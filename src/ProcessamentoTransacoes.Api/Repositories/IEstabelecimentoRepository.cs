using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Repositories;

/// <summary>
/// Leitura dos estabelecimentos cadastrados (tabela <c>Merchants</c>).
/// </summary>
public interface IEstabelecimentoRepository
{
    /// <summary>Busca o estabelecimento pelo código, como "M001". Devolve nulo se não existir.</summary>
    Task<Estabelecimento?> ObterPorCodigoAsync(string codigo, CancellationToken cancelamento);
}
