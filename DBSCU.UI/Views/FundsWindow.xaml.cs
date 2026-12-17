using System.Windows;
using DBSCU.Models;
using DBSCU.UI.Helpers;

namespace DBSCU.UI.Views
{
    /// <summary>
    /// Screen where the user enters the amount to lodge or withdraw on behalf of the
    /// account owner (REQ 8). One window serves both operations.
    /// </summary>
    public partial class FundsWindow : Window
    {
        public enum Mode
        {
            Deposit,
            Withdraw
        }

        private readonly Mode _mode;
        private readonly int _accountId;
        private Account _account;

        public FundsWindow(Mode mode, int accountId)
        {
            InitializeComponent();
            _mode = mode;
            _accountId = accountId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!UiHelper.TryRun(this, () => _account = AppServices.Accounts.GetAccount(_accountId)))
            {
                Close();
                return;
            }

            bool deposit = _mode == Mode.Deposit;
            Title = deposit ? "Deposit Funds" : "Withdraw Funds";
            HeaderText.Text = Title;
            SubHeaderText.Text = deposit
                ? "Enter the amount the account owner wishes to lodge."
                : "Enter the amount the account owner wishes to withdraw. It cannot exceed the available funds.";
            AmountLabel.Content = deposit ? "_Amount to deposit (€) *" : "_Amount to withdraw (€) *";
            ConfirmButton.Content = deposit ? "Deposit" : "Withdraw";

            HolderText.Text = _account.FullName;
            NumberText.Text = string.Format("{0}  ({1}, sort code {2})", _account.AccountNumber, _account.AccountType, _account.FormattedSortCode);
            BalanceText.Text = _account.Balance.ToString("C");
            OverdraftText.Text = _account.OverdraftLimit.ToString("C");
            AvailableText.Text = _account.AvailableFunds.ToString("C");

            AmountBox.Focus();
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            decimal amount;
            if (!InputParser.TryParseMoney(AmountBox.Text, out amount))
            {
                UiHelper.Warn(this, "Please enter a valid amount, for example 50.00.");
                AmountBox.Focus();
                AmountBox.SelectAll();
                return;
            }

            decimal newBalance = 0m;
            bool ok = UiHelper.TryRun(this, () =>
            {
                newBalance = _mode == Mode.Deposit
                    ? AppServices.Transactions.Deposit(_accountId, amount, DescriptionBox.Text)
                    : AppServices.Transactions.Withdraw(_accountId, amount, DescriptionBox.Text);
            });

            if (!ok)
            {
                AmountBox.Focus();
                AmountBox.SelectAll();
                return;
            }

            UiHelper.Info(this, string.Format("{0} of {1:C} completed.\nNew balance for account {2}: {3:C}",
                _mode == Mode.Deposit ? "Deposit" : "Withdrawal", amount, _account.AccountNumber, newBalance));
            DialogResult = true;
        }
    }
}
