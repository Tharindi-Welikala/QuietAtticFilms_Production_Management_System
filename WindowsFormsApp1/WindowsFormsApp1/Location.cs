using System;
using System.Data;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Location : Form
    {
        private readonly string _role;
        private SqlDataAdapter adapter;
        private int Location_ID = 0;

        public Location(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Location_Load(object sender, EventArgs e)
        {
            bool canWrite = _role == "Admin";
            button1.Visible = canWrite;
            button3.Visible = canWrite;
            button4.Visible = canWrite;
            DisplayData();
        }

        // Insert
        private void button1_Click(object sender, EventArgs e)
        {
            int locationId;
            if (!int.TryParse(textBox1.Text, out locationId))
            { MessageBox.Show("Location ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            { MessageBox.Show("Location Name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(textBox3.Text))
            { MessageBox.Show("Location Address is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int productionId;
            bool hasProduction = int.TryParse(textBox4.Text, out productionId);

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        try
                        {
                            SqlCommand cmd = new SqlCommand(
                                "INSERT INTO Location(Location_ID,Location_name,Location_address) " +
                                "VALUES(@Location_ID,@Location_name,@Location_address)", con, tx);
                            cmd.Parameters.AddWithValue("@Location_ID",      locationId);
                            cmd.Parameters.AddWithValue("@Location_name",    textBox2.Text.Trim());
                            cmd.Parameters.AddWithValue("@Location_address", textBox3.Text.Trim());
                            cmd.ExecuteNonQuery();

                            if (hasProduction)
                            {
                                SqlCommand chk = new SqlCommand("SELECT COUNT(*) FROM Production WHERE Production_ID=@ID", con, tx);
                                chk.Parameters.AddWithValue("@ID", productionId);
                                if ((int)chk.ExecuteScalar() == 0)
                                    throw new Exception($"Production ID {productionId} does not exist.");

                                SqlCommand jct = new SqlCommand(
                                    "INSERT INTO Production_Location(Production_ID,Location_ID) VALUES(@PID,@LID)", con, tx);
                                jct.Parameters.AddWithValue("@PID", productionId);
                                jct.Parameters.AddWithValue("@LID", locationId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Location added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error inserting location:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
                        "SELECT l.Location_ID, l.Location_name, l.Location_address, " +
                        "ISNULL(STUFF((SELECT ', ' + CAST(pl.Production_ID AS VARCHAR) + " +
                        "' (' + p.Production_type + ')' " +
                        "FROM Production_Location pl " +
                        "JOIN Production p ON pl.Production_ID=p.Production_ID " +
                        "WHERE pl.Location_ID=l.Location_ID " +
                        "FOR XML PATH(''), TYPE).value('.','NVARCHAR(MAX)'),1,2,''), 'None') AS Productions, " +
                        "(SELECT COUNT(*) FROM Production_Location_Property plp " +
                        " WHERE plp.Location_ID=l.Location_ID) AS Properties_Assigned " +
                        "FROM Location l ";

                    if (!string.IsNullOrWhiteSpace(filter))
                        sql += "WHERE l.Location_name LIKE @filter OR l.Location_address LIKE @filter " +
                               "OR CAST(l.Location_ID AS VARCHAR) LIKE @filter ";

                    sql += "ORDER BY l.Location_ID";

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
            Location_ID = 0;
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
            Location_ID   = Convert.ToInt32(row.Cells[0].Value);
            textBox1.Text = row.Cells[0].Value.ToString();
            textBox2.Text = row.Cells[1].Value.ToString();
            textBox3.Text = row.Cells[2].Value.ToString();
            textBox4.Text = "";
        }

        // Back
        private void button2_Click(object sender, EventArgs e)
        { new Home(_role).Show(); this.Hide(); }

        // Update
        private void button3_Click(object sender, EventArgs e)
        {
            int locationId;
            if (!int.TryParse(textBox1.Text, out locationId))
            { MessageBox.Show("Location ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(textBox2.Text) || string.IsNullOrWhiteSpace(textBox3.Text))
            { MessageBox.Show("Location Name and Address are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int productionId;
            bool hasProduction = int.TryParse(textBox4.Text, out productionId);

            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        try
                        {
                            SqlCommand cmd = new SqlCommand(
                                "UPDATE Location SET Location_name=@Location_name, " +
                                "Location_address=@Location_address WHERE Location_ID=@Location_ID", con, tx);
                            cmd.Parameters.AddWithValue("@Location_ID",      locationId);
                            cmd.Parameters.AddWithValue("@Location_name",    textBox2.Text.Trim());
                            cmd.Parameters.AddWithValue("@Location_address", textBox3.Text.Trim());
                            cmd.ExecuteNonQuery();

                            if (hasProduction)
                            {
                                SqlCommand jct = new SqlCommand(
                                    "IF NOT EXISTS(SELECT 1 FROM Production_Location " +
                                    "WHERE Production_ID=@PID AND Location_ID=@LID) " +
                                    "INSERT INTO Production_Location(Production_ID,Location_ID) VALUES(@PID,@LID)", con, tx);
                                jct.Parameters.AddWithValue("@PID", productionId);
                                jct.Parameters.AddWithValue("@LID", locationId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Location updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error updating location:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Delete
        private void button4_Click(object sender, EventArgs e)
        {
            int typedId;
            if (Location_ID == 0 && int.TryParse(textBox1.Text, out typedId))
                Location_ID = typedId;

            if (Location_ID == 0)
            { MessageBox.Show("Please enter a Location ID or click a row to select one.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (MessageBox.Show($"Are you sure you want to delete Location ID {Location_ID}?\nThis will also remove all its production and property assignments.",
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
                            new SqlCommand("DELETE FROM Production_Location_Property WHERE Location_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Location_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Production_Location WHERE Location_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Location_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Location WHERE Location_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Location_ID) } }.ExecuteNonQuery();
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Location deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error deleting location:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
