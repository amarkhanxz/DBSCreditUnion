using System;
using System.Collections.Generic;
using System.Linq;
using DBSCU.DataAccess;
using DBSCU.Models;

namespace DBSCU.Tests.Fakes
{
    /// <summary>
    /// In-memory replacements for the SQL repositories, so the Business Tier can be
    /// tested quickly and without a database.
    /// </summary>
    public class InMemoryAccountRepository : IAccountRepository
    {
        public readonly List<Account> Accounts = new List<Account>();
        public int UpdateCalls;
        private int _nextId = 1;

        public IList<Account> GetAll()
        {
            return Accounts.OrderBy(a => a.AccountNumber).ToList();
        }

        public Account GetById(int accountId)
        {
            return Accounts.FirstOrDefault(a => a.AccountId == accountId);
        }

        public Account GetByNumber(int sortCode, int accountNumber)
        {
            return Accounts.FirstOrDefault(a => a.SortCode == sortCode && a.AccountNumber == accountNumber);
        }

        public bool AccountNumberExists(int sortCode, int accountNumber)
        {
            return GetByNumber(sortCode, accountNumber) != null;
        }

        public int Insert(Account account)
        {
            account.AccountId = _nextId++;
            account.Balance = account.InitialBalance;
            account.DateCreated = DateTime.Now;
            Accounts.Add(account);
            return account.AccountId;
        }

        public void Update(Account account)
        {
            UpdateCalls++;
            Account stored = GetById(account.AccountId);
            stored.Email = account.Email;
            stored.Phone = account.Phone;
            stored.AddressLine1 = account.AddressLine1;
            stored.AddressLine2 = account.AddressLine2;
            stored.City = account.City;
            stored.County = account.County;
            stored.OverdraftLimit = account.OverdraftLimit;
        }

        /// <summary>Adds a ready-made account directly (test arrangement helper).</summary>
        public T Add<T>(T account) where T : Account
        {
            account.AccountId = _nextId++;
            Accounts.Add(account);
            return account;
        }
    }

    public class InMemoryTransactionRepository : ITransactionRepository
    {
        private readonly InMemoryAccountRepository _accounts;
        public readonly List<Transaction> Transactions = new List<Transaction>();
        private long _nextReference = 50000001;

        public InMemoryTransactionRepository(InMemoryAccountRepository accounts)
        {
            _accounts = accounts;
        }

        public decimal Deposit(int accountId, decimal amount, string description)
        {
            Account a = _accounts.GetById(accountId);
            a.Balance += amount;
            Record(accountId, TransactionTypes.Deposit, amount, a.Balance, description, null, null, null);
            return a.Balance;
        }

        public decimal Withdraw(int accountId, decimal amount, string description)
        {
            Account a = _accounts.GetById(accountId);
            a.Balance -= amount;
            Record(accountId, TransactionTypes.Withdrawal, amount, a.Balance, description, null, null, null);
            return a.Balance;
        }

        public TransferResult Transfer(TransferRequest request)
        {
            Account source = _accounts.GetById(request.SourceAccountId);
            Account dest = _accounts.GetByNumber(request.DestinationSortCode, request.DestinationAccountNumber);
            long reference = _nextReference++;

            source.Balance -= request.Amount;
            Record(source.AccountId, TransactionTypes.TransferOut, request.Amount, source.Balance, request.Description,
                   reference, request.DestinationSortCode, request.DestinationAccountNumber);

            if (dest != null)
            {
                dest.Balance += request.Amount;
                Record(dest.AccountId, TransactionTypes.TransferIn, request.Amount, dest.Balance, request.Description,
                       reference, source.SortCode, source.AccountNumber);
            }

            return new TransferResult
            {
                TransferReference = reference,
                TransferDate = DateTime.Now,
                IsInternal = dest != null,
                SourceBalanceAfter = source.Balance
            };
        }

        public IList<Transaction> GetByAccount(int accountId)
        {
            return Transactions.Where(t => t.AccountId == accountId).OrderByDescending(t => t.TransactionId).ToList();
        }

        private void Record(int accountId, string type, decimal amount, decimal balance, string description,
                            long? reference, int? sortCode, int? number)
        {
            Transactions.Add(new Transaction
            {
                TransactionId = Transactions.Count + 1,
                AccountId = accountId,
                TransactionType = type,
                Amount = amount,
                BalanceAfter = balance,
                Description = description,
                TransferReference = reference,
                CounterpartySortCode = sortCode,
                CounterpartyAccountNumber = number,
                TransactionDate = DateTime.Now
            });
        }
    }

    public class InMemoryUserRepository : IUserRepository
    {
        public readonly List<User> Users = new List<User>();

        public User GetByUsername(string username)
        {
            return Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
        }
    }
}
