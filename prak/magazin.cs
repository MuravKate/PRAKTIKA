using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class magazin : Form
    {
        private readonly string ConnectionString = DbHelper.GetConnectionString();
        private readonly string ConnectionString2 = DbHelper.GetServerOnlyString();
        private int failedAttempts = 0;
        private Timer blockTimer = new Timer();
        private int blockSecondsLeft = 0;
        private readonly string[] captchaAnswers = { "A7K2", "AB12", "A7B2" };
        private string currentCaptchaAnswer = "";
        private bool captchaRequired = false;
        private Random rnd = new Random();

        public magazin()
        {
            InitializeComponent();

            textBox1.MaxLength = 32;
            textBox1.KeyPress += (s, ev) =>
            {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok) ev.Handled = true;
            };

            textBox2.MaxLength = 64;
            textBox2.UseSystemPasswordChar = true;
            textBox2.KeyPress += (s, ev) =>
            {
                if (ev.KeyChar == (char)Keys.Space) ev.Handled = true;
            };

            textBox3.MaxLength = 6;
            textBox3.KeyPress += (s, ev) =>
            {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!ok) ev.Handled = true;
            };

            blockTimer.Interval = 1000;
            blockTimer.Tick += BlockTimer_Tick;

            label3.Visible = false;
            pictureBox2.Visible = false;
            textBox3.Visible = false;
        }

        private void GenerateCaptcha()
        {
            int index = rnd.Next(0, captchaAnswers.Length);
            int num = index + 1;
            string path = Path.Combine(Application.StartupPath, "Captcha", $"captcha{num}.png");

            if (File.Exists(path))
            {
                if (pictureBox2.Image != null) { pictureBox2.Image.Dispose(); pictureBox2.Image = null; }
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read))
                    pictureBox2.Image = Image.FromStream(stream);
            }
            else
            {
                Msg.Error($"Файл капчи не найден: {path}");
            }

            currentCaptchaAnswer = captchaAnswers[index];
            captchaRequired = true;
            label3.Visible = pictureBox2.Visible = textBox3.Visible = true;
            textBox3.Clear();
            textBox3.Focus();
        }

        private void ResetCaptcha()
        {
            captchaRequired = false;
            currentCaptchaAnswer = "";
            pictureBox2.Visible = textBox3.Visible = false;
            textBox3.Clear();
            if (pictureBox2.Image != null) { pictureBox2.Image.Dispose(); pictureBox2.Image = null; }
        }

        private bool CheckDatabaseReady()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM Role", conn))
                    {
                        int roleCount = Convert.ToInt32(cmd.ExecuteScalar());
                        if (roleCount >= 3) return true;
                    }
                }
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1045)
                {
                    Msg.Error("Ошибка доступа к MySQL!\n\n" +
                              "В коде формы magazin.cs указан неверный пароль от базы данных.\n" +
                              "Откройте код и проверьте константы ConnectionString и ServerOnlyConnectionString.\n\n" +
                              "Детали ошибки:\n" + ex.Message);
                    return false;
                }

                if (ex.Number != 1049 && ex.Number != 1146)
                {
                    Msg.Error($"Ошибка подключения к MySQL (Код {ex.Number}):\n" + ex.Message);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка подключения:\n" + ex.Message);
                return false;
            }

            if (!Msg.Confirm(
                "База данных не найдена или повреждена.\n\n" +
                "⚡ Восстановить из встроенного скрипта?\n\n" +
                "Существующие данные НЕ удаляются — будут созданы\n" +
                "только отсутствующие таблицы и базовые записи."))
                return false;

            if (!TryEmergencyRestore(out var log))
            {
                Msg.Error("Не удалось восстановить БД:\n\n" + log);
                return false;
            }

            Msg.Success(
                "✓ БД успешно восстановлена.\n\n" +
                "Вход:\n" +
                "• admin / 1234\n" +
                "• tovaroved / 1234\n" +
                "• prodavec / 1234");

            return true;
        }

        private bool TryEmergencyRestore(out string log)
        {
            log = "";
            try
            {
                string script = LoadEmergencyScript();
                if (string.IsNullOrWhiteSpace(script))
                {
                    log = "Встроенный скрипт пуст.";
                    return false;
                }

                using (var conn = new MySqlConnection(ConnectionString2))
                {
                    conn.Open();

                    using (var cmd = new MySqlCommand("CREATE DATABASE IF NOT EXISTS `drawing_shop_db` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    conn.ChangeDatabase("drawing_shop_db");

                    var lines = script.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                    var cleanScript = new StringBuilder();
                    foreach (var line in lines)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith("CREATE DATABASE", StringComparison.OrdinalIgnoreCase)) continue;
                        if (trimmed.StartsWith("USE ", StringComparison.OrdinalIgnoreCase)) continue;
                        cleanScript.AppendLine(line);
                    }

                    var ms = new MySqlScript(conn, cleanScript.ToString());
                    ms.Execute();
                }

                log = "Скрипт выполнен успешно.";
                return true;
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1045) log = "Ошибка доступа (Access Denied). Проверьте пароль от MySQL.";
                else if (ex.Number == 1049) log = "Не удалось создать базу данных. Убедитесь, что у пользователя root есть права на это.";
                else log = $"Ошибка MySQL ({ex.Number}): {ex.Message}";
                return false;
            }
            catch (Exception ex)
            {
                log = "Общая ошибка: " + ex.Message;
                return false;
            }
        }
        private void button2_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Выход", MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private static string LoadEmergencyScript()
        {
            var asm = Assembly.GetExecutingAssembly();
            string resourceName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(resourceName))
                throw new Exception(
                    "Встроенный SQL-скрипт не найден.\n" +
                    "Проверьте, что Script_emergency.sql добавлен как Embedded Resource.\n\n" +
                    "Найденные ресурсы:\n" +
                    string.Join("\n", asm.GetManifestResourceNames()));

            using (var stream = asm.GetManifestResourceStream(resourceName))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!CheckDatabaseReady()) return;

            string login = textBox1.Text.Trim();
            string password = textBox2.Text;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                Msg.Warning("Заполните логин и пароль!");
                return;
            }

            if (login.Length < 4 || login.Length > 32)
            {
                Msg.Warning("Логин должен содержать от 4 до 32 символов!");
                textBox1.Focus();
                return;
            }

            if (password.Length < 4 || password.Length > 64)
            {
                Msg.Warning("Пароль должен содержать от 4 до 64 символов!");
                textBox2.Focus();
                return;
            }

            if (captchaRequired)
            {
                string captchaInput = textBox3.Text.Trim();
                if (string.IsNullOrEmpty(captchaInput))
                {
                    Msg.Warning("Введите капчу!");
                    return;
                }
                if (captchaInput != currentCaptchaAnswer)
                {
                    failedAttempts++;
                    Msg.Warning($"Неверная капча. Попытка {failedAttempts}. " +
                                (failedAttempts >= 2 ? "Блокировка на 15 сек." : ""));
                    if (failedAttempts >= 2) StartBlock();
                    else GenerateCaptcha();
                    return;
                }
            }

            var user = TryAuthenticate(login, password);
            if (user != null)
            {
                failedAttempts = 0;
                ResetCaptcha();

                CurrentUser.Id = user.Value.Id;
                CurrentUser.FullName = user.Value.FullName;
                CurrentUser.Role = user.Value.Role;

                Msg.Success($"Добро пожаловать, {user.Value.FullName} ({user.Value.Role})!");

                string role = (user.Value.Role ?? "").Trim();
                if (string.Equals(role, "Администратор", StringComparison.OrdinalIgnoreCase))
                { new administrator().Show(); this.Hide(); }
                else if (string.Equals(role, "Товаровед", StringComparison.OrdinalIgnoreCase))
                { new tovaroved().Show(); this.Hide(); }
                else if (string.Equals(role, "Продавец", StringComparison.OrdinalIgnoreCase))
                { new prodavec().Show(); this.Hide(); }
                else
                {
                    Msg.Error($"Неизвестная роль: «{role}»\n" +
                              "Проверьте таблицу Role: permissions должно быть " +
                              "«Администратор», «Товаровед» или «Продавец».");
                }
            }
            else
            {
                failedAttempts++;

                string message = failedAttempts == 1
                    ? "Неверный логин или пароль. Попытка 1. Теперь потребуется ввести капчу."
                    : $"Неверный логин или пароль. Попытка {failedAttempts}. Блокировка на 15 секунд.";

                Msg.Warning(message);
                textBox1.Clear();
                textBox2.Clear();
                textBox1.Focus();

                GenerateCaptcha();
                if (failedAttempts >= 2) StartBlock();
            }
        }

        private (int Id, string FullName, string Role)? TryAuthenticate(string login, string password)
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(@"
                        SELECT u.id, u.full_name, r.permissions
                        FROM `User` u
                        JOIN Role r ON r.id = u.role_id
                        WHERE u.login = @l AND u.password = @p", conn))
                    {
                        cmd.Parameters.AddWithValue("@l", login);
                        cmd.Parameters.AddWithValue("@p", password);

                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                                return (Convert.ToInt32(rd["id"]),
                                        rd["full_name"].ToString(),
                                        rd["permissions"].ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка подключения к БД:\n" + ex.Message);
            }
            return null;
        }

        private void StartBlock()
        {
            blockSecondsLeft = 15;
            Msg.Warning("Система заблокирована на 15 секунд.");

            textBox1.Enabled = textBox2.Enabled = textBox3.Enabled = button1.Enabled = false;
            blockTimer.Start();
        }

        private void BlockTimer_Tick(object sender, EventArgs e)
        {
            blockSecondsLeft--;
            if (blockSecondsLeft <= 0)
            {
                blockTimer.Stop();
                textBox1.Enabled = textBox2.Enabled = textBox3.Enabled = button1.Enabled = true;
                textBox1.Clear(); textBox2.Clear(); textBox3.Clear();
                Msg.Success("Блокировка снята. Попробуйте снова.");
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            SettingsForm sf = new SettingsForm();
            sf.Show();
        }
    }
}