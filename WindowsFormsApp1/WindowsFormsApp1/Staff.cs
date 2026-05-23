using System;
using System.Data;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Staff : Form
    {
        private readonly string _role;
        private SqlDataAdapter adapter;
        private int Staff_ID = 0;

        public Staff(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Staff_Load(object sender, EventArgs e)
        {
            bool canWrite = _role == "Admin";
            button1.Visible = canWrite;
            button3.Visible = canWrite;
            button4.Visible = canWrite;
            label5.Text = "Production ID (optional):";
            DisplayData();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { }

        // Insert
        private void button1_Click(object sender, EventArgs e)
        {
            int staffId;
            if (!int.TryParse(textBox1.Text, out staffId))
            { MessageBox.Show("Staff ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox1.Text))
            { MessageBox.Show("Please select a Staff Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox2.Text))
            { MessageBox.Show("Please select a Fee.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int productionId;
            bool hasProduction = int.TryParse(textBox2.Text, out productionId);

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
                                "INSERT INTO Staff(StaffType_ID,StaffType_name,StaffType_Fee) " +
                                "VALUES(@StaffType_ID,@StaffType_name,@StaffType_Fee)", con, tx);
                            cmd.Parameters.AddWithValue("@StaffType_ID",   staffId);
                            cmd.Parameters.AddWithValue("@StaffType_name", comboBox1.Text);
                            cmd.Parameters.AddWithValue("@StaffType_Fee",  comboBox2.Text);
                            cmd.ExecuteNonQuery();

                            if (hasProduction)
                            {
                                SqlCommand chk = new SqlCommand(
                                    "SELECT COUNT(*) FROM Production WHERE Production_ID=@ID", con, tx);
                                chk.Parameters.AddWithValue("@ID", productionId);
                                if ((int)chk.ExecuteScalar() == 0)
                                    throw new Exception($"Production ID {productionId} does not exist.");

                                SqlCommand jct = new SqlCommand(
                                    "INSERT INTO Production_Staff(Production_ID,StaffType_ID,Quantity) " +
                                    "VALUES(@PID,@SID,1)", con, tx);
                                jct.Parameters.AddWithValue("@PID", productionId);
                                jct.Parameters.AddWithValue("@SID", staffId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Staff type added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error inserting staff:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Display data
        // SELECT order: 0=StaffType_ID, 1=StaffType_name, 2=StaffType_Fee, 3=Productions_Assigned
        private void DisplayData(string filter = "")
        {
            try
            {
                using (SqlConnection con = new SqlConnection(DatabaseConfig.ConnStr))
                {
                    con.Open();
                    string sql =
                        "SELECT s.StaffType_ID, s.StaffType_name, s.StaffType_Fee, " +
                        "ISNULL(STUFF((SELECT ', ' + CAST(ps.Quantity AS VARCHAR) + 'x ' + " +
                        "p.Production_type + ' (ID:' + CAST(ps.Production_ID AS VARCHAR) + ')' " +
                        "FROM Production_Staff ps " +
                        "JOIN Production p ON ps.Production_ID=p.Production_ID " +
                        "WHERE ps.StaffType_ID=s.StaffType_ID " +
                        "FOR XML PATH(''),TYPE).value('.','NVARCHAR(MAX)'),1,2,''), 'Unassigned') AS Productions_Assigned " +
                        "FROM Staff s ";

                    if (!string.IsNullOrWhiteSpace(filter))
                        sql += "WHERE s.StaffType_name LIKE @filter " +
                               "OR CAST(s.StaffType_ID AS VARCHAR) LIKE @filter ";

                    sql += "ORDER BY s.StaffType_ID";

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

        private void textBox3_TextChanged(object sender, EventArgs e) => DisplayData(textBox3.Text);

        // Clear 
        private void ClearData()
        {
            textBox1.Text = ""; comboBox1.Text = ""; comboBox2.Text = ""; textBox2.Text = "";
            Staff_ID = 0;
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
            // 0=StaffType_ID, 1=StaffType_name, 2=StaffType_Fee, 3=Productions_Assigned
            Staff_ID       = Convert.ToInt32(row.Cells[0].Value);
            textBox1.Text  = row.Cells[0].Value.ToString();
            comboBox1.Text = row.Cells[1].Value.ToString();
            comboBox2.Text = row.Cells[2].Value.ToString();
            textBox2.Text  = "";
        }

        // Back 
        private void button2_Click(object sender, EventArgs e)
        { new Home(_role).Show(); this.Hide(); }

        // Update 
        private void button3_Click(object sender, EventArgs e)
        {
            int staffId;
            if (!int.TryParse(textBox1.Text, out staffId))
            { MessageBox.Show("Staff ID must be a whole number.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(comboBox1.Text) || string.IsNullOrWhiteSpace(comboBox2.Text))
            { MessageBox.Show("Please select Staff Type and Fee.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            int productionId;
            bool hasProduction = int.TryParse(textBox2.Text, out productionId);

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
                                "UPDATE Staff SET StaffType_name=@StaffType_name, " +
                                "StaffType_Fee=@StaffType_Fee WHERE StaffType_ID=@StaffType_ID", con, tx);
                            cmd.Parameters.AddWithValue("@StaffType_ID",   staffId);
                            cmd.Parameters.AddWithValue("@StaffType_name", comboBox1.Text);
                            cmd.Parameters.AddWithValue("@StaffType_Fee",  comboBox2.Text);
                            cmd.ExecuteNonQuery();

                            if (hasProduction)
                            {
                                SqlCommand jct = new SqlCommand(
                                    "IF NOT EXISTS(SELECT 1 FROM Production_Staff WHERE Production_ID=@PID AND StaffType_ID=@SID) " +
                                    "INSERT INTO Production_Staff(Production_ID,StaffType_ID,Quantity) VALUES(@PID,@SID,1)", con, tx);
                                jct.Parameters.AddWithValue("@PID", productionId);
                                jct.Parameters.AddWithValue("@SID", staffId);
                                jct.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Staff type updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error updating staff:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // Delete
        private void button4_Click(object sender, EventArgs e)
        {
            int typedId;
            if (Staff_ID == 0 && int.TryParse(textBox1.Text, out typedId))
                Staff_ID = typedId;

            if (Staff_ID == 0)
            { MessageBox.Show("Please enter a Staff ID or click a row to select one.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (MessageBox.Show($"Are you sure you want to delete Staff Type ID {Staff_ID}?\nThis will also remove all its production assignments.",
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
                            new SqlCommand("DELETE FROM Production_Staff WHERE StaffType_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Staff_ID) } }.ExecuteNonQuery();
                            new SqlCommand("DELETE FROM Staff WHERE StaffType_ID=@ID", con, tx)
                                { Parameters = { new SqlParameter("@ID", Staff_ID) } }.ExecuteNonQuery();
                            tx.Commit();
                        }
                        catch { tx.Rollback(); throw; }
                    }
                }
                MessageBox.Show("Staff type deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DisplayData(); ClearData();
            }
            catch (Exception ex)
            { MessageBox.Show("Error deleting staff:\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
