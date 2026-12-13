using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class WriteOffForm : BaseForm
    {
        // Класс для хранения данных о списанном товаре в текущем акте
        private class ActItem
        {
            public string Name;
            public int Quantity;
            public decimal Price;
            public decimal Total;
            public string Reason;
        }

        private List<ActItem> currentActItems = new List<ActItem>();

        public WriteOffForm()
        {
            InitializeComponent();
            Load += WriteOffForm_Load;
        }

        private void WriteOffForm_Load(object sender, EventArgs e)
        {
            // Настраиваем ComboBox причин
            cbReasons.Items.Clear();
            cbReasons.Items.AddRange(new object[] { "Брак", "Истечение срока годности", "Порча при хранении", "Бой", "Другое" });
            cbReasons.SelectedIndex = 0;
            cbReasons.DropDownStyle = ComboBoxStyle.DropDownList;

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                DataTable dt = new DataTable();
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    // Берем только те товары, которые есть на складе
                    var cmd = new MySqlCommand("SELECT id, name, quantity, price FROM Product WHERE quantity > 0 ORDER BY name", conn);
                    var adapter = new MySqlDataAdapter(cmd);
                    adapter.Fill(dt);
                }

                cbProducts.DataSource = dt;
                cbProducts.DisplayMember = "name";
                cbProducts.ValueMember = "id";
                cbProducts.DropDownStyle = ComboBoxStyle.DropDownList;
                cbProducts.SelectedIndexChanged += CbProducts_SelectedIndexChanged;

                CbProducts_SelectedIndexChanged(null, null); // Обновляем остаток для первого товара
            }
            catch (Exception ex) { Msg.Error("Ошибка загрузки товаров:\n" + ex.Message); }
        }

        private void CbProducts_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cbProducts.SelectedItem is DataRowView drv)
            {
                int stock = Convert.ToInt32(drv["quantity"]);
                lblStock.Text = $"Остаток на складе: {stock} шт.";
                numQuantity.Maximum = stock; // Нельзя списать больше, чем есть
                numQuantity.Value = stock > 0 ? 1 : 0;
            }
        }

        // =========================================================
        // Кнопка "Списать товар"
        // =========================================================
        private void btnWriteOff_Click(object sender, EventArgs e)
        {
            
        }

        // =========================================================
        // Кнопка "Печать акта" (Word)
        // =========================================================
        private void btnPrintAct_Click(object sender, EventArgs e)
        {
          
        }

        private void GenerateWordAct(List<ActItem> items, decimal totalSum)
        {
            var sb = new StringBuilder();
            var ru = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");

            sb.AppendLine("<html><head><meta charset=\"utf-8\">");
            sb.AppendLine("<title>Акт о списании товаров</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: 'Times New Roman', serif; font-size: 12pt; margin: 30px; }");
            sb.AppendLine("h1 { text-align: center; font-size: 16pt; margin-bottom: 10px; }");
            sb.AppendLine(".info p { margin: 5px 0; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
            sb.AppendLine("th { border: 1px solid #000; padding: 6px; text-align: center; background: #eee; }");
            sb.AppendLine("td { border: 1px solid #000; padding: 6px; }");
            sb.AppendLine(".right { text-align: right; } .center { text-align: center; }");
            sb.AppendLine(".total { font-size: 14pt; font-weight: bold; margin-top: 20px; text-align: right; }");
            sb.AppendLine(".signature { margin-top: 50px; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<h1>АКТ О СПИСАНИИ ТОВАРОВ</h1>");
            sb.AppendLine($"<p class=\"center\">от {DateTime.Now:dd.MM.yyyy}</p>");
            sb.AppendLine("<div class=\"info\">");
            sb.AppendLine($"<p><b>Сотрудник:</b> {CurrentUser.FullName}</p>");
            sb.AppendLine($"<p><b>Должность:</b> {CurrentUser.Role}</p>");
            sb.AppendLine("</div>");

            sb.AppendLine("<table>");
            sb.AppendLine("<tr><th>№</th><th>Наименование товара</th><th>Кол-во</th><th>Цена (руб.)</th><th>Сумма (руб.)</th><th>Причина списания</th></tr>");

            int i = 1;
            foreach (var item in items)
            {
                sb.AppendLine($"<tr>" +
                              $"<td class=\"center\">{i++}</td>" +
                              $"<td>{item.Name}</td>" +
                              $"<td class=\"center\">{item.Quantity}</td>" +
                              $"<td class=\"right\">{item.Price.ToString("N2", ru)}</td>" +
                              $"<td class=\"right\">{item.Total.ToString("N2", ru)}</td>" +
                              $"<td>{item.Reason}</td>" +
                              $"</tr>");
            }
            sb.AppendLine("</table>");

            sb.AppendLine($"<div class=\"total\">ИТОГО СПИСАНО НА СУММУ: {totalSum.ToString("N2", ru)} руб.</div>");

            sb.AppendLine("<div class=\"signature\">");
            sb.AppendLine("<p>Подпись сотрудника: _______________________</p>");
            sb.AppendLine("<p>Подпись руководителя: _______________________</p>");
            sb.AppendLine("</div>");
            sb.AppendLine("</body></html>");

            using (var sfd = new SaveFileDialog
            {
                Filter = "Word (*.doc)|*.doc|Все файлы (*.*)|*.*",
                FileName = $"Акт_списания_{DateTime.Now:yyyyMMdd_HHmmss}.doc",
                Title = "Сохранить акт списания"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    if (Msg.Confirm("Акт сохранен. Открыть сейчас?"))
                        System.Diagnostics.Process.Start(sfd.FileName);
                }
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (cbProducts.SelectedItem == null) { Msg.Warning("Выберите товар."); return; }
            if (numQuantity.Value <= 0) { Msg.Warning("Укажите количество."); return; }

            DataRowView drv = cbProducts.SelectedItem as DataRowView;
            int productId = Convert.ToInt32(drv["id"]);
            string productName = drv["name"].ToString();
            int qty = (int)numQuantity.Value;
            decimal price = Convert.ToDecimal(drv["price"]);
            decimal totalCost = price * qty;
            string reason = cbReasons.Text;

            if (!Msg.Confirm($"Списать {qty} шт. товара «{productName}» на сумму {totalCost:F2} руб.?")) return;

            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Записываем в историю списаний
                            string sqlInsert = @"INSERT INTO WriteOff (user_id, product_id, quantity, reason, total_cost, write_off_date) 
                                                 VALUES (@u, @p, @q, @r, @t, NOW())";
                            using (var cmd = new MySqlCommand(sqlInsert, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@u", CurrentUser.Id);
                                cmd.Parameters.AddWithValue("@p", productId);
                                cmd.Parameters.AddWithValue("@q", qty);
                                cmd.Parameters.AddWithValue("@r", reason);
                                cmd.Parameters.AddWithValue("@t", totalCost);
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Уменьшаем остаток на складе
                            string sqlUpdate = "UPDATE Product SET quantity = quantity - @q WHERE id = @p";
                            using (var cmd = new MySqlCommand(sqlUpdate, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@q", qty);
                                cmd.Parameters.AddWithValue("@p", productId);
                                cmd.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch (Exception ex)
                        {
                            tx.Rollback();
                            throw new Exception("Ошибка транзакции: " + ex.Message);
                        }
                    }
                }

                // Добавляем в текущий акт для печати
                currentActItems.Add(new ActItem
                {
                    Name = productName,
                    Quantity = qty,
                    Price = price,
                    Total = totalCost,
                    Reason = reason
                });

                Msg.Success("Товар успешно списан!");
                LoadProducts(); // Обновляем список (остатки изменились)
            }
            catch (Exception ex) { Msg.Error("Ошибка списания:\n" + ex.Message); }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // Берем либо текущие списания за сессию, либо всё за сегодня
            // Для надежности сделаем запрос всех списаний за сегодняшний день
            List<ActItem> actItems = new List<ActItem>();
            decimal totalSum = 0;

            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    string sql = @"
                        SELECT p.name, w.quantity, p.price, w.total_cost, w.reason
                        FROM WriteOff w
                        JOIN Product p ON p.id = w.product_id
                        WHERE DATE(w.write_off_date) = CURDATE() AND w.user_id = @uid";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", CurrentUser.Id);
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                var item = new ActItem
                                {
                                    Name = rd["name"].ToString(),
                                    Quantity = Convert.ToInt32(rd["quantity"]),
                                    Price = Convert.ToDecimal(rd["price"]),
                                    Total = Convert.ToDecimal(rd["total_cost"]),
                                    Reason = rd["reason"].ToString()
                                };
                                actItems.Add(item);
                                totalSum += item.Total;
                            }
                        }
                    }
                }

                if (actItems.Count == 0)
                {
                    Msg.Warning("Сегодня вы еще не списывали товары.");
                    return;
                }

                GenerateWordAct(actItems, totalSum);
            }
            catch (Exception ex) { Msg.Error("Ошибка создания акта:\n" + ex.Message); }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            new tovaroved().Show();
            this.Close();
        }
    }
}