using System;
using DBSCU.Business;
using DBSCU.Models;
using DBSCU.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Business
{
    [TestClass]
    public class AccountServiceTests
    {
        private InMemoryAccountRepository _repo;
        private AccountService _service;

        [TestInitialize]
        public void Setup()
        {
            _repo = new InMemoryAccountRepository();
            _service = new AccountService(_repo, TestData.BankSortCode, new Random(42));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void Constructor_RejectsInvalidSortCode()
        {
            new AccountService(_repo, 123);
        }

        [TestMethod]
        public void GetAllAccounts_WhenNoneExist_IsEmpty()
        {
            Assert.AreEqual(0, _service.GetAllAccounts().Count);
        }

        [TestMethod]
        public void PrepareNewAccount_UsesDefaultSortCodeAndEightDigitNumber()
        {
            Account account = _service.PrepareNewAccount(AccountType.Savings);

            Assert.IsInstanceOfType(account, typeof(SavingsAccount));
            Assert.AreEqual(101010, account.SortCode);
            Assert.AreEqual(8, account.AccountNumber.ToString().Length);
        }

        [TestMethod]
        public void GenerateAccountNumber_IsUnique()
        {
            for (int i = 0; i < 50; i++)
            {
                int number = _service.GenerateAccountNumber();
                Assert.IsFalse(_repo.AccountNumberExists(101010, number));
                _repo.Add(TestData.Current(number, 0m));
            }
        }

        [TestMethod]
        public void OpenAccount_ValidAccount_IsSavedWithBalanceEqualToInitialDeposit()
        {
            var account = TestData.Current(12345678, 500m, 100m);
            account.Balance = 0m;

            int id = _service.OpenAccount(account);

            Account saved = _service.GetAccount(id);
            Assert.AreEqual(500m, saved.Balance);
            Assert.AreEqual(1, _service.GetAllAccounts().Count);
        }

        [TestMethod]
        [ExpectedException(typeof(ValidationException))]
        public void OpenAccount_InvalidData_ThrowsValidationException()
        {
            var account = TestData.Current(12345678, 0m);
            account.Email = "bad";
            _service.OpenAccount(account);
        }

        [TestMethod]
        [ExpectedException(typeof(ValidationException))]
        public void OpenAccount_WrongSortCode_IsRejected()
        {
            var account = TestData.Current(12345678, 0m);
            account.SortCode = 999999;
            _service.OpenAccount(account);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void OpenAccount_DuplicateNumber_IsRejected()
        {
            _repo.Add(TestData.Current(12345678, 0m));
            _service.OpenAccount(TestData.Savings(12345678, 0m));
        }

        [TestMethod]
        public void UpdateAccount_ChangesOnlyEditableFields()
        {
            var stored = _repo.Add(TestData.Current(12345678, 100m));

            var edited = TestData.Current(12345678, 100m, 300m);
            edited.AccountId = stored.AccountId;
            edited.FirstName = "Changed";          // read-only - must be ignored
            edited.InitialBalance = 99999m;        // read-only - must be ignored
            edited.Email = "new.email@example.ie";
            edited.City = "Cork";
            edited.County = "Cork";

            _service.UpdateAccount(edited);

            Account result = _service.GetAccount(stored.AccountId);
            Assert.AreEqual("Sean", result.FirstName);
            Assert.AreEqual(100m, result.InitialBalance);
            Assert.AreEqual("new.email@example.ie", result.Email);
            Assert.AreEqual("Cork", result.City);
            Assert.AreEqual(300m, result.OverdraftLimit);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void UpdateAccount_CannotReduceOverdraftBelowCurrentDebt()
        {
            var stored = _repo.Add(TestData.Current(12345678, 0m, 500m));
            stored.Balance = -400m;

            var edited = TestData.Current(12345678, 0m, 100m);
            edited.AccountId = stored.AccountId;
            _service.UpdateAccount(edited);
        }

        [TestMethod]
        [ExpectedException(typeof(BusinessRuleException))]
        public void GetAccount_Missing_Throws()
        {
            _service.GetAccount(999);
        }

        [TestMethod]
        public void FindAccount_ReturnsNullForUnknownNumber()
        {
            _repo.Add(TestData.Current(12345678, 0m));
            Assert.IsNotNull(_service.FindAccount(101010, 12345678));
            Assert.IsNull(_service.FindAccount(101010, 87654321));
        }
    }
}
