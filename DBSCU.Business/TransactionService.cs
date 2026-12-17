using System;
using System.Collections.Generic;
using DBSCU.DataAccess;
using DBSCU.Models;

namespace DBSCU.Business
{
    /// <summary>
    /// Business logic for lodgements, withdrawals, transfers and the transaction audit
    /// (REQ 8, REQ 9, REQ 10). Rules are checked here first so the user gets a clear
    /// message; the stored procedures check them again inside a database transaction.
    /// </summary>
    public class TransactionService
    {
        private readonly IAccountRepository _accounts;
        private readonly ITransactionRepository _transactions;

        public int BankSortCode { get; private set; }

        public TransactionService(IAccountRepository accounts, ITransactionRepository transactions, int bankSortCode)
        {
            if (accounts == null) throw new ArgumentNullException("accounts");
            if (transactions == null) throw new ArgumentNullException("transactions");
            if (!AccountValidator.IsValidSortCode(bankSortCode))
                throw new ArgumentOutOfRangeException("bankSortCode", "The bank sort code must be 6 digits.");

            _accounts = accounts;
            _transactions = transactions;
            BankSortCode = bankSortCode;
        }

        /// <summary>Lodges funds into an account. Returns the new balance.</summary>
        public decimal Deposit(int accountId, decimal amount, string description)
        {
            AccountValidator.ValidateAmount(amount);
            LoadAccount(accountId);
            return AccountService.Wrap(() => _transactions.Deposit(accountId, amount, Clean(description, "Lodgement")));
        }

        /// <summary>Withdraws funds from an account. Returns the new balance.</summary>
        public decimal Withdraw(int accountId, decimal amount, string description)
        {
            AccountValidator.ValidateAmount(amount);
            Account account = LoadAccount(accountId);

            if (!account.CanWithdraw(amount))
                throw new BusinessRuleException(string.Format(
                    "Insufficient funds. The most that can be withdrawn is {0:C} (balance {1:C} + overdraft {2:C}).",
                    account.AvailableFunds, account.Balance, account.OverdraftLimit));

            return AccountService.Wrap(() => _transactions.Withdraw(accountId, amount, Clean(description, "Withdrawal")));
        }

        /// <summary>True if the sort code belongs to DBS Credit Union.</summary>
        public bool IsInternalSortCode(int sortCode)
        {
            return sortCode == BankSortCode;
        }

        /// <summary>
        /// Transfers funds (REQ 9). Funds are always debited from the source account and
        /// credited to the destination only when it is a DBS CU account. Savings accounts
        /// may only transfer internally.
        /// </summary>
        public TransferResult Transfer(TransferRequest request)
        {
            if (request == null) throw new ArgumentNullException("request");

            var errors = new List<string>();
            if (!AccountValidator.IsValidSortCode(request.DestinationSortCode))
                errors.Add("Destination sort code must be 6 digits.");
            if (!AccountValidator.IsValidAccountNumber(request.DestinationAccountNumber))
                errors.Add("Destination account number must be 8 digits.");
            if (request.Amount <= 0)
                errors.Add("The transfer amount must be greater than 0.");
            else if (!AccountValidator.HasAtMostTwoDecimalPlaces(request.Amount))
                errors.Add("The transfer amount can have at most 2 decimal places.");
            if (errors.Count > 0)
                throw new ValidationException(errors);

            Account source = LoadAccount(request.SourceAccountId);

            if (request.DestinationSortCode == source.SortCode && request.DestinationAccountNumber == source.AccountNumber)
                throw new BusinessRuleException("The destination account cannot be the same as the source account.");

            bool isInternal = IsInternalSortCode(request.DestinationSortCode);
            if (isInternal)
            {
                Account destination = AccountService.Wrap(
                    () => _accounts.GetByNumber(request.DestinationSortCode, request.DestinationAccountNumber));
                if (destination == null)
                    throw new BusinessRuleException("No DBS Credit Union account exists with account number "
                                                    + request.DestinationAccountNumber + ".");
            }
            else if (!source.CanTransferExternally)
            {
                throw new BusinessRuleException(
                    "Funds can only be transferred from a savings account to another DBS Credit Union account.");
            }

            if (!source.CanWithdraw(request.Amount))
                throw new BusinessRuleException(string.Format(
                    "The transfer amount exceeds the account limit of {0:C} (balance {1:C} + overdraft {2:C}).",
                    source.AvailableFunds, source.Balance, source.OverdraftLimit));

            request.Description = Clean(request.Description, isInternal ? "Internal transfer" : "External transfer");
            return AccountService.Wrap(() => _transactions.Transfer(request));
        }

        /// <summary>The audit trail for an account, newest first (REQ 10).</summary>
        public IList<Transaction> GetTransactions(int accountId)
        {
            return AccountService.Wrap(() => _transactions.GetByAccount(accountId));
        }

        private Account LoadAccount(int accountId)
        {
            Account account = AccountService.Wrap(() => _accounts.GetById(accountId));
            if (account == null)
                throw new BusinessRuleException("The selected account no longer exists.");
            return account;
        }

        private static string Clean(string description, string fallback)
        {
            if (string.IsNullOrWhiteSpace(description))
                return fallback;
            string trimmed = description.Trim();
            return trimmed.Length > 200 ? trimmed.Substring(0, 200) : trimmed;
        }
    }
}
