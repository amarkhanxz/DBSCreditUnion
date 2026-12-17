using System;

namespace DBSCU.DataAccess
{
    /// <summary>
    /// Raised by the Data Tier when the database rejects an operation.
    /// When <see cref="IsBusinessRule"/> is true the message came from a THROW
    /// inside a stored procedure and is safe to show to the user.
    /// </summary>
    [Serializable]
    public class DataAccessException : Exception
    {
        public int ErrorNumber { get; private set; }

        public bool IsBusinessRule
        {
            get { return ErrorNumber >= 50000; }
        }

        public DataAccessException(string message, int errorNumber, Exception inner)
            : base(message, inner)
        {
            ErrorNumber = errorNumber;
        }
    }
}
