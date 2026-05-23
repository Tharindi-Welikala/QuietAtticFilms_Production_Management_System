namespace WindowsFormsApp1
{
    /// <summary>
    /// Central database configuration.
    /// To change the server, update this file.
    /// </summary>
    internal static class DatabaseConfig
    {
        // Change these two values to match your SQL Server setup

        /// <summary>Your SQL Server instance name, e.g. localhost, DESKTOP-ABC\SQLEXPRESS</summary>
        private const string Server = @"(LocalDB)\MSSQLLocalDB";

        /// <summary>Connection string for the main QuietAttic database.</summary>
        public static readonly string ConnStr =
            $"Data Source={Server};Initial Catalog=QuietAttic;Integrated Security=True;Encrypt=False";

        /// <summary>Connection string for the login/users database.</summary>
        public static readonly string LoginConnStr =
            $"Data Source={Server};Initial Catalog=LoginDB;Integrated Security=True;Encrypt=False";
    }
}
