namespace ProcessamentoTransacoes.Api.Entidades;

/// <summary>
/// Transação já processada, com o valor líquido calculado.
/// Corresponde à tabela <c>ProcessedTransactions</c>.
/// </summary>
public class TransacaoProcessada
{
    /// <summary>Identificador interno, gerado pelo banco.</summary>
    public int Id { get; set; }

    /// <summary>Número sequencial único: identifica uma única transação.</summary>
    public string Nsu { get; set; } = string.Empty;

    /// <summary>Código do estabelecimento que enviou a transação (coluna <c>MerchantId</c>).</summary>
    public string CodigoDoEstabelecimento { get; set; } = string.Empty;

    public DateTime DataDoPagamento { get; set; }

    /// <summary>"credito" ou "debito".</summary>
    public string FormaDePagamento { get; set; } = string.Empty;

    /// <summary>"Visa", "Mastercard" ou "Elo".</summary>
    public string Bandeira { get; set; } = string.Empty;

    /// <summary>Valor bruto, em centavos.</summary>
    public int ValorOriginal { get; set; }

    /// <summary>Valor a repassar ao estabelecimento depois das taxas, em centavos.</summary>
    public int ValorLiquido { get; set; }

    public bool Antecipada { get; set; }

    /// <summary>Momento em que a API processou a transação, em UTC.</summary>
    public DateTime ProcessadaEm { get; set; }
}
