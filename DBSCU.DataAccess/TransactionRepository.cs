using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using DBSCU.Models;

namespace DBSCU.DataAccess
{
    /// <summary>
    /// SQL Server implementation of <see cref="ITransactionRepository"/>.
    /// Each operation is a single stored procedure that updates the balance and
    /// writes the audit record inside one database transaction.
    /// </summary>
    public class TransactionRepository : ITransactionRepository
    {
        private readonly SqlDatabase _db;

        public TransactionRepository(SqlDatabase db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public decimal Deposit(int accountId, decimal amount, string description)
        {
            return ChangeBalance("dbo.usp_Deposit", accountId, amount, description);
        }

        public decimal Withdraw(int accountId, decimal amount, string description)
        {
            return ChangeBalance("dbo.usp_Withdraw", accountId, amount, description);
        }

        private decimal ChangeBalance(string procedure, int accountId, decimal amount, string description)
        {
            SqlParameter balance = null;
            _db.ExecuteNonQuery(procedure, p =>
            {
                p.Add("@AccountId", SqlDbType.Int).Value = accountId;
                SqlDatabase.AddMoney(p, "@Amount", amount);
                p.Add("@Description", SqlDbType.NVarChar, 200).Value = SqlDatabase.DbValue(description);
                balance = SqlDatabase.AddOutput(p, "@NewBalance", SqlDbType.Decimal, 18, 2);
            });
            return (decimal)balance.Value;
        }

        public TransferResult Transfer(TransferRequest request)
        {
            if (request == null) throw new ArgumentNullException("request");

            SqlParameter reference = null, date = null, isInternal = null, balance = null;
            _db.ExecuteNonQuery("dbo.usp_Transfer", p =>
            {
                p.Add("@SourceAccountId", SqlDbType.Int).Value = request.SourceAccountId;
                p.Add("@DestinationSortCode", SqlDbType.Int).Value = request.DestinationSortCode;
                p.Add("@DestinationAccountNumber", SqlDbType.Int).Value = request.DestinationAccountNumber;
                SqlDatabase.AddMoney(p, "@Amount", request.Amount);
                p.Add("@Description", SqlDbType.NVarChar, 200).Value = SqlDatabase.DbValue(request.Description);
                reference = SqlDatabase.AddOutput(p, "@TransferReference", SqlDbType.BigInt);
                date = SqlDatabase.AddOutput(p, "@TransferDate", SqlDbType.DateTime2);
                isInternal = SqlDatabase.AddOutput(p, "@IsInternal", SqlDbType.Bit);
                balance = SqlDatabase.AddOutput(p, "@SourceBalanceAfter", SqlDbType.Decimal, 18, 2);
            });

            return new TransferResult
            {
                TransferReference = (long)reference.Value,
                TransferDate = (DateTime)date.Value,
                IsInternal = (bool)isInternal.Value,
                SourceBalanceAfter = (decimal)balance.Value
            };
        }

        public IList<Transaction> GetByAccount(int accountId)
        {
            return _db.Execute("dbo.usp_GetTransactionsByAccount",
                p => p.Add("@AccountId", SqlDbType.Int).Value = accountId,
                cmd =>
                {
                    var list = new List<Transaction>();
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Transaction
                            {
                                TransactionId = r.GetInt32(r.GetOrdinal("TransactionId")),
                                AccountId = r.GetInt32(r.GetOrdinal("AccountId")),
                                TransactionType = r.GetString(r.GetOrdinal("TransactionType")),
                                Amount = r.GetDecimal(r.GetOrdinal("Amount")),
                                BalanceAfter = r.GetDecimal(r.GetOrdinal("BalanceAfter")),
                                Description = r["Description"] as string,
                                TransferReference = r["TransferReference"] as long?,
                                CounterpartySortCode = r["CounterpartySortCode"] as int?,
                                CounterpartyAccountNumber = r["CounterpartyAccountNumber"] as int?,
                                TransactionDate = r.GetDateTime(r.GetOrdinal("TransactionDate"))
                            });
                        }
                    }
                    return (IList<Transaction>)list;
                });
        }
    }
}
