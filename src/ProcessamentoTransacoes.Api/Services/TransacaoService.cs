using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Api.Excecoes;
using ProcessamentoTransacoes.Api.Repositories;

namespace ProcessamentoTransacoes.Api.Services;

public class TransacaoService : ITransacaoService
{
    // Valores aceitos, na grafia do enunciado e do cadastro de taxas. É nessa grafia que a transação é gravada.
    private static readonly string[] FormasDePagamentoAceitas = { "credito", "debito" };
    private static readonly string[] BandeirasAceitas = { "Visa", "Mastercard", "Elo" };

    private readonly IEstabelecimentoRepository _estabelecimentos;
    private readonly ITransacaoRepository _transacoes;
    private readonly ILogger<TransacaoService> _logger;

    public TransacaoService(
        IEstabelecimentoRepository estabelecimentos,
        ITransacaoRepository transacoes,
        ILogger<TransacaoService> logger)
    {
        _estabelecimentos = estabelecimentos;
        _transacoes = transacoes;
        _logger = logger;
    }

    public async Task<TransacaoResponse> ProcessarAsync(
        ProcessarTransacaoRequest requisicao, CancellationToken cancelamento)
    {
        _logger.LogInformation(
            "Transação recebida: NSU {Nsu}, estabelecimento {Estabelecimento}, {FormaDePagamento} {Bandeira}, " +
            "valor {Valor}, antecipada {Antecipada}",
            requisicao.Nsu, requisicao.CodigoDoEstabelecimento, requisicao.FormaDePagamento, requisicao.Bandeira,
            requisicao.Valor, requisicao.Antecipada);

        // Primeiro o que não depende do banco: valor fora da lista aceita é recusado antes de qualquer consulta.
        string formaDePagamento = Normalizar(requisicao.FormaDePagamento, FormasDePagamentoAceitas, "paymentMethod");
        string bandeira = Normalizar(requisicao.Bandeira, BandeirasAceitas, "brand");
        string nsu = requisicao.Nsu.Trim();

        if (await _transacoes.ExisteNsuAsync(nsu, cancelamento))
        {
            throw NsuDuplicado(nsu);
        }

        Estabelecimento estabelecimento =
            await ObterEstabelecimentoAsync(requisicao.CodigoDoEstabelecimento.Trim(), cancelamento);

        decimal? taxa = await _estabelecimentos.ObterTaxaAsync(
            estabelecimento.Codigo, formaDePagamento, bandeira, cancelamento);

        // A requisição chega validada pela entrada da API: value, isAnticipated e paymentDate estão preenchidos.
        int valor = requisicao.Valor!.Value;
        bool antecipada = requisicao.Antecipada!.Value;

        // A taxa de antecipação do estabelecimento só entra na conta quando a transação é antecipada.
        decimal taxaDeAntecipacao = antecipada ? estabelecimento.TaxaDeAntecipacao : 0m;

        var transacao = new TransacaoProcessada
        {
            Nsu = nsu,
            // O código é gravado como está no cadastro, não como foi digitado (por exemplo, "m001").
            CodigoDoEstabelecimento = estabelecimento.Codigo,
            DataDoPagamento = ParaUtc(requisicao.DataDoPagamento!.Value),
            FormaDePagamento = formaDePagamento,
            Bandeira = bandeira,
            ValorOriginal = valor,
            ValorLiquido = CalcularValorLiquido(valor, taxa, taxaDeAntecipacao),
            Antecipada = antecipada,
            ProcessadaEm = DateTime.UtcNow,
        };

        if (!await _transacoes.TentarAdicionarAsync(transacao, cancelamento))
        {
            // Outro pedido com o mesmo NSU gravou primeiro, entre a consulta lá em cima e esta gravação.
            // O banco recusou a linha pela regra de NSU único.
            throw NsuDuplicado(nsu);
        }

        RegistrarCalculo(transacao, taxa, taxaDeAntecipacao);

        return ParaResposta(transacao);
    }

    public async Task<List<TransacaoResponse>> ListarAsync(
        string? codigoDoEstabelecimento, string? nsu, CancellationToken cancelamento)
    {
        List<TransacaoProcessada> transacoes = await _transacoes.ListarAsync(
            FiltroOuNulo(codigoDoEstabelecimento), FiltroOuNulo(nsu), cancelamento);

        return transacoes.Select(ParaResposta).ToList();
    }

