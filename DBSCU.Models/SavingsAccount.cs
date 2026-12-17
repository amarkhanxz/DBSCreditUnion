using System;

namespace DBSCU.Models
{
    /// <summary>
    /// A savings account. It has no overdraft facility and can only transfer
    /// funds to other accounts within DBS Credit Union.
    /// </summary>
    [Serializable]
    public class SavingsAccount : Account
    {
        public override AccountType AccountType
        {
            get { return AccountType.Savings; }
        }

        /// <summary>A savings account never has an overdraft, so this is always zero.</summary>
        public override decimal OverdraftLimit
        {
            get { return 0m; }
            set
            {
                if (value != 0m)
                    throw new InvalidOperationException("A savings account cannot have an overdraft limit.");
            }
        }

        public override bool CanTransferExternally
        {
            get { return false; }
        }
    }
}
