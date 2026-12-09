using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    private const string Deposit = $"'{nameof(TransactionType.Deposit)}'";
    private const string Withdraw = $"'{nameof(TransactionType.Withdraw)}'";
    private const string Transfer = $"'{nameof(TransactionType.Transfer)}'";
    private const string Succeeded = $"'{nameof(TransactionStatus.Succeeded)}'";
    private const string Failed = $"'{nameof(TransactionStatus.Failed)}'";

    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions", table =>
        {
            table.HasCheckConstraint("CK_Transactions_Amount_Positive", "\"Amount\" > 0");

            table.HasCheckConstraint("CK_Transactions_Accounts_MatchType",
                $"(\"Type\" = {Deposit} AND \"SourceAccountId\" IS NULL AND \"TargetAccountId\" IS NOT NULL) OR " +
                $"(\"Type\" = {Withdraw} AND \"SourceAccountId\" IS NOT NULL AND \"TargetAccountId\" IS NULL) OR " +
                $"(\"Type\" = {Transfer} AND \"SourceAccountId\" IS NOT NULL AND \"TargetAccountId\" IS NOT NULL)");

            table.HasCheckConstraint("CK_Transactions_Source_Differs_Target",
                "\"SourceAccountId\" IS NULL OR \"TargetAccountId\" IS NULL OR \"SourceAccountId\" <> \"TargetAccountId\"");

            table.HasCheckConstraint("CK_Transactions_Status_Completed",
                $"(\"Status\" = {Succeeded} AND \"FailureCode\" IS NULL AND \"CompletedAt\" IS NOT NULL) OR " +
                $"(\"Status\" = {Failed} AND \"FailureCode\" IS NOT NULL AND \"CompletedAt\" IS NOT NULL)");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.ReferenceNo).IsRequired().HasMaxLength(FieldLengths.ReferenceNo);
        builder.Property(t => t.IdempotencyKey).IsRequired().HasMaxLength(FieldLengths.IdempotencyKey);
        builder.Property(t => t.RequestHash).IsRequired().HasMaxLength(FieldLengths.RequestHash);
        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(FieldLengths.EnumName);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(FieldLengths.EnumName);
        builder.Property(t => t.Amount).HasPrecision(MoneyConstants.Precision, MoneyConstants.Scale);
        builder.Property(t => t.FailureCode).HasMaxLength(FieldLengths.FailureCode);
        builder.Property(t => t.CreatedAt).HasColumnType(ColumnTypes.Timestamp);
        builder.Property(t => t.CompletedAt).HasColumnType(ColumnTypes.Timestamp);

        builder.HasIndex(t => t.ReferenceNo).IsUnique();
        builder.HasIndex(t => t.IdempotencyKey).IsUnique();
        builder.HasIndex(t => new { t.SourceAccountId, t.CreatedAt });
        builder.HasIndex(t => new { t.TargetAccountId, t.CreatedAt });
        builder.HasIndex(t => t.CreatedAt);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.SourceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.TargetAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
