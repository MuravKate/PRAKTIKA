using System;
using System.Data;
using System.IO; // Для работы с файлами
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MySql.Data.MySqlClient; // Нужен для теста подключения

namespace prak
{
    // =========================================================
    // ЗАДАНИЕ 01: Настройки подключения (через текстовый файл)
    // =========================================================
    public static class DbHelper
    {
        private static string ConfigPath = Path.Combine(Application.StartupPath, "db_config.txt");

        public static string GetConnectionString()
        {
            string server = "localhost", user = "root", pwd = "root";

            // Если файл есть, читаем из него
            if (File.Exists(ConfigPath))
            {
                var lines = File.ReadAllLines(ConfigPath);
                if (lines.Length >= 3)
                {
                    server = lines[0];
                    user = lines[1];
                    pwd = lines[2];
                }
            }
            return $"Server={server};Port=3306;Database=drawing_shop_db;Uid={user};Pwd={pwd};CharSet=utf8mb4;";
        }

        public static string GetServerOnlyString()
        {
            string server = "localhost", user = "root", pwd = "root";
            if (File.Exists(ConfigPath))
            {
                var lines = File.ReadAllLines(ConfigPath);
                if (lines.Length >= 3)
                {
                    server = lines[0];
                    user = lines[1];
                    pwd = lines[2];
                }
            }
            return $"Server={server};Port=3306;Uid={user};Pwd={pwd};CharSet=utf8mb4;";
        }

        public static void SaveSettings(string server, string user, string pwd)
        {
            File.WriteAllLines(ConfigPath, new[] { server, user, pwd });
        }

        // Проверка подключения при старте
        public static bool TestConnection(out string error)
        {
            try
            {
                using (var conn = new MySqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    error = "";
                    return true;
                }
            }
            catch (MySqlException ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    // =========================================================
    // ЗАДАНИЕ 02: Хеширование паролей (SHA256)
    // =========================================================
    public static class HashHelper
    {
        public static string GetHash(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return BitConverter.ToString(bytes).Replace("-", "").ToLower();
            }
        }
    }

    // =========================================================
    // ЗАДАНИЕ 04: Блокировка при неактивности (30 сек)
    // =========================================================
    public static class AppSettings
    {
        private static string configPath = Path.Combine(Application.StartupPath, "timeout.txt");

        public static int GetIdleTimeout()
        {
            if (File.Exists(configPath))
            {
                if (int.TryParse(File.ReadAllText(configPath), out int result) && result > 0)
                    return result;
            }
            return 30; // По умолчанию 30 секунд (по ТЗ)
        }

        public static void SaveIdleTimeout(int seconds)
        {
            File.WriteAllText(configPath, seconds.ToString());
        }
    }

    public class BaseForm : Form
    {
        private Timer idleTimer;
        private int idleLimit = 30000; // 30 секунд

        public BaseForm()
        {
            idleTimer = new Timer();
            idleTimer.Interval = idleLimit;
            idleTimer.Tick += IdleTimer_Tick;
            idleTimer.Start();

            this.MouseMove += (s, e) => ResetTimer();
            this.KeyPress += (s, e) => ResetTimer();
        }

        private void ResetTimer()
        {
            idleTimer.Stop();
            idleTimer.Start();
        }

        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            idleTimer.Stop();
            Msg.Warning("Система заблокирована из-за неактивности более 30 секунд.");
            new magazin().Show();
            this.Hide();
        }
    }

    public static class Msg
    {
        public static void Success(string text, string title = "Успех") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Error(string text, string title = "Ошибка") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static void Warning(string text, string title = "Внимание") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Confirm(string text, string title = "Подтверждение") =>
            MessageBox.Show(text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    public static class CurrentUser
    {
        public static int Id { get; set; } = 0;
        public static string FullName { get; set; } = "";
        public static string Role { get; set; } = "";
    }

    public static class InputValidator
    {
        public static bool NotEmpty(string s, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                Msg.Warning($"Поле «{fieldName}» не заполнено.");
                return false;
            }
            return true;
        }

        public static bool LengthBetween(string s, int min, int max, string fieldName)
        {
            s = s ?? "";
            if (s.Length < min || s.Length > max)
            {
                Msg.Warning($"Длина «{fieldName}» должна быть от {min} до {max} символов.");
                return false;
            }
            return true;
        }

        public static bool IsPhone(string s)
        {
            var digits = Regex.Replace(s ?? "", @"\D", "");
            if (digits.Length < 10 || digits.Length > 15)
            {
                Msg.Warning("Телефон должен содержать 10–15 цифр.");
                return false;
            }
            return true;
        }

        public static bool IsPositiveInt(string s, out int value, string fieldName)
        {
            if (!int.TryParse(s, out value) || value < 0)
            {
                Msg.Warning($"«{fieldName}» должно быть целым неотрицательным числом.");
                return false;
            }
            return true;
        }

        public static bool IsPositiveDecimal(string s, out decimal value, string fieldName)
        {
            if (!decimal.TryParse(s, out value) || value <= 0)
            {
                Msg.Warning($"«{fieldName}» должно быть положительным числом.");
                return false;
            }
            return true;
        }

        public static bool LoginValid(string s)
        {
            if (!Regex.IsMatch(s ?? "", @"^[a-zA-Z0-9_]{3,50}$"))
            {
                Msg.Warning("Логин: 3–50 символов, только латиница, цифры и «_».");
                return false;
            }
            return true;
        }

        public static bool PasswordValid(string s)
        {
            if ((s ?? "").Length < 4)
            {
                Msg.Warning("Пароль должен быть не короче 4 символов.");
                return false;
            }
            return true;
        }
    }

    public static class GridHelper
    {
        public static void Setup(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
        }

        public static void Bind(DataGridView grid, DataTable table, params string[] extraHidden)
        {
            Setup(grid);
            grid.DataSource = table;
            grid.ClearSelection();

            foreach (DataGridViewColumn col in grid.Columns)
            {
                string n = col.Name.Trim().ToLower();

                bool isId = n == "id" || n == "код" || n == "code";
                if (!isId && extraHidden != null)
                    isId = extraHidden.Any(x => string.Equals(x, col.Name, StringComparison.OrdinalIgnoreCase));

                if (isId)
                {
                    col.Visible = false;
                    col.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
            }
        }

        public static void DisableSort(DataGridView grid, string columnName)
        {
            if (grid.Columns.Contains(columnName))
                grid.Columns[columnName].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }
}