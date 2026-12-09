using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;

namespace FinancialTransactionSystem.UnitTests.Customers.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
    private int _violationCount;

    public int SaveCount { get; private set; }

    public string? ViolatedConstraint { get; set; }

    public int ViolationLimit { get; set; } = int.MaxValue;

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (ViolatedConstraint is not null && _violationCount < ViolationLimit)
        {
            _violationCount++;
            throw new UniqueConstraintViolationException(ViolatedConstraint, new Exception("fake"));
        }

        SaveCount++;
        return Task.CompletedTask;
    }
}
