using System.Collections.Generic;
using System.Linq;
using System.Windows;
using DBSCU.Models;
using DBSCU.UI.Helpers;

namespace DBSCU.UI.Views
{
    /// <summary>
    /// Displays the audit trail of every lodgement, withdrawal and transfer for an account (REQ 10).
    /// </summary>
    public partial class TransactionsWindow : Window
    {
        private readonly int _accountId;

        public TransactionsWindow(int accountId)
        {
            InitializeComponent();
            _accountId = accountId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Account account = null;
            IList<Transaction> transactions = null;

            bool ok = UiHelper.TryRun(this, () =>
            {
                account = AppServices.Accounts.GetAccount(_accountId);
                transactions = AppServices.Transactions.GetTransactions(_accountId);
            });
            if (!ok)
            {
                Close();
                return;
            }

            Title = "Transactions - " + account.AccountNumber;
            HeaderText.Text = string.Format("Transactions for {0} - {1}", account.AccountNumber, account.FullName);
            SummaryText.Text = string.Format("{0} account  |  {1} transaction(s)  |  money in {2:C}  |  money out {3:C}  |  balance {4:C}",
                account.AccountType,
                transactions.Count,
                transactions.Where(t => t.IsCredit).Sum(t => t.Amount),
                transactions.Where(t => !t.IsCredit).Sum(t => t.Amount),
                account.Balance);

            TransactionsGrid.ItemsSource = transactions;
        }
    }
}
