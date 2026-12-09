using FinancialTransactionSystem.Application.Customers;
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
        return services;
    }
}
