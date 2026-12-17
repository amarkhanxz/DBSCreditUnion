using System;
using System.IO;
using DBSCU.Business;
using DBSCU.Models;
using DBSCU.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DBSCU.Tests.Business
{
    [TestClass]
    public class AuthenticationServiceTests
    {
        private AuthenticationService _auth;
        private InMemoryUserRepository _users;

        [TestInitialize]
        public void Setup()
        {
            _users = new InMemoryUserRepository();
            const string salt = "abc123";
            _users.Users.Add(new User
            {
                UserId = 1, Username = "admin", FullName = "Admin", Salt = salt,
                PasswordHash = PasswordHasher.Hash("Secret@1", salt), IsActive = true
            });
            _users.Users.Add(new User
            {
                UserId = 2, Username = "old", FullName = "Old", Salt = salt,
                PasswordHash = PasswordHasher.Hash("Secret@1", salt), IsActive = false
            });
            _auth = new AuthenticationService(_users);
        }

        [TestMethod]
        public void Login_CorrectCredentials_ReturnsUser()
        {
            Assert.IsNotNull(_auth.Login("admin", "Secret@1"));
        }

        [TestMethod]
        public void Login_WrongPassword_ReturnsNull()
        {
            Assert.IsNull(_auth.Login("admin", "secret@1"));
        }

        [TestMethod]
        public void Login_UnknownUser_ReturnsNull()
        {
            Assert.IsNull(_auth.Login("nobody", "Secret@1"));
        }

        [TestMethod]
        public void Login_BlankValues_ReturnNull()
        {
            Assert.IsNull(_auth.Login("", "Secret@1"));
            Assert.IsNull(_auth.Login("admin", ""));
        }

        [TestMethod]
        public void Login_InactiveUser_ReturnsNull()
        {
            Assert.IsNull(_auth.Login("old", "Secret@1"));
        }
    }

    [TestClass]
    public class PasswordHasherTests
    {
        [TestMethod]
        public void Hash_IsDeterministicAnd32Bytes()
        {
            byte[] a = PasswordHasher.Hash("pw", "salt");
            byte[] b = PasswordHasher.Hash("pw", "salt");
            Assert.AreEqual(32, a.Length);
            CollectionAssert.AreEqual(a, b);
        }

        [TestMethod]
        public void Hash_DependsOnSalt()
        {
            CollectionAssert.AreNotEqual(PasswordHasher.Hash("pw", "salt1"), PasswordHasher.Hash("pw", "salt2"));
        }

        [TestMethod]
        public void Verify_ChecksPassword()
        {
            byte[] hash = PasswordHasher.Hash("pw", "s");
            Assert.IsTrue(PasswordHasher.Verify("pw", "s", hash));
            Assert.IsFalse(PasswordHasher.Verify("PW", "s", hash));
            Assert.IsFalse(PasswordHasher.Verify("pw", "s", null));
        }

        [TestMethod]
        public void GenerateSalt_Is16HexCharactersAndRandom()
        {
            string s1 = PasswordHasher.GenerateSalt();
            Assert.AreEqual(16, s1.Length);
            Assert.AreNotEqual(s1, PasswordHasher.GenerateSalt());
        }
    }

    [TestClass]
    public class AccountXmlSerializerTests
    {
        [TestMethod]
        public void Serialize_CurrentAccount_ContainsDetailsAndType()
        {
            var account = TestData.Current(12345678, 150.25m, 300m);
            string xml = AccountXmlSerializer.Serialize(account);

            StringAssert.Contains(xml, "CurrentAccount");
            StringAssert.Contains(xml, "<AccountNumber>12345678</AccountNumber>");
            StringAssert.Contains(xml, "<SortCode>101010</SortCode>");
            StringAssert.Contains(xml, "<Balance>150.25</Balance>");
            StringAssert.Contains(xml, "<OverdraftLimit>300</OverdraftLimit>");
        }

        [TestMethod]
        public void RoundTrip_PreservesTypeAndValues()
        {
            var original = TestData.Savings(87654321, 999.99m);
            Account copy = AccountXmlSerializer.Deserialize(AccountXmlSerializer.Serialize(original));

            Assert.IsInstanceOfType(copy, typeof(SavingsAccount));
            Assert.AreEqual(original.AccountNumber, copy.AccountNumber);
            Assert.AreEqual(original.Balance, copy.Balance);
            Assert.AreEqual(original.Email, copy.Email);
            Assert.AreEqual(original.Surname, copy.Surname);
        }

        [TestMethod]
        public void SaveToFile_WritesReadableFile()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xml");
            try
            {
                AccountXmlSerializer.SaveToFile(TestData.Current(12345678, 10m), path);
                Account loaded = AccountXmlSerializer.LoadFromFile(path);
                Assert.AreEqual(12345678, loaded.AccountNumber);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void Serialize_Null_Throws()
        {
            AccountXmlSerializer.Serialize(null);
        }

        [TestMethod]
        public void SuggestFileName_ContainsAccountNumber()
        {
            StringAssert.StartsWith(AccountXmlSerializer.SuggestFileName(TestData.Current(12345678, 0m)), "Account_12345678_");
        }
    }
}
