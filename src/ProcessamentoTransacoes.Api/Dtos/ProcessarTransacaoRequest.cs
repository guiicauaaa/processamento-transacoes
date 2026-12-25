using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProcessamentoTransacoes.Api.Dtos;

/// <summary>
/// Corpo do <c>POST /transactions/process</c>. Os nomes dos campos no JSON são os do enunciado.
/// </summary>
/// <remarks>
/// Os textos têm o tamanho máximo das colunas do banco: 50 ou 20 caracteres.
/// Data, valor e antecipação são anuláveis (<c>?</c>) para o <c>[Required]</c> perceber o campo que não veio.
/// Sem o <c>?</c>, um <c>isAnticipated</c> ausente viraria <c>false</c> e um <c>paymentDate</c> ausente viraria
/// 01/01/0001, sem erro nenhum. Um <c>value</c> ausente viraria 0 e o erro seria o de valor inválido.
/// </remarks>
public class ProcessarTransacaoRequest
{
    [JsonPropertyName("nsu")]
    [Required(ErrorMessage = "O campo nsu é obrigatório.")]
    [StringLength(50, ErrorMessage = "O campo nsu deve ter no máximo 50 caracteres.")]
    public string Nsu { get; set; } = string.Empty;

    [JsonPropertyName("merchantId")]
    [Required(ErrorMessage = "O campo merchantId é obrigatório.")]
    [StringLength(50, ErrorMessage = "O campo merchantId deve ter no máximo 50 caracteres.")]
    public string CodigoDoEstabelecimento { get; set; } = string.Empty;

    [JsonPropertyName("paymentDate")]
    [Required(ErrorMessage = "O campo paymentDate é obrigatório.")]
    public DateTime? DataDoPagamento { get; set; }

    /// <summary>"credito" ou "debito". A lista aceita é conferida no Service.</summary>
    [JsonPropertyName("paymentMethod")]
    [Required(ErrorMessage = "O campo paymentMethod é obrigatório.")]
    [StringLength(20, ErrorMessage = "O campo paymentMethod deve ter no máximo 20 caracteres.")]
    public string FormaDePagamento { get; set; } = string.Empty;

    /// <summary>"Visa", "Mastercard" ou "Elo". A lista aceita é conferida no Service.</summary>
    [JsonPropertyName("brand")]
    [Required(ErrorMessage = "O campo brand é obrigatório.")]
    [StringLength(20, ErrorMessage = "O campo brand deve ter no máximo 20 caracteres.")]
    public string Bandeira { get; set; } = string.Empty;

    /// <summary>Valor da transação, em centavos.</summary>
    [JsonPropertyName("value")]
    [Required(ErrorMessage = "O campo value é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "O campo value deve ser um inteiro maior que zero (centavos).")]
    public int? Valor { get; set; }

    [JsonPropertyName("isAnticipated")]
    [Required(ErrorMessage = "O campo isAnticipated é obrigatório.")]
    public bool? Antecipada { get; set; }
}
