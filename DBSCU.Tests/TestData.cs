using DBSCU.Models;

namespace DBSCU.Tests
{
    /// <summary>Builders for valid test accounts.</summary>
    public static class TestData
    {
        public const int BankSortCode = 101010;

        public static CurrentAccount Current(int number, decimal balance, decimal overdraft = 0m)
        {
            var a = new CurrentAccount { OverdraftLimit = overdraft };
            Fill(a, number, balance);
            return a;
        }

        public static SavingsAccount Savings(int number, decimal balance)
        {
            var a = new SavingsAccount();
            Fill(a, number, balance);
            return a;
        }

        private static void Fill(Account a, int number, decimal balance)
        {
            a.AccountNumber = number;
            a.SortCode = BankSortCode;
            a.FirstName = "Sean";
            a.Surname = "O'Brien";
            a.Email = "sean.obrien@example.ie";
            a.Phone = "087 123 4567";
            a.AddressLine1 = "1 Test Street";
            a.AddressLine2 = "Test Town";
            a.City = "Dublin";
            a.County = "Dublin";
            a.InitialBalance = balance;
            a.Balance = balance;
        }
    }
}
