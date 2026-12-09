namespace FinancialTransactionSystem.Application.Customers;

public sealed record SaveCustomerRequest(string FirstName, string LastName, string Email);
