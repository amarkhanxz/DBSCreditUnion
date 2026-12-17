using System;
using DBSCU.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Models
{
    [TestClass]
    public class AccountModelTests
    {
        [TestMethod]
        public void AvailableFunds_IsBalancePlusOverdraft()
        {
            var account = TestData.Current(12345678, 100m, 250m);
            Assert.AreEqual(350m, account.AvailableFunds);
        }

        [TestMethod]
        public void CanWithdraw_WithinOverdraft_IsTrue()
        {
            var account = TestData.Current(12345678, 100m, 250m);
            Assert.IsTrue(account.CanWithdraw(350m));
        }

        [TestMethod]
        public void CanWithdraw_BeyondLimitOrZero_IsFalse()
        {
            var account = TestData.Current(12345678, 100m, 250m);
            Assert.IsFalse(account.CanWithdraw(350.01m));
            Assert.IsFalse(account.CanWithdraw(0m));
            Assert.IsFalse(account.CanWithdraw(-5m));
        }

        [TestMethod]
        public void CurrentAccount_OverdraftDefaultsToZero()
        {
            Assert.AreEqual(0m, new CurrentAccount().OverdraftLimit);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void CurrentAccount_NegativeOverdraft_Throws()
        {
            new CurrentAccount().OverdraftLimit = -1m;
        }

        [TestMethod]
        [ExpectedException(typeof(InvalidOperationException))]
        public void SavingsAccount_CannotHaveOverdraft()
        {
            new SavingsAccount().OverdraftLimit = 100m;
        }

        [TestMethod]
        public void SavingsAccount_ZeroOverdraftIsAllowed_AndCannotTransferExternally()
        {
            var savings = new SavingsAccount { OverdraftLimit = 0m };
            Assert.AreEqual(0m, savings.OverdraftLimit);
            Assert.IsFalse(savings.CanTransferExternally);
            Assert.IsTrue(new CurrentAccount().CanTransferExternally);
        }

        [TestMethod]
        public void AccountFactory_CreatesCorrectSubclass()
        {
            Assert.IsInstanceOfType(AccountFactory.Create(AccountType.Current), typeof(CurrentAccount));
            Assert.IsInstanceOfType(AccountFactory.Create(AccountType.Savings), typeof(SavingsAccount));
            Assert.IsInstanceOfType(AccountFactory.Create("savings"), typeof(SavingsAccount));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void AccountFactory_UnknownType_Throws()
        {
            AccountFactory.Create("Mortgage");
        }

        [TestMethod]
        public void FormattedSortCode_UsesDashes()
        {
            var account = TestData.Current(12345678, 0m);
            Assert.AreEqual("10-10-10", account.FormattedSortCode);
        }

        [TestMethod]
        public void FullName_CombinesFirstNameAndSurname()
        {
            Assert.AreEqual("Sean O'Brien", TestData.Savings(12345678, 0m).FullName);
        }

        [TestMethod]
        public void Transaction_IsCredit_AndSignedAmount()
        {
            var deposit = new Transaction { TransactionType = TransactionTypes.Deposit, Amount = 10m };
            var transferIn = new Transaction { TransactionType = TransactionTypes.TransferIn, Amount = 10m };
            var withdrawal = new Transaction { TransactionType = TransactionTypes.Withdrawal, Amount = 10m };
            var transferOut = new Transaction { TransactionType = TransactionTypes.TransferOut, Amount = 10m };

            Assert.IsTrue(deposit.IsCredit);
            Assert.IsTrue(transferIn.IsCredit);
            Assert.IsFalse(withdrawal.IsCredit);
            Assert.AreEqual(-10m, transferOut.SignedAmount);
            Assert.AreEqual(10m, deposit.SignedAmount);
        }
    }
}
