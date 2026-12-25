using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;
using ProcessamentoTransacoes.Api.Excecoes;
using ProcessamentoTransacoes.Api.Repositories;
using ProcessamentoTransacoes.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var conexao = builder.Configuration.GetConnectionString("BancoDeDados");
if (string.IsNullOrWhiteSpace(conexao))
{
    throw new InvalidOperationException(
        "Configure a string de conexão em ConnectionStrings:BancoDeDados (veja o README).");
}

builder.Services.AddDbContext<TransacoesDbContext>(opcoes => opcoes.UseSqlServer(conexao));

// Scoped: uma instância por requisição, o mesmo tempo de vida do contexto do banco que eles usam.
builder.Services.AddScoped<IEstabelecimentoRepository, EstabelecimentoRepository>();
builder.Services.AddScoped<ITransacaoRepository, TransacaoRepository>();

// O service recebe os repositories pelo construtor, então tem o mesmo tempo de vida deles.
builder.Services.AddScoped<ITransacaoService, TransacaoService>();

builder.Services
    .AddControllers(opcoes =>
    {
        // No erro de validação, o campo aparece com o nome do JSON ("value"), não com o da propriedade ("Valor").
        opcoes.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    })
    .ConfigureApiBehaviorOptions(opcoes =>
    {
        // Resposta 400 com as mensagens em português, no mesmo formato dos outros erros.
        opcoes.InvalidModelStateResponseFactory = RespostaDeValidacao.Criar;
    });

// As exceções viram resposta JSON com o status certo em um único lugar, o TratadorDeErros.
builder.Services.AddExceptionHandler<TratadorDeErros>();
builder.Services.AddProblemDetails();

// Swagger: a página que documenta os endpoints e permite testar a API pelo navegador.
builder.Services.AddSwaggerGen();

// Autenticação JWT: extra opcional. O enunciado não pede autenticação, então ela vem desligada.
bool exigirToken = builder.Configuration.GetValue<bool>("Autenticacao:ExigirToken");
if (exigirToken)
{
    // Emissor, audiência e chave que validam o token vêm da configuração, nunca do código.
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    builder.Services.AddAuthorization();
}

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // O endereço que aparece no terminal, sem o /swagger, leva à página do Swagger em vez de responder 404.
    app.MapGet("/", () => Results.Redirect("/swagger"));
}

if (exigirToken)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

var controllers = app.MapControllers();
if (exigirToken)
{
    // Os dois endpoints passam a exigir um token válido; sem ele a resposta é 401.
    controllers.RequireAuthorization();
}

app.Run();
