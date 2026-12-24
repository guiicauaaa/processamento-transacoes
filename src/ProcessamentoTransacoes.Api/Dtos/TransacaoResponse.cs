using System.Text.Json.Serialization;

namespace ProcessamentoTransacoes.Api.Dtos;

/// <summary>
/// Transação devolvida pela API, no <c>POST /transactions/process</c> e no <c>GET /transactions</c>.
/// Os nomes dos campos no JSON e a ordem deles são os do enunciado.
/// </summary>
public class TransacaoResponse
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("nsu")]
    public string Nsu { get; set; } = string.Empty;

    [JsonPropertyName("merchantId")]
    public string CodigoDoEstabelecimento { get; set; } = string.Empty;

    [JsonPropertyName("paymentDate")]
    public DateTime DataDoPagamento { get; set; }

    [JsonPropertyName("paymentMethod")]
    public string FormaDePagamento { get; set; } = string.Empty;

    [JsonPropertyName("brand")]
    public string Bandeira { get; set; } = string.Empty;

    /// <summary>Valor bruto, em centavos.</summary>
    [JsonPropertyName("originalValue")]
    public int ValorOriginal { get; set; }

    /// <summary>Valor líquido depois das taxas, em centavos.</summary>
    [JsonPropertyName("netValue")]
    public int ValorLiquido { get; set; }

    [JsonPropertyName("isAnticipated")]
    public bool Antecipada { get; set; }

    /// <summary>Momento em que a API processou a transação, em UTC.</summary>
    [JsonPropertyName("processedAt")]
    public DateTime ProcessadaEm { get; set; }
}
