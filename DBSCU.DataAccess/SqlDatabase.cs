using System;
using System.Data;
using System.Data.SqlClient;

namespace DBSCU.DataAccess
{
    /// <summary>
    /// Small helper that wraps ADO.NET: opens connections, builds stored procedure
    /// commands and converts SQL Server errors into <see cref="DataAccessException"/>.
    /// Every repository shares one instance.
    /// </summary>
    public class SqlDatabase
    {
        private readonly string _connectionString;

        public SqlDatabase(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("A connection string is required.", "connectionString");
            _connectionString = connectionString;
        }

        /// <summary>Runs a stored procedure and hands the open command to <paramref name="work"/>.</summary>
        public T Execute<T>(string procedureName, Action<SqlParameterCollection> addParameters, Func<SqlCommand, T> work)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(procedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    if (addParameters != null)
                        addParameters(command.Parameters);

                    connection.Open();
                    return work(command);
                }
            }
            catch (SqlException ex)
            {
                // Errors 50000+ are business rules raised with THROW in a stored procedure.
                string message = ex.Number >= 50000
                    ? ex.Message
                    : "A database error occurred: " + ex.Message;
                throw new DataAccessException(message, ex.Number, ex);
            }
        }

        /// <summary>Runs a stored procedure that returns no rows.</summary>
        public void ExecuteNonQuery(string procedureName, Action<SqlParameterCollection> addParameters)
        {
            Execute(procedureName, addParameters, cmd => cmd.ExecuteNonQuery());
        }

        /// <summary>Checks the database can be reached.</summary>
        public bool CanConnect()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch (SqlException)
            {
                return false;
            }
        }

        /// <summary>Adds an output parameter and returns it so its value can be read afterwards.</summary>
        public static SqlParameter AddOutput(SqlParameterCollection parameters, string name, SqlDbType type, byte precision = 0, byte scale = 0)
        {
            var p = parameters.Add(name, type);
            p.Direction = ParameterDirection.Output;
            if (precision > 0)
            {
                p.Precision = precision;
                p.Scale = scale;
            }
            return p;
        }

        /// <summary>Adds a DECIMAL(18,2) input parameter.</summary>
        public static void AddMoney(SqlParameterCollection parameters, string name, decimal value)
        {
            var p = parameters.Add(name, SqlDbType.Decimal);
            p.Precision = 18;
            p.Scale = 2;
            p.Value = value;
        }

        /// <summary>Converts null / empty strings to DBNull.</summary>
        public static object DbValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }
    }
}
