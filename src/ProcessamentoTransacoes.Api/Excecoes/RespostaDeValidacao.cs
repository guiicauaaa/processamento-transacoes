using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProcessamentoTransacoes.Api.Excecoes;

/// <summary>
/// Monta a resposta 400 (Bad Request) da requisição que não passa na validação de entrada, no mesmo formato
/// dos outros erros da API e com as mensagens em português.
/// </summary>
public static class RespostaDeValidacao
{
    public const string Titulo = "Dados inválidos";

    private const string CorpoInvalido =
        "O corpo da requisição deve ser um JSON válido com os dados da transação.";

    public static IActionResult Criar(ActionContext contexto)
    {
        var fabrica = contexto.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();

        ValidationProblemDetails problema = fabrica.CreateValidationProblemDetails(
            contexto.HttpContext,
            ErrosDeLeituraDoJson(contexto.ModelState) ?? contexto.ModelState,
            StatusCodes.Status400BadRequest,
            Titulo);

        return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
    }

    // Quando o JSON não pode ser lido (corpo vazio, texto malformado, tipo errado em um campo), o framework
    // informa a causa em inglês e com detalhes internos, na chave "$.campo", "$" ou vazia (corpo vazio). Aqui
    // ela vira uma mensagem em português, na chave com o nome do campo. Devolve null quando o JSON foi lido sem
    // problema.
    private static ModelStateDictionary? ErrosDeLeituraDoJson(ModelStateDictionary estado)
    {
        var erros = new ModelStateDictionary();

        foreach (string chave in estado.Where(item => item.Value?.Errors.Count > 0).Select(item => item.Key))
        {
            if (chave.StartsWith("$.", StringComparison.Ordinal))
            {
                string campo = chave[2..];
                erros.AddModelError(campo, $"O campo {campo} está em um formato inválido.");
            }
            else if (chave.Length == 0 || chave.StartsWith('$'))
            {
                // O problema é o corpo: veio vazio, cortado, não é um objeto JSON ou tem erro em um campo de
                // nome fora do padrão (chave "$['nome']").
                erros.AddModelError("$", CorpoInvalido);
            }
        }

        return erros.ErrorCount > 0 ? erros : null;
    }
}
