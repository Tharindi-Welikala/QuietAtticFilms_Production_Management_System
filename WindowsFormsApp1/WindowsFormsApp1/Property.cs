using System;
using System.Data;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Property : Form
    {
        private readonly string _role;
        private SqlDataAdapter adapter;
        private int Property_ID = 0;

        public Property(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Property_Load(object sender, EventArgs e)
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
            int propertyId;
            if (!int.TryParse(textBox1.Text, out propertyId))
            { MessageBox.Show("Property ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            { MessageBox.Show("Property Name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox1.Text))
            { MessageBox.Show("Please select a Property Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int locationId, productionId;
            bool hasLocation   = int.TryParse(textBox3.Text, out locationId);
            bool hasProduction = int.TryParse(textBox4.Text, out productionId);

            if ((hasLocation && !hasProduction) || (!hasLocation && hasProduction))
            { MessageBox.Show("Please enter both Location ID and Production ID to assign this property, or leave both blank.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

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
                                "INSERT INTO Property(Property_ID,Property_name,Property_type) " +
                                "VALUES(@Property_ID,@Property_name,@Property_type)", con, tx);
                            cmd.Parameters.AddWithValue("@Property_ID",   propertyId);
                            cmd.Parameters.AddWithValue("@Property_name", textBox2.Text.Trim());
                            cmd.Parameters.AddWithValue("@Property_type", comboBox1.Text);
                            cmd.ExecuteNonQuery();

                            if (hasLocation && hasProduction)
                            {
                                SqlCommand ensureLink = new SqlCommand(
                                    "IF NOT EXISTS(SELECT 1 FROM Production_Location WHERE Production_ID=@PID AND Location_ID=@LID) " +
                                    "INSERT INTO Production_Location(Production_ID,Location_ID) VALUES(@PID,@LID)", con, tx);
                                ensureLink.Parameters.AddWithValue("@PID", productionId);
                                ensureLink.Parameters.AddWithValue("@LID", locationId);
                                ensureLink.ExecuteNonQuery();

                                SqlCommand jct = new SqlCommand(
                                    "INSERT INTO Production_Location_Property(Production_ID,Location_ID,Property_ID) " +
                                    "VALUES(@PID,@LID,@PropID)", con, tx);
                                jct.Parameters.AddWithValue("@PID",    productionId);
                                jct.Parameters.AddWithValue("@LID",    locationId);
                                jct.Parameters.AddWithValue("@PropID", propertyId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Property added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error inserting property:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Display
        // SELECT order: 0=Property_ID, 1=Property_name, 2=Property_type, 3=Assignment
        private void DisplayData(string filter = "")
        {
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    string sql =
                        "SELECT pr.Property_ID, pr.Property_name, pr.Property_type, " +
                        "ISNULL(STUFF((SELECT ', ' + l.Location_name + " +
                        "' for ' + p.Production_type " +
                        "FROM Production_Location_Property plp " +
                        "JOIN Location l ON plp.Location_ID=l.Location_ID " +
                        "JOIN Production p ON plp.Production_ID=p.Production_ID " +
                        "WHERE plp.Property_ID=pr.Property_ID " +
                        "FOR XML PATH(''),TYPE).value('.','NVARCHAR(MAX)'),1,2,''), 'Unassigned') AS Assignment " +
                        "FROM Property pr ";

                    if (!string.IsNullOrWhiteSpace(filter))
                        sql += "WHERE pr.Property_name LIKE @filter OR pr.Property_type LIKE @filter " +
                               "OR CAST(pr.Property_ID AS VARCHAR) LIKE @filter ";

                    sql += "ORDER BY pr.Property_ID";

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
            textBox1.Text = ""; textBox2.Text = ""; comboBox1.Text = "";
            textBox3.Text = ""; textBox4.Text = "";
            Property_ID = 0;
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
            // 0=Property_ID, 1=Property_name, 2=Property_type, 3=Assignment
            Property_ID    = Convert.ToInt32(row.Cells[0].Value);
            textBox1.Text  = row.Cells[0].Value.ToString();
            textBox2.Text  = row.Cells[1].Value.ToString();
            comboBox1.Text = row.Cells[2].Value.ToString();
            textBox3.Text  = "";
            textBox4.Text  = "";
        }

        // Back 
        private void button2_Click(object sender, EventArgs e)
        { new Home(_role).Show(); this.Hide(); }

        // Update 
        private void button3_Click(object sender, EventArgs e)
        {
            int propertyId;
            if (!int.TryParse(textBox1.Text, out propertyId))
            { MessageBox.Show("Property ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(textBox2.Text) || string.IsNullOrWhiteSpace(comboBox1.Text))
            { MessageBox.Show("Property Name and Type are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int locationId, productionId;
            bool hasLocation   = int.TryParse(textBox3.Text, out locationId);
            bool hasProduction = int.TryParse(textBox4.Text, out productionId);

            if ((hasLocation && !hasProduction) || (!hasLocation && hasProduction))
            { MessageBox.Show("Please enter both Location ID and Production ID to assign, or leave both blank.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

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
                                "UPDATE Property SET Property_name=@Property_name, " +
                                "Property_type=@Property_type WHERE Property_ID=@Property_ID", con, tx);
                            cmd.Parameters.AddWithValue("@Property_ID",   propertyId);
                            cmd.Parameters.AddWithValue("@Property_name", textBox2.Text.Trim());
                            cmd.Parameters.AddWithValue("@Property_type", comboBox1.Text);
                            cmd.ExecuteNonQuery();

                            if (hasLocation && hasProduction)
                            {
                                SqlCommand ensureLink = new SqlCommand(
                                    "IF NOT EXISTS(SELECT 1 FROM Production_Location WHERE Production_ID=@PID AND Location_ID=@LID) " +
                                    "INSERT INTO Production_Location(Production_ID,Location_ID) VALUES(@PID,@LID)", con, tx);
                                ensureLink.Parameters.AddWithValue("@PID", productionId);
                                ensureLink.Parameters.AddWithValue("@LID", locationId);
                                ensureLink.ExecuteNonQuery();

                                SqlCommand jct = new SqlCommand(
                                    "IF NOT EXISTS(SELECT 1 FROM Production_Location_Property " +
                                    "WHERE Production_ID=@PID AND Location_ID=@LID AND Property_ID=@PropID) " +
                                    "INSERT INTO Production_Location_Property(Production_ID,Location_ID,Property_ID) " +
                                    "VALUES(@PID,@LID,@PropID)", con, tx);
                                jct.Parameters.AddWithValue("@PID",    productionId);
                                jct.Parameters.AddWithValue("@LID",    locationId);
                                jct.Parameters.AddWithValue("@PropID", propertyId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Property updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error updating property:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Delete 
        private void button4_Click(object sender, EventArgs e)
        {
            int typedId;
            if (Property_ID == 0 && int.TryParse(textBox1.Text, out typedId))
                Property_ID = typedId;

            if (Property_ID == 0)
            { MessageBox.Show("Please enter a Property ID or click a row to select one.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (MessageBox.Show($"Are you sure you want to delete Property ID {Property_ID}?\nThis will also remove all its location/production assignments.",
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
                            new SqlCommand("DELETE FROM Production_Location_Property WHERE Property_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Property_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Property WHERE Property_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Property_ID) } }.ExecuteNonQuery();
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Property deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error deleting property:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

    }
}
