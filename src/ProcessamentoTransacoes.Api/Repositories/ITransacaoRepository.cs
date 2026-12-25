using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Repositories;

/// <summary>
/// Leitura e gravação das transações processadas (tabela <c>ProcessedTransactions</c>).
/// </summary>
public interface ITransacaoRepository
{
    /// <summary>Diz se já existe uma transação gravada com este NSU.</summary>
    Task<bool> ExisteNsuAsync(string nsu, CancellationToken cancelamento);

    /// <summary>
    /// Grava a transação e deixa na própria entidade o <c>Id</c> gerado pelo banco. Devolve <c>false</c>,
    /// sem gravar, quando o banco recusa a linha porque o NSU já existe. É a proteção para dois pedidos
    /// com o mesmo NSU que chegam ao mesmo tempo. Qualquer outro erro do banco sobe como exceção.
    /// </summary>
    Task<bool> TentarAdicionarAsync(TransacaoProcessada transacao, CancellationToken cancelamento);

    /// <summary>
    /// Lista as transações na ordem em que foram gravadas. Um filtro nulo não é aplicado;
    /// com os dois nulos, devolve todas.
    /// </summary>
    Task<List<TransacaoProcessada>> ListarAsync(
        string? codigoDoEstabelecimento, string? nsu, CancellationToken cancelamento);
}
