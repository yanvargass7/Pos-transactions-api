using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosTransactions.Domain.Models;

namespace PosTransactions.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(transaction => transaction.TransactionId);

        builder.Property(transaction => transaction.TransactionId)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(transaction => transaction.Nsu)
            .HasColumnName("NSU")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(transaction => transaction.TerminalId)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(transaction => transaction.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(transaction => transaction.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(transaction => transaction.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(transaction => transaction.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(transaction => new { transaction.TerminalId, transaction.Nsu })
            .IsUnique()
            .HasDatabaseName("UX_Transactions_TerminalId_NSU");
    }
}
