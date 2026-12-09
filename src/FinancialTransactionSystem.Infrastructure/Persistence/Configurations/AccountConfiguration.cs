using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts", table =>
            table.HasCheckConstraint("CK_Accounts_Balance_NonNegative", "\"Balance\" >= 0"));

        builder.HasKey(a => a.Id);

        builder.Property(a => a.AccountNumber).IsRequired().HasMaxLength(FieldLengths.AccountNumber);
        builder.Property(a => a.Balance).HasPrecision(MoneyConstants.Precision, MoneyConstants.Scale);
        builder.Property(a => a.CreatedAt).HasColumnType(ColumnTypes.Timestamp);

        builder.HasIndex(a => a.AccountNumber).IsUnique();

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
