using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class polzovateli : Form
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";
        private bool suppressSelection;
        private bool initializing = true;

        private static readonly Regex RegexName = new Regex(@"^[А-Яа-яЁё\s\-]+$", RegexOptions.Compiled);
        private static readonly Regex RegexLogin = new Regex(@"^[a-zA-Z][a-zA-Z0-9_]*$", RegexOptions.Compiled);

        public polzovateli()
        {
            InitializeComponent();
            Load += polzovateli_Load;
        }

        private static string CapitalizeFio(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";

            var words = input.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length == 0) continue;

                var parts = w.Split('-');
                for (int j = 0; j < parts.Length; j++)
                {
                    if (parts[j].Length == 0) continue;
                    parts[j] = char.ToUpper(parts[j][0]) + parts[j].Substring(1).ToLower();
                }
                words[i] = string.Join("-", parts);
            }
            return string.Join(" ", words);
        }

        private void polzovateli_Load(object sender, EventArgs e)
        {
            initializing = true;

            GridHelper.Setup(dataGridView1);
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;

            button1.Click += button1_Click;
            button2.Click += button2_Click;
            button3.Click += button3_Click;
            button5.Click += (s, ev) => { ClearFields(); LoadData(); }; 

            SetupFioFilter();

            textBox3.MaxLength = 100;
            textBox3.KeyPress += (s, ev) =>
            {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                bool ok =
                    (c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') ||
                    c == '_';
                if (!ok) ev.Handled = true;
            };

            textBox4.UseSystemPasswordChar = true;
            textBox4.KeyPress += (s, ev) => { if (ev.KeyChar == (char)Keys.Space) ev.Handled = true; };

            chkShowPass.CheckedChanged += (s, ev) =>
                textBox4.UseSystemPasswordChar = !chkShowPass.Checked;

            txtSearch.TextChanged += (s, ev) => { if (!initializing) LoadData(); };
            cbFilterRole.SelectedIndexChanged += (s, ev) => { if (!initializing) LoadData(); };

            cbSort.Items.AddRange(new object[]
            {
                "По умолчанию", "ФИО А-Я", "ФИО Я-А", "Логин А-Я", "Роль"
            });
            cbSort.SelectedIndex = 0;
            cbSort.SelectedIndexChanged += (s, ev) => { if (!initializing) LoadData(); };

            LoadRoles();

            initializing = false;
            LoadData();
        }

        private void SetupFioFilter()
        {
            textBox1.MaxLength = 150;
            textBox1.KeyPress += (s, ev) =>
            {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                if (!((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё' || c == ' ' || c == '-'))
                {
                    ev.Handled = true;
                    return;
                }
                bool needUpper = textBox1.SelectionStart == 0
                                 || (textBox1.SelectionStart > 0
                                     && (textBox1.Text[textBox1.SelectionStart - 1] == ' '
                                         || textBox1.Text[textBox1.SelectionStart - 1] == '-'));
                if (needUpper && c >= 'а' && c <= 'я')
                    ev.KeyChar = char.ToUpper(c);
                else if (needUpper && c == 'ё')
                    ev.KeyChar = 'Ё';
            };
        }

        private static string ShortName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "";
            var parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0];
            if (parts.Length == 2) return $"{parts[0]} {parts[1][0]}.";
            return $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
        }

        private void LoadRoles()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();

                    using (var a1 = new MySqlDataAdapter(
                        "SELECT id, permissions FROM Role ORDER BY id", conn))
                    {
                        var t1 = new DataTable();
                        a1.Fill(t1);
                        comboBox1.DisplayMember = "permissions";
                        comboBox1.ValueMember = "id";
                        comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
                        comboBox1.DataSource = t1;
                        comboBox1.SelectedIndex = -1; 
                    }

                    using (var a2 = new MySqlDataAdapter(
                        "SELECT id, permissions FROM Role ORDER BY id", conn))
                    {
                        var t2 = new DataTable();
                        a2.Fill(t2);
                        var row = t2.NewRow();
                        row["id"] = 0;
                        row["permissions"] = "— Все роли —";
                        t2.Rows.InsertAt(row, 0);
                        cbFilterRole.DisplayMember = "permissions";
                        cbFilterRole.ValueMember = "id";
                        cbFilterRole.DataSource = t2;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки ролей:\n" + ex); }
        }

        private void LoadData()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();

                    string where = "WHERE 1=1";
                    var ps = new List<MySqlParameter>();

                    if (!string.IsNullOrWhiteSpace(txtSearch?.Text))
                    {
                        where += " AND (u.full_name LIKE @q OR u.login LIKE @q)";
                        ps.Add(new MySqlParameter("@q", "%" + txtSearch.Text.Trim() + "%"));
                    }

                    int roleFilter = 0;
                    var sv = cbFilterRole?.SelectedValue;
                    if (sv != null && sv != DBNull.Value)
                        int.TryParse(sv.ToString(), out roleFilter);

                    if (roleFilter > 0)
                    {
                        where += " AND u.role_id = @role";
                        ps.Add(new MySqlParameter("@role", roleFilter));
                    }

                    string orderBy = "u.id";
                    switch (cbSort?.SelectedIndex ?? 0)
                    {
                        case 1: orderBy = "u.full_name ASC"; break;
                        case 2: orderBy = "u.full_name DESC"; break;
                        case 3: orderBy = "u.login ASC"; break;
                        case 4: orderBy = "r.permissions ASC"; break;
                    }

                    string sql = $@"
                        SELECT u.id          AS 'ID',
                               u.full_name   AS 'Полное ФИО',
                               u.full_name   AS 'ФИО',
                               u.login       AS 'Логин',
                               r.permissions AS 'Роль'
                        FROM `User` u
                        JOIN Role r ON r.id = u.role_id
                        {where}
                        ORDER BY {orderBy}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps)
                            adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);

                        var table = new DataTable();
                        adapter.Fill(table);

                        foreach (DataRow row in table.Rows)
                            row["ФИО"] = ShortName(row["Полное ФИО"].ToString());

                        suppressSelection = true;
                        GridHelper.Bind(dataGridView1, table, "Полное ФИО");
                        dataGridView1.ClearSelection();
                        dataGridView1.CurrentCell = null;
                        dataGridView1.AutoResizeColumns();
                        foreach (DataGridViewColumn col in dataGridView1.Columns)
                            col.SortMode = DataGridViewColumnSortMode.NotSortable;
                        suppressSelection = false;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки пользователей:\n" + ex); }
        }

        private void ClearFields()
        {
            textBox1.Clear();
            textBox3.Clear();
            textBox4.Clear();
            comboBox1.SelectedIndex = -1;
            if (chkShowPass != null) chkShowPass.Checked = false;
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (suppressSelection) return;
            if (dataGridView1.CurrentRow == null) return;
            if (!dataGridView1.Columns.Contains("Полное ФИО")) return;

            textBox1.Text = dataGridView1.CurrentRow.Cells["Полное ФИО"].Value?.ToString() ?? "";
            textBox3.Text = dataGridView1.CurrentRow.Cells["Логин"].Value?.ToString() ?? "";
            textBox4.Clear();
            comboBox1.Text = dataGridView1.CurrentRow.Cells["Роль"].Value?.ToString() ?? "";
        }

        private void button3_Click(object sender, EventArgs e) 
        {
            if (!InputValidator.NotEmpty(textBox1.Text, "ФИО")) return;
            if (!InputValidator.LengthBetween(textBox1.Text.Trim(), 2, 150, "ФИО")) return;
            if (!RegexName.IsMatch(textBox1.Text.Trim()))
            { Msg.Warning("ФИО: только русские буквы, пробел и дефис."); return; }
            if (!InputValidator.NotEmpty(textBox3.Text, "Логин")) return;
            if (!InputValidator.LoginValid(textBox3.Text.Trim())) return;
            if (!InputValidator.NotEmpty(textBox4.Text, "Пароль")) return;
            if (!InputValidator.PasswordValid(textBox4.Text)) return;
            if (comboBox1.SelectedIndex < 0 || comboBox1.SelectedValue == null)
            { Msg.Warning("Выберите роль."); return; }

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(@"
                        INSERT INTO `User` (full_name, login, password, role_id)
                        VALUES (@n, @l, @p, @r)", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", CapitalizeFio(textBox1.Text.Trim()));
                        cmd.Parameters.AddWithValue("@l", textBox3.Text.Trim());
                        cmd.Parameters.AddWithValue("@p", textBox4.Text.Trim());
                        cmd.Parameters.AddWithValue("@r", Convert.ToInt32(comboBox1.SelectedValue));
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Пользователь добавлен.");
                ClearFields();
                LoadData();
            }
            catch (MySqlException mex) when (mex.Number == 1062)
            { Msg.Error($"Логин «{textBox3.Text.Trim()}» уже занят."); }
            catch (Exception ex) { Msg.Error("Ошибка добавления:\n" + ex); }
        }

        private void button1_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.CurrentRow == null)
            { Msg.Warning("Выберите пользователя в таблице."); return; }

            if (!InputValidator.NotEmpty(textBox1.Text, "ФИО")) return;
            if (!InputValidator.LengthBetween(textBox1.Text.Trim(), 2, 150, "ФИО")) return;
            if (!RegexName.IsMatch(textBox1.Text.Trim()))
            { Msg.Warning("ФИО: только русские буквы, пробел и дефис."); return; }
            if (!InputValidator.NotEmpty(textBox3.Text, "Логин")) return;
            if (!InputValidator.LoginValid(textBox3.Text.Trim())) return;
            if (comboBox1.SelectedIndex < 0 || comboBox1.SelectedValue == null)
            { Msg.Warning("Выберите роль."); return; }

            int id = Convert.ToInt32(dataGridView1.CurrentRow.Cells["ID"].Value);

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string password = textBox4.Text;
                    string sql = string.IsNullOrWhiteSpace(password)
                        ? "UPDATE `User` SET full_name=@n, login=@l, role_id=@r WHERE id=@id"
                        : "UPDATE `User` SET full_name=@n, login=@l, password=@p, role_id=@r WHERE id=@id";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@n", CapitalizeFio(textBox1.Text.Trim()));
                        cmd.Parameters.AddWithValue("@l", textBox3.Text.Trim());
                        cmd.Parameters.AddWithValue("@r", Convert.ToInt32(comboBox1.SelectedValue));
                        if (!string.IsNullOrWhiteSpace(password))
                            cmd.Parameters.AddWithValue("@p", password.Trim());
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Пользователь обновлён.");
                ClearFields();
                LoadData();
            }
            catch (MySqlException mex) when (mex.Number == 1062)
            { Msg.Error($"Логин «{textBox3.Text.Trim()}» уже занят."); }
            catch (Exception ex) { Msg.Error("Ошибка обновления:\n" + ex); }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
            { Msg.Warning("Выберите пользователя в таблице."); return; }

            int id = Convert.ToInt32(dataGridView1.CurrentRow.Cells["ID"].Value);
            string fio = dataGridView1.CurrentRow.Cells["Полное ФИО"].Value?.ToString() ?? "";

            if (id == CurrentUser.Id)
            { Msg.Warning("Нельзя удалить свою учётную запись."); return; }

          
            int ordersCount = 0;
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "SELECT COUNT(*) FROM `Order` WHERE user_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        ordersCount = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка проверки заказов пользователя:\n" + ex.Message);
                return;
            }

            if (ordersCount > 0)
            {
                Msg.Warning(
                    $"Пользователя «{fio}» нельзя удалить — у него есть заказы ({ordersCount} шт.).\n\n" +
                    "Сначала удалите или переназначьте его заказы другому продавцу.");
                return;
            }

            if (!Msg.Confirm($"Удалить пользователя «{fio}»?")) return;

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM `User` WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Пользователь удалён.");
                ClearFields();
                LoadData();
            }
            catch (MySqlException mex) when (mex.Number == 1451)
            {
                Msg.Error("Пользователя нельзя удалить — он используется в заказах.");
            }
            catch (Exception ex) { Msg.Error("Ошибка удаления:\n" + ex.Message); }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            new administrator().Show();
            this.Close();
        }
    }
}