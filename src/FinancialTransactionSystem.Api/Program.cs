using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Api.Security;
using FinancialTransactionSystem.Api.Swagger;
using FinancialTransactionSystem.Application;
using FinancialTransactionSystem.Infrastructure;
using System.Text.Json.Serialization;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.UseUtcTimestamp = true;
        options.TimestampFormat = "O";
    });
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddLocalization();
builder.Services.AddTransient<ProblemResponseFactory>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddJwtAuthentication();
builder.Services.AddLoginRateLimit();
builder.Services.AddWebCors(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.OperationFilter<ApiOperationFilter>();
    options.SupportNonNullableReferenceTypes();
    options.SchemaFilter<RequiredResponsePropertiesFilter>();
    options.DescribeAllParametersInCamelCase();
});

builder.Services
    .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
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

app.UseCors(CorsConstants.PolicyName);
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

await app.SeedUsersAsync();

app.Run();

public partial class Program
{
}
