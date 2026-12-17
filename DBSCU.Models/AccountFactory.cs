using System;

namespace DBSCU.Models
{
    /// <summary>
    /// Factory used to create the correct concrete <see cref="Account"/> subclass
    /// for a given <see cref="AccountType"/>.
    /// </summary>
    public static class AccountFactory
    {
        public static Account Create(AccountType type)
        {
            switch (type)
            {
                case AccountType.Current:
                    return new CurrentAccount();
                case AccountType.Savings:
                    return new SavingsAccount();
                default:
                    throw new ArgumentOutOfRangeException("type", "Unknown account type: " + type);
            }
        }

        /// <summary>Creates an account from the text stored in the database ("Current" / "Savings").</summary>
        public static Account Create(string typeName)
        {
            AccountType type;
            if (!Enum.TryParse(typeName, true, out type))
                throw new ArgumentException("Unknown account type: " + typeName, "typeName");
            return Create(type);
        }
    }
}
