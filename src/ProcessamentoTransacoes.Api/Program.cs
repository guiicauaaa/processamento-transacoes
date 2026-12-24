using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;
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

builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
