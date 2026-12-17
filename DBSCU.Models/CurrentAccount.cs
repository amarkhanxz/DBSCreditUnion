using System;

namespace DBSCU.Models
{
    /// <summary>
    /// A current account. It may have an overdraft facility and may transfer
    /// funds to accounts held in other banks.
    /// </summary>
    [Serializable]
    public class CurrentAccount : Account
    {
        private decimal _overdraftLimit;

        public override AccountType AccountType
        {
            get { return AccountType.Current; }
        }

        /// <summary>Overdraft limit. Defaults to zero and can never be negative.</summary>
        public override decimal OverdraftLimit
        {
            get { return _overdraftLimit; }
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException("value", "The overdraft limit cannot be negative.");
                _overdraftLimit = value;
            }
        }

        public override bool CanTransferExternally
        {
            get { return true; }
        }
    }
}
