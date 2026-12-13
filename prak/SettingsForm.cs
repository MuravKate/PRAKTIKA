using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace prak
{
    public partial class SettingsForm : BaseForm
    {
        public SettingsForm()
        {
            InitializeComponent();
            numTimeout.Value = AppSettings.GetIdleTimeout();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) || string.IsNullOrWhiteSpace(textBox2.Text))
            {
                Msg.Warning("Заполните хост и логин!");
                return;
            }

            // Сохраняем БД
            DbHelper.SaveSettings(textBox1.Text.Trim(), textBox2.Text.Trim(), textBox3.Text);

            // Сохраняем таймаут
            AppSettings.SaveIdleTimeout((int)numTimeout.Value);

            Msg.Success("Настройки сохранены. Программа будет перезапущена.");
            Application.Restart();
        }
    }
}
