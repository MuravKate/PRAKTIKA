using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class tovar : Form
    {
        private const string ConnectionString = "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";
        private NumericUpDown numQty, numPrice;
        private TextBox txtName;
        private string imagePath = "";
        private int currentPage = 1;
        private const int pageSize = 10;
        private int totalPages = 1;
        private int totalRecords = 0;
        private Button btnFirst, btnPrev, btnNext, btnLast;
        private Label lblPageInfo;
        private bool suppressSelection;

        public tovar()
        {
            InitializeComponent();
            this.AcceptButton = null;
            Load += tovar_Load;
        }

        private void tovar_Load(object sender, EventArgs e)
        {
            GridHelper.Setup(dataGridView1);
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;

            button1.Click -= button1_Click; button1.Click += button1_Click;
            button2.Click -= button2_Click; button2.Click += button2_Click;
            button3.Click -= PickImage_Click; button3.Click += PickImage_Click;
            button4.Click -= button4_Click; button4.Click += button4_Click;
            button5.Click -= button5_Click; button5.Click += button5_Click;
            button6.Click -= PickImage_Click; button6.Click += PickImage_Click;
            button7.Click -= button7_Click; button7.Click += button7_Click;
            button8.Click -= button8_Click; button8.Click += button8_Click;

         
            textBox1.ReadOnly = false;
            textBox1.MaxLength = 50;
            textBox1.KeyPress -= textBox1_KeyPress;
            textBox1.KeyPress += textBox1_KeyPress;
            textBox1.Enter -= textBox1_Enter;
            textBox1.Enter += textBox1_Enter;

            SetupNameTextBox();
            SetupNumericControls();

            textBox4.TextChanged -= TextBox4_TextChanged; textBox4.TextChanged += TextBox4_TextChanged;
            cbFilterCat.SelectedIndexChanged -= CbFilterCat_SelectedIndexChanged; cbFilterCat.SelectedIndexChanged += CbFilterCat_SelectedIndexChanged;

            cbSort.Items.Clear(); cbSort.Items.AddRange(new object[] { "По умолчанию", "Цена ↑", "Цена ↓", "Название А-Я", "Название Я-А", "Количество ↑" });
            cbSort.SelectedIndex = 0; cbSort.SelectedIndexChanged -= CbSort_SelectedIndexChanged; cbSort.SelectedIndexChanged += CbSort_SelectedIndexChanged;

            SetupPagination(); LoadCategories(); LoadProducts();
        }

      
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private void textBox1_Enter(object sender, EventArgs e)
        {
            if (textBox1.ReadOnly)
                Msg.Warning("Артикул нельзя изменить после создания товара.");
        }

        private void TextBox4_TextChanged(object sender, EventArgs e) { currentPage = 1; LoadProducts(); }
        private void CbFilterCat_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 1; LoadProducts(); }
        private void CbSort_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 1; LoadProducts(); }
        private void button7_Click(object sender, EventArgs e) => ClearPicture();
        private void button8_Click(object sender, EventArgs e) { ClearFields(); textBox4.Clear(); if (cbFilterCat != null && cbFilterCat.Items.Count > 0) cbFilterCat.SelectedIndex = 0; if (cbSort != null && cbSort.Items.Count > 0) cbSort.SelectedIndex = 0; currentPage = 1; LoadProducts(); }

        private void SetupNameTextBox()
        {
            comboBox1.Visible = false;
            txtName = new TextBox { Location = comboBox1.Location, Size = comboBox1.Size, Font = comboBox1.Font, MaxLength = 255, TabIndex = comboBox1.TabIndex };
            (comboBox1.Parent ?? this).Controls.Add(txtName);
            txtName.BringToFront();
            txtName.KeyPress -= txtName_KeyPress;
            txtName.KeyPress += txtName_KeyPress;
        }

        private void txtName_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            if (!((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё' || c == ' ' || c == '-'))
                e.Handled = true;
            else if (txtName.SelectionStart == 0 && (c >= 'а' && c <= 'я'))
                e.KeyChar = char.ToUpper(c);
        }

        private void SetupNumericControls()
        {
            textBox2.Visible = false;
            numQty = new NumericUpDown { Location = textBox2.Location, Size = textBox2.Size, Font = textBox2.Font, BackColor = textBox2.BackColor, Minimum = 0, Maximum = 1000000, ThousandsSeparator = true };
            (textBox2.Parent ?? this).Controls.Add(numQty); numQty.BringToFront();

            textBox3.Visible = false;
            numPrice = new NumericUpDown { Location = textBox3.Location, Size = textBox3.Size, Font = textBox3.Font, BackColor = textBox3.BackColor, Minimum = 0, Maximum = 10000000, DecimalPlaces = 2, Increment = 10 };
            (textBox3.Parent ?? this).Controls.Add(numPrice); numPrice.BringToFront();
        }

        private void SetupPagination()
        {
            int x = 17, y = dataGridView1.Bottom + 10;
            btnFirst = new Button { Text = "|<", Location = new Point(x, y), Size = new Size(50, 32), BackColor = SystemColors.InactiveCaption };
            btnPrev = new Button { Text = "<", Location = new Point(x + 55, y), Size = new Size(50, 32), BackColor = SystemColors.InactiveCaption };
            lblPageInfo = new Label { Text = "Страница 1 из 1", Location = new Point(x + 115, y + 4), Size = new Size(260, 24), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Bold), ForeColor = Color.DarkBlue, BackColor = Color.LightYellow, BorderStyle = BorderStyle.FixedSingle };
            btnNext = new Button { Text = ">", Location = new Point(x + 385, y), Size = new Size(50, 32), BackColor = SystemColors.InactiveCaption };
            btnLast = new Button { Text = ">|", Location = new Point(x + 440, y), Size = new Size(50, 32), BackColor = SystemColors.InactiveCaption };

            btnFirst.Click += (s, e) => { if (currentPage != 1) { currentPage = 1; LoadProducts(); } };
            btnPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadProducts(); } };
            btnNext.Click += (s, e) => { if (currentPage < totalPages) { currentPage++; LoadProducts(); } };
            btnLast.Click += (s, e) => { if (currentPage < totalPages) { currentPage = totalPages; LoadProducts(); } };

            Controls.AddRange(new Control[] { btnFirst, btnPrev, lblPageInfo, btnNext, btnLast });
            btnFirst.BringToFront(); btnPrev.BringToFront(); lblPageInfo.BringToFront(); btnNext.BringToFront(); btnLast.BringToFront();
        }

        private void LoadCategories()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var a1 = new MySqlDataAdapter("SELECT id, category_name FROM Category ORDER BY category_name", conn))
                    {
                        var t1 = new DataTable(); a1.Fill(t1);
                        comboBox2.DisplayMember = "category_name"; comboBox2.ValueMember = "id"; comboBox2.DropDownStyle = ComboBoxStyle.DropDownList; comboBox2.DataSource = t1; comboBox2.SelectedIndex = -1;
                    }
                    using (var a2 = new MySqlDataAdapter("SELECT id, category_name FROM Category ORDER BY category_name", conn))
                    {
                        var t2 = new DataTable(); a2.Fill(t2);
                        var row = t2.NewRow(); row["id"] = 0; row["category_name"] = "— Все категории —"; t2.Rows.InsertAt(row, 0);
                        cbFilterCat.DisplayMember = "category_name"; cbFilterCat.ValueMember = "id"; cbFilterCat.DataSource = t2;
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка категорий:\n" + ex); }
        }

        private void LoadProducts()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string where = "WHERE 1=1"; var ps = new List<MySqlParameter>();
                    if (!string.IsNullOrWhiteSpace(textBox4?.Text)) { where += " AND p.name LIKE @q"; ps.Add(new MySqlParameter("@q", "%" + textBox4.Text.Trim() + "%")); }
                    int catFilter = 0; var sv = cbFilterCat?.SelectedValue; if (sv != null && sv != DBNull.Value) int.TryParse(sv.ToString(), out catFilter);
                    if (catFilter > 0) { where += " AND p.category_id = @cat"; ps.Add(new MySqlParameter("@cat", catFilter)); }

                    string orderBy = "p.id";
                    switch (cbSort?.SelectedIndex ?? 0) { case 1: orderBy = "p.price ASC"; break; case 2: orderBy = "p.price DESC"; break; case 3: orderBy = "p.name ASC"; break; case 4: orderBy = "p.name DESC"; break; case 5: orderBy = "p.quantity ASC"; break; }

                    using (var countCmd = new MySqlCommand("SELECT COUNT(*) FROM Product p " + where, conn))
                    {
                        foreach (var p in ps) countCmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                        totalRecords = Convert.ToInt32(countCmd.ExecuteScalar());
                        totalPages = Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize));
                        if (currentPage > totalPages) currentPage = totalPages; if (currentPage < 1) currentPage = 1;
                    }

                    int offset = (currentPage - 1) * pageSize;
                    string sql = $@"SELECT p.id AS 'ID', p.name AS 'Название', c.category_name AS 'Категория', p.quantity AS 'Кол-во', p.price AS 'Цена', p.image AS 'Картинка', p.description AS 'Состав' FROM Product p LEFT JOIN Category c ON p.category_id = c.id {where} ORDER BY {orderBy} LIMIT {pageSize} OFFSET {offset}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);
                        var table = new DataTable(); adapter.Fill(table);
                        suppressSelection = true; GridHelper.Bind(dataGridView1, table);
                        dataGridView1.ClearSelection(); dataGridView1.CurrentCell = null; dataGridView1.AutoResizeColumns();
                        foreach (DataGridViewColumn col in dataGridView1.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
                        suppressSelection = false;
                    }
                    lblPageInfo.Text = $"Страница {currentPage} из {totalPages}";
                    btnFirst.Enabled = btnPrev.Enabled = currentPage > 1; btnNext.Enabled = btnLast.Enabled = currentPage < totalPages;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка: " + ex.Message); }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (suppressSelection || dataGridView1.SelectedRows.Count == 0 || !dataGridView1.Columns.Contains("Название")) return;
            var row = dataGridView1.SelectedRows[0];

            textBox1.ReadOnly = true;
            textBox1.BackColor = SystemColors.Control;

            textBox1.Text = row.Cells["ID"].Value?.ToString() ?? "";
            txtName.Text = row.Cells["Название"].Value?.ToString() ?? "";
            comboBox2.Text = row.Cells["Категория"].Value?.ToString() ?? "";
            numQty.Value = Convert.ToDecimal(row.Cells["Кол-во"].Value ?? 0);
            numPrice.Value = Convert.ToDecimal(row.Cells["Цена"].Value ?? 0);
            richTextBox1.Text = row.Cells["Состав"].Value?.ToString() ?? "";
            imagePath = row.Cells["Картинка"].Value?.ToString() ?? "";
            ShowImage(imagePath);
        }

        private string ResolveImageForSave(string currentImagePath)
        {
            if (string.IsNullOrWhiteSpace(currentImagePath)) return null;
            if (!Path.IsPathRooted(currentImagePath)) return currentImagePath;
            string imagesDir = Path.Combine(Application.StartupPath, "Images"); Directory.CreateDirectory(imagesDir);
            string fileName = Path.GetFileName(currentImagePath); string destFull = Path.Combine(imagesDir, fileName);
            File.Copy(currentImagePath, destFull, overwrite: true); return fileName;
        }

        private void ShowImage(string imgName)
        {
            try
            {
                if (pictureBox1.Image != null) { pictureBox1.Image.Dispose(); pictureBox1.Image = null; }
                if (string.IsNullOrWhiteSpace(imgName)) return;
                string path = Path.IsPathRooted(imgName) ? imgName : Path.Combine(Application.StartupPath, "Images", imgName);
                if (File.Exists(path))
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read)) pictureBox1.Image = Image.FromStream(fs);
            }
            catch { }
        }

        private void PickImage_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp|Все файлы|*.*", Title = "Выберите фото" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    imagePath = ofd.FileName; ShowImage(imagePath);
                }
            }
        }

        private void ClearPicture() { imagePath = ""; if (pictureBox1.Image != null) { pictureBox1.Image.Dispose(); pictureBox1.Image = null; } }

        private bool ValidateProductInput(int excludeId = 0)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text)) { Msg.Warning("Введите артикул."); textBox1.Focus(); return false; }
            string name = (txtName.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name)) { Msg.Warning("Введите название."); txtName.Focus(); return false; }
            if (comboBox2.SelectedIndex < 0 || comboBox2.SelectedValue == null) { Msg.Warning("Выберите категорию."); comboBox2.Focus(); return false; }
            if (numQty.Value <= 0) { Msg.Warning("Количество > 0."); numQty.Focus(); return false; }
            if (numPrice.Value <= 0) { Msg.Warning("Цена > 0."); numPrice.Focus(); return false; }

            if (string.IsNullOrWhiteSpace(richTextBox1.Text)) { Msg.Warning("Введите состав."); richTextBox1.Focus(); return false; }
            if (string.IsNullOrWhiteSpace(imagePath)) { Msg.Warning("Добавьте фото."); return false; }

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(excludeId > 0 ? "SELECT COUNT(*) FROM Product WHERE LOWER(name)=LOWER(@n) AND id<>@id" : "SELECT COUNT(*) FROM Product WHERE LOWER(name)=LOWER(@n)", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", name);
                        if (excludeId > 0) cmd.Parameters.AddWithValue("@id", excludeId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) > 0) { Msg.Warning($"Товар «{name}» уже существует."); txtName.Focus(); return false; }
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка проверки:\n" + ex.Message); return false; }
            return true;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) && string.IsNullOrWhiteSpace(txtName.Text)) return;
            if (!ValidateProductInput()) return;
            try
            {
                string savedImageName = ResolveImageForSave(imagePath);
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("INSERT INTO Product (category_id, name, description, quantity, price, image) VALUES (@cat, @name, @desc, @qty, @price, @img)", conn))
                    {
                        cmd.Parameters.AddWithValue("@cat", Convert.ToInt32(comboBox2.SelectedValue));
                        cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@desc", richTextBox1.Text.Trim());
                        cmd.Parameters.AddWithValue("@qty", (int)numQty.Value);
                        cmd.Parameters.AddWithValue("@price", numPrice.Value);
                        cmd.Parameters.AddWithValue("@img", (object)savedImageName ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Товар добавлен."); ClearFields(); LoadProducts(); this.ActiveControl = null;
            }
            catch (Exception ex) { Msg.Error("Ошибка: " + ex.Message); }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);
            if (!ValidateProductInput(id)) return;
            try
            {
                string savedImageName = ResolveImageForSave(imagePath);
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("UPDATE Product SET category_id=@cat, name=@name, description=@desc, quantity=@qty, price=@price, image=@img WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@cat", Convert.ToInt32(comboBox2.SelectedValue));
                        cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@desc", richTextBox1.Text.Trim());
                        cmd.Parameters.AddWithValue("@qty", (int)numQty.Value);
                        cmd.Parameters.AddWithValue("@price", numPrice.Value);
                        cmd.Parameters.AddWithValue("@img", (object)savedImageName ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Msg.Success("Товар обновлён."); ClearFields(); LoadProducts(); this.ActiveControl = null;
            }
            catch (Exception ex) { Msg.Error("Ошибка: " + ex.Message); }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["ID"].Value);
            string name = dataGridView1.SelectedRows[0].Cells["Название"].Value?.ToString() ?? "";

            int orderItemsCount = 0;
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM OrderItem WHERE product_id = @id", conn))
                    { cmd.Parameters.AddWithValue("@id", id); orderItemsCount = Convert.ToInt32(cmd.ExecuteScalar()); }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка: " + ex.Message); return; }

            if (orderItemsCount > 0) { Msg.Warning($"Товар «{name}» нельзя удалить — он в заказах."); return; }
            if (!Msg.Confirm($"Удалить товар «{name}»?")) return;
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM Product WHERE id=@id", conn)) { cmd.Parameters.AddWithValue("@id", id); cmd.ExecuteNonQuery(); }
                }
                Msg.Success("Товар удалён."); ClearFields(); LoadProducts();
            }
            catch (Exception ex) { Msg.Error("Ошибка: " + ex.Message); }
        }

        private void ClearFields()
        {
            textBox1.ReadOnly = false;
            textBox1.BackColor = SystemColors.InactiveCaption;

            textBox1.Clear(); txtName.Clear(); comboBox2.SelectedIndex = -1;
            numQty.Value = 0; numPrice.Value = 0; richTextBox1.Clear(); ClearPicture();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void button5_Click(object sender, EventArgs e) { new tovaroved().Show(); this.Close(); }
    }
}