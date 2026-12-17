using System.Configuration;
using DBSCU.Business;
using DBSCU.DataAccess;

namespace DBSCU.UI.Helpers
{
    /// <summary>
    /// Composition root: reads App.config and creates the Business and Data tier
    /// objects used by every window. Windows only ever talk to the Business tier.
    /// </summary>
    public static class AppServices
    {
        public static AuthenticationService Authentication { get; private set; }
        public static AccountService Accounts { get; private set; }
        public static TransactionService Transactions { get; private set; }
        public static SqlDatabase Database { get; private set; }
        public static int BankSortCode { get; private set; }

        public static void Initialise()
        {
            BankSortCode = AppConfig.ParseSortCode(ConfigurationManager.AppSettings["DefaultSortCode"]);

            var connection = ConfigurationManager.ConnectionStrings["DBSCreditUnion"];
            if (connection == null || string.IsNullOrWhiteSpace(connection.ConnectionString))
                throw new ConfigurationErrorsException("The 'DBSCreditUnion' connection string is missing from App.config.");

            Database = new SqlDatabase(connection.ConnectionString);
            var accountRepository = new AccountRepository(Database);

            Authentication = new AuthenticationService(new UserRepository(Database));
            Accounts = new AccountService(accountRepository, BankSortCode);
            Transactions = new TransactionService(accountRepository, new TransactionRepository(Database), BankSortCode);
        }
    }
}
