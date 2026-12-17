using System.Configuration;
using DBSCU.Models;
using DBSCU.UI.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Presentation
{
    [TestClass]
    public class InputParserTests
    {
        [DataTestMethod]
        [DataRow("100", 100.0)]
        [DataRow("1,250.50", 1250.50)]
        [DataRow("€ 99.99", 99.99)]
        [DataRow("  0.01 ", 0.01)]
        [DataRow("-5", -5.0)]
        public void TryParseMoney_AcceptsValidAmounts(string text, double expected)
        {
            decimal amount;
            Assert.IsTrue(InputParser.TryParseMoney(text, out amount));
            Assert.AreEqual((decimal)expected, amount);
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow(null)]
        [DataRow("abc")]
        [DataRow("12.3.4")]
        public void TryParseMoney_RejectsInvalidText(string text)
        {
            decimal amount;
            Assert.IsFalse(InputParser.TryParseMoney(text, out amount));
        }

        [TestMethod]
        public void TryParseDigits_AcceptsExactLength_WithDashesOrSpaces()
        {
            int value;
            Assert.IsTrue(InputParser.TryParseDigits("10-10-10", 6, out value));
            Assert.AreEqual(101010, value);
            Assert.IsTrue(InputParser.TryParseDigits("1234 5678", 8, out value));
            Assert.AreEqual(12345678, value);
        }

        [TestMethod]
        public void TryParseDigits_RejectsWrongLengthOrLetters()
        {
            int value;
            Assert.IsFalse(InputParser.TryParseDigits("12345", 6, out value));
            Assert.IsFalse(InputParser.TryParseDigits("1234567", 6, out value));
            Assert.IsFalse(InputParser.TryParseDigits("12a456", 6, out value));
            Assert.IsFalse(InputParser.TryParseDigits("", 6, out value));
        }
    }

    [TestClass]
    public class AppConfigTests
    {
        [TestMethod]
        public void ParseSortCode_ReadsConfiguredValue()
        {
            Assert.AreEqual(931234, AppConfig.ParseSortCode("931234"));
        }

        [TestMethod]
        public void ParseSortCode_MissingValue_DefaultsTo101010()
        {
            Assert.AreEqual(101010, AppConfig.ParseSortCode(null));
        }

        [TestMethod]
        [ExpectedException(typeof(ConfigurationErrorsException))]
        public void ParseSortCode_Invalid_Throws()
        {
            AppConfig.ParseSortCode("12AB");
        }

        [TestMethod]
        public void ConfigurationFile_DefaultSortCodeIs101010()
        {
            // The test project's App.config mirrors the application's setting (REQ 6).
            Assert.AreEqual(101010, AppConfig.ParseSortCode(ConfigurationManager.AppSettings["DefaultSortCode"]));
        }
    }

    [TestClass]
    public class UserSessionTests
    {
        [TestMethod]
        public void LogInAndLogOut_ChangeStateAndRaiseEvent()
        {
            var session = new UserSession();
            int changes = 0;
            session.Changed += (s, e) => changes++;

            Assert.IsFalse(session.IsLoggedIn);

            session.LogIn(new User { Username = "admin" });
            Assert.IsTrue(session.IsLoggedIn);
            Assert.AreEqual("admin", session.CurrentUser.Username);

            session.LogOut();
            Assert.IsFalse(session.IsLoggedIn);
            Assert.IsNull(session.CurrentUser);
            Assert.AreEqual(2, changes);
        }

        [TestMethod]
        [ExpectedException(typeof(System.ArgumentNullException))]
        public void LogIn_Null_Throws()
        {
            new UserSession().LogIn(null);
        }
    }
}
