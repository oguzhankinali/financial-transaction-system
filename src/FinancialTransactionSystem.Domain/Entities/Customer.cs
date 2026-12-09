namespace FinancialTransactionSystem.Domain.Entities;

public class Customer
{
    private Customer()
    {
    }

    public long Id { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static Customer Create(string firstName, string lastName, string email, DateTime utcNow)
    {
        var customer = new Customer { CreatedAt = utcNow };
        customer.Apply(firstName, lastName, email, utcNow);
        return customer;
    }

    public void Update(string firstName, string lastName, string email, DateTime utcNow)
    {
        Apply(firstName, lastName, email, utcNow);
    }

    public static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private void Apply(string firstName, string lastName, string email, DateTime utcNow)
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = NormalizeEmail(email);
        UpdatedAt = utcNow;
    }
}
