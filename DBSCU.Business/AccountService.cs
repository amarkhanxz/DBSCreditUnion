using System;
using System.Collections.Generic;
using DBSCU.DataAccess;
using DBSCU.Models;

namespace DBSCU.Business
{
    /// <summary>
    /// Business logic for opening, viewing and editing accounts (REQ 5, REQ 6, REQ 7).
    /// </summary>
    public class AccountService
    {
        private const int MaxNumberAttempts = 100;

        private readonly IAccountRepository _accounts;
        private readonly Random _random;

        /// <summary>The bank's own sort code, read from App.config by the Presentation Tier.</summary>
        public int BankSortCode { get; private set; }

        public AccountService(IAccountRepository accounts, int bankSortCode)
            : this(accounts, bankSortCode, new Random())
        {
        }

        /// <summary>Constructor allowing a seeded Random to be supplied for repeatable tests.</summary>
        public AccountService(IAccountRepository accounts, int bankSortCode, Random random)
        {
            if (accounts == null) throw new ArgumentNullException("accounts");
            if (random == null) throw new ArgumentNullException("random");
            if (!AccountValidator.IsValidSortCode(bankSortCode))
                throw new ArgumentOutOfRangeException("bankSortCode", "The bank sort code must be 6 digits.");

            _accounts = accounts;
            _random = random;
            BankSortCode = bankSortCode;
        }

        public IList<Account> GetAllAccounts()
        {
            return Wrap(() => _accounts.GetAll());
        }

        public Account GetAccount(int accountId)
        {
            Account account = Wrap(() => _accounts.GetById(accountId));
            if (account == null)
                throw new BusinessRuleException("The selected account no longer exists.");
            return account;
        }

        /// <summary>Finds an account by sort code and number; returns null if it is not a DBS CU account.</summary>
        public Account FindAccount(int sortCode, int accountNumber)
        {
            return Wrap(() => _accounts.GetByNumber(sortCode, accountNumber));
        }

        /// <summary>
        /// Prepares a blank account of the chosen type with the default sort code and a
        /// new unique 8 digit account number, ready for the New Account screen.
        /// </summary>
        public Account PrepareNewAccount(AccountType type)
        {
            Account account = AccountFactory.Create(type);
            account.SortCode = BankSortCode;
            account.AccountNumber = GenerateAccountNumber();
            return account;
        }

        /// <summary>Generates a random 8 digit account number not already used in the bank.</summary>
        public int GenerateAccountNumber()
        {
            for (int attempt = 0; attempt < MaxNumberAttempts; attempt++)
            {
                int candidate = _random.Next(AccountValidator.MinAccountNumber, AccountValidator.MaxAccountNumber + 1);
                if (!Wrap(() => _accounts.AccountNumberExists(BankSortCode, candidate)))
                    return candidate;
            }
            throw new BusinessRuleException("Unable to generate a unique account number. Please try again.");
        }

        /// <summary>Validates and saves a new account. Returns the new AccountId.</summary>
        public int OpenAccount(Account account)
        {
            if (account == null) throw new ArgumentNullException("account");

            var errors = AccountValidator.Validate(account, isNew: true);
            if (account.SortCode != BankSortCode)
                errors.Add("New accounts must use the bank's sort code " + BankSortCode + ".");
            if (errors.Count > 0)
                throw new ValidationException(errors);

            if (Wrap(() => _accounts.AccountNumberExists(account.SortCode, account.AccountNumber)))
                throw new BusinessRuleException("Account number " + account.AccountNumber + " is already in use.");

            account.Balance = account.InitialBalance;
            return Wrap(() => _accounts.Insert(account));
        }

        /// <summary>
        /// Saves changes to an existing account. Only the contact details, address and
        /// overdraft (current accounts) are changed; the read-only fields listed in REQ 7
        /// are taken from the database, not from the screen.
        /// </summary>
        public void UpdateAccount(Account edited)
        {
            if (edited == null) throw new ArgumentNullException("edited");

            var errors = AccountValidator.Validate(edited, isNew: false);
            if (errors.Count > 0)
                throw new ValidationException(errors);

            Account existing = GetAccount(edited.AccountId);
            if (existing.Balance < -edited.OverdraftLimit)
                throw new BusinessRuleException(
                    "The overdraft limit cannot be reduced below the amount the account is currently overdrawn ("
                    + (-existing.Balance).ToString("C") + ").");

            existing.Email = edited.Email;
            existing.Phone = edited.Phone;
            existing.AddressLine1 = edited.AddressLine1;
            existing.AddressLine2 = edited.AddressLine2;
            existing.City = edited.City;
            existing.County = edited.County;
            existing.OverdraftLimit = edited.OverdraftLimit;

            Wrap(() => { _accounts.Update(existing); return true; });
        }

        /// <summary>Converts Data Tier rule violations into Business Tier exceptions.</summary>
        internal static T Wrap<T>(Func<T> action)
        {
            try
            {
                return action();
            }
            catch (DataAccessException ex) when (ex.IsBusinessRule)
            {
                throw new BusinessRuleException(ex.Message, ex);
            }
        }
    }
}
