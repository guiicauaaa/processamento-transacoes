using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;

var builder = WebApplication.CreateBuilder(args);

var conexao = builder.Configuration.GetConnectionString("BancoDeDados");
if (string.IsNullOrWhiteSpace(conexao))
{
    throw new InvalidOperationException(
        "Configure a string de conexão em ConnectionStrings:BancoDeDados (veja o README).");
}

builder.Services.AddDbContext<TransacoesDbContext>(opcoes => opcoes.UseSqlServer(conexao));
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
