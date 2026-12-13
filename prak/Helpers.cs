using System;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace prak
{
    public static class Msg
    {
        public static void Success(string text, string title = "Успех") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Error(string text, string title = "Ошибка") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static void Warning(string text, string title = "Внимание") =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Confirm(string text, string title = "Подтверждение") =>
            MessageBox.Show(text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    public static class CurrentUser
    {
        public static int Id { get; set; } = 3;
        public static string FullName { get; set; } = "Сидоров Сидор Сидорович";
        public static string Role { get; set; } = "Продавец";
    }

    // ⚠️ Было: Validate — конфликт с Control.Validate()
    // Теперь: InputValidator
    public static class InputValidator
    {
        public static bool NotEmpty(string s, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                Msg.Warning($"Поле «{fieldName}» не заполнено.");
                return false;
            }
            return true;
        }

        public static bool LengthBetween(string s, int min, int max, string fieldName)
        {
            s = s ?? "";
            if (s.Length < min || s.Length > max)
            {
                Msg.Warning($"Длина «{fieldName}» должна быть от {min} до {max} символов.");
                return false;
            }
            return true;
        }

        public static bool IsPhone(string s)
        {
            var digits = Regex.Replace(s ?? "", @"\D", "");
            if (digits.Length < 10 || digits.Length > 15)
            {
                Msg.Warning("Телефон должен содержать 10–15 цифр.");
                return false;
            }
            return true;
        }

        public static bool IsPositiveInt(string s, out int value, string fieldName)
        {
            if (!int.TryParse(s, out value) || value < 0)
            {
                Msg.Warning($"«{fieldName}» должно быть целым неотрицательным числом.");
                return false;
            }
            return true;
        }

        public static bool IsPositiveDecimal(string s, out decimal value, string fieldName)
        {
            if (!decimal.TryParse(s, out value) || value <= 0)
            {
                Msg.Warning($"«{fieldName}» должно быть положительным числом.");
                return false;
            }
            return true;
        }

        public static bool LoginValid(string s)
        {
            if (!Regex.IsMatch(s ?? "", @"^[a-zA-Z0-9_]{3,50}$"))
            {
                Msg.Warning("Логин: 3–50 символов, только латиница, цифры и «_».");
                return false;
            }
            return true;
        }

        public static bool PasswordValid(string s)
        {
            if ((s ?? "").Length < 4)
            {
                Msg.Warning("Пароль должен быть не короче 4 символов.");
                return false;
            }
            return true;
        }
    }

    public static class GridHelper
    {
        /// <summary>Единые настройки таблицы (без пустой строки, без выделения, без мультивыбора).</summary>
        public static void Setup(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;   // ← убирает последнюю пустую строку
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
        }

        /// <summary>
        /// Привязывает DataTable и применяет правила:
        /// — снимает выделение с первой строки;
        /// — скрывает колонки ID и запрещает по ним сортировку.
        /// </summary>
        public static void Bind(DataGridView grid, DataTable table, params string[] extraHidden)
        {
            Setup(grid);
            grid.DataSource = table;
            grid.ClearSelection();

            foreach (DataGridViewColumn col in grid.Columns)
            {
                string n = col.Name.Trim().ToLower();

                // скрываем чисто технические ID-колонки
                bool isId = n == "id" || n == "код" || n == "code";
                // точечно можно скрыть доп. колонки через extraHidden
                if (!isId && extraHidden != null)
                    isId = extraHidden.Any(x => string.Equals(x, col.Name, StringComparison.OrdinalIgnoreCase));

                if (isId)
                {
                    col.Visible = false;
                    col.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
            }
        }

        /// <summary>Явно запретить сортировку по колонке (например, «№ заказа»).</summary>
        public static void DisableSort(DataGridView grid, string columnName)
        {
            if (grid.Columns.Contains(columnName))
                grid.Columns[columnName].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }
}