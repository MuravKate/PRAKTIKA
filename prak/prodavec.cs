using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace prak
{
    public partial class prodavec : BaseForm
    {
        public prodavec()
        {
            InitializeComponent();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            prosmotr_tovarov pt = new prosmotr_tovarov();
            pt.Show();
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            klients kl = new klients();
            kl.Show();
            this.Close();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            nov_zakaz nz = new nov_zakaz();
            nz.Show();
            this.Close();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            var yz = new ychet_zakazov("prodavec");
            yz.Show();
            this.Close();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            magazin m = new magazin();
            m.Show();
            this.Close();
        }
    
    }
}
