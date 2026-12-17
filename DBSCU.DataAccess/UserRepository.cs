using System;
using System.Data;
using DBSCU.Models;

namespace DBSCU.DataAccess
{
    /// <summary>SQL Server implementation of <see cref="IUserRepository"/>.</summary>
    public class UserRepository : IUserRepository
    {
        private readonly SqlDatabase _db;

        public UserRepository(SqlDatabase db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public User GetByUsername(string username)
        {
            return _db.Execute("dbo.usp_GetUserByUsername",
                p => p.Add("@Username", SqlDbType.NVarChar, 50).Value = username ?? string.Empty,
                cmd =>
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        return new User
                        {
                            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                            Username = reader.GetString(reader.GetOrdinal("Username")),
                            FullName = reader.GetString(reader.GetOrdinal("FullName")),
                            PasswordHash = (byte[])reader["PasswordHash"],
                            Salt = reader.GetString(reader.GetOrdinal("Salt")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                        };
                    }
                });
        }
    }
}
