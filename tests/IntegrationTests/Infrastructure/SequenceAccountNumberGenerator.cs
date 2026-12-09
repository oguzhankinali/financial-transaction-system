using FinancialTransactionSystem.Application.Accounts;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public class SequenceAccountNumberGenerator : IAccountNumberGenerator
{
    private readonly Queue<string> _numbers;

    public SequenceAccountNumberGenerator(params string[] numbers)
    {
        _numbers = new Queue<string>(numbers);
    }

    public string Generate() => _numbers.Dequeue();
}
