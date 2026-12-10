using System.Data;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Infrastructure.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace FinancialTransactionSystem.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;
    private IDbContextTransaction? _transaction;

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
        catch (Exception exception) when (PostgresErrors.IsLockConflict(exception))
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken)
    {
        _transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await _dbContext.Database.ExecuteSqlRawAsync(DatabaseConstants.SetLockTimeoutSql, cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("There is no active transaction to commit.");
        }

        try
        {
            await _transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            // Cleared first, so a failing dispose cannot leave a finished transaction behind.
            var transaction = _transaction;
            _transaction = null;
            await transaction.DisposeAsync();
        }
    }

    public async Task RollbackAsync()
    {
        var transaction = _transaction;
        _transaction = null;

        try
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
        }
        finally
        {
            try
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
            finally
            {
                _dbContext.ChangeTracker.Clear();
            }
        }
    }
}
