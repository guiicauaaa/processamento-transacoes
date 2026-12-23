namespace ProcessamentoTransacoes.Api.Entidades;

/// <summary>
/// Estabelecimento parceiro que envia as transações. Corresponde à tabela <c>Merchants</c>.
/// </summary>
public class Estabelecimento
{
    /// <summary>Identificador interno, gerado pelo banco.</summary>
    public int Id { get; set; }

    /// <summary>Código único do estabelecimento, como "M001" (coluna <c>MerchantId</c>).</summary>
    public string Codigo { get; set; } = string.Empty;

    public string Nome { get; set; } = string.Empty;

    /// <summary>Taxa de antecipação em fração: 0.0150 equivale a 1,5%.</summary>
    public decimal TaxaDeAntecipacao { get; set; }

    public DateTime CriadoEm { get; set; }
}
