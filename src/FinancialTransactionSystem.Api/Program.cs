using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application;
using FinancialTransactionSystem.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddLocalization();
builder.Services.AddTransient<ProblemResponseFactory>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services
    .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
            context.HttpContext.RequestServices
                .GetRequiredService<ProblemResponseFactory>()
                .ModelStateResult(context.HttpContext, context.ModelState);
    });

var app = builder.Build();

app.UseRequestLocalization(options => options
    .SetDefaultCulture(LocalizationConstants.DefaultCulture)
    .AddSupportedCultures(LocalizationConstants.SupportedCultures)
    .AddSupportedUICultures(LocalizationConstants.SupportedCultures));

app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
