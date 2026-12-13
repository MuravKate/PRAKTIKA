using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class prosmotr_tovarov : Form
    {
        private const string ConnectionString = "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";
        private int currentPage = 1;
        private const int pageSize = 10;
        private int totalPages = 1;
        private int totalRecords = 0;

       
        private Button btnFirst, btnPrev, btnNext, btnLast;
        private Label lblPageInfo;

        private bool suppressSelection;
        private bool initializing = true;

        public prosmotr_tovarov()
        {
            InitializeComponent();
            Load += prosmotr_tovarov_Load;
        }

        private void prosmotr_tovarov_Load(object sender, EventArgs e)
        {
            initializing = true;
            GridHelper.Setup(dataGridView1);
            dataGridView1.DataBindingComplete += DataGridView1_DataBindingComplete;

          
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dataGridView1.RowTemplate.Height = 100;

            textBox1.MaxLength = 50;
            textBox1.KeyPress += (s, ev) => {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                if (!((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё' || c == ' ' || c == '-'))
                    ev.Handled = true;
            };

            LoadCategories();
            SetupSortCombo();
            SetupPagination(); 

            textBox1.TextChanged += (s, ev) => { if (!initializing) { currentPage = 1; LoadProducts(); } };
            comboBox1.SelectedIndexChanged += (s, ev) => { if (!initializing) { currentPage = 1; LoadProducts(); } };
            comboBox2.SelectedIndexChanged += (s, ev) => { if (!initializing) { currentPage = 1; LoadProducts(); } };

            initializing = false;
            LoadProducts();
        }

        private void DataGridView1_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (!IsHandleCreated || IsDisposed) return;
            BeginInvoke(new Action(() => {
                if (dataGridView1?.IsDisposed == false && dataGridView1.Rows.Count > 0)
                {
                    dataGridView1.ClearSelection();
                    dataGridView1.CurrentCell = null;
                }
            }));
        }

        private void LoadCategories()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var adapter = new MySqlDataAdapter("SELECT id, category_name FROM Category ORDER BY category_name", conn))
                    {
                        var table = new DataTable();
                        adapter.Fill(table);
                        var row = table.NewRow();
                        row["id"] = 0;
                        row["category_name"] = "— Все категории —";
                        table.Rows.InsertAt(row, 0);
                        comboBox1.DisplayMember = "category_name";
                        comboBox1.ValueMember = "id";
                        comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
                        comboBox1.DataSource = table;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки категорий:\n" + ex); }
        }

        private void SetupSortCombo()
        {
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.Items.Clear();
            comboBox2.Items.AddRange(new object[] { "По умолчанию", "Цена ↑", "Цена ↓", "Название А-Я", "Название Я-А", "Количество ↑", "Категория А-Я" });
            comboBox2.SelectedIndex = 0;
        }

        private void SetupPagination()
        {
            int x = 17, y = dataGridView1.Bottom + 5;

            btnFirst = new Button { Text = "|<", Location = new Point(x, y), Size = new Size(40, 30), BackColor = SystemColors.InactiveCaption };
            btnPrev = new Button { Text = "<", Location = new Point(x + 45, y), Size = new Size(40, 30), BackColor = SystemColors.InactiveCaption };

            lblPageInfo = new Label
            {
                Text = "Страница 1 из 1",
                Location = new Point(x + 95, y + 3),
                Size = new Size(220, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft Sans Serif", 11F, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                BackColor = Color.LightYellow,
                BorderStyle = BorderStyle.FixedSingle
            };

            btnNext = new Button { Text = ">", Location = new Point(x + 325, y), Size = new Size(40, 30), BackColor = SystemColors.InactiveCaption };
            btnLast = new Button { Text = ">|", Location = new Point(x + 370, y), Size = new Size(40, 30), BackColor = SystemColors.InactiveCaption };

           
            btnFirst.Click += (s, e) => { if (currentPage != 1) { currentPage = 1; LoadProducts(); } };
            btnPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadProducts(); } };
            btnNext.Click += (s, e) => { if (currentPage < totalPages) { currentPage++; LoadProducts(); } };
            btnLast.Click += (s, e) => { if (currentPage < totalPages) { currentPage = totalPages; LoadProducts(); } };

            Controls.AddRange(new Control[] { btnFirst, btnPrev, lblPageInfo, btnNext, btnLast });

  
            btnFirst.BringToFront();
            btnPrev.BringToFront();
            lblPageInfo.BringToFront();
            btnNext.BringToFront();
            btnLast.BringToFront();
        }

        private void LoadProducts()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string where = "WHERE 1=1";
                    var ps = new List<MySqlParameter>();

                    if (!string.IsNullOrWhiteSpace(textBox1?.Text))
                    {
                        where += " AND p.name LIKE @q";
                        ps.Add(new MySqlParameter("@q", "%" + textBox1.Text.Trim() + "%"));
                    }

                    int catFilter = 0;
                    var sv = comboBox1?.SelectedValue;
                    if (sv != null && sv != DBNull.Value)
                        int.TryParse(sv.ToString(), out catFilter);

                    if (catFilter > 0)
                    {
                        where += " AND p.category_id = @cat";
                        ps.Add(new MySqlParameter("@cat", catFilter));
                    }

                    string orderBy = "p.id";
                    switch (comboBox2?.SelectedIndex ?? 0)
                    {
                        case 1: orderBy = "p.price ASC"; break;
                        case 2: orderBy = "p.price DESC"; break;
                        case 3: orderBy = "p.name ASC"; break;
                        case 4: orderBy = "p.name DESC"; break;
                        case 5: orderBy = "p.quantity ASC"; break;
                        case 6: orderBy = "c.category_name ASC"; break;
                    }

                    using (var countCmd = new MySqlCommand("SELECT COUNT(*) FROM Product p LEFT JOIN Category c ON p.category_id=c.id " + where, conn))
                    {
                        foreach (var p in ps) countCmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                        totalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                        totalPages = Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize));

                        if (currentPage > totalPages) currentPage = totalPages;
                        if (currentPage < 1) currentPage = 1;
                    }

                    int offset = (currentPage - 1) * pageSize;
                    string sql = $@"
                        SELECT p.id AS 'ID', 
                               c.category_name AS 'Категория', 
                               p.name AS 'Наименование', 
                               p.quantity AS 'Количество', 
                               p.price AS 'Цена', 
                               p.image AS 'ImgPath' 
                        FROM Product p 
                        LEFT JOIN Category c ON p.category_id = c.id 
                        {where} 
                        ORDER BY {orderBy} 
                        LIMIT {pageSize} OFFSET {offset}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);
                        var table = new DataTable();
                        adapter.Fill(table);

             
                        if (!table.Columns.Contains("Фото")) table.Columns.Add("Фото", typeof(Image));
                        foreach (DataRow row in table.Rows)
                        {
                            string imgPath = row["ImgPath"]?.ToString();
                            if (!string.IsNullOrEmpty(imgPath))
                            {
                                string fullPath = Path.Combine(Application.StartupPath, "Images", imgPath);
                                if (File.Exists(fullPath))
                                {
                                    using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                                        row["Фото"] = Image.FromStream(fs);
                                }
                            }
                        }

                        suppressSelection = true;
                        GridHelper.Bind(dataGridView1, table, "ImgPath", "ID");

                        if (dataGridView1.Columns.Contains("Фото"))
                        {
                            var imgCol = (DataGridViewImageColumn)dataGridView1.Columns["Фото"];
                            imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom; 
                            imgCol.Width = 100;
                        }
                        if (dataGridView1.Columns.Contains("Наименование")) dataGridView1.Columns["Наименование"].Width = 250;
                        if (dataGridView1.Columns.Contains("Категория")) dataGridView1.Columns["Категория"].Width = 150;

                        dataGridView1.ClearSelection();
                        dataGridView1.CurrentCell = null;
                        suppressSelection = false;
                    }

           
                    lblPageInfo.Text = $"Страница {currentPage} из {totalPages}";
                    btnFirst.Enabled = btnPrev.Enabled = currentPage > 1;
                    btnNext.Enabled = btnLast.Enabled = currentPage < totalPages;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки товаров:\n" + ex); }
        }

        private void label3_Click(object sender, EventArgs e) { }
        private void button4_Click(object sender, EventArgs e) { new prodavec().Show(); this.Close(); }
    }
}