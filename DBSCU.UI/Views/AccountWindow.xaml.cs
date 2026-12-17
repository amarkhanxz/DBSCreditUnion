using System.Linq;
using System.Windows;
using DBSCU.Business;
using DBSCU.Models;
using DBSCU.UI.Helpers;

namespace DBSCU.UI.Views
{
    /// <summary>
    /// Window used both to open a new account (REQ 6) and to edit an existing one (REQ 7).
    /// In edit mode the name, initial balance, account type, account number and sort code
    /// are read-only; every other field is pre-populated and editable.
    /// </summary>
    public partial class AccountWindow : Window
    {
        private readonly int? _accountId;
        private Account _account;

        /// <summary>The AccountId of the saved account, available after DialogResult is true.</summary>
        public int SavedAccountId { get; private set; }

        private bool IsEditMode
        {
            get { return _accountId.HasValue; }
        }

        /// <param name="accountId">Null to create a new account, otherwise the account to edit.</param>
        public AccountWindow(int? accountId)
        {
            InitializeComponent();
            _accountId = accountId;
            CountyCombo.ItemsSource = Counties.All;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            bool loaded = UiHelper.TryRun(this, () =>
            {
                _account = IsEditMode
                    ? AppServices.Accounts.GetAccount(_accountId.Value)
                    : AppServices.Accounts.PrepareNewAccount(AccountType.Current);
            });

            if (!loaded)
            {
                Close();
                return;
            }

            if (IsEditMode)
                ShowForEdit();
            else
                ShowForNew();
        }

        private void ShowForNew()
        {
            Title = "New Account";
            AccountNumberBox.Text = _account.AccountNumber.ToString();
            SortCodeBox.Text = _account.SortCode.ToString();
            CountyCombo.SelectedItem = "Dublin";
            UpdateOverdraftState();
            FirstNameBox.Focus();
        }

        private void ShowForEdit()
        {
            Title = "Edit Account";
            HeaderText.Text = "Edit Account " + _account.AccountNumber;
            SubHeaderText.Text = "Greyed fields are read-only and cannot be changed on this screen.";
            SaveButton.Content = "Save Changes";

            FirstNameBox.Text = _account.FirstName;
            SurnameBox.Text = _account.Surname;
            EmailBox.Text = _account.Email;
            PhoneBox.Text = _account.Phone;
            Address1Box.Text = _account.AddressLine1;
            Address2Box.Text = _account.AddressLine2;
            CityBox.Text = _account.City;
            CountyCombo.SelectedItem = Counties.All.Contains(_account.County) ? _account.County : null;
            CurrentRadio.IsChecked = _account.AccountType == AccountType.Current;
            SavingsRadio.IsChecked = _account.AccountType == AccountType.Savings;
            AccountNumberBox.Text = _account.AccountNumber.ToString();
            SortCodeBox.Text = _account.SortCode.ToString();
            InitialBalanceBox.Text = _account.InitialBalance.ToString("0.00");
            OverdraftBox.Text = _account.OverdraftLimit.ToString("0.00");

            CurrentBalancePanel.Visibility = Visibility.Visible;
            CurrentBalanceBox.Text = _account.Balance.ToString("N2");

            // REQ 7: read-only fields.
            FirstNameBox.IsReadOnly = true;
            SurnameBox.IsReadOnly = true;
            InitialBalanceBox.IsReadOnly = true;
            CurrentRadio.IsEnabled = false;
            SavingsRadio.IsEnabled = false;

            UpdateOverdraftState();
            EmailBox.Focus();
        }

        private void AccountType_Checked(object sender, RoutedEventArgs e)
        {
            UpdateOverdraftState();
        }

        /// <summary>The overdraft is only available for current accounts.</summary>
        private void UpdateOverdraftState()
        {
            if (OverdraftBox == null) return; // Called during InitializeComponent.

            bool isCurrent = CurrentRadio.IsChecked == true;
            OverdraftBox.IsReadOnly = !isCurrent;
            if (!isCurrent)
                OverdraftBox.Text = "0.00";
        }

        private AccountType SelectedType
        {
            get { return SavingsRadio.IsChecked == true ? AccountType.Savings : AccountType.Current; }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal initialBalance = 0m, overdraft = 0m;
            if (!IsEditMode && !InputParser.TryParseMoney(InitialBalanceBox.Text, out initialBalance))
            {
                UiHelper.Warn(this, "Initial balance must be a number, for example 100.00.");
                InitialBalanceBox.Focus();
                return;
            }
            if (SelectedType == AccountType.Current && !InputParser.TryParseMoney(OverdraftBox.Text, out overdraft))
            {
                UiHelper.Warn(this, "Overdraft limit must be a number, for example 250.00.");
                OverdraftBox.Focus();
                return;
            }

            bool saved = UiHelper.TryRun(this, () =>
            {
                if (IsEditMode)
                {
                    Account edited = AccountFactory.Create(_account.AccountType);
                    edited.AccountId = _account.AccountId;
                    FillEditableFields(edited, overdraft);
                    AppServices.Accounts.UpdateAccount(edited);
                    SavedAccountId = edited.AccountId;
                }
                else
                {
                    if (overdraft < 0)
                        throw new ValidationException("Overdraft limit cannot be negative.");

                    Account account = AccountFactory.Create(SelectedType);
                    account.AccountNumber = _account.AccountNumber;
                    account.SortCode = _account.SortCode;
                    account.FirstName = FirstNameBox.Text.Trim();
                    account.Surname = SurnameBox.Text.Trim();
                    account.InitialBalance = initialBalance;
                    FillEditableFields(account, overdraft);
                    SavedAccountId = AppServices.Accounts.OpenAccount(account);
                }
            });

            if (!saved) return;

            UiHelper.Info(this, IsEditMode
                ? "The account details have been updated."
                : "Account " + _account.AccountNumber + " has been created successfully.");
            DialogResult = true;
        }

        private void FillEditableFields(Account account, decimal overdraft)
        {
            account.Email = EmailBox.Text.Trim();
            account.Phone = PhoneBox.Text.Trim();
            account.AddressLine1 = Address1Box.Text.Trim();
            account.AddressLine2 = Address2Box.Text.Trim();
            account.City = CityBox.Text.Trim();
            account.County = CountyCombo.SelectedItem as string;
            if (account.AccountType == AccountType.Current)
                account.OverdraftLimit = overdraft;
        }
    }
}
