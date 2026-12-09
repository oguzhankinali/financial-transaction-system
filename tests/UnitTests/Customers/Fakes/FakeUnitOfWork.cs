using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;

namespace FinancialTransactionSystem.UnitTests.Customers.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public string? ViolatedConstraint { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (ViolatedConstraint is not null)
        {
            throw new UniqueConstraintViolationException(ViolatedConstraint, new Exception("fake"));
        }

        SaveCount++;
        return Task.CompletedTask;
    }
}
