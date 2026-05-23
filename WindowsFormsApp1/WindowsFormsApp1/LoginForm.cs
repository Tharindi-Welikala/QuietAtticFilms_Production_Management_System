using System;
using System.Data;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void textBox1_TextChanged(object sender, EventArgs e) { }

        // Login
        private void button1_Click(object sender, EventArgs e)
        {
            string username = textBox1.Text.Trim();
            string password = textBox2.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter both username and password.", "Login",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.LoginConnStr))
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT Role FROM Users WHERE Username=@Username AND Password=@Password", con);
                    cmd.Parameters.AddWithValue("@Username", username);
                    cmd.Parameters.AddWithValue("@Password", password);

                    string role = cmd.ExecuteScalar() as string;

                    if (role != null)
                    {
                        new Home(role).Show();
                        this.Hide();
                    }
                    else
                    {
                        MessageBox.Show("Incorrect username or password.", "Login Failed",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                        textBox2.Clear();
                        textBox2.Focus();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not connect to the login database.\n\n" +
                                "Ensure LoginDB exists and contains a Users table.\n\n" +
                                "Error: " + ex.Message,
                                "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Back to splash screen
        private void button2_Click(object sender, EventArgs e)
        { new QuietAttic().Show(); this.Hide(); }

    }
}
