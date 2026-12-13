using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace prak
{
    public partial class prosmotr_tovarov : BaseForm
    {
        public prosmotr_tovarov()
        {
            InitializeComponent();
            Load += prosmotr_tovarov_Load;

            // Ограничение на ввод в поиск
            textBox1.MaxLength = 50;
            textBox1.KeyPress += (s, ev) => {
                char c = ev.KeyChar;
                if (char.IsControl(c)) return;
                if (!((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё' || c == ' ' || c == '-'))
                    ev.Handled = true;
            };
        }

        private void prosmotr_tovarov_Load(object sender, EventArgs e)
        {
            LoadCategories();
            SetupSortCombo();

            textBox1.TextChanged += (s, ev) => LoadProducts();
            comboBox1.SelectedIndexChanged += (s, ev) => LoadProducts();
            comboBox2.SelectedIndexChanged += (s, ev) => LoadProducts();

            LoadProducts();
        }

        private void LoadCategories()
        {
            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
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
            comboBox2.Items.AddRange(new object[] { "По умолчанию", "Цена ↑", "Цена ↓", "Название А-Я", "Количество ↑" });
            comboBox2.SelectedIndex = 0;
        }

        // =========================================================
        // ЗАДАНИЕ 05: Отрисовка карточек товаров
        // =========================================================
        private void LoadProducts()
        {
            flpProducts.Controls.Clear();

            try
            {
                using (var conn = new MySqlConnection(DbHelper.GetConnectionString()))
                {
                    conn.Open();
                    string where = "WHERE 1=1";
                    var ps = new System.Collections.Generic.List<MySqlParameter>();

                    if (!string.IsNullOrWhiteSpace(textBox1?.Text))
                    {
                        where += " AND p.name LIKE @q";
                        ps.Add(new MySqlParameter("@q", "%" + textBox1.Text.Trim() + "%"));
                    }

                    int catFilter = 0;
                    if (comboBox1?.SelectedValue != null)
                        int.TryParse(comboBox1.SelectedValue.ToString(), out catFilter);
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
                        case 4: orderBy = "p.quantity ASC"; break;
                    }

                    // Подтягиваем данные + производителя из таблицы Supplier
                    string sql = $@"
                        SELECT p.name, p.description, p.quantity, p.price, p.image, 
                               IFNULL(s.name, 'Не указан') AS supplier
                        FROM Product p
                        LEFT JOIN Supplier s ON p.supplier_id = s.id
                        {where} 
                        ORDER BY {orderBy}";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        foreach (var p in ps) cmd.Parameters.AddWithValue(p.ParameterName, p.Value);

                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                // 1. Расчет скидки (по заданию)
                                int qty = Convert.ToInt32(rd["quantity"]);
                                int discount = 0;
                                if (qty > 1000) discount = 20;
                                else if (qty > 500) discount = 15;
                                else if (qty > 200) discount = 10;

                                // 2. Создаем саму карточку (Panel)
                                Panel card = new Panel
                                {
                                    Width = flpProducts.Width - 40,
                                    Height = 140,
                                    BorderStyle = BorderStyle.FixedSingle,
                                    BackColor = Color.White,
                                    Margin = new Padding(0, 0, 0, 10) // Отступ снизу
                                };

                                // 3. Левая колонка: Фото
                                PictureBox pb = new PictureBox
                                {
                                    Width = 120,
                                    Height = 120,
                                    Location = new Point(10, 10),
                                    SizeMode = PictureBoxSizeMode.Zoom,
                                    BorderStyle = BorderStyle.FixedSingle
                                };

                                string imgPath = Path.Combine(Application.StartupPath, "Images", rd["image"]?.ToString() ?? "");
                                if (File.Exists(imgPath))
                                {
                                    using (var fs = new FileStream(imgPath, FileMode.Open, FileAccess.Read))
                                        pb.Image = Image.FromStream(fs);
                                }
                                else
                                {
                                    // Заглушка, если нет фото (рисуем серый фон и текст)
                                    Bitmap bmp = new Bitmap(120, 120);
                                    using (Graphics g = Graphics.FromImage(bmp))
                                    {
                                        g.Clear(Color.LightGray);
                                        g.DrawString("Нет фото", new Font("Arial", 12), Brushes.DimGray, 25, 50);
                                    }
                                    pb.Image = bmp;
                                }

                                // 4. Центральная колонка: Информация
                                Label lblInfo = new Label
                                {
                                    Location = new Point(145, 10),
                                    Width = card.Width - 250,
                                    Height = 120,
                                    Font = new Font("Microsoft Sans Serif", 11F)
                                };
                                // Форматируем текст как на макете
                                lblInfo.Text = $"Наименование: {rd["name"]}\n" +
                                               $"Описание: {rd["description"]}\n" +
                                               $"Производитель: {rd["supplier"]}\n" +
                                               $"Цена: {rd["price"]} руб.";

                                // 5. Правая колонка: Скидка
                                Label lblDiscount = new Label
                                {
                                    Location = new Point(card.Width - 90, 50),
                                    Width = 80,
                                    Height = 40,
                                    Font = new Font("Microsoft Sans Serif", 14F, FontStyle.Bold),
                                    ForeColor = Color.DarkRed,
                                    TextAlign = ContentAlignment.MiddleCenter,
                                    BorderStyle = BorderStyle.FixedSingle,
                                    BackColor = Color.LightYellow
                                };

                                if (discount > 0)
                                    lblDiscount.Text = $"-{discount}%";
                                else
                                {
                                    lblDiscount.Text = "0%";
                                    lblDiscount.ForeColor = Color.Gray;
                                    lblDiscount.BackColor = Color.WhiteSmoke;
                                }

                                // 6. Собираем карточку
                                card.Controls.Add(pb);
                                card.Controls.Add(lblInfo);
                                card.Controls.Add(lblDiscount);

                                // 7. Добавляем на форму
                                flpProducts.Controls.Add(card);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Error("Ошибка загрузки товаров:\n" + ex.Message);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            new prodavec().Show();
            this.Close();
        }

        private void label3_Click(object sender, EventArgs e) { }
    }
}