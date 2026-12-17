namespace DBSCU.Models
{
    /// <summary>
    /// A member of DBS Credit Union staff who may log in to the application (REQ 3).
    /// Passwords are never stored: only a salted SHA-256 hash.
    /// </summary>
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public byte[] PasswordHash { get; set; }
        public string Salt { get; set; }
        public bool IsActive { get; set; }
    }
}
