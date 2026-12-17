using System.Linq;
using DBSCU.Business;
using DBSCU.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Business
{
    [TestClass]
    public class AccountValidatorTests
    {
        [TestMethod]
        public void ValidAccount_HasNoErrors()
        {
            var errors = AccountValidator.Validate(TestData.Current(12345678, 100m), isNew: true);
            Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        }

        [TestMethod]
        public void NullAccount_ReturnsError()
        {
            Assert.AreEqual(1, AccountValidator.Validate(null, true).Count);
        }

        [TestMethod]
        public void MissingRequiredFields_AreAllReported()
        {
            var account = new CurrentAccount { AccountNumber = 12345678, SortCode = 101010 };
            var errors = AccountValidator.Validate(account, isNew: true);

            Assert.IsTrue(errors.Any(e => e.StartsWith("First name")));
            Assert.IsTrue(errors.Any(e => e.StartsWith("Surname")));
            Assert.IsTrue(errors.Any(e => e.StartsWith("Email")));
            Assert.IsTrue(errors.Any(e => e.StartsWith("Phone")));
            Assert.IsTrue(errors.Any(e => e.StartsWith("Address line 1")));
            Assert.IsTrue(errors.Any(e => e.StartsWith("City")));
            Assert.IsTrue(errors.Any(e => e.Contains("county")));
            Assert.IsFalse(errors.Any(e => e.StartsWith("Address line 2")), "Address line 2 is optional.");
        }

        [TestMethod]
        public void InvalidEmail_IsRejected()
        {
            var account = TestData.Current(12345678, 0m);
            account.Email = "not-an-email";
            Assert.IsTrue(AccountValidator.Validate(account, true).Any(e => e.Contains("valid email")));
        }

        [TestMethod]
        public void InvalidPhone_IsRejected()
        {
            var account = TestData.Current(12345678, 0m);
            account.Phone = "abc123";
            Assert.IsTrue(AccountValidator.Validate(account, true).Any(e => e.StartsWith("Phone")));
        }

        [TestMethod]
        public void CountyNotInList_IsRejected()
        {
            var account = TestData.Current(12345678, 0m);
            account.County = "Atlantis";
            Assert.IsTrue(AccountValidator.Validate(account, true).Any(e => e.Contains("county")));
        }

        [TestMethod]
        public void AccountNumberAndSortCode_MustHaveCorrectDigits()
        {
            var account = TestData.Current(1234567, 0m);   // 7 digits
            account.SortCode = 10101;                       // 5 digits
            var errors = AccountValidator.Validate(account, true);
            Assert.IsTrue(errors.Any(e => e.Contains("8 digits")));
            Assert.IsTrue(errors.Any(e => e.Contains("6 digits")));
        }

        [TestMethod]
        public void NegativeInitialBalance_IsRejected()
        {
            var account = TestData.Current(12345678, -1m);
            Assert.IsTrue(AccountValidator.Validate(account, true).Any(e => e.StartsWith("Initial balance")));
        }

        [TestMethod]
        public void EditMode_DoesNotRecheckReadOnlyFields()
        {
            var account = TestData.Current(12345678, 0m);
            account.FirstName = string.Empty;   // read-only on the edit screen
            account.InitialBalance = -5m;       // read-only on the edit screen
            Assert.AreEqual(0, AccountValidator.Validate(account, isNew: false).Count);
        }

        [TestMethod]
        public void ValidateAmount_RejectsZeroNegativeAndThreeDecimals()
        {
            AssertThrows(() => AccountValidator.ValidateAmount(0m));
            AssertThrows(() => AccountValidator.ValidateAmount(-10m));
            AssertThrows(() => AccountValidator.ValidateAmount(1.005m));
            AccountValidator.ValidateAmount(0.01m); // should not throw
        }

        [TestMethod]
        public void Counties_Has32IrishCounties()
        {
            Assert.AreEqual(32, Counties.All.Count);
            Assert.IsTrue(Counties.IsValid("dublin"));
            Assert.IsFalse(Counties.IsValid(""));
        }

        private static void AssertThrows(System.Action action)
        {
            try
            {
                action();
                Assert.Fail("Expected a ValidationException.");
            }
            catch (ValidationException)
            {
            }
        }
    }
}
