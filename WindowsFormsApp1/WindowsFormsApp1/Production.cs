using System;
using System.Data;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Production : Form
    {
        private readonly string _role;
        private SqlDataAdapter adapter;
        private int Production_ID = 0;

        public Production(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Production_Load(object sender, EventArgs e)
        {
            bool canWrite = _role == "Admin";
            button1.Visible = canWrite;
            button3.Visible = canWrite;
            button4.Visible = canWrite;
            DisplayData();
        }

        private bool IsValidDays(string input, out int days) =>
            int.TryParse(input, out days) && days > 0;

        // Insert
        private void button1_Click(object sender, EventArgs e)
        {
            int productionId, clientId, days;
            if (!int.TryParse(textBox1.Text, out productionId))
            { MessageBox.Show("Production ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!int.TryParse(textBox4.Text, out clientId))
            { MessageBox.Show("Client ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!IsValidDays(textBox3.Text, out days))
            { MessageBox.Show("Production Days must be a positive whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox1.Text))
            { MessageBox.Show("Please select a Production Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    SqlCommand chk = new SqlCommand("SELECT COUNT(*) FROM Client WHERE Client_ID=@ID", con);
                    chk.Parameters.AddWithValue("@ID", clientId);
                    if ((int)chk.ExecuteScalar() == 0)
                    { MessageBox.Show($"Client ID {clientId} does not exist. Add the client first.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                    SqlCommand cmd = new SqlCommand(
                        "INSERT INTO Production(Production_ID,Production_type,Production_days,Client_ID) " +
                        "VALUES(@Production_ID,@Production_type,@Production_days,@Client_ID)", con);
                    cmd.Parameters.AddWithValue("@Production_ID",   productionId);
                    cmd.Parameters.AddWithValue("@Production_type", comboBox1.Text);
                    cmd.Parameters.AddWithValue("@Production_days", days);
                    cmd.Parameters.AddWithValue("@Client_ID",       clientId);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Production added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error inserting production:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Display
        private void DisplayData(string filter = "")
        {
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    string sql =
                        "SELECT p.Production_ID, p.Production_type, p.Production_days, " +
                        "p.Client_ID, c.Client_name, " +
                        "(SELECT COUNT(*) FROM Production_Location pl WHERE pl.Production_ID=p.Production_ID) AS Locations, " +
                        "(SELECT COUNT(*) FROM Production_Staff ps WHERE ps.Production_ID=p.Production_ID) AS Staff_Types " +
                        "FROM Production p " +
                        "LEFT JOIN Client c ON p.Client_ID=c.Client_ID ";

                    if (!string.IsNullOrWhiteSpace(filter))
                        sql += "WHERE p.Production_type LIKE @filter OR c.Client_name LIKE @filter " +
                               "OR CAST(p.Production_ID AS VARCHAR) LIKE @filter ";

                    sql += "ORDER BY p.Production_ID";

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
            textBox1.Text = ""; comboBox1.Text = ""; textBox3.Text = ""; textBox4.Text = "";
            Production_ID = 0;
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
            Production_ID  = Convert.ToInt32(row.Cells[0].Value);
            textBox1.Text  = row.Cells[0].Value.ToString();
            comboBox1.Text = row.Cells[1].Value.ToString();
            textBox3.Text  = row.Cells[2].Value.ToString();
            textBox4.Text  = row.Cells[3].Value.ToString();
        }

        // Back
        private void button2_Click(object sender, EventArgs e)
        { new Home(_role).Show(); this.Hide(); }

        // Update
        private void button3_Click(object sender, EventArgs e)
        {
            int productionId, clientId, days;
            if (!int.TryParse(textBox1.Text, out productionId))
            { MessageBox.Show("Production ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!int.TryParse(textBox4.Text, out clientId))
            { MessageBox.Show("Client ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!IsValidDays(textBox3.Text, out days))
            { MessageBox.Show("Production Days must be a positive whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox1.Text))
            { MessageBox.Show("Please select a Production Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE Production SET Production_type=@Production_type, " +
                        "Production_days=@Production_days, Client_ID=@Client_ID " +
                        "WHERE Production_ID=@Production_ID", con);
                    cmd.Parameters.AddWithValue("@Production_ID",   productionId);
                    cmd.Parameters.AddWithValue("@Production_type", comboBox1.Text);
                    cmd.Parameters.AddWithValue("@Production_days", days);
                    cmd.Parameters.AddWithValue("@Client_ID",       clientId);
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Production updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error updating production:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Delete
        private void button4_Click(object sender, EventArgs e)
        {
            int typedId;
            if (Production_ID == 0 && int.TryParse(textBox1.Text, out typedId))
                Production_ID = typedId;

            if (Production_ID == 0)
            { MessageBox.Show("Please enter a Production ID or click a row to select one.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (MessageBox.Show($"Are you sure you want to delete Production ID {Production_ID}?\nThis will also remove its location and staff assignments.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        try
                        {
                            new SqlCommand("DELETE FROM Production_Location_Property WHERE Production_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Production_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Production_Location WHERE Production_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Production_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Production_Staff WHERE Production_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Production_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Production WHERE Production_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Production_ID) } }.ExecuteNonQuery();
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Production deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error deleting production:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { }
    }
}
