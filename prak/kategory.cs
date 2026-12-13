using System;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class kategory : Form
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";

        private bool suppressSelection;

        private static readonly Regex RegexCategory =
            new Regex(@"^[А-Яа-яЁёA-Za-z\s\-\.\,\(\)]+$", RegexOptions.Compiled);

        public kategory()
        {
            InitializeComponent();
            Load += kategory_Load;
        }

        private void kategory_Load(object sender, EventArgs e)
        {
            GridHelper.Setup(dataGridView1);
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;

            button1.Click += button1_Click;
            button2.Click += button2_Click;
            button3.Click += button3_Click;
            button5.Click += (s, ev) => { textBox1.Clear(); LoadData(); }; 

            textBox1.MaxLength = 100;
            textBox1.KeyPress += (s, ev) =>
            {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                bool ok =
                    (c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё' ||
                    (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    c == ' ' || c == '-' || c == '.' || c == ',' ||
                    c == '(' || c == ')';
                if (!ok) ev.Handled = true;
            };

            txtSearch.TextChanged += (s, ev) => LoadData();

            cbSort.Items.AddRange(new object[]
            {
                "По умолчанию", "Название А-Я", "Название Я-А"
            });
            cbSort.SelectedIndex = 0;
            cbSort.SelectedIndexChanged += (s, ev) => LoadData();

            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();

                    string where = "WHERE 1=1";
                    MySqlParameter q = null;
                    if (!string.IsNullOrWhiteSpace(txtSearch?.Text))
                    {
                        where += " AND category_name LIKE @q";
                        q = new MySqlParameter("@q", "%" + txtSearch.Text.Trim() + "%");
                    }

                    string orderBy = "id";
                    switch (cbSort?.SelectedIndex ?? 0)
                    {
                        case 1: orderBy = "category_name ASC"; break;
                        case 2: orderBy = "category_name DESC"; break;
                    }

                    string sql = $@"
                        SELECT id            AS 'ID',
                               category_name AS 'Название категории'
                        FROM Category
                        {where}
                        ORDER BY {orderBy}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        if (q != null)
                            adapter.SelectCommand.Parameters.AddWithValue("@q", q.Value);

                        var table = new DataTable();
                        adapter.Fill(table);

                        suppressSelection = true;
                        GridHelper.Bind(dataGridView1, table);
                        dataGridView1.ClearSelection();
                        dataGridView1.CurrentCell = null;
                        dataGridView1.AutoResizeColumns();
                        foreach (DataGridViewColumn col in dataGridView1.Columns)
                            col.SortMode = DataGridViewColumnSortMode.NotSortable;
                        suppressSelection = false;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки категорий:\n" + ex.Message); }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (suppressSelection) return;
            if (dataGridView1.SelectedRows.Count == 0) return;
            if (!dataGridView1.Columns.Contains("Название категории")) return;

            textBox1.Text = dataGridView1.SelectedRows[0]
                .Cells["Название категории"].Value?.ToString() ?? "";
        }

        private void button3_Click(object sender, EventArgs e) 
        {
            if (!InputValidator.NotEmpty(textBox1.Text, "Название категории")) return;
            if (!InputValidator.LengthBetween(textBox1.Text.Trim(), 2, 100, "Название категории")) return;
            if (!RegexCategory.IsMatch(textBox1.Text.Trim()))
            { Msg.Warning("Название: только буквы, пробел, дефис, точка, запятая, скобки (без цифр)."); return; }

            string name = textBox1.Text.Trim();

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var check = new MySqlCommand(
                        "SELECT COUNT(*) FROM Category WHERE LOWER(category_name) = LOWER(@n)", conn))
                    {
                        check.Parameters.AddWithValue("@n", name);
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        { Msg.Warning($"Категория «{name}» уже существует."); return; }
                    }
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO Category (category_name) VALUES (@n)", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", name);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Категория добавлена.");
                textBox1.Clear();
                LoadData();
            }
            catch (Exception ex) { Msg.Error("Ошибка добавления категории:\n" + ex.Message); }
        }

        private void button1_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.SelectedRows.Count == 0)
            { Msg.Warning("Выберите категорию в таблице."); return; }

            if (!InputValidator.NotEmpty(textBox1.Text, "Название категории")) return;
            if (!InputValidator.LengthBetween(textBox1.Text.Trim(), 2, 100, "Название категории")) return;
            if (!RegexCategory.IsMatch(textBox1.Text.Trim()))
            { Msg.Warning("Название: только буквы, пробел, дефис, точка, запятая, скобки (без цифр)."); return; }

            string name = textBox1.Text.Trim();
            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var check = new MySqlCommand(
                        "SELECT COUNT(*) FROM Category WHERE LOWER(category_name) = LOWER(@n) AND id <> @id", conn))
                    {
                        check.Parameters.AddWithValue("@n", name);
                        check.Parameters.AddWithValue("@id", id);
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        { Msg.Warning($"Категория «{name}» уже существует."); return; }
                    }
                    using (var cmd = new MySqlCommand(
                        "UPDATE Category SET category_name=@n WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", name);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Категория обновлена.");
                textBox1.Clear();
                LoadData();
            }
            catch (Exception ex) { Msg.Error("Ошибка обновления:\n" + ex.Message); }
        }

        private void button2_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.SelectedRows.Count == 0)
            { Msg.Warning("Выберите категорию в таблице."); return; }

            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);

            
            int productsCount = 0;
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "SELECT COUNT(*) FROM Product WHERE category_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        productsCount = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка проверки товаров:\n" + ex.Message);
                return;
            }

            if (productsCount > 0)
            {
                Msg.Warning(
                    $"Категорию нельзя удалить — в ней {productsCount} товаров.\n\n" +
                    "Сначала удалите или переназначьте товары в другую категорию.");
                return;
            }

            if (!Msg.Confirm("Удалить категорию?")) return;

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM Category WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Категория удалена.");
                textBox1.Clear();
                LoadData();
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