using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Domain;

public class CustomerTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_TrimsNamesAndNormalizesEmail()
    {
        var customer = Customer.Create("  Ayse ", " Yilmaz  ", "  Ayse.Yilmaz@Example.COM ", Now);

        Assert.Equal("Ayse", customer.FirstName);
        Assert.Equal("Yilmaz", customer.LastName);
        Assert.Equal("ayse.yilmaz@example.com", customer.Email);
        Assert.Equal(Now, customer.CreatedAt);
        Assert.Equal(Now, customer.UpdatedAt);
    }

    [Fact]
    public void Update_ChangesDetails_AndKeepsCreatedAt()
    {
        var customer = Customer.Create("Ayse", "Yilmaz", "ayse@example.com", Now);
        var later = Now.AddHours(1);

        customer.Update("Fatma", "Demir", " FATMA@Example.com ", later);

        Assert.Equal("Fatma", customer.FirstName);
        Assert.Equal("fatma@example.com", customer.Email);
        Assert.Equal(Now, customer.CreatedAt);
        Assert.Equal(later, customer.UpdatedAt);
    }
}
