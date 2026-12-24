using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Repositories;

/// <summary>
/// Leitura dos estabelecimentos e das taxas cadastradas (tabelas <c>Merchants</c> e <c>MerchantFees</c>).
/// </summary>
public interface IEstabelecimentoRepository
{
    /// <summary>Busca o estabelecimento pelo código, como "M001". Devolve nulo se não existir.</summary>
    Task<Estabelecimento?> ObterPorCodigoAsync(string codigo, CancellationToken cancelamento);

    /// <summary>
    /// Busca a taxa cadastrada para o estabelecimento, a forma de pagamento e a bandeira.
    /// Devolve nulo quando a combinação não tem taxa cadastrada, o que é diferente de taxa zero.
    /// </summary>
    Task<decimal?> ObterTaxaAsync(
        string codigoDoEstabelecimento, string formaDePagamento, string bandeira, CancellationToken cancelamento);
}
