using Microsoft.AspNetCore.Mvc;
using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Services;

namespace ProcessamentoTransacoes.Api.Controllers;

/// <summary>
/// Recebe as requisições HTTP e devolve as respostas. Não tem regra de negócio: tudo é pedido ao Service.
/// </summary>
[ApiController]
[Route("transactions")]
public class TransacoesController : ControllerBase
{
    private readonly ITransacaoService _service;

    public TransacoesController(ITransacaoService service)
    {
        _service = service;
    }

    /// <summary>Processa uma transação: calcula o valor líquido e grava o resultado.</summary>
    [HttpPost("process")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransacaoResponse>> ProcessarAsync(
        ProcessarTransacaoRequest requisicao, CancellationToken cancelamento)
    {
        TransacaoResponse resposta = await _service.ProcessarAsync(requisicao, cancelamento);

        // 201 (Created) com o endereço em que a transação gravada pode ser consultada.
        return Created($"/transactions?nsu={Uri.EscapeDataString(resposta.Nsu)}", resposta);
    }
}
