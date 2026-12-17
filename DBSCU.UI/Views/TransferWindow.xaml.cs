using System.Windows;
using DBSCU.Models;
using DBSCU.UI.Helpers;

namespace DBSCU.UI.Views
{
    /// <summary>
    /// Transfers funds from the selected account to another account (REQ 9).
    /// Current accounts may transfer internally or externally; savings accounts only internally.
    /// </summary>
    public partial class TransferWindow : Window
    {
        private readonly int _sourceAccountId;
        private Account _source;

        /// <summary>True once a transfer has been made, so the main grid can be refreshed.</summary>
        public bool TransferCompleted { get; private set; }

        public TransferWindow(int sourceAccountId)
        {
            InitializeComponent();
            _sourceAccountId = sourceAccountId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!UiHelper.TryRun(this, () => _source = AppServices.Accounts.GetAccount(_sourceAccountId)))
            {
                Close();
                return;
            }

            SourceText.Text = string.Format("{0} - {1} ({2} account)", _source.AccountNumber, _source.FullName, _source.AccountType);
            ShowSourceBalances(_source.Balance);

            if (!_source.CanTransferExternally)
            {
                ExternalRadio.IsEnabled = false;
                SavingsNote.Visibility = Visibility.Visible;
            }

            ApplyDestinationType();
            AccountNumberBox.Focus();
        }

        private void ShowSourceBalances(decimal balance)
        {
            SourceBalanceText.Text = string.Format("{0:C} / {1:C}", balance, _source.OverdraftLimit);
            SourceLimitText.Text = (balance + _source.OverdraftLimit).ToString("C");
        }

        private void Destination_Checked(object sender, RoutedEventArgs e)
        {
            ApplyDestinationType();
        }

        /// <summary>Internal transfers use the bank's sort code; external ones need it typed in.</summary>
        private void ApplyDestinationType()
        {
            if (SortCodeBox == null) return; // Called during InitializeComponent.

            bool isInternal = InternalRadio.IsChecked == true;
            SortCodeBox.IsReadOnly = isInternal;
            SortCodeBox.Text = isInternal ? AppServices.BankSortCode.ToString() : string.Empty;
            DestinationNameText.Text = string.Empty;
            if (isInternal) LookUpDestination();
        }

        private void AccountNumberBox_LostFocus(object sender, RoutedEventArgs e)
        {
            LookUpDestination();
        }

        /// <summary>Shows the name of the internal destination account so staff can confirm it.</summary>
        private void LookUpDestination()
        {
            DestinationNameText.Text = string.Empty;
            int sortCode, number;
            if (InternalRadio.IsChecked != true
                || !InputParser.TryParseDigits(SortCodeBox.Text, 6, out sortCode)
                || !InputParser.TryParseDigits(AccountNumberBox.Text, 8, out number))
                return;

            Account destination = null;
            UiHelper.TryRun(this, () => destination = AppServices.Accounts.FindAccount(sortCode, number));
            DestinationNameText.Text = destination == null
                ? "No DBS Credit Union account found with this number."
                : "Account holder: " + destination.FullName + " (" + destination.AccountType + ")";
            DestinationNameText.Foreground = destination == null
                ? (System.Windows.Media.Brush)FindResource("ErrorBrush")
                : (System.Windows.Media.Brush)FindResource("CreditBrush");
        }

        private void Transfer_Click(object sender, RoutedEventArgs e)
        {
            int sortCode, number;
            decimal amount;

            if (!InputParser.TryParseDigits(SortCodeBox.Text, 6, out sortCode))
            {
                UiHelper.Warn(this, "The destination sort code must be 6 digits.");
                SortCodeBox.Focus();
                return;
            }
            if (!InputParser.TryParseDigits(AccountNumberBox.Text, 8, out number))
            {
                UiHelper.Warn(this, "The destination account number must be 8 digits.");
                AccountNumberBox.Focus();
                return;
            }
            if (!InputParser.TryParseMoney(AmountBox.Text, out amount))
            {
                UiHelper.Warn(this, "Please enter a valid transfer amount, for example 100.00.");
                AmountBox.Focus();
                return;
            }

            string confirm = string.Format("Transfer {0:C} from account {1} to {2} / {3}?",
                amount, _source.AccountNumber, sortCode, number);
            if (MessageBox.Show(this, confirm, UiHelper.Caption, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            var request = new TransferRequest
            {
                SourceAccountId = _sourceAccountId,
                DestinationSortCode = sortCode,
                DestinationAccountNumber = number,
                Amount = amount,
                Description = DescriptionBox.Text
            };

            TransferResult result = null;
            if (!UiHelper.TryRun(this, () => result = AppServices.Transactions.Transfer(request)))
                return;

            TransferCompleted = true;
            ShowResult(result);
        }

        /// <summary>Displays the transfer reference number and date/time, and locks the form.</summary>
        private void ShowResult(TransferResult result)
        {
            ReferenceBox.Text = result.TransferReference.ToString();
            DateText.Text = result.TransferDate.ToString("dd/MM/yyyy HH:mm:ss");
            NewBalanceText.Text = result.SourceBalanceAfter.ToString("C")
                + (result.IsInternal ? "  (destination account credited)" : "  (external transfer)");
            ResultPanel.Visibility = Visibility.Visible;
            ShowSourceBalances(result.SourceBalanceAfter);

            DestinationGroup.IsEnabled = false;
            AmountBox.IsReadOnly = true;
            DescriptionBox.IsReadOnly = true;
            TransferButton.Visibility = Visibility.Collapsed;
            CloseButton.Content = "Close";
            CloseButton.IsDefault = true;
            CloseButton.Focus();
        }
    }
}
