using System;
using System.Xml.Serialization;

namespace DBSCU.Models
{
    /// <summary>
    /// Abstract base class for every bank account held by DBS Credit Union.
    /// Holds the owner details and balance information common to all account types.
    /// Concrete behaviour (overdraft rules, external transfers) is supplied by the
    /// <see cref="CurrentAccount"/> and <see cref="SavingsAccount"/> subclasses.
    /// </summary>
    /// <remarks>
    /// The XmlInclude attributes allow <see cref="System.Xml.Serialization.XmlSerializer"/>
    /// to serialise an Account reference polymorphically (REQ 11).
    /// </remarks>
    [Serializable]
    [XmlInclude(typeof(CurrentAccount))]
    [XmlInclude(typeof(SavingsAccount))]
    public abstract class Account
    {
        /// <summary>Database primary key.</summary>
        public int AccountId { get; set; }

        /// <summary>8 digit account number (10000000 - 99999999).</summary>
        public int AccountNumber { get; set; }

        /// <summary>6 digit sort code. Defaults to the value held in App.config (101010).</summary>
        public int SortCode { get; set; }

        public string FirstName { get; set; }
        public string Surname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string County { get; set; }

        /// <summary>The deposit made when the account was opened. Never changes after creation.</summary>
        public decimal InitialBalance { get; set; }

        /// <summary>The current balance of the account. May be negative for a current account within its overdraft.</summary>
        public decimal Balance { get; set; }

        public DateTime DateCreated { get; set; }

        /// <summary>The type of the account, decided by the concrete subclass.</summary>
        [XmlIgnore]
        public abstract AccountType AccountType { get; }

        /// <summary>The amount the owner can go overdrawn. Always zero for a savings account.</summary>
        public abstract decimal OverdraftLimit { get; set; }

        /// <summary>True if funds may be transferred to an account held in another bank.</summary>
        [XmlIgnore]
        public abstract bool CanTransferExternally { get; }

        /// <summary>The account limit: current balance plus the overdraft limit (REQ 9).</summary>
        [XmlIgnore]
        public decimal AvailableFunds
        {
            get { return Balance + OverdraftLimit; }
        }

        [XmlIgnore]
        public string FullName
        {
            get { return string.Format("{0} {1}", FirstName, Surname).Trim(); }
        }

        /// <summary>Sort code formatted the way it is printed on Irish bank statements (10-10-10).</summary>
        [XmlIgnore]
        public string FormattedSortCode
        {
            get
            {
                string s = SortCode.ToString("D6");
                return string.Format("{0}-{1}-{2}", s.Substring(0, 2), s.Substring(2, 2), s.Substring(4, 2));
            }
        }

        /// <summary>
        /// Returns true when the requested amount can be taken from the account without
        /// exceeding the account limit (balance + overdraft).
        /// </summary>
        public bool CanWithdraw(decimal amount)
        {
            return amount > 0 && amount <= AvailableFunds;
        }

        public override string ToString()
        {
            return string.Format("{0} - {1} ({2})", AccountNumber, FullName, AccountType);
        }
    }
}
