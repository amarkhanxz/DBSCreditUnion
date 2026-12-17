using System.Linq;
using DBSCU.Business;
using DBSCU.Models;
using DBSCU.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Business
{
    [TestClass]
    public class TransactionServiceTests
    {
        private InMemoryAccountRepository _accounts;
        private InMemoryTransactionRepository _transactions;
        private TransactionService _service;
        private CurrentAccount _current;
        private SavingsAccount _savings;

        [TestInitialize]
        public void Setup()
        {
            _accounts = new InMemoryAccountRepository();
            _transactions = new InMemoryTransactionRepository(_accounts);
            _service = new TransactionService(_accounts, _transactions, TestData.BankSortCode);

            _current = _accounts.Add(TestData.Current(11111111, 100m, 200m));
            _savings = _accounts.Add(TestData.Savings(22222222, 1000m));
        }

        // ---------------- Deposit / Withdraw (REQ 8) ----------------

        [TestMethod]
        public void Deposit_IncreasesBalance_AndRecordsTransaction()
        {
            decimal balance = _service.Deposit(_current.AccountId, 50m, null);

            Assert.AreEqual(150m, balance);
            Transaction t = _service.GetTransactions(_current.AccountId).Single();
            Assert.AreEqual(TransactionTypes.Deposit, t.TransactionType);
            Assert.AreEqual("Lodgement", t.Description, "A default description is used when none is given.");
        }

        [TestMethod]
        [ExpectedException(typeof(ValidationException))]
        public void Deposit_ZeroAmount_IsRejected()
        {
            _service.Deposit(_current.AccountId, 0m, null);
        }

        [TestMethod]
        public void Withdraw_IntoOverdraft_IsAllowed()
        {
            decimal balance = _service.Withdraw(_current.AccountId, 300m, "Cash");
            Assert.AreEqual(-200m, balance);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Withdraw_BeyondOverdraft_IsRejected()
        {
            _service.Withdraw(_current.AccountId, 300.01m, null);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Withdraw_SavingsBeyondBalance_IsRejected()
        {
            _service.Withdraw(_savings.AccountId, 1000.01m, null);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Deposit_UnknownAccount_IsRejected()
        {
            _service.Deposit(999, 10m, null);
        }

        // ---------------- Transfers (REQ 9 / REQ 10) ----------------

        private TransferRequest Request(Account source, int sortCode, int number, decimal amount)
        {
            return new TransferRequest
            {
                SourceAccountId = source.AccountId,
                DestinationSortCode = sortCode,
                DestinationAccountNumber = number,
                Amount = amount
            };
        }

        [TestMethod]
        public void Transfer_Internal_DebitsSourceAndCreditsDestination()
        {
            TransferResult result = _service.Transfer(Request(_savings, 101010, _current.AccountNumber, 250m));

            Assert.IsTrue(result.IsInternal);
            Assert.AreEqual(750m, _savings.Balance);
            Assert.AreEqual(350m, _current.Balance);
            Assert.IsTrue(result.TransferReference > 0);

            // REQ 10: an audit record against both accounts with the same reference.
            Transaction outT = _service.GetTransactions(_savings.AccountId).Single();
            Transaction inT = _service.GetTransactions(_current.AccountId).Single();
            Assert.AreEqual(TransactionTypes.TransferOut, outT.TransactionType);
            Assert.AreEqual(TransactionTypes.TransferIn, inT.TransactionType);
            Assert.AreEqual(outT.TransferReference, inT.TransferReference);
        }

        [TestMethod]
        public void Transfer_External_FromCurrent_OnlyDebitsSource()
        {
            TransferResult result = _service.Transfer(Request(_current, 931234, 12345678, 100m));

            Assert.IsFalse(result.IsInternal);
            Assert.AreEqual(0m, _current.Balance);
            Assert.AreEqual(1, _transactions.Transactions.Count);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Transfer_External_FromSavings_IsRejected()
        {
            _service.Transfer(Request(_savings, 931234, 12345678, 100m));
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Transfer_ExceedingLimit_IsRejected()
        {
            // Limit = balance 100 + overdraft 200 = 300
            _service.Transfer(Request(_current, 101010, _savings.AccountNumber, 300.01m));
        }

        [TestMethod]
        public void Transfer_ExactlyAtLimit_IsAllowed()
        {
            _service.Transfer(Request(_current, 101010, _savings.AccountNumber, 300m));
            Assert.AreEqual(-200m, _current.Balance);
        }

        [TestMethod]
        [ExpectedException(typeof(ValidationException))]
        public void Transfer_ZeroAmount_IsRejected()
        {
            _service.Transfer(Request(_current, 101010, _savings.AccountNumber, 0m));
        }

        [TestMethod]
        [ExpectedException(typeof(ValidationException))]
        public void Transfer_BadSortCodeOrAccountNumber_IsRejected()
        {
            _service.Transfer(Request(_current, 1234, 99, 10m));
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Transfer_ToSameAccount_IsRejected()
        {
            _service.Transfer(Request(_current, 101010, _current.AccountNumber, 10m));
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void Transfer_InternalAccountNotFound_IsRejected()
        {
            _service.Transfer(Request(_current, 101010, 99999999, 10m));
        }

        [TestMethod]
        public void Transfer_References_AreUnique()
        {
            var r1 = _service.Transfer(Request(_savings, 101010, _current.AccountNumber, 1m));
            var r2 = _service.Transfer(Request(_savings, 101010, _current.AccountNumber, 1m));
            Assert.AreNotEqual(r1.TransferReference, r2.TransferReference);
        }

        [TestMethod]
        public void IsInternalSortCode_MatchesBankSortCode()
        {
            Assert.IsTrue(_service.IsInternalSortCode(101010));
            Assert.IsFalse(_service.IsInternalSortCode(931234));
        }
    }
}
