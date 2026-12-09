using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;

namespace FinancialTransactionSystem.UnitTests.Customers.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
    private int _violationCount;

    public int SaveCount { get; private set; }

    public int BeginCount { get; private set; }

    public int CommitCount { get; private set; }

    public int RollbackCount { get; private set; }

    public string? ViolatedConstraint { get; set; }

    public int ViolationLimit { get; set; } = int.MaxValue;

    public Exception? BeginException { get; set; }

    public Exception? SaveException { get; set; }

    public Action? OnRollback { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (ViolatedConstraint is not null && _violationCount < ViolationLimit)
        {
            _violationCount++;
            throw new UniqueConstraintViolationException(ViolatedConstraint, new Exception("fake"));
        }

        if (SaveException is not null)
        {
            throw SaveException;
        }

        SaveCount++;
        return Task.CompletedTask;
    }

    public Task BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (BeginException is not null)
        {
            throw BeginException;
        }

        BeginCount++;
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        CommitCount++;
        return Task.CompletedTask;
    }

    public Task RollbackAsync()
    {
        RollbackCount++;
        OnRollback?.Invoke();
        return Task.CompletedTask;
    }
}
