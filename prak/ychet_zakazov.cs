using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class ychet_zakazov : Form
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";

        private readonly string returnRole;
        private int currentPage = 1;
        private const int pageSize = 15;
        private int totalPages = 1;
        private bool suppressDates;
        private ComboBox cbSeller;

        public ychet_zakazov() : this("prodavec") { }

        public ychet_zakazov(string role)
        {
            InitializeComponent();
            this.returnRole = string.IsNullOrWhiteSpace(role) ? "prodavec" : role;
            Load += ychet_zakazov_Load;
        }

        public void RefreshOrders() { LoadOrders(); }

        private void ychet_zakazov_Load(object sender, EventArgs e)
        {
            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;

            dataGridView1.DataBindingComplete += DataGridView1_DataBindingComplete;

            DateTime today = DateTime.Today;
            if (dtpFrom.Value > today) dtpFrom.Value = today;
            if (dtpTo.Value > today) dtpTo.Value = today;
            dtpFrom.MaxDate = today;
            dtpTo.MaxDate = today;

            comboBox1.Items.Clear();
            comboBox1.Items.AddRange(new object[]
            {
                "По умолчанию (№↓)", "Дата ↑", "Дата ↓", "Клиент А-Я", "Клиент Я-А", "Сумма ↑", "Сумма ↓", "Статус"
            });
            comboBox1.SelectedIndex = 0;

      
            textBox1.MaxLength = 10;
            textBox1.KeyPress += (s, ev) => { if (!char.IsControl(ev.KeyChar) && !char.IsDigit(ev.KeyChar)) ev.Handled = true; };

     
            var lblSeller = new Label { Text = "Сотрудник:", Location = new Point(240, 573), AutoSize = true, Font = new Font("Microsoft Sans Serif", 12F) };
            cbSeller = new ComboBox { Location = new Point(340, 570), Size = new Size(180, 24), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Microsoft Sans Serif", 12F) };
            Controls.Add(lblSeller); Controls.Add(cbSeller); cbSeller.BringToFront();

            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT DISTINCT full_name FROM `User` WHERE role_id IN (2, 3) ORDER BY full_name", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        cbSeller.Items.Add("— Все сотрудники —");
                        while (rd.Read()) cbSeller.Items.Add(rd["full_name"].ToString());
                    }
                }
            }
            catch { cbSeller.Items.Add("— Все сотрудники —"); }
            cbSeller.SelectedIndex = 0;

            textBox1.Clear(); dtpFrom.Checked = false; dtpTo.Checked = false;
            checkBox1.Checked = false; checkBox2.Checked = false; checkBox3.Checked = false; checkBox4.Checked = false;
            currentPage = 1;

            button1.Click -= button1_Click; button1.Click += button1_Click;
            button2.Click -= button2_Click; button2.Click += button2_Click;
            button3.Click -= button3_Click; button3.Click += button3_Click;
            button4.Click -= button4_Click; button4.Click += button4_Click;

            dtpFrom.ValueChanged -= DtpFrom_ValueChanged; dtpFrom.ValueChanged += DtpFrom_ValueChanged;
            dtpTo.ValueChanged -= DtpTo_ValueChanged; dtpTo.ValueChanged += DtpTo_ValueChanged;
            comboBox1.SelectedIndexChanged -= ComboBox1_SelectedIndexChanged; comboBox1.SelectedIndexChanged += ComboBox1_SelectedIndexChanged;
            cbSeller.SelectedIndexChanged -= CbSeller_SelectedIndexChanged; cbSeller.SelectedIndexChanged += CbSeller_SelectedIndexChanged;

            btnFirst.Click -= BtnFirst_Click; btnFirst.Click += BtnFirst_Click;
            btnPrev.Click -= BtnPrev_Click; btnPrev.Click += BtnPrev_Click;
            btnNext.Click -= BtnNext_Click; btnNext.Click += BtnNext_Click;
            btnLast.Click -= BtnLast_Click; btnLast.Click += BtnLast_Click;

            button1.Enabled = false;
            dataGridView1.SelectionChanged -= DataGridView1_SelectionChanged; dataGridView1.SelectionChanged += DataGridView1_SelectionChanged;

            textBox1.TextChanged -= TextBox1_TextChanged; textBox1.TextChanged += TextBox1_TextChanged;
            checkBox1.CheckedChanged -= CheckBox_Changed; checkBox1.CheckedChanged += CheckBox_Changed;
            checkBox2.CheckedChanged -= CheckBox_Changed; checkBox2.CheckedChanged += CheckBox_Changed;
            checkBox3.CheckedChanged -= CheckBox_Changed; checkBox3.CheckedChanged += CheckBox_Changed;
            checkBox4.CheckedChanged -= CheckBox_Changed; checkBox4.CheckedChanged += CheckBox_Changed;

            LoadOrders();
        }

        private void DataGridView1_SelectionChanged(object sender, EventArgs e) { button1.Enabled = dataGridView1.SelectedRows.Count > 0; }
        private void ComboBox1_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 1; LoadOrders(); }
        private void CbSeller_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 1; LoadOrders(); }
        private void TextBox1_TextChanged(object sender, EventArgs e) { currentPage = 1; LoadOrders(); }
        private void CheckBox_Changed(object sender, EventArgs e) { currentPage = 1; LoadOrders(); }
        private void BtnFirst_Click(object sender, EventArgs e) { if (currentPage != 1) { currentPage = 1; LoadOrders(); } }
        private void BtnPrev_Click(object sender, EventArgs e) { if (currentPage > 1) { currentPage--; LoadOrders(); } }
        private void BtnNext_Click(object sender, EventArgs e) { if (currentPage < totalPages) { currentPage++; LoadOrders(); } }
        private void BtnLast_Click(object sender, EventArgs e) { if (currentPage < totalPages) { currentPage = totalPages; LoadOrders(); } }

        private static string ShortName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "";
            var parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0];
            if (parts.Length == 2) return $"{parts[0]} {parts[1][0]}.";
            return $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
        }

        private void DataGridView1_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (!IsHandleCreated || IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                if (dataGridView1?.IsDisposed == false && dataGridView1.Rows.Count > 0)
                {
                    dataGridView1.ClearSelection();
                    dataGridView1.CurrentCell = null;
                }
                button1.Enabled = false;
            }));
        }

        private void DtpFrom_ValueChanged(object sender, EventArgs e)
        {
            if (suppressDates) return;
            if (dtpFrom.Value.Date > DateTime.Today) { suppressDates = true; try { dtpFrom.Value = DateTime.Today; } finally { suppressDates = false; } }
            if (dtpFrom.Checked && dtpTo.Checked && dtpFrom.Value.Date > dtpTo.Value.Date) { suppressDates = true; try { dtpTo.Value = dtpFrom.Value; } finally { suppressDates = false; } }
            currentPage = 1; LoadOrders();
        }

        private void DtpTo_ValueChanged(object sender, EventArgs e)
        {
            if (suppressDates) return;
            if (dtpTo.Value.Date > DateTime.Today) { suppressDates = true; try { dtpTo.Value = DateTime.Today; } finally { suppressDates = false; } }
            if (dtpFrom.Checked && dtpTo.Checked && dtpTo.Value.Date < dtpFrom.Value.Date) { suppressDates = true; try { dtpFrom.Value = dtpTo.Value; } finally { suppressDates = false; } }
            currentPage = 1; LoadOrders();
        }

        private (string Where, List<MySqlParameter> Params) BuildOrdersFilter()
        {
            string where = "WHERE 1=1";
            var ps = new List<MySqlParameter>();

            string search = (textBox1.Text ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(search)) { where += " AND o.id = @num"; ps.Add(new MySqlParameter("@num", Convert.ToInt32(search))); }

            if (cbSeller.SelectedIndex > 0) { where += " AND u.full_name = @seller"; ps.Add(new MySqlParameter("@seller", cbSeller.SelectedItem.ToString())); }

            if (dtpFrom.Checked) { where += " AND o.order_date >= @d1"; ps.Add(new MySqlParameter("@d1", dtpFrom.Value.Date)); }
            if (dtpTo.Checked) { where += " AND o.order_date <= @d2"; ps.Add(new MySqlParameter("@d2", dtpTo.Value.Date)); }

            var statuses = new List<string>();
            if (checkBox1.Checked) statuses.Add("Новый");
            if (checkBox2.Checked) statuses.Add("Завершён");
            if (checkBox3.Checked) statuses.Add("Отменён");
            if (checkBox4.Checked) statuses.Add("В обработке");
            if (statuses.Count > 0)
            {
                var inParams = new List<string>();
                for (int i = 0; i < statuses.Count; i++) { var pn = "@s" + i; inParams.Add(pn); ps.Add(new MySqlParameter(pn, statuses[i])); }
                where += $" AND os.status_name IN ({string.Join(",", inParams)})";
            }
            return (where, ps);
        }

        private void LoadOrders()
        {
            try
            {
                using (var conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    var (where, ps) = BuildOrdersFilter();

                    using (var countCmd = new MySqlCommand("SELECT COUNT(*) FROM `Order` o JOIN Client c ON c.id = o.client_id JOIN `User` u ON u.id = o.user_id JOIN OrderStatus os ON os.id = o.status_id " + where, conn))
                    {
                        foreach (var p in ps) countCmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                        int total = Convert.ToInt32(countCmd.ExecuteScalar());
                        totalPages = Math.Max(1, (int)Math.Ceiling((double)total / pageSize));
                        if (currentPage > totalPages) currentPage = totalPages;
                        if (currentPage < 1) currentPage = 1;
                    }

                    string orderBy = "o.id DESC";
                    switch (comboBox1.SelectedIndex)
                    {
                        case 0: orderBy = "o.id DESC"; break;
                        case 1: orderBy = "o.order_date ASC"; break;
                        case 2: orderBy = "o.order_date DESC"; break;
                        case 3: orderBy = "c.full_name ASC"; break;
                        case 4: orderBy = "c.full_name DESC"; break;
                        case 5: orderBy = "o.total_cost ASC"; break;
                        case 6: orderBy = "o.total_cost DESC"; break;
                        case 7: orderBy = "os.status_name ASC"; break;
                    }

                    int offset = (currentPage - 1) * pageSize;
                    string sql = $@"
                        SELECT o.id AS '№ заказа', o.order_date AS 'Дата', 
                               c.full_name AS 'Клиент', u.full_name AS 'Продавец', 
                               os.status_name AS 'Статус', o.total_cost AS 'Сумма'
                        FROM `Order` o
                        JOIN Client c ON c.id = o.client_id
                        JOIN `User` u ON u.id = o.user_id
                        JOIN OrderStatus os ON os.id = o.status_id
                        {where} ORDER BY {orderBy} LIMIT {pageSize} OFFSET {offset}";

                    using (var adapter = new MySqlDataAdapter(sql, conn))
                    {
                        foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value);
                        var table = new DataTable();
                        adapter.Fill(table);

                        if (table.Columns.Contains("Клиент") && table.Columns.Contains("Продавец"))
                        {
                            foreach (DataRow row in table.Rows)
                            {
                                row["Клиент"] = ShortName(row["Клиент"]?.ToString() ?? "");
                                row["Продавец"] = ShortName(row["Продавец"]?.ToString() ?? "");
                            }
                        }
                        GridHelper.Bind(dataGridView1, table);
                        dataGridView1.AutoResizeColumns();
                    }

                    if (dataGridView1.Rows.Count > 0) { dataGridView1.ClearSelection(); dataGridView1.CurrentCell = null; }
                    button1.Enabled = false;

                    lblPageInfo.Text = $"Стр. {currentPage} из {totalPages}";
                    btnFirst.Enabled = btnPrev.Enabled = currentPage > 1;
                    btnNext.Enabled = btnLast.Enabled = currentPage < totalPages;
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка чтения заказов:\n" + ex.Message); }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0) return;
            if (!int.TryParse(dataGridView1.SelectedRows[0].Cells["№ заказа"].Value?.ToString(), out var orderId))
            { Msg.Warning("Не удалось определить номер заказа."); return; }

            var pm = new prosmotr_zakaza(orderId, returnRole, this);
            this.Hide();
            pm.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            textBox1.Clear();
            dtpFrom.Checked = false; dtpTo.Checked = false;
            checkBox1.Checked = false; checkBox2.Checked = false; checkBox3.Checked = false; checkBox4.Checked = false;
            comboBox1.SelectedIndex = 0;
            cbSeller.SelectedIndex = 0;
            currentPage = 1;
            LoadOrders();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                var (where, ps) = BuildOrdersFilter();
                var kpi = GetKpi(where, ps);
                if (kpi.Orders == 0) { Msg.Warning("Нет данных для отчёта по выбранным фильтрам."); return; }

                var topProducts = GetTopProducts(where, ps, 10);
                var categories = GetCategoriesBreakdown(where, ps);
                var statuses = GetStatusBreakdown(where, ps);
                var months = GetMonthlyTrend(where, ps);

                using (var sfd = new SaveFileDialog
                {
                    Filter = "Excel (*.xls)|*.xls|Все файлы (*.*)|*.*",
                    FileName = "Отчет_по_продажам_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xls",
                    Title = "Сохранить аналитический отчёт в Excel"
                })
                {
                    if (sfd.ShowDialog() != DialogResult.OK) return;
                    string html = BuildSalesReportHtml(kpi, topProducts, categories, statuses, months);
                    File.WriteAllText(sfd.FileName, html, new UTF8Encoding(true));
                    if (Msg.Confirm("Отчёт сохранён:\n" + sfd.FileName + "\n\nОткрыть его сейчас?"))
                        System.Diagnostics.Process.Start(sfd.FileName);
                }
            }
            catch (Exception ex) { Msg.Error("Ошибка экспорта:\n" + ex.Message); }
        }

        private class KpiData { public int Orders; public decimal Total; public int Items; public decimal Avg => Orders > 0 ? Total / Orders : 0m; }

        private KpiData GetKpi(string where, List<MySqlParameter> ps)
        {
            var result = new KpiData();
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new MySqlCommand("SELECT COUNT(*) AS cnt, IFNULL(SUM(o.total_cost),0) AS total FROM `Order` o JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id " + where, conn))
                {
                    foreach (var p in ps) cmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                    using (var rd = cmd.ExecuteReader()) { if (rd.Read()) { result.Orders = Convert.ToInt32(rd["cnt"]); result.Total = Convert.ToDecimal(rd["total"]); } }
                }
                using (var cmd = new MySqlCommand("SELECT IFNULL(SUM(oi.quantity),0) AS items FROM OrderItem oi JOIN `Order` o ON o.id = oi.order_id JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id " + where, conn))
                {
                    foreach (var p in ps) cmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                    result.Items = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            return result;
        }

        private DataTable GetTopProducts(string where, List<MySqlParameter> ps, int limit)
        {
            var t = new DataTable();
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = $"SELECT p.name AS product, IFNULL(cat.category_name,'—') AS category, SUM(oi.quantity) AS qty, SUM(oi.total_cost) AS revenue FROM OrderItem oi JOIN Product p ON p.id = oi.product_id LEFT JOIN Category cat ON cat.id = p.category_id JOIN `Order` o ON o.id = oi.order_id JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id {where} GROUP BY p.id, p.name, cat.category_name ORDER BY revenue DESC LIMIT {limit}";
                using (var adapter = new MySqlDataAdapter(sql, conn)) { foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value); adapter.Fill(t); }
            }
            return t;
        }

        private DataTable GetCategoriesBreakdown(string where, List<MySqlParameter> ps)
        {
            var t = new DataTable();
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = $"SELECT IFNULL(cat.category_name,'— Без категории —') AS category, SUM(oi.quantity) AS qty, SUM(oi.total_cost) AS revenue FROM OrderItem oi JOIN Product p ON p.id = oi.product_id LEFT JOIN Category cat ON cat.id = p.category_id JOIN `Order` o ON o.id = oi.order_id JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id {where} GROUP BY cat.id, cat.category_name ORDER BY revenue DESC";
                using (var adapter = new MySqlDataAdapter(sql, conn)) { foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value); adapter.Fill(t); }
            }
            return t;
        }

        private DataTable GetStatusBreakdown(string where, List<MySqlParameter> ps)
        {
            var t = new DataTable();
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = $"SELECT os.status_name AS status, COUNT(*) AS cnt, IFNULL(SUM(o.total_cost),0) AS total FROM `Order` o JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id {where} GROUP BY os.id, os.status_name ORDER BY cnt DESC";
                using (var adapter = new MySqlDataAdapter(sql, conn)) { foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value); adapter.Fill(t); }
            }
            return t;
        }

        private DataTable GetMonthlyTrend(string where, List<MySqlParameter> ps)
        {
            var t = new DataTable();
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = $"SELECT DATE_FORMAT(o.order_date, '%Y-%m') AS ym, COUNT(*) AS cnt, IFNULL(SUM(o.total_cost),0) AS total FROM `Order` o JOIN Client c ON c.id = o.client_id JOIN OrderStatus os ON os.id = o.status_id {where} GROUP BY ym ORDER BY ym ASC";
                using (var adapter = new MySqlDataAdapter(sql, conn)) { foreach (var p in ps) adapter.SelectCommand.Parameters.AddWithValue(p.ParameterName, p.Value); adapter.Fill(t); }
            }
            return t;
        }

        private string BuildSalesReportHtml(KpiData kpi, DataTable topProducts, DataTable categories, DataTable statuses, DataTable months)
        {
            var sb = new StringBuilder();
            var ru = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");

            sb.AppendLine("<html xmlns:x=\"urn:schemas-microsoft-com:office:excel\"><head><meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\">");
            sb.AppendLine("<!--[if gte mso 9]><xml><x:ExcelWorkbook><x:ExcelWorksheets><x:ExcelWorksheet><x:Name>Отчёт по продажам</x:Name><x:WorksheetOptions><x:DisplayGridlines/></x:WorksheetOptions></x:ExcelWorksheet></x:ExcelWorksheets></x:ExcelWorkbook></xml><![endif]-->");
            sb.AppendLine("<style>body { font-family: 'Calibri', Arial, sans-serif; font-size: 11pt; } table { border-collapse: collapse; } th { background-color: #4F81BD; color: #FFFFFF; padding: 8px 10px; border: 1px solid #385D8A; text-align: center; font-weight: bold; font-size: 10pt; } td { padding: 6px 10px; border: 1px solid #B8CCE4; } .title { font-size: 22pt; font-weight: bold; color: #1F3864; padding: 10px 4px; text-align: center; } .subtitle { font-size: 10pt; color: #555; padding: 2px 4px; text-align: center; } .section { font-size: 14pt; font-weight: bold; color: #1F3864; padding: 15px 4px 8px 4px; border-bottom: 2px solid #4F81BD; } .kpi-label { background-color: #4F81BD; color: #FFFFFF; padding: 12px; font-size: 10pt; text-align: center; border: 1px solid #385D8A; } .kpi-value { padding: 20px; font-size: 18pt; font-weight: bold; color: #1F3864; text-align: center; border: 1px solid #B8CCE4; background-color: #F2F7FB; } .num { text-align: right; } .center { text-align: center; } .zebra { background-color: #F7FAFC; }</style></head><body><table><colgroup>");
            for (int i = 0; i < 12; i++) sb.AppendLine("<col width=\"65\">");
            sb.AppendLine("</colgroup>");

            sb.AppendLine("<tr><td colspan=\"12\" class=\"title\">Аналитический отчёт по продажам</td></tr>");

            string periodStr = "за всё время";
            if (dtpFrom.Checked && dtpTo.Checked) periodStr = $"с {dtpFrom.Value:dd.MM.yyyy} по {dtpTo.Value:dd.MM.yyyy}";
            else if (dtpFrom.Checked) periodStr = $"с {dtpFrom.Value:dd.MM.yyyy}";
            else if (dtpTo.Checked) periodStr = $"по {dtpTo.Value:dd.MM.yyyy}";

            sb.AppendLine($"<tr><td colspan=\"12\" class=\"subtitle\">Период: {periodStr}</td></tr>");
            sb.AppendLine($"<tr><td colspan=\"12\" class=\"subtitle\">Сформирован: {DateTime.Now:dd.MM.yyyy HH:mm}</td></tr>");

            var filterInfo = new List<string>();
            var st = new List<string>();
            if (checkBox1.Checked) st.Add("Новый"); if (checkBox2.Checked) st.Add("Завершён");
            if (checkBox3.Checked) st.Add("Отменён"); if (checkBox4.Checked) st.Add("В обработке");
            if (st.Count > 0) filterInfo.Add("статусы: " + string.Join(", ", st));
            if (cbSeller.SelectedIndex > 0) filterInfo.Add($"сотрудник: «{cbSeller.SelectedItem}»");
            if (filterInfo.Count > 0) sb.AppendLine($"<tr><td colspan=\"12\" class=\"subtitle\">Доп. фильтры: {string.Join(" | ", filterInfo)}</td></tr>");

            sb.AppendLine("<tr><td colspan=\"12\" style=\"height:15px;border:none;\"></td></tr>");
            sb.AppendLine("<tr><td colspan=\"3\" class=\"kpi-label\">ВЫРУЧКА</td><td colspan=\"3\" class=\"kpi-label\">ЗАКАЗОВ</td><td colspan=\"3\" class=\"kpi-label\">СРЕДНИЙ ЧЕК</td><td colspan=\"3\" class=\"kpi-label\">ПРОДАНО ЕДИНИЦ</td></tr>");
            sb.AppendLine($"<tr><td colspan=\"3\" class=\"kpi-value\">{kpi.Total.ToString("N2", ru)} ₽</td><td colspan=\"3\" class=\"kpi-value\">{kpi.Orders}</td><td colspan=\"3\" class=\"kpi-value\">{kpi.Avg.ToString("N2", ru)} ₽</td><td colspan=\"3\" class=\"kpi-value\">{kpi.Items}</td></tr>");
            sb.AppendLine("<tr><td colspan=\"12\" style=\"height:20px;border:none;\"></td></tr>");

            sb.AppendLine("<tr><td colspan=\"12\" class=\"section\">Топ-10 товаров по выручке</td></tr>");
            sb.AppendLine("<tr><th>#</th><th colspan=\"4\">Товар</th><th colspan=\"3\">Категория</th><th>Кол-во</th><th colspan=\"2\">Выручка</th><th>Доля</th></tr>");
            int rank = 0;
            foreach (DataRow row in topProducts.Rows)
            {
                rank++;
                decimal rev = row["revenue"] == DBNull.Value ? 0m : Convert.ToDecimal(row["revenue"]);
                decimal share = kpi.Total > 0 ? (rev / kpi.Total * 100m) : 0m;
                string cls = rank % 2 == 0 ? " class=\"zebra\"" : "";
                sb.AppendLine($"<tr{cls}><td class=\"center\">{rank}</td><td colspan=\"4\">{EscapeHtml(row["product"].ToString())}</td><td colspan=\"3\">{EscapeHtml(row["category"].ToString())}</td><td class=\"center\">{row["qty"]}</td><td colspan=\"2\" class=\"num\">{rev.ToString("N2", ru)}</td><td class=\"center\">{share:F1}%</td></tr>");
            }
            sb.AppendLine("<tr><td colspan=\"12\" style=\"height:20px;border:none;\"></td></tr>");

            sb.AppendLine("<tr><td colspan=\"12\" class=\"section\">Выручка по категориям</td></tr>");
            sb.AppendLine("<tr><th colspan=\"4\">Категория</th><th colspan=\"3\">Продано единиц</th><th colspan=\"3\">Выручка</th><th colspan=\"2\">Доля</th></tr>");
            int catIndex = 0;
            foreach (DataRow row in categories.Rows)
            {
                catIndex++;
                decimal rev = row["revenue"] == DBNull.Value ? 0m : Convert.ToDecimal(row["revenue"]);
                decimal share = kpi.Total > 0 ? (rev / kpi.Total * 100m) : 0m;
                string cls = catIndex % 2 == 0 ? " class=\"zebra\"" : "";
                sb.AppendLine($"<tr{cls}><td colspan=\"4\">{EscapeHtml(row["category"].ToString())}</td><td colspan=\"3\" class=\"center\">{row["qty"]}</td><td colspan=\"3\" class=\"num\">{rev.ToString("N2", ru)}</td><td colspan=\"2\" class=\"center\">{share:F1}%</td></tr>");
            }
            sb.AppendLine("<tr><td colspan=\"12\" style=\"height:20px;border:none;\"></td></tr>");

            sb.AppendLine("<tr><td colspan=\"12\" class=\"section\">Распределение заказов по статусам</td></tr>");
            sb.AppendLine("<tr><th colspan=\"4\">Статус</th><th colspan=\"3\">Заказов</th><th colspan=\"3\">Сумма</th><th colspan=\"2\">Доля</th></tr>");
            int stIndex = 0;
            foreach (DataRow row in statuses.Rows)
            {
                stIndex++;
                int cnt = Convert.ToInt32(row["cnt"]);
                decimal total = row["total"] == DBNull.Value ? 0m : Convert.ToDecimal(row["total"]);
                decimal share = kpi.Orders > 0 ? ((decimal)cnt / kpi.Orders * 100m) : 0m;
                string cls = stIndex % 2 == 0 ? " class=\"zebra\"" : "";
                sb.AppendLine($"<tr{cls}><td colspan=\"4\">{EscapeHtml(row["status"].ToString())}</td><td colspan=\"3\" class=\"center\">{cnt}</td><td colspan=\"3\" class=\"num\">{total.ToString("N2", ru)}</td><td colspan=\"2\" class=\"center\">{share:F1}%</td></tr>");
            }
            sb.AppendLine("<tr><td colspan=\"12\" style=\"height:20px;border:none;\"></td></tr>");

            sb.AppendLine("<tr><td colspan=\"12\" class=\"section\">Динамика продаж по месяцам</td></tr>");
            sb.AppendLine("<tr><th colspan=\"4\">Месяц</th><th colspan=\"4\">Заказов</th><th colspan=\"4\">Выручка</th></tr>");
            int mIndex = 0;
            foreach (DataRow row in months.Rows)
            {
                mIndex++;
                string ym = row["ym"].ToString();
                string monthLabel = ym;
                DateTime dt;
                if (DateTime.TryParseExact(ym + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                {
                    monthLabel = dt.ToString("MMMM yyyy", ru);
                    if (monthLabel.Length > 0) monthLabel = char.ToUpper(monthLabel[0]) + monthLabel.Substring(1);
                }
                decimal total = row["total"] == DBNull.Value ? 0m : Convert.ToDecimal(row["total"]);
                string cls = mIndex % 2 == 0 ? " class=\"zebra\"" : "";
                sb.AppendLine($"<tr{cls}><td colspan=\"4\">{EscapeHtml(monthLabel)}</td><td colspan=\"4\" class=\"center\">{row["cnt"]}</td><td colspan=\"4\" class=\"num\">{total.ToString("N2", ru)}</td></tr>");
            }
            sb.AppendLine("</table></body></html>");
            return sb.ToString();
        }

        private static string EscapeHtml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (returnRole == "tovaroved") new tovaroved().Show();
            else new prodavec().Show();
            this.Close();
        }

        private void label2_Click(object sender, EventArgs e) { }
    }
}