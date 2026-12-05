using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace LeastSquaresWinForms
{
    public sealed class GenerateDataDialog : Form
    {
        private readonly NumericUpDown countInput;
        private readonly TextBox minXInput;
        private readonly TextBox maxXInput;
        private readonly TextBox a0Input;
        private readonly TextBox a1Input;
        private readonly TextBox a2Input;
        private readonly TextBox noiseInput;

        public List<PointData> GeneratedPoints { get; private set; }

        public GenerateDataDialog()
        {
            Text = "Генерация исходных данных";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(430, 350);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.Padding = new Padding(12);
            table.ColumnCount = 2;
            table.RowCount = 8;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            Controls.Add(table);

            countInput = new NumericUpDown();
            countInput.Minimum = 3;
            countInput.Maximum = 500;
            countInput.Value = 12;
            minXInput = CreateTextBox("-5");
            maxXInput = CreateTextBox("5");
            a0Input = CreateTextBox("2");
            a1Input = CreateTextBox("1.5");
            a2Input = CreateTextBox("0.25");
            noiseInput = CreateTextBox("0.5");

            AddRow(table, 0, "Количество точек:", countInput);
            AddRow(table, 1, "Минимум X:", minXInput);
            AddRow(table, 2, "Максимум X:", maxXInput);
            AddRow(table, 3, "Коэффициент a₀:", a0Input);
            AddRow(table, 4, "Коэффициент a₁:", a1Input);
            AddRow(table, 5, "Коэффициент a₂:", a2Input);
            AddRow(table, 6, "Случайный шум (±):", noiseInput);

            Label hint = new Label();
            hint.Text = "Генерируется y = a₀ + a₁·x + a₂·x² + случайный шум.\r\nШум указывается как максимальное отклонение по Y.";
            hint.Dock = DockStyle.Fill;
            hint.ForeColor = Color.DimGray;
            hint.AutoSize = true;
            table.Controls.Add(hint, 0, 7);
            table.SetColumnSpan(hint, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Dock = DockStyle.Bottom;
            buttons.Height = 45;
            buttons.Padding = new Padding(8, 4, 8, 4);
            Controls.Add(buttons);

            Button generateButton = new Button();
            generateButton.Text = "Сгенерировать";
            generateButton.Width = 120;
            generateButton.DialogResult = DialogResult.None;
            generateButton.Click += GenerateButtonClick;
            buttons.Controls.Add(generateButton);

            Button cancelButton = new Button();
            cancelButton.Text = "Отмена";
            cancelButton.Width = 90;
            cancelButton.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancelButton);

            AcceptButton = generateButton;
            CancelButton = cancelButton;
        }

        private static TextBox CreateTextBox(string value)
        {
            TextBox textBox = new TextBox();
            textBox.Text = value;
            textBox.Dock = DockStyle.Fill;
            return textBox;
        }

        private static void AddRow(TableLayoutPanel table, int row, string labelText, Control editor)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            Label label = new Label();
            label.Text = labelText;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            editor.Dock = DockStyle.Fill;
            table.Controls.Add(label, 0, row);
            table.Controls.Add(editor, 1, row);
        }

        private void GenerateButtonClick(object sender, EventArgs e)
        {
            double minX;
            double maxX;
            double a0;
            double a1;
            double a2;
            double noise;

            if (!NumberParser.TryParse(minXInput.Text, out minX) ||
                !NumberParser.TryParse(maxXInput.Text, out maxX) ||
                !NumberParser.TryParse(a0Input.Text, out a0) ||
                !NumberParser.TryParse(a1Input.Text, out a1) ||
                !NumberParser.TryParse(a2Input.Text, out a2) ||
                !NumberParser.TryParse(noiseInput.Text, out noise))
            {
                MessageBox.Show(this, "Все поля должны содержать корректные конечные числа.", "Некорректные данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (minX >= maxX)
            {
                MessageBox.Show(this, "Минимум X должен быть меньше максимума X.", "Некорректный диапазон", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (noise < 0.0)
            {
                MessageBox.Show(this, "Шум не может быть отрицательным.", "Некорректное значение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int count = (int)countInput.Value;
            Random random = new Random();
            List<PointData> points = new List<PointData>();
            for (int i = 0; i < count; i++)
            {
                double x = minX + (maxX - minX) * i / (count - 1.0);
                double randomNoise = (random.NextDouble() * 2.0 - 1.0) * noise;
                double y = a0 + a1 * x + a2 * x * x + randomNoise;
                if (double.IsNaN(y) || double.IsInfinity(y))
                {
                    MessageBox.Show(this, "Сгенерированные значения вышли за числовой диапазон.", "Ошибка генерации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                points.Add(new PointData(x, y));
            }

            GeneratedPoints = points;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
