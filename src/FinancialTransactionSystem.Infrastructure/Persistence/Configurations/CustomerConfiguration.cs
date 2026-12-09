using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.FirstName).IsRequired().HasMaxLength(FieldLengths.Name);
        builder.Property(c => c.LastName).IsRequired().HasMaxLength(FieldLengths.Name);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(FieldLengths.Email);
        builder.Property(c => c.CreatedAt).HasColumnType(ColumnTypes.Timestamp);
        builder.Property(c => c.UpdatedAt).HasColumnType(ColumnTypes.Timestamp);

        builder.HasIndex(c => c.Email).IsUnique().HasDatabaseName(ConstraintNames.CustomerEmail);
    }
}
