using System;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Client : Form
    {
        private readonly string _role;
        private SqlDataAdapter adapter;
        private int Client_ID = 0;

        public Client(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Client_Load(object sender, EventArgs e)
        {
            bool canWrite = _role == "Admin";
            button1.Visible = canWrite;
            button3.Visible = canWrite;
            button5.Visible = canWrite;
            DisplayData();
        }

        private void label2_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }

        // Validation 
        private bool IsValidEmail(string email) =>
            Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);

        private bool IsValidPhone(string phone) =>
            Regex.IsMatch(phone.Trim(), @"^\+?[0-9]{7,15}$");

        private bool ValidateInputs(out int clientId)
        {
            clientId = 0;
            if (!int.TryParse(textBox1.Text, out clientId))
            { MessageBox.Show("Client ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            { MessageBox.Show("Client Name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            if (!IsValidEmail(textBox3.Text))
            { MessageBox.Show("Please enter a valid email address (e.g. name@example.com).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            if (!IsValidPhone(textBox4.Text))
            { MessageBox.Show("Contact number must be 7-15 digits (optionally starting with +).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            return true;
        }

        // Insert
        private void button1_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!ValidateInputs(out clientId)) return;
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand(
                        "INSERT INTO Client(Client_ID,Client_name,Contact_no,Client_email) " +
                        "VALUES(@Client_ID,@Client_name,@Contact_no,@Client_email)", con))
                    {
                        cmd.Parameters.AddWithValue("@Client_ID",    clientId);
                        cmd.Parameters.AddWithValue("@Client_name",  textBox2.Text.Trim());
                        cmd.Parameters.AddWithValue("@Contact_no",   textBox4.Text.Trim());
                        cmd.Parameters.AddWithValue("@Client_email", textBox3.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Client added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error inserting client:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Display with JOIN
        // SELECT order: 0=Client_ID, 1=Client_name, 2=Contact_no, 3=Client_email, 4=Total_Productions
        private void DisplayData(string filter = "")
        {
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    string sql =
                        "SELECT c.Client_ID, c.Client_name, c.Contact_no, c.Client_email, " +
                        "COUNT(p.Production_ID) AS Total_Productions " +
                        "FROM Client c " +
                        "LEFT JOIN Production p ON c.Client_ID = p.Client_ID ";

                    if (!string.IsNullOrWhiteSpace(filter))
                        sql += "WHERE c.Client_name LIKE @filter OR c.Client_email LIKE @filter " +
                               "OR CAST(c.Client_ID AS VARCHAR) LIKE @filter ";

                    sql += "GROUP BY c.Client_ID, c.Client_name, c.Contact_no, c.Client_email " +
                           "ORDER BY c.Client_name";

                    adapter = new SqlDataAdapter(sql, con);
                    if (!string.IsNullOrWhiteSpace(filter))
                        adapter.SelectCommand.Parameters.AddWithValue("@filter", "%" + filter + "%");

                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            { MessageBox.Show("Error loading data:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void textBox5_TextChanged(object sender, EventArgs e) => DisplayData(textBox5.Text);

        // Clear
        private void ClearData()
        {
            textBox1.Text = ""; textBox2.Text = ""; textBox3.Text = ""; textBox4.Text = "";
            Client_ID = 0;
        }

        // Populate from row click
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dataGridView1.Rows.Count)
                PopulateFromRow(e.RowIndex);
        }

        private void dataGridView1_RowHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dataGridView1.Rows.Count)
                PopulateFromRow(e.RowIndex);
        }

        private void PopulateFromRow(int rowIndex)
        {
            var row = dataGridView1.Rows[rowIndex];
            if (row.Cells[0].Value == null) return;
            // 0=Client_ID, 1=Client_name, 2=Contact_no, 3=Client_email
            Client_ID     = Convert.ToInt32(row.Cells[0].Value);
            textBox1.Text = row.Cells[0].Value.ToString();
            textBox2.Text = row.Cells[1].Value.ToString();
            textBox3.Text = row.Cells[3].Value.ToString();  // email
            textBox4.Text = row.Cells[2].Value.ToString();  // contact
        }

        // Back
        private void button2_Click(object sender, EventArgs e)
        { new Home(_role).Show(); this.Hide(); }

        // Update
        private void button3_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!ValidateInputs(out clientId)) return;
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE Client SET Client_name=@Client_name, Client_email=@Client_email, " +
                        "Contact_no=@Contact_no WHERE Client_ID=@Client_ID", con);
                    cmd.Parameters.AddWithValue("@Client_ID",    clientId);
                    cmd.Parameters.AddWithValue("@Client_name",  textBox2.Text.Trim());
                    cmd.Parameters.AddWithValue("@Client_email", textBox3.Text.Trim());
                    cmd.Parameters.AddWithValue("@Contact_no",   textBox4.Text.Trim());
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Client updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error updating client:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Delete
        // Works from typed ID (textBox1) OR from row click — both set Client_ID
        private void button5_Click(object sender, EventArgs e)
        {
            // Allow delete by typed ID even if row wasn't clicked
            int typedId;
            if (Client_ID == 0 && int.TryParse(textBox1.Text, out typedId))
                Client_ID = typedId;

            if (Client_ID == 0)
            { MessageBox.Show("Please enter a Client ID or click a row to select one.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (MessageBox.Show($"Are you sure you want to delete Client ID {Client_ID}?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    SqlCommand chk = new SqlCommand("SELECT COUNT(*) FROM Production WHERE Client_ID=@ID", con);
                    chk.Parameters.AddWithValue("@ID", Client_ID);
                    int count = (int)chk.ExecuteScalar();
                    if (count > 0)
                    { MessageBox.Show($"Cannot delete — {count} production(s) are linked to this client.\nDelete or reassign them first.", "Delete Blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                    SqlCommand cmd = new SqlCommand("DELETE FROM Client WHERE Client_ID=@ID", con);
                    cmd.Parameters.AddWithValue("@ID", Client_ID);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Client deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error deleting client:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
