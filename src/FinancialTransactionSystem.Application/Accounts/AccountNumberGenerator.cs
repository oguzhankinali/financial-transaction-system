using System.Security.Cryptography;
using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.Application.Accounts;

public class AccountNumberGenerator : IAccountNumberGenerator
{
    public string Generate()
    {
        return RandomNumberGenerator.GetString(AccountNumberConstants.Digits, AccountNumberConstants.Length);
    }
}
