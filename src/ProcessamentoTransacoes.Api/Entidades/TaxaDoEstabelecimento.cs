namespace ProcessamentoTransacoes.Api.Entidades;

/// <summary>
/// Taxa cobrada de um estabelecimento para uma forma de pagamento e uma bandeira.
/// Corresponde à tabela <c>MerchantFees</c>.
/// </summary>
public class TaxaDoEstabelecimento
{
    /// <summary>Identificador interno, gerado pelo banco.</summary>
    public int Id { get; set; }

    /// <summary>Código do estabelecimento dono da taxa (coluna <c>MerchantId</c>).</summary>
    public string CodigoDoEstabelecimento { get; set; } = string.Empty;

    /// <summary>"credito" ou "debito".</summary>
    public string FormaDePagamento { get; set; } = string.Empty;

    /// <summary>"Visa", "Mastercard" ou "Elo".</summary>
    public string Bandeira { get; set; } = string.Empty;

    /// <summary>Taxa em fração: 0.0250 equivale a 2,5%.</summary>
    public decimal Taxa { get; set; }

    public DateTime CriadoEm { get; set; }
}
