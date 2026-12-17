using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using DBSCU.Business;
using DBSCU.Models;
using DBSCU.UI.Helpers;
using DBSCU.UI.Views;
using Microsoft.Win32;

namespace DBSCU.UI
{
    /// <summary>
    /// Main application window. Shows the login screen until a member of staff logs in,
    /// then the grid of all accounts. The menu changes with the login state (REQ 2 - REQ 5).
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly UserSession _session = new UserSession();
        private ICollectionView _accountsView;

        public MainWindow()
        {
            InitializeComponent();
            _session.Changed += (s, e) => ApplySessionState();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySessionState();
            UsernameBox.Focus();
        }

        // ------------------------------------------------------------------
        //  Session / menu context
        // ------------------------------------------------------------------

        /// <summary>
        /// Switches the menu and content between the logged-out state
        /// (File: Login, Exit) and the logged-in state (File: Log Out, Exit + Account menu).
        /// </summary>
        private void ApplySessionState()
        {
            bool loggedIn = _session.IsLoggedIn;

            LoginMenuItem.Visibility = loggedIn ? Visibility.Collapsed : Visibility.Visible;
            LogoutMenuItem.Visibility = loggedIn ? Visibility.Visible : Visibility.Collapsed;
            AccountMenu.Visibility = loggedIn ? Visibility.Visible : Visibility.Collapsed;

            LoginPanel.Visibility = loggedIn ? Visibility.Collapsed : Visibility.Visible;
            AccountsPanel.Visibility = loggedIn ? Visibility.Visible : Visibility.Collapsed;

            if (loggedIn)
            {
                UserText.Text = string.Format("Logged in as {0} ({1})", _session.CurrentUser.FullName, _session.CurrentUser.Username);
                LoadAccounts(null);
            }
            else
            {
                UserText.Text = "Not logged in";
                StatusText.Text = "Please log in to continue";
                AccountsGrid.ItemsSource = null;
                SearchBox.Text = string.Empty;
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim();
            if (username.Length == 0 || PasswordBox.Password.Length == 0)
            {
                ShowLoginError("Please enter both a username and a password.");
                return;
            }

            User user = null;
            Mouse.OverrideCursor = Cursors.Wait;
            bool ok;
            try
            {
                ok = UiHelper.TryRun(this, () => user = AppServices.Authentication.Login(username, PasswordBox.Password));
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
            if (!ok) return;

            if (user == null)
            {
                // REQ 3: tell the user the username and/or password is incorrect.
                PasswordBox.Clear();
                ShowLoginError("Incorrect username and/or password.");
                UiHelper.Warn(this, "Incorrect username and/or password. Please try again.");
                PasswordBox.Focus();
                return;
            }

            LoginErrorText.Visibility = Visibility.Collapsed;
            PasswordBox.Clear();
            _session.LogIn(user);
        }

        private void ShowLoginError(string message)
        {
            LoginErrorText.Text = message;
            LoginErrorText.Visibility = Visibility.Visible;
        }

        private void LoginMenu_Click(object sender, RoutedEventArgs e)
        {
            UsernameBox.Focus();
            UsernameBox.SelectAll();
        }

        private void LogoutMenu_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Are you sure you want to log out?", UiHelper.Caption,
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            _session.LogOut();
            UsernameBox.Clear();
            UsernameBox.Focus();
        }

        private void ExitMenu_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ------------------------------------------------------------------
        //  Accounts grid (REQ 5)
        // ------------------------------------------------------------------

        /// <summary>Reloads all accounts from the database, keeping the chosen account selected.</summary>
        private void LoadAccounts(int? selectAccountId)
        {
            if (!selectAccountId.HasValue && SelectedAccount != null)
                selectAccountId = SelectedAccount.AccountId;

            IList<Account> accounts = null;
            if (!UiHelper.TryRun(this, () => accounts = AppServices.Accounts.GetAllAccounts()))
            {
                StatusText.Text = "Unable to load accounts";
                return;
            }

            AccountsGrid.ItemsSource = accounts;
            _accountsView = CollectionViewSource.GetDefaultView(accounts);
            _accountsView.Filter = FilterAccount;

            if (selectAccountId.HasValue)
            {
                Account match = accounts.FirstOrDefault(a => a.AccountId == selectAccountId.Value);
                if (match != null)
                {
                    AccountsGrid.SelectedItem = match;
                    AccountsGrid.ScrollIntoView(match);
                }
            }

            UpdateCounts();
            StatusText.Text = "Accounts loaded at " + DateTime.Now.ToString("HH:mm:ss");
        }

        private bool FilterAccount(object item)
        {
            string term = SearchBox.Text.Trim();
            if (term.Length == 0) return true;

            var a = (Account)item;
            return a.AccountNumber.ToString().Contains(term)
                || Contains(a.FirstName, term) || Contains(a.Surname, term) || Contains(a.FullName, term)
                || Contains(a.Email, term) || Contains(a.City, term) || Contains(a.County, term);
        }

        private static bool Contains(string value, string term)
        {
            return value != null && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_accountsView != null)
            {
                _accountsView.Refresh();
                UpdateCounts();
            }
        }

