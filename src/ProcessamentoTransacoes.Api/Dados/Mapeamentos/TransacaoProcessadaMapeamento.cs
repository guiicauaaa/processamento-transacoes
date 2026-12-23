using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Dados.Mapeamentos;

public class TransacaoProcessadaMapeamento : IEntityTypeConfiguration<TransacaoProcessada>
{
    // DATETIME2 não guarda fuso. A API grava as datas em UTC e, na leitura, este conversor
    // devolve a marca de UTC ao valor, para o JSON de resposta sair com "Z" no fim.
    private static readonly ValueConverter<DateTime, DateTime> ComoUtc =
        new(valor => valor, valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<TransacaoProcessada> tabela)
    {
        tabela.ToTable("ProcessedTransactions");
        tabela.HasKey(t => t.Id);

        tabela.Property(t => t.Id).HasColumnName("Id");
        tabela.Property(t => t.Nsu).HasColumnName("Nsu").HasMaxLength(50).IsUnicode(false).IsRequired();
        tabela.Property(t => t.CodigoDoEstabelecimento).HasColumnName("MerchantId").HasMaxLength(50).IsUnicode(false).IsRequired();
        tabela.Property(t => t.DataDoPagamento).HasColumnName("PaymentDate").HasConversion(ComoUtc);
        tabela.Property(t => t.FormaDePagamento).HasColumnName("PaymentMethod").HasMaxLength(20).IsUnicode(false).IsRequired();
        tabela.Property(t => t.Bandeira).HasColumnName("Brand").HasMaxLength(20).IsUnicode(false).IsRequired();
        tabela.Property(t => t.ValorOriginal).HasColumnName("OriginalValue");
        tabela.Property(t => t.ValorLiquido).HasColumnName("NetValue");
        tabela.Property(t => t.Antecipada).HasColumnName("IsAnticipated");
        tabela.Property(t => t.ProcessadaEm).HasColumnName("ProcessedAt").HasConversion(ComoUtc);

        // O NSU identifica uma única transação: a constraint do banco é a última defesa contra duplicidade.
        tabela.HasIndex(t => t.Nsu).IsUnique().HasDatabaseName("UQ_ProcTrans_Nsu");

        tabela.HasOne<Estabelecimento>()
            .WithMany()
            .HasForeignKey(t => t.CodigoDoEstabelecimento)
            .HasPrincipalKey(e => e.Codigo)
            .HasConstraintName("FK_ProcTrans_Merchant");
    }
}
