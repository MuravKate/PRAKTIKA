using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class nov_zakaz : BaseForm
    {
        private readonly string ConnectionString = DbHelper.GetConnectionString();
        private class CartItem
        {
            public int ProductId;
            public string ProductName;
            public decimal Price;
            public int Quantity;
            public decimal Total => Price * Quantity;
        }

        private readonly List<CartItem> cart = new List<CartItem>();
        private int? selectedProductId;
        private string selectedProductName = "";
        private decimal selectedPrice;
        private int selectedStock;

        private bool suppressSelection;

        public nov_zakaz()
        {
            InitializeComponent();
            Load += nov_zakaz_Load;
        }

        private void nov_zakaz_Load(object sender, EventArgs e)
{
    label10.Text = CurrentUser.FullName;
    label11.Text = CurrentUser.Role;
    label14.Text = DateTime.Now.ToString("dd.MM.yyyy");

    numericUpDown1.Minimum = 1;
    numericUpDown1.Maximum = 1;
    numericUpDown1.Value = 1;

    richTextBox1.Clear();
    label19.Text = "0.00";


    dataGridView1.AllowUserToAddRows = false; 



            LoadNextOrderNumber();
            LoadClients();
            LoadCategories();

            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            dataGridView1.DataBindingComplete += DataGridView1_DataBindingComplete;

            SetupCartGrid();
            SetupPlaceOrderButton();

            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            comboBox2.SelectedIndexChanged += (s, ev) => LoadProducts();
            textBox1.TextChanged += (s, ev) => LoadProducts();

            button2.Click += button2_Click;
            button4.Click += button4_Click;

            LoadProducts();
            RecalcTotal();
            UpdateClientLock();
            UpdatePlaceOrderButtonState();
        }

        private void UpdatePlaceOrderButtonState()
        {
            bool clientChosen = comboBox1.SelectedValue != null && comboBox1.SelectedIndex >= 0;
            bool cartFilled = cart.Count > 0;

            button3.Enabled = clientChosen && cartFilled;
            button3.BackColor = button3.Enabled ? Color.LightGreen : SystemColors.Control;
        }

        private void UpdateClientLock()
        {
            bool locked = cart.Count > 0;
            comboBox1.Enabled = !locked;

            if (locked)
                comboBox1.BackColor = Color.LightGray;
            else
                comboBox1.BackColor = SystemColors.Window;

            UpdatePlaceOrderButtonState();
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

                selectedProductId = null;
                suppressSelection = false;

                numericUpDown1.Maximum = 1;
                numericUpDown1.Value = 1;
                richTextBox1.Clear();
                label19.Text = "0.00";

                if (pictureBox1.Image != null)
                {
                    pictureBox1.Image.Dispose();
                    pictureBox1.Image = null;
                }
            }));
        }

        private void DataGridView2_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (!IsHandleCreated || IsDisposed) return;

            BeginInvoke(new Action(() =>
            {
                if (dataGridView2 == null || dataGridView2.IsDisposed) return;

                if (dataGridView2.Rows.Count > 0)
                {
                    dataGridView2.ClearSelection();
                    dataGridView2.CurrentCell = null;
                }
            }));
        }

        private void SetupPlaceOrderButton()
        {
            button3.Text = "Оформить заказ";
            button3.BackColor = Color.LightGreen;
            button3.Click += PlaceOrder_Click;
            button3.Enabled = false;
        }

        private void LoadNextOrderNumber()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT IFNULL(MAX(id),0)+1 FROM `Order`", conn))
                        label2.Text = cmd.ExecuteScalar().ToString();
                }
            }
            catch { label2.Text = "1"; }
        }

        private void LoadClients()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    var adapter = new MySqlDataAdapter(
                        "SELECT id, full_name, phone FROM Client ORDER BY full_name", conn);
                    var t = new DataTable();
                    adapter.Fill(t);
                    comboBox1.DataSource = t;
                    comboBox1.DisplayMember = "full_name";
                    comboBox1.ValueMember = "id";
                    comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
                    comboBox1.AutoCompleteMode = AutoCompleteMode.None;
                    comboBox1.AutoCompleteSource = AutoCompleteSource.ListItems;
                    comboBox1.SelectedIndex = -1;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки клиентов:\n" + ex.Message); }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem is DataRowView drv)
                label5.Text = drv["phone"]?.ToString() ?? "—";
            else
                label5.Text = "—";

            UpdatePlaceOrderButtonState();
        }

        private void LoadCategories()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    var adapter = new MySqlDataAdapter(
                        "SELECT id, category_name FROM Category ORDER BY category_name", conn);
                    var t = new DataTable();
                    adapter.Fill(t);
                    var row = t.NewRow();
                    row["id"] = 0; row["category_name"] = "— Все категории —";
                    t.Rows.InsertAt(row, 0);

                    comboBox2.DataSource = t;
                    comboBox2.DisplayMember = "category_name";
                    comboBox2.ValueMember = "id";
                    comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки категорий:\n" + ex.Message); }
        }

        private void LoadProducts()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string where = "WHERE p.quantity > 0";
                    var ps = new List<MySqlParameter>();

                    if (comboBox2?.SelectedValue != null && Convert.ToInt32(comboBox2.SelectedValue) > 0)
                    { where += " AND p.category_id = @cat"; ps.Add(new MySqlParameter("@cat", Convert.ToInt32(comboBox2.SelectedValue))); }

                    if (!string.IsNullOrWhiteSpace(textBox1.Text))
                    { where += " AND p.name LIKE @q"; ps.Add(new MySqlParameter("@q", "%" + textBox1.Text.Trim() + "%")); }

                    string sql = $@"
                        SELECT p.id AS 'ID', p.name AS 'Наименование',
                               p.quantity AS 'Остаток', p.price AS 'Цена'
                        FROM Product p {where} ORDER BY p.name";
                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);
                        var t = new DataTable();
                        adapter.Fill(t);

                        suppressSelection = true;
                        dataGridView1.DataSource = t;
                        dataGridView1.AutoResizeColumns();
                        dataGridView1.ClearSelection();
                        dataGridView1.CurrentCell = null;
                        suppressSelection = false;
                        selectedProductId = null;

                        numericUpDown1.Maximum = 1;
                        numericUpDown1.Value = 1;
                        richTextBox1.Clear();
                        label19.Text = "0.00";

                        if (pictureBox1.Image != null)
                        {
                            pictureBox1.Image.Dispose();
                            pictureBox1.Image = null;
                        }
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки товаров:\n" + ex.Message); }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (suppressSelection) return;

            if (dataGridView1.SelectedRows.Count == 0)
            {
                selectedProductId = null;
                return;
            }

            var row = dataGridView1.SelectedRows[0];
            selectedProductId = Convert.ToInt32(row.Cells["ID"].Value);
            selectedProductName = row.Cells["Наименование"].Value?.ToString() ?? "";
            selectedPrice = Convert.ToDecimal(row.Cells["Цена"].Value ?? 0);
            selectedStock = Convert.ToInt32(row.Cells["Остаток"].Value ?? 0);

            label19.Text = selectedPrice.ToString("F2");
            richTextBox1.Text = $"{selectedProductName}\nЦена: {selectedPrice:F2} ₽\nНа складе: {selectedStock} шт.";

            numericUpDown1.Maximum = Math.Max(1, selectedStock);
            numericUpDown1.Value = 1;

            ShowProductImage(selectedProductId.Value);
        }

        private void ShowProductImage(int productId)
        {
            try
            {
                if (pictureBox1.Image != null) { pictureBox1.Image.Dispose(); pictureBox1.Image = null; }
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT image FROM Product WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", productId);
                        var img = cmd.ExecuteScalar()?.ToString();
                        if (string.IsNullOrWhiteSpace(img)) return;
                        string path = Path.Combine(Application.StartupPath, "Images", img);
                        if (File.Exists(path))
                            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                                pictureBox1.Image = Image.FromStream(fs);
                    }
                }
            }
            catch { }
        }

        private void SetupCartGrid()
        {
            dataGridView2.ReadOnly = true;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView2.MultiSelect = false;
            dataGridView2.AutoGenerateColumns = true;
            dataGridView2.DataBindingComplete += DataGridView2_DataBindingComplete;
        }

        private void button2_Click(object sender, EventArgs e) 
        {
            if (selectedProductId == null)
            { Msg.Warning("Выберите товар в таблице."); return; }

            if (comboBox1.SelectedValue == null)
            { Msg.Warning("Сначала выберите клиента."); return; }

            int qty = (int)numericUpDown1.Value;
            if (qty <= 0) { Msg.Warning("Количество должно быть больше 0."); return; }

            int alreadyInCart = 0;
            var existing = cart.Find(c => c.ProductId == selectedProductId.Value);
            if (existing != null) alreadyInCart = existing.Quantity;

            if (qty + alreadyInCart > selectedStock)
            { Msg.Warning($"На складе всего {selectedStock} шт., в корзине уже {alreadyInCart}."); return; }

            if (existing != null)
            {
                existing.Quantity += qty;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = selectedProductId.Value,
                    ProductName = selectedProductName,
                    Price = selectedPrice,
                    Quantity = qty
                });
            }
            RefreshCart();
            Msg.Success("Товар добавлен в корзину.");
        }

        private void button4_Click(object sender, EventArgs e) 
        {
            if (dataGridView2.SelectedRows.Count == 0)
            { Msg.Warning("Выберите позицию в корзине."); return; }

            int idx = dataGridView2.SelectedRows[0].Index;
            if (idx < 0 || idx >= cart.Count) return;
            if (!Msg.Confirm($"Удалить «{cart[idx].ProductName}» из корзины?")) return;
            cart.RemoveAt(idx);
            RefreshCart();
            Msg.Success("Позиция удалена из корзины.");
        }

        private void RefreshCart()
        {
            dataGridView2.DataSource = null;
            dataGridView2.DataSource = cart.ConvertAll(c => new
            {
                Товар = c.ProductName,
                Цена = c.Price,
                Количество = c.Quantity,
                Сумма = c.Total
            });
            dataGridView2.AutoResizeColumns();
            dataGridView2.ClearSelection();
            dataGridView2.CurrentCell = null;

            RecalcTotal();
            UpdateClientLock();
        }

        private void RecalcTotal()
        {
            decimal total = 0;
            foreach (var c in cart) total += c.Total;
            label19.Text = total.ToString("F2");
        }

        private void PlaceOrder_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedValue == null) { Msg.Warning("Выберите клиента."); return; }
            if (cart.Count == 0) { Msg.Warning("Корзина пуста."); return; }

            decimal total = 0;
            foreach (var c in cart) total += c.Total;

            if (!Msg.Confirm($"Оформить заказ на сумму {total:F2} ₽?")) return;

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            long orderId;
                            using (var cmd = new MySqlCommand(@"
                                INSERT INTO `Order` (order_date, user_id, status_id, total_cost, client_id)
                                VALUES (@d, @u, 1, @t, @c);
                                SELECT LAST_INSERT_ID();", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@d", DateTime.Now.Date);
                                cmd.Parameters.AddWithValue("@u", CurrentUser.Id);
                                cmd.Parameters.AddWithValue("@t", total);
                                cmd.Parameters.AddWithValue("@c", Convert.ToInt32(comboBox1.SelectedValue));
                                orderId = Convert.ToInt64(cmd.ExecuteScalar());
                            }

                            foreach (var c in cart)
                            {
                                using (var cmd = new MySqlCommand(@"
                                    INSERT INTO OrderItem (product_id, quantity, total_cost, order_id)
                                    VALUES (@p, @q, @t, @o)", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@p", c.ProductId);
                                    cmd.Parameters.AddWithValue("@q", c.Quantity);
                                    cmd.Parameters.AddWithValue("@t", c.Total);
                                    cmd.Parameters.AddWithValue("@o", orderId);
                                    cmd.ExecuteNonQuery();
                                }

                                using (var cmd = new MySqlCommand(
                                    "UPDATE Product SET quantity = quantity - @q WHERE id=@p AND quantity >= @q", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@q", c.Quantity);
                                    cmd.Parameters.AddWithValue("@p", c.ProductId);
                                    if (cmd.ExecuteNonQuery() == 0)
                                        throw new Exception($"Недостаточно остатка для «{c.ProductName}».");
                                }
                            }

                            tx.Commit();
                            Msg.Success($"Заказ №{orderId} успешно оформлен на сумму {total:F2} ₽.");

                            cart.Clear();
                            comboBox1.SelectedIndex = -1;
                            RefreshCart();
                            LoadProducts();
                            LoadNextOrderNumber();
                        }
                        catch (Exception ex)
                        {
                            tx.Rollback();
                            Msg.Error("Ошибка оформления заказа:\n" + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка подключения:\n" + ex.Message); }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            new prodavec().Show();
            this.Close();
        }
    }
}