using System;

namespace DBSCU.Models
{
    /// <summary>
    /// The details captured on the Transfer Funds screen (REQ 9).
    /// </summary>
    public class TransferRequest
    {
        public int SourceAccountId { get; set; }
        public int DestinationSortCode { get; set; }
        public int DestinationAccountNumber { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
    }

    /// <summary>
    /// The outcome of a completed transfer: the unique reference number and the
    /// system date/time at which the transfer took place (REQ 9).
    /// </summary>
    public class TransferResult
    {
        public long TransferReference { get; set; }
        public DateTime TransferDate { get; set; }

        /// <summary>True if the destination account is held in DBS Credit Union and was credited.</summary>
        public bool IsInternal { get; set; }

        public decimal SourceBalanceAfter { get; set; }
    }
}
