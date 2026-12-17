using System;

namespace DBSCU.Models
{
    /// <summary>
    /// The kinds of audit record written against an account (REQ 10).
    /// The display text is stored in the database (see <see cref="TransactionTypes"/>).
    /// </summary>
    public static class TransactionTypes
    {
        public const string OpeningDeposit = "Opening Deposit";
        public const string Deposit = "Deposit";
        public const string Withdrawal = "Withdrawal";
        public const string TransferIn = "Transfer In";
        public const string TransferOut = "Transfer Out";
    }

    /// <summary>
    /// An audit record of funds entering or leaving an account (REQ 10).
    /// </summary>
    public class Transaction
    {
        public int TransactionId { get; set; }
        public int AccountId { get; set; }
        public string TransactionType { get; set; }

        /// <summary>Always a positive amount; <see cref="IsCredit"/> gives the direction.</summary>
        public decimal Amount { get; set; }

        /// <summary>The account balance immediately after this transaction.</summary>
        public decimal BalanceAfter { get; set; }

        public string Description { get; set; }

        /// <summary>The unique transfer reference number, only set for transfers.</summary>
        public long? TransferReference { get; set; }

        public int? CounterpartySortCode { get; set; }
        public int? CounterpartyAccountNumber { get; set; }
        public DateTime TransactionDate { get; set; }

        /// <summary>True when the transaction put money into the account.</summary>
        public bool IsCredit
        {
            get
            {
                return TransactionType == TransactionTypes.Deposit
                    || TransactionType == TransactionTypes.OpeningDeposit
                    || TransactionType == TransactionTypes.TransferIn;
            }
        }

        /// <summary>Signed amount: positive for money in, negative for money out.</summary>
        public decimal SignedAmount
        {
            get { return IsCredit ? Amount : -Amount; }
        }
    }
}
