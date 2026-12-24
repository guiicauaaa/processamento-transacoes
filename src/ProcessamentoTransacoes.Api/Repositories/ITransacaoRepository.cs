namespace ProcessamentoTransacoes.Api.Repositories;

/// <summary>
/// Leitura e gravação das transações processadas (tabela <c>ProcessedTransactions</c>).
/// </summary>
public interface ITransacaoRepository
{
    /// <summary>Diz se já existe uma transação gravada com este NSU.</summary>
    Task<bool> ExisteNsuAsync(string nsu, CancellationToken cancelamento);
}
