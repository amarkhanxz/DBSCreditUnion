using System.Collections.Generic;
using DBSCU.Models;

namespace DBSCU.DataAccess
{
    /// <summary>Data access for staff users (REQ 3).</summary>
    public interface IUserRepository
    {
        /// <summary>Returns the user with the given username, or null if none exists.</summary>
        User GetByUsername(string username);
    }

    /// <summary>Data access for bank accounts (REQ 5, 6, 7).</summary>
    public interface IAccountRepository
    {
        IList<Account> GetAll();
        Account GetById(int accountId);
        Account GetByNumber(int sortCode, int accountNumber);
        bool AccountNumberExists(int sortCode, int accountNumber);

        /// <summary>Inserts the account and returns the new AccountId.</summary>
        int Insert(Account account);

        /// <summary>Updates the editable details (contact, address, overdraft) of the account.</summary>
        void Update(Account account);
    }

    /// <summary>Data access for lodgements, withdrawals, transfers and the audit trail (REQ 8, 9, 10).</summary>
    public interface ITransactionRepository
    {
        /// <summary>Lodges funds and returns the new balance.</summary>
        decimal Deposit(int accountId, decimal amount, string description);

        /// <summary>Withdraws funds and returns the new balance.</summary>
        decimal Withdraw(int accountId, decimal amount, string description);

        TransferResult Transfer(TransferRequest request);

        IList<Transaction> GetByAccount(int accountId);
    }
}
