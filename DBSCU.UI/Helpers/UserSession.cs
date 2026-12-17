using System;
using DBSCU.Models;

namespace DBSCU.UI.Helpers
{
    /// <summary>
    /// Tracks which member of staff is logged in. The main window listens to
    /// <see cref="Changed"/> to switch the menu context (REQ 2 / REQ 4).
    /// </summary>
    public class UserSession
    {
        public User CurrentUser { get; private set; }

        public bool IsLoggedIn
        {
            get { return CurrentUser != null; }
        }

        public event EventHandler Changed;

        public void LogIn(User user)
        {
            if (user == null) throw new ArgumentNullException("user");
            CurrentUser = user;
            OnChanged();
        }

        public void LogOut()
        {
            CurrentUser = null;
            OnChanged();
        }

        private void OnChanged()
        {
            var handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}
