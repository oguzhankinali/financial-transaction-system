using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Application.Reports;
using FinancialTransactionSystem.Application.Transactions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<SaveCustomerRequestValidator>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddSingleton<IAccountNumberGenerator, AccountNumberGenerator>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ITransactionQueryService, TransactionQueryService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<UserSeeder>();
        return services;
    }
}
