using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class klients : Form
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";

        private bool suppressSelection;

        private static readonly Regex RegexFio = new Regex(@"^[А-Яа-яЁё\s\-]+$", RegexOptions.Compiled);

        public klients()
        {
            InitializeComponent();
            Load += klients_Load;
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

        private void klients_Load(object sender, EventArgs e)
        {
            GridHelper.Setup(dataGridView1);
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            dataGridView1.DataBindingComplete += DataGridView1_DataBindingComplete;

            button1.Click += button1_Click;
            button2.Click += button2_Click;
            button3.Click += button3_Click;

            SetupFioFilter();
            SetupMaskedPhone();

           
            txtSearch.TextChanged += (s, ev) => LoadData();

            cbSort.Items.AddRange(new object[]
            {
                "По умолчанию", "ФИО А-Я", "ФИО Я-А", "Телефон ↑"
            });
            cbSort.SelectedIndex = 0;
            cbSort.SelectedIndexChanged += (s, ev) => LoadData();

            LoadData();
        }

        private void DataGridView1_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (!IsHandleCreated || IsDisposed) return;

            BeginInvoke(new Action(() =>
            {
                if (dataGridView1 == null || dataGridView1.IsDisposed) return;

                if (dataGridView1.Rows.Count > 0)
                {
                    dataGridView1.ClearSelection();
                    dataGridView1.CurrentCell = null;
                }
            }));
        }

        private void ClearFields()
        {
            textBox1.Clear();
            mtbPhone.Clear();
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

        private bool ValidateFio()
        {
            string s = textBox1.Text?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(s))
            {
                Msg.Warning("Введите ФИО.");
                return false;
            }
            if (s.Length < 2)
            {
                Msg.Warning("ФИО: минимум 2 символа.");
                return false;
            }
            if (!RegexFio.IsMatch(s))
            {
                Msg.Warning("ФИО: только русские буквы, пробел и дефис.");
                return false;
            }

            string phoneDigits = Regex.Replace(mtbPhone.Text ?? "", @"\D", "");
            if (phoneDigits.Length < 11)
            {
                Msg.Warning("Введите номер телефона полностью (11 цифр).");
                mtbPhone.Focus();
                return false;
            }

            return true;
        }


        private void SetupMaskedPhone()
        {
            textBox2.Visible = false;

            mtbPhone.KeyPress += (s, ev) =>
            {
                if (!char.IsControl(ev.KeyChar) && !char.IsDigit(ev.KeyChar))
                    ev.Handled = true;
            };
        }

        private string ReadPhone()
        {
            var raw = Regex.Replace(mtbPhone.Text ?? "", @"\D", "");
            if (raw.Length <= 1) return null;
            return mtbPhone.Text.Trim();
        }

        private static string ShortName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "";
            var parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0];
            if (parts.Length == 2) return $"{parts[0]} {parts[1][0]}.";
            return $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
        }

        private static string MaskPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return "";
            var digits = Regex.Replace(phone, @"\D", "");
            if (digits.Length >= 11 && (digits[0] == '7' || digits[0] == '8'))
                digits = digits.Substring(1);
            if (digits.Length < 4)
                return "+7 (***) ***-**-**";
            string last4 = digits.Substring(digits.Length - 4);
            return $"+7 (***) ***-{last4.Substring(0, 2)}-{last4.Substring(2, 2)}";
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
                        where += " AND (full_name LIKE @q OR phone LIKE @q)";
                        ps.Add(new MySqlParameter("@q", "%" + txtSearch.Text.Trim() + "%"));
                    }

                    string orderBy = "id";
                    switch (cbSort?.SelectedIndex ?? 0)
                    {
                        case 1: orderBy = "full_name ASC"; break;
                        case 2: orderBy = "full_name DESC"; break;
                        case 3: orderBy = "phone ASC"; break;
                    }

                    string sql = $@"
                        SELECT id        AS 'ID',
                               full_name AS 'Полное ФИО',
                               phone     AS 'Полный телефон',
                               full_name AS 'ФИО',
                               phone     AS 'Телефон'
                        FROM Client
                        {where}
                        ORDER BY {orderBy}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps)
                            adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);

                        var table = new DataTable();
                        adapter.Fill(table);

                        foreach (DataRow row in table.Rows)
                        {
                            row["ФИО"] = ShortName(row["Полное ФИО"]?.ToString() ?? "");
                            row["Телефон"] = MaskPhone(row["Полный телефон"]?.ToString() ?? "");
                        }

                        suppressSelection = true;
                        GridHelper.Bind(dataGridView1, table, "Полное ФИО", "Полный телефон");
                        dataGridView1.ClearSelection();
                        dataGridView1.CurrentCell = null;
                        dataGridView1.AutoResizeColumns();
                        foreach (DataGridViewColumn col in dataGridView1.Columns)
                            col.SortMode = DataGridViewColumnSortMode.NotSortable;
                        suppressSelection = false;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки клиентов:\n" + ex); }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (suppressSelection) return;
            if (dataGridView1.SelectedRows.Count == 0) return;
            if (!dataGridView1.Columns.Contains("Полное ФИО")) return;

            textBox1.Text = dataGridView1.SelectedRows[0].Cells["Полное ФИО"].Value?.ToString() ?? "";

            var phone = dataGridView1.SelectedRows[0].Cells["Полный телефон"].Value?.ToString() ?? "";
            mtbPhone.Clear();
            if (!string.IsNullOrWhiteSpace(phone))
            {
                var digits = Regex.Replace(phone, @"\D", "");
                if (digits.Length >= 11 && (digits[0] == '7' || digits[0] == '8'))
                    digits = digits.Substring(1);
                if (digits.Length == 10)
                    mtbPhone.Text = "+7 (" + digits.Substring(0, 3) + ") " + digits.Substring(3, 3) + "-" + digits.Substring(6, 2) + "-" + digits.Substring(8, 2);
            }
        }

        private bool PhoneExists(string phone, int? excludeId)
        {
            string norm = Regex.Replace(phone ?? "", @"\D", "");
            if (norm.Length <= 1) return false;

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = excludeId.HasValue
                        ? "SELECT COUNT(*) FROM Client WHERE id<>@id AND REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(phone,'-',''),' ',''),'(',''),')',''),'+','') = @p"
                        : "SELECT COUNT(*) FROM Client WHERE REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(phone,'-',''),' ',''),'(',''),')',''),'+','') = @p";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        if (excludeId.HasValue)
                            cmd.Parameters.AddWithValue("@id", excludeId.Value);
                        cmd.Parameters.AddWithValue("@p", norm);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка проверки телефона:\n" + ex);
                return true;
            }
        }

        private void button3_Click(object sender, EventArgs e) 
        {
            if (!ValidateFio()) return;

            string phone = ReadPhone();

            if (phone != null && PhoneExists(phone, null))
            {
                Msg.Error($"Клиент с телефоном «{phone}» уже существует.");
                return;
            }

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO Client (full_name, phone) VALUES (@n, @p)", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", CapitalizeFio(textBox1.Text.Trim()));
                        cmd.Parameters.AddWithValue("@p", (object)phone ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Клиент добавлен.");

                ClearFields();
                LoadData();
                this.ActiveControl = null;
            }
            catch (Exception ex) { Msg.Error("Ошибка добавления клиента:\n" + ex); }
        }

        private void button1_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.SelectedRows.Count == 0)
            { Msg.Warning("Выберите клиента в таблице."); return; }

            if (!ValidateFio()) return;

            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);
            string phone = ReadPhone();

            if (phone != null && PhoneExists(phone, id))
            {
                Msg.Error($"Клиент с телефоном «{phone}» уже существует.");
                return;
            }

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "UPDATE Client SET full_name=@n, phone=@p WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", CapitalizeFio(textBox1.Text.Trim()));
                        cmd.Parameters.AddWithValue("@p", (object)phone ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Клиент обновлён.");

                ClearFields();
                LoadData();
                this.ActiveControl = null;
            }
            catch (Exception ex) { Msg.Error("Ошибка обновления:\n" + ex); }
        }

        private void button2_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.SelectedRows.Count == 0)
            { Msg.Warning("Выберите клиента в таблице."); return; }

            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);
            string fio = dataGridView1.SelectedRows[0].Cells["Полное ФИО"].Value?.ToString() ?? "";

            int ordersCount = 0;
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "SELECT COUNT(*) FROM `Order` WHERE client_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        ordersCount = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка проверки заказов клиента:\n" + ex.Message);
                return;
            }

            if (ordersCount > 0)
            {
                Msg.Warning(
                    $"Клиента «{fio}» нельзя удалить — у него есть заказы ({ordersCount} шт.).\n\n" +
                    "Сначала удалите или переназначьте его заказы.");
                return;
            }

            if (!Msg.Confirm($"Удалить клиента «{fio}»?")) return;

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM Client WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Клиент удалён.");

                ClearFields();
                LoadData();
                this.ActiveControl = null;
            }
            catch (MySqlException mex) when (mex.Number == 1451)
            {
                Msg.Error("Клиента нельзя удалить — у него есть заказы.");
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка удаления клиента:\n" + ex.Message);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            new prodavec().Show();
            this.Close();
        }
    }
}