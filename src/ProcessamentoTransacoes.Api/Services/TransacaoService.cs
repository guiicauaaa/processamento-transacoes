using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Api.Excecoes;
using ProcessamentoTransacoes.Api.Repositories;

namespace ProcessamentoTransacoes.Api.Services;

public class TransacaoService : ITransacaoService
{
    private readonly IEstabelecimentoRepository _estabelecimentos;
    private readonly ITransacaoRepository _transacoes;

    public TransacaoService(IEstabelecimentoRepository estabelecimentos, ITransacaoRepository transacoes)
    {
        _estabelecimentos = estabelecimentos;
        _transacoes = transacoes;
    }

    public async Task<TransacaoResponse> ProcessarAsync(
        ProcessarTransacaoRequest requisicao, CancellationToken cancelamento)
    {
        string nsu = requisicao.Nsu.Trim();

        if (await _transacoes.ExisteNsuAsync(nsu, cancelamento))
        {
            throw new NsuDuplicadoException(nsu);
        }

        string codigo = requisicao.CodigoDoEstabelecimento.Trim();
        Estabelecimento? estabelecimento = await _estabelecimentos.ObterPorCodigoAsync(codigo, cancelamento);
        if (estabelecimento is null)
        {
            throw new EstabelecimentoNaoEncontradoException(codigo);
        }

        decimal? taxa = await _estabelecimentos.ObterTaxaAsync(
            estabelecimento.Codigo, requisicao.FormaDePagamento, requisicao.Bandeira, cancelamento);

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
            DataDoPagamento = requisicao.DataDoPagamento!.Value,
            FormaDePagamento = requisicao.FormaDePagamento,
            Bandeira = requisicao.Bandeira,
            ValorOriginal = valor,
            ValorLiquido = CalcularValorLiquido(valor, taxa, taxaDeAntecipacao),
            Antecipada = antecipada,
            ProcessadaEm = DateTime.UtcNow,
        };

        if (!await _transacoes.TentarAdicionarAsync(transacao, cancelamento))
        {
            // Outro pedido com o mesmo NSU gravou primeiro, entre a consulta lá em cima e esta gravação.
            // O banco recusou a linha pela regra de NSU único.
            throw new NsuDuplicadoException(nsu);
        }

        return ParaResposta(transacao);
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
