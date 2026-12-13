using System;
using System.Data; // Для DataTable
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
        private int failedAttempts = 0;
        private Timer blockTimer = new Timer();
        private int blockSecondsLeft = 0;

        // Задание 03: 5 вариантов капчи
        private readonly string[] captchaAnswers = { "A7K2", "AB12", "A7B2", "X9Z1", "M4N8" };
        private string currentCaptchaAnswer = "";
        private bool captchaRequired = false;
        private Random rnd = new Random();

        public magazin()
        {
            InitializeComponent();

            // Скрываем старое поле логина, если оно осталось в дизайнере
            textBox2.UseSystemPasswordChar = true; // Скрытие пароля
            textBox2.KeyPress += (s, ev) => { if (ev.KeyChar == (char)Keys.Space) ev.Handled = true; };

            blockTimer.Interval = 1000;
            blockTimer.Tick += BlockTimer_Tick;

            label3.Visible = false;
            pictureBox2.Visible = false;
            textBox3.Visible = false;

            this.Load += Magazin_Load;
        }

        private void Magazin_Load(object sender, EventArgs e)
        {
            LoadUsers();
        }

        // Загрузка пользователей в ComboBox
        private void LoadUsers()
        {
            try
            {
                DataTable dt = new DataTable();
                dt.Columns.Add("login", typeof(string));
                dt.Columns.Add("display", typeof(string));

                // 1. Добавляем админа по умолчанию (Задание 02: admin/admin)
                dt.Rows.Add("admin", "Системный администратор (admin)");

                // 2. Загружаем остальных из БД
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("SELECT login, full_name FROM `User` ORDER BY full_name", conn);
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string login = rd["login"].ToString();
                            string name = rd["full_name"].ToString();
                            dt.Rows.Add(login, $"{name} ({login})");
                        }
                    }
                }

                cbUsers.DataSource = dt;
                cbUsers.DisplayMember = "display"; // Показываем ФИО
                cbUsers.ValueMember = "login";     // Внутри храним логин для БД
                cbUsers.DropDownStyle = ComboBoxStyle.DropDownList;
                cbUsers.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка загрузки пользователей:\n" + ex.Message);
            }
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

        // Проверка БД перед входом (Задание 01)
        private bool CheckDatabaseReady()
        {
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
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
                    Msg.Error("Ошибка доступа к MySQL!\nПроверьте настройки подключения.");
                    return false;
                }
                if (ex.Number != 1049 && ex.Number != 1146)
                {
                    Msg.Error($"Ошибка подключения (Код {ex.Number}):\n" + ex.Message);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка подключения:\n" + ex.Message);
                return false;
            }

            if (!Msg.Confirm("База данных не найдена или повреждена.\n⚡ Восстановить из встроенного скрипта?"))
                return false;

            if (!TryEmergencyRestore(out var log))
            {
                Msg.Error("Не удалось восстановить БД:\n\n" + log);
                return false;
            }

            Msg.Success("✓ БД успешно восстановлена.\nВход: admin / 1234");
            return true;
        }

        // Экстренное восстановление (Задание 01)
        private bool TryEmergencyRestore(out string log)
        {
            log = "";
            try
            {
                string script = LoadEmergencyScript();
                if (string.IsNullOrWhiteSpace(script)) { log = "Скрипт пуст."; return false; }

                using (var conn = new MySqlConnection(DbHelper.GetServerOnlyString()))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("CREATE DATABASE IF NOT EXISTS `drawing_shop_db` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", conn))
                        cmd.ExecuteNonQuery();

                    conn.ChangeDatabase("drawing_shop_db");
                    var ms = new MySqlScript(conn, script);
                    ms.Execute();
                }
                log = "Успешно.";
                return true;
            }
            catch (Exception ex) { log = ex.Message; return false; }
        }

        private static string LoadEmergencyScript()
        {
            var asm = Assembly.GetExecutingAssembly();
            string resourceName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(resourceName)) throw new Exception("SQL-скрипт не найден (Embedded Resource).");

            using (var stream = asm.GetManifestResourceStream(resourceName))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!CheckDatabaseReady()) return;

            // Берем логин из скрытого ValueMember ComboBox
            string login = cbUsers.SelectedValue?.ToString();
            string password = textBox2.Text;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                Msg.Warning("Выберите пользователя и введите пароль!");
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
                                (failedAttempts >= 2 ? "Блокировка на 10 сек." : ""));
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
                    Msg.Error($"Неизвестная роль: «{role}»");
                }
            }
            else
            {
                failedAttempts++;

                // Текст ошибки из ТЗ (Задание 02)
                string message = "Вы ввели неверный логин или пароль. Пожалуйста, проверьте ещё раз введенные данные.";

                if (failedAttempts > 1)
                    message += $"\nПопытка {failedAttempts}. Блокировка на 10 секунд.";

                Msg.Warning(message);
                textBox2.Clear();
                textBox2.Focus();

                GenerateCaptcha();
                if (failedAttempts >= 2) StartBlock();
            }
        }

        private (int Id, string FullName, string Role)? TryAuthenticate(string login, string password)
        {
            // 1. Проверка "админа по умолчанию" (которого нет в БД)
            if (login == "admin" && password == "admin")
            {
                return (0, "Системный администратор", "Администратор");
            }

            // 2. Проверка через БД (Задание 02: SHA256)
            try
            {
                string hashedPassword = HashHelper.GetHash(password);
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(@"
                        SELECT u.id, u.full_name, r.permissions
                        FROM `User` u
                        JOIN Role r ON r.id = u.role_id
                        WHERE u.login = @l AND u.password = @p", conn))
                    {
                        cmd.Parameters.AddWithValue("@l", login);
                        cmd.Parameters.AddWithValue("@p", hashedPassword); // Сравниваем хеши

                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                                return (Convert.ToInt32(rd["id"]), rd["full_name"].ToString(), rd["permissions"].ToString());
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
            blockSecondsLeft = 10; // Задание 03: блокировка на 10 секунд
            Msg.Warning("Система заблокирована на 10 секунд.");

            cbUsers.Enabled = textBox2.Enabled = textBox3.Enabled = button1.Enabled = false;
            blockTimer.Start();
        }

        private void BlockTimer_Tick(object sender, EventArgs e)
        {
            blockSecondsLeft--;
            if (blockSecondsLeft <= 0)
            {
                blockTimer.Stop();
                cbUsers.Enabled = textBox2.Enabled = textBox3.Enabled = button1.Enabled = true;
                textBox2.Clear(); textBox3.Clear();
                Msg.Success("Блокировка снята. Попробуйте снова.");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Выход", MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
            {
                Application.Exit();
            }
        }


        private void button3_Click(object sender, EventArgs e)
        {
            SettingsForm sf = new SettingsForm();
            sf.Show();
        }
    }
}