        private void UpdateCounts()
        {
            var all = AccountsGrid.ItemsSource as IList<Account>;
            int total = all == null ? 0 : all.Count;
            int shown = _accountsView == null ? total : _accountsView.Cast<object>().Count();

            if (total == 0)
                AccountCountText.Text = "No accounts exist yet. Use Account > New Account to open one.";
            else if (shown == total)
                AccountCountText.Text = string.Format("{0} account(s) - total balances {1:C}", total, all.Sum(a => a.Balance));
            else
                AccountCountText.Text = string.Format("Showing {0} of {1} account(s)", shown, total);
        }

        private Account SelectedAccount
        {
            get { return AccountsGrid.SelectedItem as Account; }
        }

        /// <summary>Returns the selected account, or tells the user to select one first.</summary>
        private Account RequireSelectedAccount(string action)
        {
            Account account = SelectedAccount;
            if (account == null)
                UiHelper.Info(this, "Please select an account in the grid to " + action + ".");
            return account;
        }

        private void AccountsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Account a = SelectedAccount;
            if (a != null)
                StatusText.Text = string.Format("Selected: {0} - {1}, balance {2:C}", a.AccountNumber, a.FullName, a.Balance);
        }

        private void AccountsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedAccount != null)
                EditAccount_Click(sender, e);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAccounts(null);
        }

        // ------------------------------------------------------------------
        //  Account menu actions (REQ 6 - REQ 11)
        // ------------------------------------------------------------------

        private void NewAccount_Click(object sender, RoutedEventArgs e)
        {
            var window = new AccountWindow(null) { Owner = this };
            if (window.ShowDialog() == true)
                LoadAccounts(window.SavedAccountId);
        }

        private void EditAccount_Click(object sender, RoutedEventArgs e)
        {
            Account account = RequireSelectedAccount("edit");
            if (account == null) return;

            var window = new AccountWindow(account.AccountId) { Owner = this };
            if (window.ShowDialog() == true)
                LoadAccounts(account.AccountId);
        }

        private void Deposit_Click(object sender, RoutedEventArgs e)
        {
            OpenFundsWindow(FundsWindow.Mode.Deposit, "deposit funds into");
        }

        private void Withdraw_Click(object sender, RoutedEventArgs e)
        {
            OpenFundsWindow(FundsWindow.Mode.Withdraw, "withdraw funds from");
        }

        private void OpenFundsWindow(FundsWindow.Mode mode, string action)
        {
            Account account = RequireSelectedAccount(action);
            if (account == null) return;

            var window = new FundsWindow(mode, account.AccountId) { Owner = this };
            if (window.ShowDialog() == true)
                LoadAccounts(account.AccountId);
        }

        private void Transfer_Click(object sender, RoutedEventArgs e)
        {
            Account account = RequireSelectedAccount("transfer funds from");
            if (account == null) return;

            var window = new TransferWindow(account.AccountId) { Owner = this };
            window.ShowDialog();
            if (window.TransferCompleted)
                LoadAccounts(account.AccountId);
        }

        private void ViewTransactions_Click(object sender, RoutedEventArgs e)
        {
            Account account = RequireSelectedAccount("view its transactions");
            if (account == null) return;

            new TransactionsWindow(account.AccountId) { Owner = this }.ShowDialog();
        }

        /// <summary>Serialises the selected account to an XML file (REQ 11).</summary>
        private void ExportXml_Click(object sender, RoutedEventArgs e)
        {
            Account selected = RequireSelectedAccount("export to XML");
            if (selected == null) return;

            var dialog = new SaveFileDialog
            {
                Title = "Export Account to XML",
                Filter = "XML files (*.xml)|*.xml",
                FileName = AccountXmlSerializer.SuggestFileName(selected),
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            if (dialog.ShowDialog(this) != true) return;

            if (UiHelper.TryRun(this, () =>
            {
                // Re-read the account so the file contains the latest balance.
                Account account = AppServices.Accounts.GetAccount(selected.AccountId);
                AccountXmlSerializer.SaveToFile(account, dialog.FileName);
            }))
            {
                StatusText.Text = "Account exported to " + dialog.FileName;
                UiHelper.Info(this, "Account " + selected.AccountNumber + " was exported to:\n" + dialog.FileName);
            }
        }
    }
}
