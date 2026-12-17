using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using DBSCU.Models;

namespace DBSCU.DataAccess
{
    /// <summary>SQL Server implementation of <see cref="IAccountRepository"/>.</summary>
    public class AccountRepository : IAccountRepository
    {
        private readonly SqlDatabase _db;

        public AccountRepository(SqlDatabase db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public IList<Account> GetAll()
        {
            return _db.Execute("dbo.usp_GetAllAccounts", null, cmd =>
            {
                var accounts = new List<Account>();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        accounts.Add(Map(reader));
                }
                return (IList<Account>)accounts;
            });
        }

        public Account GetById(int accountId)
        {
            return _db.Execute("dbo.usp_GetAccountById",
                p => p.Add("@AccountId", SqlDbType.Int).Value = accountId,
                ReadSingle);
        }

        public Account GetByNumber(int sortCode, int accountNumber)
        {
            return _db.Execute("dbo.usp_GetAccountByNumber",
                p =>
                {
                    p.Add("@SortCode", SqlDbType.Int).Value = sortCode;
                    p.Add("@AccountNumber", SqlDbType.Int).Value = accountNumber;
                },
                ReadSingle);
        }

        public bool AccountNumberExists(int sortCode, int accountNumber)
        {
            return _db.Execute("dbo.usp_AccountNumberExists",
                p =>
                {
                    p.Add("@SortCode", SqlDbType.Int).Value = sortCode;
                    p.Add("@AccountNumber", SqlDbType.Int).Value = accountNumber;
                },
                cmd => Convert.ToBoolean(cmd.ExecuteScalar()));
        }

        public int Insert(Account account)
        {
            if (account == null) throw new ArgumentNullException("account");

            SqlParameter idParam = null;
            _db.ExecuteNonQuery("dbo.usp_InsertAccount", p =>
            {
                p.Add("@AccountNumber", SqlDbType.Int).Value = account.AccountNumber;
                p.Add("@SortCode", SqlDbType.Int).Value = account.SortCode;
                p.Add("@AccountType", SqlDbType.NVarChar, 10).Value = account.AccountType.ToString();
                p.Add("@FirstName", SqlDbType.NVarChar, 50).Value = account.FirstName.Trim();
                p.Add("@Surname", SqlDbType.NVarChar, 50).Value = account.Surname.Trim();
                AddContactParameters(p, account);
                SqlDatabase.AddMoney(p, "@InitialBalance", account.InitialBalance);
                SqlDatabase.AddMoney(p, "@OverdraftLimit", account.OverdraftLimit);
                idParam = SqlDatabase.AddOutput(p, "@AccountId", SqlDbType.Int);
            });

            account.AccountId = (int)idParam.Value;
            account.Balance = account.InitialBalance;
            return account.AccountId;
        }

        public void Update(Account account)
        {
            if (account == null) throw new ArgumentNullException("account");

            _db.ExecuteNonQuery("dbo.usp_UpdateAccount", p =>
            {
                p.Add("@AccountId", SqlDbType.Int).Value = account.AccountId;
                AddContactParameters(p, account);
                SqlDatabase.AddMoney(p, "@OverdraftLimit", account.OverdraftLimit);
            });
        }

        private static void AddContactParameters(SqlParameterCollection p, Account account)
        {
            p.Add("@Email", SqlDbType.NVarChar, 100).Value = account.Email.Trim();
            p.Add("@Phone", SqlDbType.NVarChar, 20).Value = account.Phone.Trim();
            p.Add("@AddressLine1", SqlDbType.NVarChar, 100).Value = account.AddressLine1.Trim();
            p.Add("@AddressLine2", SqlDbType.NVarChar, 100).Value = SqlDatabase.DbValue(account.AddressLine2);
            p.Add("@City", SqlDbType.NVarChar, 50).Value = account.City.Trim();
            p.Add("@County", SqlDbType.NVarChar, 30).Value = account.County.Trim();
        }

        private static Account ReadSingle(SqlCommand cmd)
        {
            using (var reader = cmd.ExecuteReader())
            {
                return reader.Read() ? Map(reader) : null;
            }
        }

        /// <summary>Maps one row of the Accounts table onto the correct Account subclass.</summary>
        private static Account Map(IDataRecord r)
        {
            Account account = AccountFactory.Create(r.GetString(r.GetOrdinal("AccountType")));
            account.AccountId = r.GetInt32(r.GetOrdinal("AccountId"));
            account.AccountNumber = r.GetInt32(r.GetOrdinal("AccountNumber"));
            account.SortCode = r.GetInt32(r.GetOrdinal("SortCode"));
            account.FirstName = r.GetString(r.GetOrdinal("FirstName"));
            account.Surname = r.GetString(r.GetOrdinal("Surname"));
            account.Email = r.GetString(r.GetOrdinal("Email"));
            account.Phone = r.GetString(r.GetOrdinal("Phone"));
            account.AddressLine1 = r.GetString(r.GetOrdinal("AddressLine1"));
            int line2 = r.GetOrdinal("AddressLine2");
            account.AddressLine2 = r.IsDBNull(line2) ? string.Empty : r.GetString(line2);
            account.City = r.GetString(r.GetOrdinal("City"));
            account.County = r.GetString(r.GetOrdinal("County"));
            account.InitialBalance = r.GetDecimal(r.GetOrdinal("InitialBalance"));
            account.Balance = r.GetDecimal(r.GetOrdinal("Balance"));
            account.OverdraftLimit = r.GetDecimal(r.GetOrdinal("OverdraftLimit"));
            account.DateCreated = r.GetDateTime(r.GetOrdinal("DateCreated"));
            return account;
        }
    }
}
