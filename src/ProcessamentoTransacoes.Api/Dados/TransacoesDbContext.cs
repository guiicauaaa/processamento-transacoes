using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Dados;

/// <summary>
/// Acesso do Entity Framework Core ao banco. As tabelas são criadas pelos scripts da pasta
/// <c>sql</c>; aqui existe só o mapeamento das classes para elas.
/// </summary>
public class TransacoesDbContext : DbContext
{
    public TransacoesDbContext(DbContextOptions<TransacoesDbContext> opcoes) : base(opcoes)
    {
    }

    public DbSet<Estabelecimento> Estabelecimentos => Set<Estabelecimento>();

    public DbSet<TaxaDoEstabelecimento> TaxasDosEstabelecimentos => Set<TaxaDoEstabelecimento>();

    public DbSet<TransacaoProcessada> TransacoesProcessadas => Set<TransacaoProcessada>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aplica todas as classes de mapeamento da pasta Dados/Mapeamentos.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TransacoesDbContext).Assembly);
    }
}
