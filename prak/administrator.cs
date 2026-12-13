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
    public partial class administrator : BaseForm
    {
        public administrator()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            polzovateli pl = new polzovateli();
            pl.Show();
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            kategory kg = new kategory();
            kg.Show();
            this.Close();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            specvozmcs sv = new specvozmcs();
            sv.Show();
            this.Close();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            magazin m = new magazin();
            m.Show();
            this.Close();
        }
    }
    
}
