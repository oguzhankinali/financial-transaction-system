using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
            table.HasCheckConstraint("CK_Users_Role", "\"Role\" IN ('Operator', 'Viewer')"));
        builder.HasKey(u => u.Id);

        builder.Property(u => u.UserName).IsRequired().HasMaxLength(FieldLengths.UserName);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(FieldLengths.PasswordHash);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(FieldLengths.EnumName);

        builder.HasIndex(u => u.UserName).IsUnique();
    }
}
