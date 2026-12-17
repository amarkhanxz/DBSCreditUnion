using System;
using System.Windows;
using DBSCU.Business;
using DBSCU.DataAccess;

namespace DBSCU.UI.Helpers
{
    /// <summary>
    /// Shared error handling and message boxes for the windows.
    /// </summary>
    public static class UiHelper
    {
        public const string Caption = "DBS Credit Union";

        /// <summary>
        /// Runs an action and shows a suitable message if it fails.
        /// Returns true when the action completed successfully.
        /// </summary>
        public static bool TryRun(Window owner, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (ValidationException ex)
            {
                Warn(owner, ex.Message);
            }
            catch (BusinessRuleException ex)
            {
                Warn(owner, ex.Message);
            }
            catch (DataAccessException ex)
            {
                Error(owner, ex.Message + "\n\nCheck that SQL Server is running and the connection string in App.config is correct.");
            }
            catch (Exception ex)
            {
                Error(owner, ex.Message);
            }
            return false;
        }

        public static void Info(Window owner, string message)
        {
            Show(owner, message, MessageBoxImage.Information);
        }

        public static void Warn(Window owner, string message)
        {
            Show(owner, message, MessageBoxImage.Warning);
        }

        public static void Error(Window owner, string message)
        {
            Show(owner, message, MessageBoxImage.Error);
        }

        private static void Show(Window owner, string message, MessageBoxImage image)
        {
            if (owner != null && owner.IsLoaded)
                MessageBox.Show(owner, message, Caption, MessageBoxButton.OK, image);
            else
                MessageBox.Show(message, Caption, MessageBoxButton.OK, image);
        }
    }
}
