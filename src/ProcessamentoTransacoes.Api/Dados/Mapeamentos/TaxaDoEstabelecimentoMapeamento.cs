using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Dados.Mapeamentos;

public class TaxaDoEstabelecimentoMapeamento : IEntityTypeConfiguration<TaxaDoEstabelecimento>
{
    public void Configure(EntityTypeBuilder<TaxaDoEstabelecimento> tabela)
    {
        tabela.ToTable("MerchantFees");
        tabela.HasKey(t => t.Id);

        tabela.Property(t => t.Id).HasColumnName("Id");
        tabela.Property(t => t.CodigoDoEstabelecimento).HasColumnName("MerchantId").HasMaxLength(50).IsUnicode(false).IsRequired();
        tabela.Property(t => t.FormaDePagamento).HasColumnName("PaymentMethod").HasMaxLength(20).IsUnicode(false).IsRequired();
        tabela.Property(t => t.Bandeira).HasColumnName("Brand").HasMaxLength(20).IsUnicode(false).IsRequired();
        tabela.Property(t => t.Taxa).HasColumnName("Fee").HasPrecision(5, 4);
        tabela.Property(t => t.CriadoEm).HasColumnName("CreatedAt").HasDefaultValueSql("GETDATE()");

        // Só pode existir uma taxa por estabelecimento + forma de pagamento + bandeira.
        tabela.HasIndex(t => new { t.CodigoDoEstabelecimento, t.FormaDePagamento, t.Bandeira })
            .IsUnique()
            .HasDatabaseName("UQ_MerchantFees");

        tabela.HasOne<Estabelecimento>()
            .WithMany()
            .HasForeignKey(t => t.CodigoDoEstabelecimento)
            .HasPrincipalKey(e => e.Codigo)
            .HasConstraintName("FK_MerchantFees_Merchant");
    }
}
