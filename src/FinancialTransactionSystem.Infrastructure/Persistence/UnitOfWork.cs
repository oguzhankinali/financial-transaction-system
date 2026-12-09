using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinancialTransactionSystem.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;

    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgresException)
        {
            throw new UniqueConstraintViolationException(postgresException.ConstraintName ?? string.Empty, exception);
        }
    }
}