    // Devolve o valor na grafia aceita, sem diferenciar maiúsculas de minúsculas: "VISA" vira "Visa".
    private string Normalizar(string valor, string[] aceitos, string campo)
    {
        string informado = valor.Trim();
        string? aceito = aceitos.FirstOrDefault(a => a.Equals(informado, StringComparison.OrdinalIgnoreCase));

        if (aceito is null)
        {
            _logger.LogWarning(
                "Transação recusada: {Campo} com valor fora da lista aceita ({Valor})", campo, informado);
            throw new DadosInvalidosException(
                campo, $"O campo {campo} deve ser um destes valores: {string.Join(", ", aceitos)}.");
        }

        return aceito;
    }

    // Registra a recusa no log e devolve a exceção que vira 409 (Conflict).
    private NsuDuplicadoException NsuDuplicado(string nsu)
    {
        _logger.LogWarning("Transação recusada: já existe uma transação com o NSU {Nsu}", nsu);

        return new NsuDuplicadoException(nsu);
    }

    private async Task<Estabelecimento> ObterEstabelecimentoAsync(string codigo, CancellationToken cancelamento)
    {
        Estabelecimento? estabelecimento = await _estabelecimentos.ObterPorCodigoAsync(codigo, cancelamento);

        if (estabelecimento is null)
        {
            _logger.LogWarning("Transação recusada: estabelecimento {Estabelecimento} não encontrado", codigo);
            throw new EstabelecimentoNaoEncontradoException(codigo);
        }

        return estabelecimento;
    }

    // A coluna do banco não guarda fuso, então a data do pagamento é sempre gravada em UTC.
    private static DateTime ParaUtc(DateTime data)
    {
        // Data com deslocamento no JSON (por exemplo, -03:00) chega como hora local da máquina: é convertida.
        if (data.Kind == DateTimeKind.Local)
        {
            return data.ToUniversalTime();
        }

        // Data com "Z" já está em UTC. Data sem fuso é tratada como UTC, sem mudar a hora.
        return DateTime.SpecifyKind(data, DateTimeKind.Utc);
    }

    private static int CalcularValorLiquido(int valor, decimal? taxa, decimal taxaDeAntecipacao)
    {
        // Sem taxa cadastrada para a combinação, o enunciado manda devolver 0, com ou sem antecipação.
        if (taxa is null)
        {
            return 0;
        }

        // Conta em decimal, exata: 1180 - (1180 * 0.0100) = 1168.20
        decimal valorLiquido = valor - (valor * (taxa.Value + taxaDeAntecipacao));

        // Único arredondamento, sempre para cima, sobre o resultado final: 1168.20 vira 1169.
        return (int)Math.Ceiling(valorLiquido);
    }

    // Deixa no log as taxas usadas e o resultado, para que a conta de cada transação possa ser conferida.
    private void RegistrarCalculo(TransacaoProcessada transacao, decimal? taxa, decimal taxaDeAntecipacao)
    {
        if (taxa is null)
        {
            // Sem taxa não há conta para mostrar: o aviso diz qual combinação está sem cadastro.
            _logger.LogWarning(
                "Transação {Id} processada sem taxa cadastrada para {Estabelecimento}, {FormaDePagamento}, " +
                "{Bandeira}: NSU {Nsu}, valor original {ValorOriginal}, valor líquido {ValorLiquido}",
                transacao.Id, transacao.CodigoDoEstabelecimento, transacao.FormaDePagamento, transacao.Bandeira,
                transacao.Nsu, transacao.ValorOriginal, transacao.ValorLiquido);
            return;
        }

        _logger.LogInformation(
            "Transação {Id} processada: NSU {Nsu}, valor original {ValorOriginal}, taxa {Taxa}, " +
            "taxa de antecipação {TaxaDeAntecipacao}, valor líquido {ValorLiquido}",
            transacao.Id, transacao.Nsu, transacao.ValorOriginal, taxa, taxaDeAntecipacao, transacao.ValorLiquido);
    }

    // Filtro vazio ou só com espaços conta como não informado.
    private static string? FiltroOuNulo(string? filtro)
    {
        return string.IsNullOrWhiteSpace(filtro) ? null : filtro.Trim();
    }

    private static TransacaoResponse ParaResposta(TransacaoProcessada transacao)
    {
        return new TransacaoResponse
        {
            Id = transacao.Id,
            Nsu = transacao.Nsu,
            CodigoDoEstabelecimento = transacao.CodigoDoEstabelecimento,
            DataDoPagamento = transacao.DataDoPagamento,
            FormaDePagamento = transacao.FormaDePagamento,
            Bandeira = transacao.Bandeira,
            ValorOriginal = transacao.ValorOriginal,
            ValorLiquido = transacao.ValorLiquido,
            Antecipada = transacao.Antecipada,
            ProcessadaEm = transacao.ProcessadaEm,
        };
    }
}
