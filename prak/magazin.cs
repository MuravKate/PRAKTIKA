using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D; // Для рисования капчи
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class magazin : BaseForm
    {
        private int failedAttempts = 0;
        private Timer blockTimer = new Timer();
        private int blockSecondsLeft = 0;

        // Переменные для капчи
        private string currentCaptchaAnswer = "";
        private bool captchaRequired = false;
        private Random rnd = new Random();

        public magazin()
        {
            InitializeComponent();

            textBox2.UseSystemPasswordChar = true;
            textBox2.KeyPress += (s, ev) => { if (ev.KeyChar == (char)Keys.Space) ev.Handled = true; };

            blockTimer.Interval = 1000;
            blockTimer.Tick += BlockTimer_Tick;

            // Скрываем капчу до первой ошибки
            pictureBox2.Visible = false;
            textBox3.Visible = false;
            label3.Visible = false;

            // Клик по картинке = смена капчи
            pictureBox2.Click += (s, ev) => GenerateCaptcha();
            pictureBox2.Cursor = Cursors.Hand; // Курсор-рука, чтобы было понятно, что можно кликнуть

            this.Load += Magazin_Load;
        }

        private void Magazin_Load(object sender, EventArgs e)
        {
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                DataTable dt = new DataTable();
                dt.Columns.Add("login", typeof(string));
                dt.Columns.Add("display", typeof(string));
                dt.Rows.Add("admin", "Системный администратор (admin)");

                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("SELECT login, full_name FROM `User` ORDER BY full_name", conn);
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                            dt.Rows.Add(rd["login"].ToString(), $"{rd["full_name"]} ({rd["login"]})");
                    }
                }
                cbUsers.DataSource = dt;
                cbUsers.DisplayMember = "display";
                cbUsers.ValueMember = "login";
                cbUsers.SelectedIndex = 0;
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки пользователей:\n" + ex.Message); }
        }

        // =========================================================
        // ЗАДАНИЕ 03: Динамическая генерация капчи
        // =========================================================
        private void GenerateCaptcha()
        {
            // 1. Генерируем 4 случайных символа (только латиница и цифры)
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // Без похожих (O, 0, I, 1)
            char[] captchaChars = new char[4];
            currentCaptchaAnswer = "";

            for (int i = 0; i < 4; i++)
            {
                captchaChars[i] = chars[rnd.Next(chars.Length)];
                currentCaptchaAnswer += captchaChars[i];
            }

            // 2. Рисуем картинку
            Bitmap bmp = new Bitmap(180, 50);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.LightGray); // Фон

                // Шум (линии)
                for (int i = 0; i < 10; i++)
                {
                    Pen pen = new Pen(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)), 1);
                    g.DrawLine(pen, rnd.Next(180), rnd.Next(50), rnd.Next(180), rnd.Next(50));
                }

                // Рисуем символы с наклоном
                for (int i = 0; i < 4; i++)
                {
                    string fontName = new[] { "Arial", "Times New Roman", "Verdana" }[rnd.Next(3)];
                    Font font = new Font(fontName, 22, FontStyle.Bold | FontStyle.Italic);

                    // Наклоняем каждый символ
                    g.TranslateTransform(30 + (i * 30), 25);
                    g.RotateTransform(rnd.Next(-15, 15));

                    // Рисуем символ
                    g.DrawString(captchaChars[i].ToString(), font, Brushes.Black, -10, -15);

                    // Возвращаем трансформацию назад
                    g.ResetTransform();
                }

                // Шум (точки поверх)
                for (int i = 0; i < 100; i++)
                {
                    bmp.SetPixel(rnd.Next(180), rnd.Next(50), Color.DarkGray);
                }

                // Перечеркивание (линия поверх текста)
                g.DrawLine(new Pen(Color.Red, 2), 10, 25, 170, 25);
            }

            // 3. Выводим на форму
            pictureBox2.Image = bmp;
            captchaRequired = true;
            pictureBox2.Visible = textBox3.Visible = label3.Visible = true;

            textBox3.Clear();
            textBox3.Focus();
        }

        private void ResetCaptcha()
        {
            captchaRequired = false;
            currentCaptchaAnswer = "";
            pictureBox2.Visible = textBox3.Visible = label3.Visible = false;
            textBox3.Clear();
            if (pictureBox2.Image != null) { pictureBox2.Image.Dispose(); pictureBox2.Image = null; }
        }

        // =========================================================
        // Обработка кнопки "Войти"
        // =========================================================
        private void button1_Click(object sender, EventArgs e)
        {
            if (!CheckDatabaseReady()) return;

            string login = cbUsers.SelectedValue?.ToString();
            string password = textBox2.Text;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                Msg.Warning("Выберите пользователя и введите пароль!");
                return;
            }

            // Проверка капчи (если требуется)
            if (captchaRequired)
            {
                string captchaInput = textBox3.Text.Trim();
                if (string.IsNullOrEmpty(captchaInput))
                {
                    Msg.Warning("Введите капчу!");
                    return;
                }
                if (captchaInput.ToUpper() != currentCaptchaAnswer) // Игнорируем регистр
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
                // Успешный вход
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
            }
            else
            {
                // Ошибка входа
                failedAttempts++;

                string message = "Вы ввели неверный логин или пароль. Пожалуйста, проверьте ещё раз введенные данные.";
                if (failedAttempts > 1)
                    message += $"\nПопытка {failedAttempts}. Блокировка на 10 секунд.";

                Msg.Warning(message);
                textBox2.Clear();
                textBox2.Focus();

                // При первой ошибке показываем капчу
                GenerateCaptcha();

                // При второй ошибке блокируем
                if (failedAttempts >= 2) StartBlock();
            }
        }

        private (int Id, string FullName, string Role)? TryAuthenticate(string login, string password)
        {
            if (login == "admin" && password == "admin")
                return (0, "Системный администратор", "Администратор");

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
                        cmd.Parameters.AddWithValue("@p", hashedPassword);
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                                return (Convert.ToInt32(rd["id"]), rd["full_name"].ToString(), rd["permissions"].ToString());
                        }
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка БД:\n" + ex.Message); }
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

        private void button3_Click_1(object sender, EventArgs e)
        {
            SettingsForm sf = new SettingsForm();
            sf.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        // Заглушки для методов из 1 задания (БД), чтобы код компилировался
        private bool CheckDatabaseReady() { return true; }
        private bool TryEmergencyRestore(out string log) { log = ""; return true; }
    }
}