using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProcessamentoTransacoes.Api.Excecoes;

/// <summary>
/// Ponto único em que uma exceção vira resposta HTTP: escolhe o status e devolve o erro em JSON, sempre no
/// mesmo formato (ProblemDetails). Por isso o controller não precisa de try/catch.
/// </summary>
public class TratadorDeErros : IExceptionHandler
{
    private const string TipoDoConteudo = "application/problem+json; charset=utf-8";

    private readonly ProblemDetailsFactory _fabrica;
    private readonly ILogger<TratadorDeErros> _logger;

    public TratadorDeErros(ProblemDetailsFactory fabrica, ILogger<TratadorDeErros> logger)
    {
        _fabrica = fabrica;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto, Exception erro, CancellationToken cancelamento)
    {
        ProblemDetails problema = erro switch
        {
            DadosInvalidosException invalido => DadosInvalidos(contexto, invalido),
            EstabelecimentoNaoEncontradoException => Problema(
                contexto, StatusCodes.Status404NotFound, "Estabelecimento não encontrado", erro.Message),
            NsuDuplicadoException => Problema(
                contexto, StatusCodes.Status409Conflict, "NSU duplicado", erro.Message),
            BadHttpRequestException recusada => RequisicaoRecusada(contexto, recusada),
            _ => ErroInesperado(contexto, erro),
        };

        contexto.Response.StatusCode = problema.Status!.Value;

        // Escrito pelo tipo real do objeto, para que a lista "errors" do 400 também saia no JSON.
        await contexto.Response.WriteAsJsonAsync(
            problema, problema.GetType(), options: null, contentType: TipoDoConteudo, cancelamento);

        // true: a exceção foi tratada aqui e a resposta já foi escrita.
        return true;
    }

    private ValidationProblemDetails DadosInvalidos(HttpContext contexto, DadosInvalidosException erro)
    {
        var erros = new ModelStateDictionary();
        erros.AddModelError(erro.Campo, erro.Message);

        return _fabrica.CreateValidationProblemDetails(
            contexto, erros, StatusCodes.Status400BadRequest, RespostaDeValidacao.Titulo);
    }

    private ProblemDetails Problema(HttpContext contexto, int status, string titulo, string detalhe)
    {
        return _fabrica.CreateProblemDetails(contexto, status, titulo, detail: detalhe);
    }

    private ProblemDetails RequisicaoRecusada(HttpContext contexto, BadHttpRequestException erro)
    {
        // O servidor recusou a requisição antes de ela chegar ao controller (corpo acima do limite, por
        // exemplo). É erro de quem chamou: a resposta mantém o status indicado pelo servidor, não vira 500.
        _logger.LogWarning(
            "Requisição recusada pelo servidor em {Metodo} {Caminho}: {Motivo}",
            contexto.Request.Method, contexto.Request.Path, erro.Message);

        return Problema(
            contexto, erro.StatusCode, "Requisição recusada",
            "O servidor não conseguiu ler a requisição. Confira o tamanho e o formato do corpo.");
    }

    private ProblemDetails ErroInesperado(HttpContext contexto, Exception erro)
    {
        // O detalhe do erro fica só no log. Quem chamou recebe uma mensagem genérica, sem dados internos.
        _logger.LogError(
            erro, "Erro inesperado em {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);

        return Problema(
            contexto, StatusCodes.Status500InternalServerError, "Erro interno",
            "Ocorreu um erro inesperado ao processar a requisição.");
    }
}
