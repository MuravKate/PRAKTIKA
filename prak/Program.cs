using System;
using System.Windows.Forms;

namespace prak
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            while (true)
            {
                if (DbHelper.TestConnection(out string error))
                {
                    break; 
                }
                else
                {
                    var result = MessageBox.Show(
                        "Не удалось подключиться к базе данных!\n\nОшибка: " + error +
                        "\n\nХотите настроить подключение?",
                        "Ошибка подключения", MessageBoxButtons.YesNo, MessageBoxIcon.Error);

                    if (result == DialogResult.Yes)
                    {
                        Application.Run(new SettingsForm());
                    }
                    else
                    {
                        return;
                    }
                }
            }

            Application.Run(new magazin());
        }
    }
}