using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class prosmotr_zakaza : BaseForm
    {
        private readonly int orderId;
        private readonly string returnRole;
        private readonly Form parentForm;

        private decimal orderTotal = 0m;
        private int itemsCount = 0;
        private decimal prepayment = 0m;
        private decimal discountPercent = 0m;
        private decimal extraCosts = 0m;

        private int originalStatusId = 0;
        private decimal originalExtraCosts = 0m;
        private bool orderLocked = false;
        private const decimal MondayDiscountPercent = 5m;

        public prosmotr_zakaza() : this(1, "prodavec", null) { }
        public prosmotr_zakaza(int orderId) : this(orderId, "prodavec", null) { }
        public prosmotr_zakaza(int orderId, string role) : this(orderId, role, null) { }

        public prosmotr_zakaza(int orderId, string role, Form parent)
        {
            InitializeComponent();
            this.orderId = orderId;
            this.returnRole = string.IsNullOrWhiteSpace(role) ? "prodavec" : role;
            this.parentForm = parent;
            Load += prosmotr_zakaza_Load;
        }

        private void prosmotr_zakaza_Load(object sender, EventArgs e)
        {
            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;

            button1.Click -= button1_Click; button1.Click += button1_Click;
            button2.Click -= button2_Click; button2.Click += button2_Click;
            button5.Click -= button5_Click; button5.Click += button5_Click;
            button6.Click -= button6_Click; button6.Click += button6_Click;

            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            textBox1.TextChanged -= textBox1_TextChanged;
            textBox1.TextChanged += textBox1_TextChanged;

            LoadStatuses();
            LoadHeader();
            LoadItems();
            RecalcTotals();
            ApplyLockState();
        }

        private void LoadStatuses()
        {
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    var adapter = new MySqlDataAdapter("SELECT id, status_name FROM OrderStatus ORDER BY id", conn);
                    var t = new DataTable();
                    adapter.Fill(t);
                    comboBox1.DataSource = t;
                    comboBox1.DisplayMember = "status_name";
                    comboBox1.ValueMember = "id";
                    comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки статусов:\n" + ex.Message); }
        }

        private void LoadHeader()
        {
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(@"
                        SELECT o.id, o.order_date, o.total_cost,
                               IFNULL(c.full_name, 'Клиент удалён') AS client_name, 
                               IFNULL(c.phone, '—') AS phone,
                               IFNULL(os.status_name, 'Статус удалён') AS status_name, 
                               o.status_id
                        FROM `Order` o
                        LEFT JOIN Client c       ON c.id  = o.client_id
                        LEFT JOIN OrderStatus os ON os.id = o.status_id
                        WHERE o.id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", orderId);
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                            {
                                Msg.Warning($"Заказ №{orderId} не найден.");
                                this.Close();
                                return;
                            }

                            label2.Text = rd["id"].ToString();
                            label5.Text = rd["client_name"].ToString();
                            label6.Text = rd["phone"]?.ToString() ?? "—";
                            label8.Text = Convert.ToDateTime(rd["order_date"]).ToString("dd.MM.yyyy");
                            orderTotal = Convert.ToDecimal(rd["total_cost"]);

                            int statusId = Convert.ToInt32(rd["status_id"]);
                            comboBox1.SelectedValue = statusId;

                            originalStatusId = statusId;
                            originalExtraCosts = extraCosts;

                            string statusName = rd["status_name"].ToString();
                            orderLocked = statusName == "Завершён" || statusName == "Отменён";
                        }
                    }
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка чтения заказа:\n" + ex.Message); }
        }

        // ★ ИЗМЕНЕНО: Теперь подтягиваем остаток на складе для расчета скидки
        private void LoadItems()
        {
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    var adapter = new MySqlDataAdapter(@"
                        SELECT oi.id AS 'ID', 
                               p.name AS 'Товар', 
                               oi.quantity AS 'Кол-во', 
                               p.price AS 'Цена', 
                               oi.total_cost AS 'Сумма', 
                               p.quantity AS 'StockQty'
                        FROM OrderItem oi
                        JOIN Product p ON p.id = oi.product_id
                        WHERE oi.order_id = @id
                        ORDER BY oi.id", conn);
                    adapter.SelectCommand.Parameters.AddWithValue("@id", orderId);

                    var t = new DataTable();
                    adapter.Fill(t);

                    // Добавляем визуальную колонку для скидки
                    if (!t.Columns.Contains("Скидка"))
                        t.Columns.Add("Скидка", typeof(string));

                    // Считаем скидку за объем
                    foreach (DataRow row in t.Rows)
                    {
                        int stockQty = Convert.ToInt32(row["StockQty"]);
                        int disc = 0;
                        if (stockQty > 1000) disc = 20;
                        else if (stockQty > 500) disc = 15;
                        else if (stockQty > 200) disc = 10;

                        if (disc > 0)
                        {
                            decimal oldSum = Convert.ToDecimal(row["Сумма"]);
                            // Пересчитываем сумму с учетом скидки
                            row["Сумма"] = oldSum * (1 - disc / 100m);
                            row["Скидка"] = $"-{disc}%";
                        }
                        else
                        {
                            row["Скидка"] = "0%";
                        }
                    }

                    t.Columns.Remove("StockQty"); // Скрываем техническую колонку

                    dataGridView1.DataSource = t;

                    // Перемещаем колонку скидки перед колонкой "Сумма"
                    if (dataGridView1.Columns.Contains("Скидка"))
                        dataGridView1.Columns["Скидка"].DisplayIndex = 3;

                    dataGridView1.AutoResizeColumns();

                    itemsCount = t.Rows.Count;
                    label17.Text = itemsCount.ToString();
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка чтения позиций заказа:\n" + ex.Message); }
        }

        private void RecalcTotals()
        {
            decimal subtotal = 0m;
            if (dataGridView1.DataSource is DataTable dt)
            {
                foreach (DataRow row in dt.Rows)
                {
                    if (row["Сумма"] != DBNull.Value)
                        subtotal += Convert.ToDecimal(row["Сумма"]);
                }
            }

            discountPercent = (DateTime.Today.DayOfWeek == DayOfWeek.Monday) ? MondayDiscountPercent : 0m;

            decimal baseTotal = subtotal + extraCosts;
            decimal discountAmount = baseTotal * (discountPercent / 100m);
            orderTotal = baseTotal - discountAmount;

            label18.Text = orderTotal.ToString("F2"); 
            label16.Text = prepayment.ToString("F2"); 

            if (discountPercent > 0)
            {
                label15.Text = $"{discountPercent}% (-{discountAmount:F2} руб.)";
                label15.ForeColor = System.Drawing.Color.DarkRed; 
            }
            else
            {
                label15.Text = "0%";
                label15.ForeColor = System.Drawing.Color.Black;
            }

            label17.Text = itemsCount.ToString(); 
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            string cleaned = "";
            foreach (char c in textBox1.Text)
                if (char.IsDigit(c) || c == '.' || c == ',')
                    cleaned += c;

            if (cleaned != textBox1.Text)
            {
                int pos = textBox1.SelectionStart;
                textBox1.Text = cleaned;
                textBox1.SelectionStart = Math.Min(pos, cleaned.Length);
            }

            if (decimal.TryParse(textBox1.Text.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v))
                extraCosts = v;
            else
                extraCosts = 0m;

            RecalcTotals();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem is DataRowView drv)
            {
                switch (drv["status_name"].ToString())
                {
                    case "Новый": comboBox1.BackColor = System.Drawing.Color.LightSkyBlue; break;
                    case "В обработке": comboBox1.BackColor = System.Drawing.Color.Khaki; break;
                    case "Завершён": comboBox1.BackColor = System.Drawing.Color.LightGreen; break;
                    case "Отменён": comboBox1.BackColor = System.Drawing.Color.LightCoral; break;
                    default: comboBox1.BackColor = SystemColors.InactiveCaption; break;
                }
            }
        }

        private void ApplyLockState()
        {
            if (orderLocked)
            {
                comboBox1.Enabled = false;
                textBox1.Enabled = false;
                button2.Enabled = false;
                comboBox1.BackColor = System.Drawing.Color.LightGray;
                textBox1.BackColor = System.Drawing.Color.LightGray;
                this.Text = $"Заказ №{orderId} — завершён (изменения недоступны)";
            }
            else
            {
                comboBox1.Enabled = true;
                textBox1.Enabled = true;
                button2.Enabled = true;
                this.Text = $"Заказ №{orderId}";
            }
        }

        private bool HasUnsavedChanges()
        {
            if (orderLocked) return false;
            int curStatus = comboBox1.SelectedValue != null ? Convert.ToInt32(comboBox1.SelectedValue) : 0;
            return curStatus != originalStatusId || Math.Abs(extraCosts - originalExtraCosts) > 0.001m;
        }

        private bool SaveOrder()
        {
            if (comboBox1.SelectedValue == null) { Msg.Warning("Не выбран статус."); return false; }
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("UPDATE `Order` SET status_id=@s, total_cost=@t WHERE id=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@s", Convert.ToInt32(comboBox1.SelectedValue));
                        cmd.Parameters.AddWithValue("@t", orderTotal);
                        cmd.Parameters.AddWithValue("@id", orderId);
                        cmd.ExecuteNonQuery();
                    }
                }
                originalStatusId = Convert.ToInt32(comboBox1.SelectedValue);
                originalExtraCosts = extraCosts;
                return true;
            }
            catch (Exception ex) { Msg.Error("Ошибка сохранения:\n" + ex.Message); return false; }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (HasUnsavedChanges() && Msg.Confirm("Сохранить изменения?")) if (!SaveOrder()) return;
            if (parentForm != null && !parentForm.IsDisposed)
            {
                var yz = parentForm as ychet_zakazov; if (yz != null) yz.RefreshOrders();
                parentForm.Show(); parentForm.BringToFront(); this.Close();
            }
            else { new ychet_zakazov().Show(); this.Close(); }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (orderLocked) { Msg.Warning("Заказ завершён или отменён — изменения недоступны."); return; }
            if (!Msg.Confirm("Сохранить изменения?")) return;
            if (SaveOrder()) { Msg.Success("Заказ обновлён."); LoadHeader(); ApplyLockState(); }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (HasUnsavedChanges() && Msg.Confirm("Сохранить изменения?")) if (!SaveOrder()) return;
            if (parentForm != null && !parentForm.IsDisposed) parentForm.Close();
            if (returnRole == "tovaroved") new tovaroved().Show(); else new prodavec().Show();
            this.Close();
        }

        // =========================================================
        // Генерация чека в Word (с учетом всех скидок)
        // =========================================================
        private class ReceiptData
        {
            public int Id;
            public DateTime Date;
            public string Client = "";
            public string Phone = "";
            public string Seller = "";
            public string Status = "";
            public decimal Total;
            public decimal MondayDiscount;
            public decimal ExtraCosts;
            public List<ReceiptItem> Items = new List<ReceiptItem>();
        }

        private class ReceiptItem
        {
            public string Product = "";
            public int Quantity;
            public decimal Price;
            public decimal DiscountPercent;
            public decimal Total;
        }

        private ReceiptData GetReceiptData()
        {
            var result = new ReceiptData { Id = orderId };
            using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new MySqlCommand(@"
                    SELECT o.order_date, c.full_name AS client, c.phone,
                           u.full_name AS seller, os.status_name, o.total_cost
                    FROM `Order` o
                    JOIN Client c ON c.id = o.client_id
                    JOIN `User` u ON u.id = o.user_id
                    JOIN OrderStatus os ON os.id = o.status_id
                    WHERE o.id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;
                        result.Date = Convert.ToDateTime(rd["order_date"]);
                        result.Client = rd["client"].ToString();
                        result.Phone = rd["phone"]?.ToString() ?? "";
                        result.Seller = rd["seller"].ToString();
                        result.Status = rd["status_name"].ToString();
                        result.Total = Convert.ToDecimal(rd["total_cost"]);
                    }
                }

                using (var cmd = new MySqlCommand(@"
                    SELECT p.name, oi.quantity, p.price, oi.total_cost, p.quantity AS stock_qty
                    FROM OrderItem oi 
                    JOIN Product p ON p.id = oi.product_id
                    WHERE oi.order_id = @id 
                    ORDER BY oi.id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            int stock = Convert.ToInt32(rd["stock_qty"]);
                            int disc = 0;
                            if (stock > 1000) disc = 20;
                            else if (stock > 500) disc = 15;
                            else if (stock > 200) disc = 10;

                            decimal originalTotal = Convert.ToDecimal(rd["total_cost"]);
                            decimal newTotal = originalTotal * (1 - disc / 100m);

                            result.Items.Add(new ReceiptItem
                            {
                                Product = rd["name"].ToString(),
                                Quantity = Convert.ToInt32(rd["quantity"]),
                                Price = Convert.ToDecimal(rd["price"]),
                                DiscountPercent = disc,
                                Total = newTotal
                            });
                        }
                    }
                }
            }
            result.MondayDiscount = discountPercent; // Берем скидку понедельника из текущего состояния
            result.ExtraCosts = extraCosts;
            return result;
        }

        private string BuildReceiptHtml(ReceiptData order)
        {
            var sb = new StringBuilder();
            var ru = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");

            sb.AppendLine("<html><head><meta charset=\"utf-8\">");
            sb.AppendLine("<title>Чек по заказу №" + order.Id + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: 'Times New Roman', serif; font-size: 12pt; margin: 25px; }");
            sb.AppendLine("h1 { text-align: center; font-size: 16pt; margin-bottom: 20px; }");
            sb.AppendLine(".info p { margin: 5px 0; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 15px; }");
            sb.AppendLine("th { border-bottom: 2px solid #000; padding: 6px; text-align: left; background: #eee; }");
            sb.AppendLine("td { padding: 6px; border-bottom: 1px dotted #666; }");
            sb.AppendLine(".right { text-align: right; } .center { text-align: center; }");
            sb.AppendLine(".total { font-size: 14pt; font-weight: bold; margin-top: 20px; text-align: right; }");
            sb.AppendLine(".discount { color: #c00; margin-top: 10px; text-align: right; }");
            sb.AppendLine(".signature { margin-top: 60px; }");
            sb.AppendLine(".signature p { margin: 25px 0; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<h1>Чек по заказу №" + order.Id + "</h1>");
            sb.AppendLine("<div class=\"info\">");
            sb.AppendLine("<p><b>Дата:</b> " + order.Date.ToString("dd.MM.yyyy HH:mm") + "</p>");
            sb.AppendLine("<p><b>Клиент:</b> " + EscapeHtml(order.Client) + (string.IsNullOrEmpty(order.Phone) ? "" : " (" + EscapeHtml(order.Phone) + ")") + "</p>");
            sb.AppendLine("<p><b>Продавец:</b> " + EscapeHtml(order.Seller) + "</p>");
            sb.AppendLine("<p><b>Статус:</b> " + EscapeHtml(order.Status) + "</p>");
            sb.AppendLine("</div>");

            sb.AppendLine("<table>");
            sb.AppendLine("<tr><th class=\"center\">№</th><th>Товар</th><th class=\"center\">Кол-во</th><th class=\"right\">Цена</th><th class=\"right\">Сумма</th></tr>");

            int i = 0;
            foreach (var item in order.Items)
            {
                i++;
                // Если есть скидка на товар, выводим ее в скобках
                string discStr = item.DiscountPercent > 0 ? $" <span style='color:#c00;'>(скидка {item.DiscountPercent}%)</span>" : "";

                sb.AppendLine($"<tr><td class=\"center\">{i}</td>" +
                              $"<td>{EscapeHtml(item.Product)}{discStr}</td>" +
                              $"<td class=\"center\">{item.Quantity}</td>" +
                              $"<td class=\"right\">{item.Price.ToString("N2", ru)}</td>" +
                              $"<td class=\"right\">{item.Total.ToString("N2", ru)}</td></tr>");
            }
            sb.AppendLine("</table>");

            if (order.MondayDiscount > 0)
                sb.AppendLine($"<p class=\"discount\">Скидка по понедельникам ({order.MondayDiscount:F0}%)</p>");

            if (order.ExtraCosts > 0)
                sb.AppendLine($"<p class=\"right\">Доп. расходы: {order.ExtraCosts.ToString("N2", ru)} ₽</p>");

            sb.AppendLine($"<div class=\"total\">ИТОГО К ОПЛАТЕ: {order.Total.ToString("N2", ru)} ₽</div>");
            sb.AppendLine("<div class=\"signature\"><p>Подпись продавца: _______________________</p><p>Подпись клиента: _______________________</p></div>");
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        private static string EscapeHtml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private void button6_Click(object sender, EventArgs e)
        {
            try
            {
                var order = GetReceiptData();
                if (order == null) { Msg.Warning("Не удалось загрузить данные заказа."); return; }

                using (var sfd = new SaveFileDialog
                {
                    Filter = "Word (*.doc)|*.doc|Все файлы (*.*)|*.*",
                    FileName = $"Чек_заказ_{orderId}_{DateTime.Now:yyyyMMdd_HHmmss}.doc",
                    Title = "Сохранить чек"
                })
                {
                    if (sfd.ShowDialog() != DialogResult.OK) return;

                    string html = BuildReceiptHtml(order);
                    System.IO.File.WriteAllText(sfd.FileName, html, new UTF8Encoding(true));

                    if (Msg.Confirm("Чек сохранён:\n" + sfd.FileName + "\n\nОткрыть сейчас?"))
                        System.Diagnostics.Process.Start(sfd.FileName);
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка создания чека:\n" + ex.Message); }
        }
    }
}