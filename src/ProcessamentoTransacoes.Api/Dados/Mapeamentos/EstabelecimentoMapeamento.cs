using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Dados.Mapeamentos;

public class EstabelecimentoMapeamento : IEntityTypeConfiguration<Estabelecimento>
{
    public void Configure(EntityTypeBuilder<Estabelecimento> tabela)
    {
        tabela.ToTable("Merchants");
        tabela.HasKey(e => e.Id);

        tabela.Property(e => e.Id).HasColumnName("Id");
        tabela.Property(e => e.Codigo).HasColumnName("MerchantId").HasMaxLength(50).IsUnicode(false).IsRequired();
        tabela.Property(e => e.Nome).HasColumnName("Name").HasMaxLength(200).IsUnicode(false).IsRequired();
        tabela.Property(e => e.TaxaDeAntecipacao).HasColumnName("AnticipationFee").HasPrecision(5, 4);
        tabela.Property(e => e.CriadoEm).HasColumnName("CreatedAt").HasDefaultValueSql("GETDATE()");

        // MerchantId é UNIQUE no banco, e é para ele (não para o Id) que as outras tabelas apontam.
        tabela.HasAlternateKey(e => e.Codigo);
    }
}
