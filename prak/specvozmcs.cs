using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class specvozmcs : Form
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=drawing_shop_db;Uid=root;Pwd=root;CharSet=utf8mb4;";

        private const string ServerOnlyConnectionString =
            "Server=localhost;Port=3306;Uid=root;Pwd=Root123;CharSet=utf8mb4;";

        private static readonly string[] Tables =
        {
            "Role", "OrderStatus", "Category", "User", "Client", "Product", "Order", "OrderItem"
        };

        public specvozmcs()
        {
            InitializeComponent();
            Load += specvozmcs_Load;
        }

        private void specvozmcs_Load(object sender, EventArgs e)
        {
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.Items.Clear();
            comboBox1.Items.AddRange(Tables);
            comboBox1.SelectedIndex = -1; 

            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.Items.Clear();
            comboBox2.Items.AddRange(Tables);
            comboBox2.SelectedIndex = -1; 

            button1.Click -= button1_Click; button1.Click += button1_Click;
            button2.Click -= button2_Click; button2.Click += button2_Click;
            button3.Click -= button3_Click; button3.Click += button3_Click;
            button4.Click -= button4_Click; button4.Click += button4_Click;
            button5.Click -= button5_Click; button5.Click += button5_Click;
        }

        private void button1_Click(object sender, EventArgs e) 
        {
            if (comboBox1.SelectedItem == null) { Msg.Warning("Выберите таблицу для импорта."); return; }
            string table = comboBox1.SelectedItem.ToString();

            using (var ofd = new OpenFileDialog { Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*", Title = $"Импорт в таблицу «{table}»" })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;
                if (ParseCsv(ofd.FileName).Count < 2) { Msg.Warning("В файле нет данных."); return; }
                if (!Msg.Confirm($"Импортировать «{Path.GetFileName(ofd.FileName)}» в таблицу «{table}»?\nВсе текущие данные будут заменены.")) return;

                try
                {
                    using (var conn = new MySqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var tx = conn.BeginTransaction())
                        {
                            try
                            {
                                Exec(conn, tx, "SET FOREIGN_KEY_CHECKS = 0");
                                Exec(conn, tx, $"DELETE FROM `{table}`");
                                ImportCsvIntoTable(conn, tx, table, ofd.FileName);
                                Exec(conn, tx, "SET FOREIGN_KEY_CHECKS = 1");
                                tx.Commit();
                                Msg.Success($"Таблица «{table}» импортирована.");
                            }
                            catch
                            {
                                tx.Rollback();
                                throw;
                            }
                        }
                    }
                }
                catch (Exception ex) { Msg.Error("Ошибка импорта:\n" + ex.Message); }
            }
        }

        private void button2_Click(object sender, EventArgs e) 
        {
            if (comboBox2.SelectedItem == null) { Msg.Warning("Выберите таблицу для экспорта."); return; }
            string table = comboBox2.SelectedItem.ToString();

            using (var sfd = new SaveFileDialog { Filter = "CSV файлы (*.csv)|*.csv", FileName = $"{table}_{DateTime.Now:yyyyMMdd_HHmmss}.csv" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    ExportTableToCsv(table, sfd.FileName);
                    Msg.Success($"Таблица «{table}» экспортирована.");
                }
                catch (Exception ex) { Msg.Error("Ошибка экспорта:\n" + ex.Message); }
            }
        }

        private void button3_Click(object sender, EventArgs e) 
        {
            using (var fbd = new FolderBrowserDialog { Description = "Выберите папку для бэкапа" })
            {
                if (fbd.ShowDialog() != DialogResult.OK) return;
                string dir = Path.Combine(fbd.SelectedPath, "backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                try
                {
                    Directory.CreateDirectory(dir);
                    foreach (var t in Tables)
                        ExportTableToCsv(t, Path.Combine(dir, t + ".csv"));
                    Msg.Success($"Резервная копия создана:\n{dir}");
                }
                catch (Exception ex) { Msg.Error("Ошибка бэкапа:\n" + ex.Message); }
            }
        }

        private void button4_Click(object sender, EventArgs e) 
        {
            using (var fbd = new FolderBrowserDialog { Description = "Выберите папку с бэкапом" })
            {
                if (fbd.ShowDialog() != DialogResult.OK) return;
                var missing = Tables.Where(t => !File.Exists(Path.Combine(fbd.SelectedPath, t + ".csv"))).ToList();
                if (missing.Count > 0) { Msg.Warning("В папке нет файлов:\n" + string.Join(", ", missing)); return; }
                if (!Msg.Confirm("Восстановить БД? Текущие данные удалятся!")) return;

                try
                {
                    using (var conn = new MySqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var tx = conn.BeginTransaction())
                        {
                            try
                            {
                                Exec(conn, tx, "SET FOREIGN_KEY_CHECKS = 0");
                                foreach (var t in Tables)
                                {
                                    Exec(conn, tx, $"DELETE FROM `{t}`");
                                    ImportCsvIntoTable(conn, tx, t, Path.Combine(fbd.SelectedPath, t + ".csv"));
                                }
                                Exec(conn, tx, "SET FOREIGN_KEY_CHECKS = 1");
                                tx.Commit();
                            }
                            catch
                            {
                                tx.Rollback();
                                throw;
                            }
                        }
                    }
                    Msg.Success("База данных восстановлена.");
                }
                catch (Exception ex) { Msg.Error("Ошибка восстановления:\n" + ex.Message); }
            }
        }

        private void button5_Click(object sender, EventArgs e) 
        {
            new administrator().Show();
            this.Close();
        }

        private void button6_Click(object sender, EventArgs e) 
        {
            if (!Msg.Confirm("⚡ ЭКСТРЕННОЕ ВОССТАНОВЛЕНИЕ БД?\nСуществующие данные не удалятся.")) return;

            try
            {
                using (var conn = new MySqlConnection(ServerOnlyConnectionString))
                {
                    conn.Open();
                    ExecServer(conn, "CREATE DATABASE IF NOT EXISTS `drawing_shop_db`");
                    conn.ChangeDatabase("drawing_shop_db");

                    string[] ddl = {
                        "CREATE TABLE IF NOT EXISTS Role (id INT AUTO_INCREMENT PRIMARY KEY, permissions VARCHAR(100)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS `User` (id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(150), login VARCHAR(100) UNIQUE, password VARCHAR(255), role_id INT, FOREIGN KEY (role_id) REFERENCES Role(id)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS Client (id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(150), phone VARCHAR(30)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS OrderStatus (id INT AUTO_INCREMENT PRIMARY KEY, status_name VARCHAR(50)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS Category (id INT AUTO_INCREMENT PRIMARY KEY, category_name VARCHAR(100)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS Product (id INT AUTO_INCREMENT PRIMARY KEY, category_id INT, name VARCHAR(255), description TEXT, quantity INT, price DECIMAL(10,2), image VARCHAR(255), FOREIGN KEY (category_id) REFERENCES Category(id)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS `Order` (id INT AUTO_INCREMENT PRIMARY KEY, order_date DATE, user_id INT, status_id INT, total_cost DECIMAL(10,2), client_id INT, FOREIGN KEY (user_id) REFERENCES `User`(id), FOREIGN KEY (status_id) REFERENCES OrderStatus(id), FOREIGN KEY (client_id) REFERENCES Client(id)) ENGINE=InnoDB",
                        "CREATE TABLE IF NOT EXISTS OrderItem (id INT AUTO_INCREMENT PRIMARY KEY, product_id INT, quantity INT, total_cost DECIMAL(10,2), order_id INT, FOREIGN KEY (product_id) REFERENCES Product(id), FOREIGN KEY (order_id) REFERENCES `Order`(id) ON DELETE CASCADE) ENGINE=InnoDB"
                    };
                    foreach (var sql in ddl)
                        ExecServer(conn, sql);

                    ExecServer(conn, "INSERT IGNORE INTO Role (id, permissions) VALUES (1,'Администратор'),(2,'Товаровед'),(3,'Продавец')");
                    ExecServer(conn, "INSERT IGNORE INTO OrderStatus (id, status_name) VALUES (1,'Новый'),(2,'В обработке'),(3,'Завершён'),(4,'Отменён')");
                    ExecServer(conn, "INSERT IGNORE INTO Category (id, category_name) VALUES (1,'Карандаши'),(2,'Краски'),(3,'Кисти'),(4,'Бумага'),(5,'Наборы')");
                    ExecServer(conn, "INSERT IGNORE INTO `User` (id, full_name, login, password, role_id) VALUES (1,'Админ','admin','1234',1),(2,'Товаровед','tovaroved','1234',2),(3,'Продавец','prodavec','1234',3)");
                }
                Msg.Success("Экстренное восстановление завершено!\nВход: admin / 1234");
            }
            catch (Exception ex) { Msg.Error("Ошибка:\n" + ex.Message); }
        }

        private class ImportReport { public int Inserted; }

        private void Exec(MySqlConnection conn, MySqlTransaction tx, string sql)
        {
            using (var cmd = new MySqlCommand(sql, conn, tx)) cmd.ExecuteNonQuery();
        }

        private static void ExecServer(MySqlConnection conn, string sql)
        {
            using (var cmd = new MySqlCommand(sql, conn)) cmd.ExecuteNonQuery();
        }

        private void ExportTableToCsv(string table, string filePath)
        {
            using (var conn = new MySqlConnection(ConnectionString))
            {
                conn.Open();
                var adapter = new MySqlDataAdapter($"SELECT * FROM `{table}`", conn);
                var dt = new DataTable();
                adapter.Fill(dt);

                var sb = new StringBuilder();
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    sb.Append(dt.Columns[i].ColumnName);
                    if (i < dt.Columns.Count - 1) sb.Append(';');
                }
                sb.AppendLine();

                foreach (DataRow row in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        sb.Append(EscapeCsv(row[i] == DBNull.Value ? "" : row[i].ToString()));
                        if (i < dt.Columns.Count - 1) sb.Append(';');
                    }
                    sb.AppendLine();
                }
                File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
            }
        }

        private ImportReport ImportCsvIntoTable(MySqlConnection conn, MySqlTransaction tx, string table, string filePath)
        {
            var report = new ImportReport();
            var rows = ParseCsv(filePath);
            if (rows.Count < 2) return report;

            var headers = rows[0].Select(h => (h ?? "").Trim().TrimStart('\uFEFF')).ToArray();
            var dataRows = rows.Skip(1).Where(r => r.Length > 0 && r.Any(c => !string.IsNullOrEmpty(c))).ToList();
            if (dataRows.Count == 0) return report;

            string cols = string.Join(",", headers.Select(h => $"`{h}`"));
            string paramsList = string.Join(",", headers.Select((_, i) => $"@p{i}"));
            string sql = $"INSERT INTO `{table}` ({cols}) VALUES ({paramsList})";

            foreach (var row in dataRows)
            {
                using (var cmd = new MySqlCommand(sql, conn, tx))
                {
                    for (int i = 0; i < headers.Length; i++)
                    {
                        string v = i < row.Length ? row[i] : "";
                        cmd.Parameters.AddWithValue($"@p{i}", string.IsNullOrWhiteSpace(v) ? (object)DBNull.Value : v.Trim());
                    }
                    cmd.ExecuteNonQuery();
                    report.Inserted++;
                }
            }
            return report;
        }

        private List<string[]> ParseCsv(string path)
        {
            var result = new List<string[]>();
            if (!File.Exists(path)) return result;

            var text = File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF');
            if (text.StartsWith("sep=", StringComparison.OrdinalIgnoreCase))
            {
                int nl = text.IndexOf('\n');
                if (nl >= 0) text = text.Substring(nl + 1);
            }

            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (var line in lines)
            {
                if (string.IsNullOrEmpty(line)) continue;
                result.Add(ParseCsvLine(line));
            }
            return result;
        }

        private string[] ParseCsvLine(string line)
        {
            var fields = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else current.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ';') { fields.Add(current.ToString()); current.Clear(); }
                    else current.Append(c);
                }
            }
            fields.Add(current.ToString());
            return fields.ToArray();
        }

        private string EscapeCsv(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            if (v.Contains(";") || v.Contains("\"") || v.Contains("\n") || v.Contains("\r"))
                return "\"" + v.Replace("\"", "\"\"") + "\"";
            return v;
        }
    }
}