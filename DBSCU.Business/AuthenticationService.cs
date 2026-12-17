using System;
using DBSCU.DataAccess;
using DBSCU.Models;

namespace DBSCU.Business
{
    /// <summary>
    /// Checks staff credentials so that only internal staff may use the application (REQ 3).
    /// </summary>
    public class AuthenticationService
    {
        private readonly IUserRepository _users;

        public AuthenticationService(IUserRepository users)
        {
            if (users == null) throw new ArgumentNullException("users");
            _users = users;
        }

        /// <summary>
        /// Returns the logged-in user, or null when the username and/or password is incorrect.
        /// The same null result is used for an unknown user and a wrong password so the
        /// message does not reveal which usernames exist.
        /// </summary>
        public User Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return null;

            User user = _users.GetByUsername(username.Trim());
            if (user == null || !user.IsActive)
                return null;

            return PasswordHasher.Verify(password, user.Salt, user.PasswordHash) ? user : null;
        }
    }
}
