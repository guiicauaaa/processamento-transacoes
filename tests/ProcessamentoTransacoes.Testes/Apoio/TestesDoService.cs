using Microsoft.Extensions.Logging.Abstractions;
using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Services;

namespace ProcessamentoTransacoes.Testes.Apoio;

/// <summary>
/// Base dos testes do Service: monta o <see cref="TransacaoService"/> com os repositórios falsos, já com
/// o seed do enunciado. O xUnit cria uma instância da classe para cada teste, então todo teste começa
/// sem nenhuma transação gravada.
/// </summary>
public abstract class TestesDoService
{
    protected TestesDoService()
    {
        // NullLogger: o Service registra log, mas nos testes ele não é escrito em lugar nenhum.
        Service = new TransacaoService(Estabelecimentos, Transacoes, NullLogger<TransacaoService>.Instance);
    }

    protected EstabelecimentoRepositoryFalso Estabelecimentos { get; } =
        EstabelecimentoRepositoryFalso.ComSeedDoEnunciado();

    protected TransacaoRepositoryFalso Transacoes { get; } = new();

    protected TransacaoService Service { get; }

    /// <summary>
    /// Requisição válida. Sem argumentos é o exemplo do enunciado (M003, débito, Visa, 1180, sem antecipação);
    /// cada teste troca só o campo que interessa.
    /// </summary>
    protected static ProcessarTransacaoRequest Requisicao(
        string nsu = "NSU-0001",
        string estabelecimento = "M003",
        string formaDePagamento = "debito",
        string bandeira = "Visa",
        int valor = 1180,
        bool antecipada = false)
    {
        return new ProcessarTransacaoRequest
        {
            Nsu = nsu,
            CodigoDoEstabelecimento = estabelecimento,
            DataDoPagamento = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc),
            FormaDePagamento = formaDePagamento,
            Bandeira = bandeira,
            Valor = valor,
            Antecipada = antecipada,
        };
    }

    protected Task<TransacaoResponse> ProcessarAsync(ProcessarTransacaoRequest requisicao)
    {
        return Service.ProcessarAsync(requisicao, CancellationToken.None);
    }
}
