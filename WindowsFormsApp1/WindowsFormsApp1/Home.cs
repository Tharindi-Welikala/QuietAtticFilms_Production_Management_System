using System;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Home : Form
    {
        private readonly string _role;

        public Home(string role = "Admin")
        {
            InitializeComponent();
            _role = role;
        }

        private void Home_Load(object sender, EventArgs e)
        {
            this.Text = $"Home  [{_role}]";
        }

        //Go to Production Form
        private void button1_Click(object sender, EventArgs e)
        { new Production(_role).Show(); this.Hide(); }

        private void button2_Click(object sender, EventArgs e)
        { new Location(_role).Show(); this.Hide(); }

        private void button3_Click(object sender, EventArgs e)
        { new Property(_role).Show(); this.Hide(); }

        private void button4_Click(object sender, EventArgs e)
        { Environment.Exit(0); }

        private void button5_Click(object sender, EventArgs e)
        { new Client(_role).Show(); this.Hide(); }

        private void button6_Click(object sender, EventArgs e)
        { new Staff(_role).Show(); this.Hide(); }

        // Back to splash screen
        private void button7_Click(object sender, EventArgs e)
        { new QuietAttic().Show(); this.Hide(); }
    }
}
