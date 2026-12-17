using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using DBSCU.UI.Helpers;

namespace DBSCU.UI
{
    /// <summary>
    /// Application entry point. Sets Irish culture (euro currency), wires up the
    /// services and installs a last-chance error handler.
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Show money as euro and dates in Irish format everywhere, including WPF bindings.
            var culture = new CultureInfo("en-IE");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

            DispatcherUnhandledException += OnUnhandledException;

            try
            {
                AppServices.Initialise();
            }
            catch (Exception ex)
            {
                MessageBox.Show("The application could not start because its configuration is invalid:\n\n" + ex.Message,
                    "DBS Credit Union", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
                return;
            }

            base.OnStartup(e);
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show("An unexpected error occurred:\n\n" + e.Exception.Message,
                "DBS Credit Union", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
