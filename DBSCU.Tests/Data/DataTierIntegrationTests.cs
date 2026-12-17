using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using DBSCU.Business;
using DBSCU.DataAccess;
using DBSCU.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Data
{
    /// <summary>
    /// Integration tests for the Data Tier against the real DBSCreditUnion database
    /// (tables + stored procedures). Every account created here is deleted in cleanup.
    /// If SQL Server cannot be reached the tests are reported as Inconclusive.
    /// </summary>
    [TestClass]
    [TestCategory("Integration")]
    public class DataTierIntegrationTests
    {
        private static string _connectionString;
        private static SqlDatabase _db;
        private static bool _available;
        private static readonly List<int> CreatedIds = new List<int>();
        private static readonly Random Random = new Random();

        private AccountRepository _accounts;
        private TransactionRepository _transactions;

        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DBSCreditUnion"].ConnectionString;
            _db = new SqlDatabase(_connectionString);
            _available = _db.CanConnect();
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (!_available || CreatedIds.Count == 0) return;

            using (var connection = new SqlConnection(_connectionString))
            using (var cmd = connection.CreateCommand())
            {
                string ids = string.Join(",", CreatedIds);
                cmd.CommandText = "DELETE FROM dbo.Transactions WHERE AccountId IN (" + ids + ");"
                                + "DELETE FROM dbo.Accounts WHERE AccountId IN (" + ids + ");";
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        [TestInitialize]
        public void Setup()
        {
            if (!_available)
                Assert.Inconclusive("SQL Server database DBSCreditUnion is not available. Run Database\\SetupDatabase.bat.");

            _accounts = new AccountRepository(_db);
            _transactions = new TransactionRepository(_db);
        }

        /// <summary>Inserts a test account with an unused number in the range 9xxxxxxx.</summary>
        private T CreateAccount<T>(T account) where T : Account
        {
            int number;
            do { number = Random.Next(90000000, 100000000); }
            while (_accounts.AccountNumberExists(101010, number));

            account.AccountNumber = number;
            int id = _accounts.Insert(account);
            CreatedIds.Add(id);
            return account;
        }

        // ---------------- Accounts ----------------

        [TestMethod]
        public void Insert_ThenGetById_ReturnsSameData()
        {
            var created = CreateAccount(TestData.Current(0, 250m, 100m));

            Account loaded = _accounts.GetById(created.AccountId);

            Assert.IsInstanceOfType(loaded, typeof(CurrentAccount));
            Assert.AreEqual(created.AccountNumber, loaded.AccountNumber);
            Assert.AreEqual(101010, loaded.SortCode);
            Assert.AreEqual("O'Brien", loaded.Surname);
            Assert.AreEqual(250m, loaded.InitialBalance);
            Assert.AreEqual(250m, loaded.Balance);
            Assert.AreEqual(100m, loaded.OverdraftLimit);
        }

        [TestMethod]
        public void Insert_WithInitialBalance_RecordsOpeningDeposit()
        {
            var created = CreateAccount(TestData.Savings(0, 75m));
            Transaction t = _transactions.GetByAccount(created.AccountId).Single();
            Assert.AreEqual(TransactionTypes.OpeningDeposit, t.TransactionType);
            Assert.AreEqual(75m, t.Amount);
        }

        [TestMethod]
        public void GetAll_And_GetByNumber_FindTheNewAccount()
        {
            var created = CreateAccount(TestData.Savings(0, 10m));

            Assert.IsTrue(_accounts.GetAll().Any(a => a.AccountId == created.AccountId));
            Assert.AreEqual(created.AccountId, _accounts.GetByNumber(101010, created.AccountNumber).AccountId);
            Assert.IsTrue(_accounts.AccountNumberExists(101010, created.AccountNumber));
            Assert.IsNull(_accounts.GetById(-1));
        }

        [TestMethod]
        public void Insert_DuplicateNumber_IsRejectedByDatabase()
        {
            var created = CreateAccount(TestData.Savings(0, 0m));
            var duplicate = TestData.Savings(created.AccountNumber, 0m);

            var ex = Assert.ThrowsException<DataAccessException>(() => _accounts.Insert(duplicate));
            Assert.IsTrue(ex.IsBusinessRule);
        }

        [TestMethod]
        public void Update_ChangesContactDetailsAndOverdraft()
        {
            var created = CreateAccount(TestData.Current(0, 0m));
            created.Email = "updated@example.ie";
            created.City = "Galway";
            created.County = "Galway";
            created.AddressLine2 = null;
            created.OverdraftLimit = 750m;

            _accounts.Update(created);

            Account loaded = _accounts.GetById(created.AccountId);
            Assert.AreEqual("updated@example.ie", loaded.Email);
            Assert.AreEqual("Galway", loaded.City);
            Assert.AreEqual(string.Empty, loaded.AddressLine2);
            Assert.AreEqual(750m, loaded.OverdraftLimit);
            Assert.AreEqual("Sean", loaded.FirstName, "Name must not change.");
        }

        // ---------------- Lodgements / withdrawals ----------------

        [TestMethod]
        public void Deposit_And_Withdraw_UpdateBalance_AndAreAudited()
        {
            var created = CreateAccount(TestData.Current(0, 100m, 50m));

            Assert.AreEqual(150m, _transactions.Deposit(created.AccountId, 50m, "Test lodgement"));
            Assert.AreEqual(-50m, _transactions.Withdraw(created.AccountId, 200m, "Test withdrawal"));
            Assert.AreEqual(-50m, _accounts.GetById(created.AccountId).Balance);

            var history = _transactions.GetByAccount(created.AccountId);
            Assert.AreEqual(3, history.Count);
            Assert.AreEqual(TransactionTypes.Withdrawal, history[0].TransactionType, "Newest first.");
            Assert.AreEqual(-50m, history[0].BalanceAfter);
        }

        [TestMethod]
        public void Withdraw_BeyondLimit_IsRejectedByStoredProcedure()
        {
            var created = CreateAccount(TestData.Savings(0, 20m));

            var ex = Assert.ThrowsException<DataAccessException>(() => _transactions.Withdraw(created.AccountId, 20.01m, null));
            Assert.IsTrue(ex.IsBusinessRule);
            Assert.AreEqual(20m, _accounts.GetById(created.AccountId).Balance, "Balance must be unchanged.");
        }

        // ---------------- Transfers ----------------

        [TestMethod]
        public void Transfer_Internal_CreditsBothSidesWithSameReference()
        {
            var source = CreateAccount(TestData.Current(0, 500m));
            var dest = CreateAccount(TestData.Savings(0, 0m));

            TransferResult result = _transactions.Transfer(new TransferRequest
            {
                SourceAccountId = source.AccountId,
                DestinationSortCode = 101010,
                DestinationAccountNumber = dest.AccountNumber,
                Amount = 125.50m,
                Description = "Integration test"
            });

            Assert.IsTrue(result.IsInternal);
            Assert.AreEqual(374.50m, result.SourceBalanceAfter);
            Assert.AreEqual(374.50m, _accounts.GetById(source.AccountId).Balance);
            Assert.AreEqual(125.50m, _accounts.GetById(dest.AccountId).Balance);
            Assert.IsTrue((DateTime.Now - result.TransferDate).Duration() < TimeSpan.FromMinutes(5));

            Transaction inT = _transactions.GetByAccount(dest.AccountId).Single();
            Assert.AreEqual(TransactionTypes.TransferIn, inT.TransactionType);
            Assert.AreEqual(result.TransferReference, inT.TransferReference);
            Assert.AreEqual(source.AccountNumber, inT.CounterpartyAccountNumber);
        }

        [TestMethod]
        public void Transfer_External_OnlyDebitsSource()
        {
            var source = CreateAccount(TestData.Current(0, 100m));

            TransferResult result = _transactions.Transfer(new TransferRequest
            {
                SourceAccountId = source.AccountId,
                DestinationSortCode = 931234,
                DestinationAccountNumber = 12345678,
                Amount = 40m
            });

            Assert.IsFalse(result.IsInternal);
            Assert.AreEqual(60m, _accounts.GetById(source.AccountId).Balance);
            Transaction outT = _transactions.GetByAccount(source.AccountId).First();
            Assert.AreEqual(TransactionTypes.TransferOut, outT.TransactionType);
            Assert.AreEqual(931234, outT.CounterpartySortCode);
        }

        [TestMethod]
        public void Transfer_ExternalFromSavings_IsRejectedByStoredProcedure()
        {
            var source = CreateAccount(TestData.Savings(0, 100m));

            var ex = Assert.ThrowsException<DataAccessException>(() => _transactions.Transfer(new TransferRequest
            {
                SourceAccountId = source.AccountId,
                DestinationSortCode = 931234,
                DestinationAccountNumber = 12345678,
                Amount = 10m
            }));
            Assert.IsTrue(ex.IsBusinessRule);
            Assert.AreEqual(100m, _accounts.GetById(source.AccountId).Balance);
        }

        [TestMethod]
        public void TransferReferences_AreUnique()
        {
            var source = CreateAccount(TestData.Current(0, 100m));
            var request = new TransferRequest
            {
                SourceAccountId = source.AccountId, DestinationSortCode = 931234,
                DestinationAccountNumber = 12345678, Amount = 1m
            };
            Assert.AreNotEqual(_transactions.Transfer(request).TransferReference, _transactions.Transfer(request).TransferReference);
        }

        // ---------------- Users / end-to-end through the Business tier ----------------

        [TestMethod]
        public void UserRepository_ReturnsSeededAdmin_AndNullForUnknown()
        {
            var users = new UserRepository(_db);
            User admin = users.GetByUsername("admin");

            Assert.IsNotNull(admin, "Run Database\\04_SeedUsers.sql.");
            Assert.AreEqual(32, admin.PasswordHash.Length);
            Assert.IsNull(users.GetByUsername("no-such-user-" + Guid.NewGuid()));
        }

        [TestMethod]
        public void Login_WithSeededCredentials_WorksAgainstDatabaseHash()
        {
            // Proves the C# PasswordHasher matches SQL Server HASHBYTES used to seed the users.
            var auth = new AuthenticationService(new UserRepository(_db));
            Assert.IsNotNull(auth.Login("admin", "Admin@123"));
            Assert.IsNull(auth.Login("admin", "wrong-password"));
        }

        [TestMethod]
        public void BusinessServices_EndToEnd_OpenDepositAndTransfer()
        {
            var accountService = new AccountService(_accounts, 101010);
            var transactionService = new TransactionService(_accounts, _transactions, 101010);

            Account a = accountService.PrepareNewAccount(AccountType.Current);
            a.FirstName = "End"; a.Surname = "ToEnd"; a.Email = "e2e@example.ie"; a.Phone = "0851234567";
            a.AddressLine1 = "1 Road"; a.City = "Dublin"; a.County = "Dublin"; a.InitialBalance = 10m;
            int id = accountService.OpenAccount(a);
            CreatedIds.Add(id);

            transactionService.Deposit(id, 90m, null);
            TransferResult result = transactionService.Transfer(new TransferRequest
            {
                SourceAccountId = id, DestinationSortCode = 900017, DestinationAccountNumber = 11223344, Amount = 100m
            });

            Assert.AreEqual(0m, result.SourceBalanceAfter);
            Assert.AreEqual(3, transactionService.GetTransactions(id).Count);
        }
    }
}
