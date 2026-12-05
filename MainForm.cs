using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LeastSquaresWinForms
{
    public sealed class MainForm : Form
    {
        private readonly DataGridView dataGrid;
        private readonly TextBox resultsBox;
        private readonly ApproximationChart chart;
        private readonly CheckBox showLinearCheckBox;
        private readonly CheckBox showQuadraticCheckBox;
        private readonly ToolStripStatusLabel statusLabel;
        private bool suppressGridEvents;
        private PolynomialModel linearModel;
        private PolynomialModel quadraticModel;

        public MainForm()
        {
            Text = "Метод наименьших квадратов — аппроксимация полиномами";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1050, 680);
            Size = new Size(1380, 850);

            MenuStrip menu = CreateMenu();
            MainMenuStrip = menu;

            StatusStrip status = new StatusStrip();
            statusLabel = new ToolStripStatusLabel("Готово. Добавьте не менее трёх точек или сгенерируйте пример.");
            status.Items.Add(statusLabel);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Vertical;
            split.Size = new Size(1320, 760);
            split.SplitterDistance = 455;
            split.Panel1MinSize = 330;
            split.Panel2MinSize = 440;

            TableLayoutPanel rootLayout = new TableLayoutPanel();
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 3;
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            rootLayout.Controls.Add(menu, 0, 0);
            rootLayout.Controls.Add(split, 0, 1);
            rootLayout.Controls.Add(status, 0, 2);
            Controls.Add(rootLayout);

            TableLayoutPanel leftLayout = new TableLayoutPanel();
            leftLayout.Dock = DockStyle.Fill;
            leftLayout.ColumnCount = 1;
            leftLayout.RowCount = 3;
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 68));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
            leftLayout.Padding = new Padding(8, 8, 5, 8);
            split.Panel1.Controls.Add(leftLayout);

            Label dataHeader = new Label();
            dataHeader.Text = "Исходные точки (столбцы X и Y)";
            dataHeader.Font = new Font(Font, FontStyle.Bold);
            dataHeader.Dock = DockStyle.Fill;
            dataHeader.TextAlign = ContentAlignment.MiddleLeft;
            leftLayout.Controls.Add(dataHeader, 0, 0);

            dataGrid = CreateDataGrid();
            leftLayout.Controls.Add(dataGrid, 0, 1);

            GroupBox resultsGroup = new GroupBox();
            resultsGroup.Text = "Результаты аппроксимации";
            resultsGroup.Dock = DockStyle.Fill;
            resultsBox = new TextBox();
            resultsBox.Multiline = true;
            resultsBox.ReadOnly = true;
            resultsBox.ScrollBars = ScrollBars.Vertical;
            resultsBox.Dock = DockStyle.Fill;
            resultsBox.Font = new Font("Monospace", 9.0f);
            resultsBox.BackColor = SystemColors.Window;
            resultsGroup.Controls.Add(resultsBox);
            leftLayout.Controls.Add(resultsGroup, 0, 2);

            TableLayoutPanel rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Fill;
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 2;
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            rightLayout.Padding = new Padding(5, 8, 8, 8);
            split.Panel2.Controls.Add(rightLayout);

            chart = new ApproximationChart();
            chart.Dock = DockStyle.Fill;
            rightLayout.Controls.Add(chart, 0, 0);

            FlowLayoutPanel chartOptions = new FlowLayoutPanel();
            chartOptions.Dock = DockStyle.Fill;
            chartOptions.FlowDirection = FlowDirection.LeftToRight;
            chartOptions.WrapContents = false;
            chartOptions.Padding = new Padding(5, 8, 0, 0);

            showLinearCheckBox = new CheckBox();
            showLinearCheckBox.Text = "Показывать линейную модель (n = 1)";
            showLinearCheckBox.Checked = true;
            showLinearCheckBox.AutoSize = true;
            showLinearCheckBox.CheckedChanged += ChartOptionsChanged;
            chartOptions.Controls.Add(showLinearCheckBox);

            showQuadraticCheckBox = new CheckBox();
            showQuadraticCheckBox.Text = "Показывать квадратичную модель (n = 2)";
            showQuadraticCheckBox.Checked = true;
            showQuadraticCheckBox.AutoSize = true;
            showQuadraticCheckBox.Margin = new Padding(24, 3, 3, 3);
            showQuadraticCheckBox.CheckedChanged += ChartOptionsChanged;
            chartOptions.Controls.Add(showQuadraticCheckBox);

            rightLayout.Controls.Add(chartOptions, 0, 1);

            dataGrid.CellValueChanged += DataGridCellValueChanged;
            dataGrid.RowsRemoved += DataGridRowsChanged;
            dataGrid.UserDeletedRow += DataGridUserDeletedRow;
            dataGrid.CurrentCellDirtyStateChanged += DataGridCurrentCellDirtyStateChanged;

            resultsBox.Text = "Линейная модель: f(x) = a₀ + a₁·x\r\nКвадратичная модель: f(x) = a₀ + a₁·x + a₂·x²\r\n\r\nДобавьте точки, затем выберите «Действия → Рассчитать».";
        }

        private MenuStrip CreateMenu()
        {
            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem actions = new ToolStripMenuItem("Действия");

            ToolStripMenuItem calculate = new ToolStripMenuItem("Рассчитать", null, CalculateClick);
            calculate.ShortcutKeys = Keys.F5;
            actions.DropDownItems.Add(calculate);

            actions.DropDownItems.Add(new ToolStripSeparator());
            actions.DropDownItems.Add(new ToolStripMenuItem("Сгенерировать данные...", null, GenerateClick));
            actions.DropDownItems.Add(new ToolStripMenuItem("Загрузить из Excel / CSV...", null, ImportFileClick));
            actions.DropDownItems.Add(new ToolStripMenuItem("Загрузить из Google Sheets...", null, ImportGoogleClick));
            actions.DropDownItems.Add(new ToolStripMenuItem("Экспортировать точки в CSV...", null, ExportCsvClick));
            actions.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem clear = new ToolStripMenuItem("Очистить", null, ClearClick);
            clear.ShortcutKeys = Keys.Control | Keys.Shift | Keys.Delete;
            actions.DropDownItems.Add(clear);
            actions.DropDownItems.Add(new ToolStripSeparator());
            actions.DropDownItems.Add(new ToolStripMenuItem("Выход", null, delegate { Close(); }));
            menu.Items.Add(actions);

            ToolStripMenuItem help = new ToolStripMenuItem("Справка");
            help.DropDownItems.Add(new ToolStripMenuItem("О программе", null, AboutClick));
            menu.Items.Add(help);
            return menu;
        }

        private static DataGridView CreateDataGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = true;
            grid.AllowUserToDeleteRows = true;
            grid.AllowUserToResizeRows = false;
            grid.AutoGenerateColumns = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            grid.MultiSelect = false;
            grid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 239, 244);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            DataGridViewTextBoxColumn xColumn = new DataGridViewTextBoxColumn();
            xColumn.Name = "X";
            xColumn.HeaderText = "X";
            xColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            xColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            xColumn.FillWeight = 50;
            xColumn.ValueType = typeof(double);
            grid.Columns.Add(xColumn);

            DataGridViewTextBoxColumn yColumn = new DataGridViewTextBoxColumn();
            yColumn.Name = "Y";
            yColumn.HeaderText = "Y";
            yColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            yColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            yColumn.FillWeight = 50;
            yColumn.ValueType = typeof(double);
            grid.Columns.Add(yColumn);
            return grid;
        }

        private void CalculateClick(object sender, EventArgs e)
        {
            try
            {
                List<PointData> points = CollectPointsFromGrid();
                if (points.Count < 3)
                    throw new InvalidOperationException("Для расчёта моделей степеней 1 и 2 необходимо не менее трёх точек.");

                int distinctX = CountDistinctX(points);
                if (distinctX < 3)
                    throw new InvalidOperationException("Для квадратичной модели нужны минимум три различных значения X.");

                linearModel = LeastSquaresSolver.Fit(points, 1);
                quadraticModel = LeastSquaresSolver.Fit(points, 2);

                chart.SetData(points, linearModel, quadraticModel);
                chart.ShowLinear = showLinearCheckBox.Checked;
                chart.ShowQuadratic = showQuadraticCheckBox.Checked;

                resultsBox.Text = FormatResults(linearModel, quadraticModel);
                statusLabel.Text = "Расчёт выполнен. Точек: " + points.Count + ". Построены модели степеней 1 и 2.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Не удалось выполнить расчёт", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                statusLabel.Text = "Проверьте входные данные.";
            }
        }

        private List<PointData> CollectPointsFromGrid()
        {
            dataGrid.EndEdit();
            List<PointData> points = new List<PointData>();
            for (int rowIndex = 0; rowIndex < dataGrid.Rows.Count; rowIndex++)
            {
                DataGridViewRow row = dataGrid.Rows[rowIndex];
                if (row.IsNewRow) continue;

                string xText = Convert.ToString(row.Cells[0].Value, CultureInfo.CurrentCulture);
                string yText = Convert.ToString(row.Cells[1].Value, CultureInfo.CurrentCulture);
                bool emptyX = string.IsNullOrWhiteSpace(xText);
                bool emptyY = string.IsNullOrWhiteSpace(yText);
                if (emptyX && emptyY) continue;
                if (emptyX || emptyY)
                    throw new InvalidOperationException("В строке " + (rowIndex + 1) + " заполнено только одно значение. Для каждой точки нужны оба значения: X и Y.");

                double x;
                double y;
                if (!NumberParser.TryParse(xText, out x))
                    throw new InvalidOperationException("В строке " + (rowIndex + 1) + " столбец X содержит некорректное число: «" + xText + "».");
                if (!NumberParser.TryParse(yText, out y))
                    throw new InvalidOperationException("В строке " + (rowIndex + 1) + " столбец Y содержит некорректное число: «" + yText + "».");

                points.Add(new PointData(x, y));
            }
            return points;
        }

        private static int CountDistinctX(IList<PointData> points)
        {
            List<double> values = new List<double>();
            for (int i = 0; i < points.Count; i++)
            {
                bool exists = false;
                for (int j = 0; j < values.Count; j++)
                {
                    double tolerance = 1e-12 * Math.Max(1.0, Math.Max(Math.Abs(values[j]), Math.Abs(points[i].X)));
                    if (Math.Abs(values[j] - points[i].X) <= tolerance)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists) values.Add(points[i].X);
            }
            return values.Count;
        }

        private static string FormatResults(PolynomialModel linear, PolynomialModel quadratic)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("ЛИНЕЙНАЯ АППРОКСИМАЦИЯ (n = 1)");
            builder.AppendLine(linear.ToFormulaString(culture));
            AppendCoefficients(builder, linear);
            builder.AppendLine("RMSE = " + linear.RootMeanSquaredError.ToString("G8", culture));
            builder.AppendLine("R² = " + linear.RSquared.ToString("G8", culture));
            builder.AppendLine("SSE = " + linear.SumSquaredErrors.ToString("G8", culture));
            builder.AppendLine();
            builder.AppendLine("КВАДРАТИЧНАЯ АППРОКСИМАЦИЯ (n = 2)");
            builder.AppendLine(quadratic.ToFormulaString(culture));
            AppendCoefficients(builder, quadratic);
            builder.AppendLine("RMSE = " + quadratic.RootMeanSquaredError.ToString("G8", culture));
            builder.AppendLine("R² = " + quadratic.RSquared.ToString("G8", culture));
            builder.AppendLine("SSE = " + quadratic.SumSquaredErrors.ToString("G8", culture));
            builder.AppendLine();
            builder.Append("RMSE — среднеквадратичная ошибка; R² — коэффициент детерминации; SSE — сумма квадратов остатков.");
            return builder.ToString();
        }

        private static void AppendCoefficients(StringBuilder builder, PolynomialModel model)
        {
            double[] coefficients = model.Coefficients;
            for (int i = 0; i < coefficients.Length; i++)
                builder.AppendLine("a" + i + " = " + coefficients[i].ToString("G12", CultureInfo.CurrentCulture));
        }

        private void GenerateClick(object sender, EventArgs e)
        {
            using (GenerateDataDialog dialog = new GenerateDataDialog())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    ReplaceGridData(dialog.GeneratedPoints, "Сгенерировано точек: ");
            }
        }

        private void ImportFileClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Импорт точек из Excel или CSV";
                dialog.Filter = "Книги Excel (*.xlsx)|*.xlsx|CSV / TSV (*.csv;*.tsv;*.txt)|*.csv;*.tsv;*.txt|Все поддерживаемые файлы|*.xlsx;*.csv;*.tsv;*.txt";
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    List<PointData> imported = DataImport.ReadFile(dialog.FileName);
                    ReplaceGridData(imported, "Импортировано точек: ");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Ошибка импорта", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ImportGoogleClick(object sender, EventArgs e)
        {
            using (TextPromptDialog dialog = new TextPromptDialog("Импорт из Google Sheets",
                "Вставьте ссылку на таблицу Google Sheets (доступ по ссылке должен быть разрешён):",
                "https://docs.google.com/spreadsheets/d/"))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    UseWaitCursor = true;
                    statusLabel.Text = "Загрузка Google Sheets...";
                    Application.DoEvents();
                    List<PointData> imported = DataImport.ReadGoogleSheet(dialog.ValueText);
                    ReplaceGridData(imported, "Загружено из Google Sheets точек: ");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Ошибка загрузки Google Sheets", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    statusLabel.Text = "Не удалось загрузить таблицу.";
                }
                finally
                {
                    UseWaitCursor = false;
                }
            }
        }

        private void ExportCsvClick(object sender, EventArgs e)
        {
            List<PointData> points;
            try
            {
                points = CollectPointsFromGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Нельзя экспортировать данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (points.Count == 0)
            {
                MessageBox.Show(this, "В таблице нет точек для экспорта.", "Экспорт CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Экспорт исходных точек";
                dialog.Filter = "CSV (*.csv)|*.csv";
                dialog.FileName = "points.csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine("X;Y");
                    for (int i = 0; i < points.Count; i++)
                    {
                        writer.Write(points[i].X.ToString("R", CultureInfo.InvariantCulture));
                        writer.Write(';');
                        writer.WriteLine(points[i].Y.ToString("R", CultureInfo.InvariantCulture));
                    }
                }
                statusLabel.Text = "CSV сохранён: " + dialog.FileName;
            }
        }

        private void ReplaceGridData(IList<PointData> points, string statusPrefix)
        {
            suppressGridEvents = true;
            try
            {
                dataGrid.Rows.Clear();
                for (int i = 0; i < points.Count; i++)
                {
                    int rowIndex = dataGrid.Rows.Add();
                    dataGrid.Rows[rowIndex].Cells[0].Value = points[i].X.ToString("G15", CultureInfo.CurrentCulture);
                    dataGrid.Rows[rowIndex].Cells[1].Value = points[i].Y.ToString("G15", CultureInfo.CurrentCulture);
                }
            }
            finally
            {
                suppressGridEvents = false;
            }
            InvalidateCalculation();
            statusLabel.Text = statusPrefix + points.Count + ".";
        }

        private void ClearClick(object sender, EventArgs e)
        {
            suppressGridEvents = true;
            try
            {
                dataGrid.Rows.Clear();
            }
            finally
            {
                suppressGridEvents = false;
            }
            linearModel = null;
            quadraticModel = null;
            chart.ClearData();
            resultsBox.Clear();
            statusLabel.Text = "Таблица и результаты очищены.";
        }

        private void InvalidateCalculation()
        {
            linearModel = null;
            quadraticModel = null;
            chart.ClearData();
            resultsBox.Text = "Данные изменились. Выполните расчёт повторно.";
        }

        private void DataGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (!suppressGridEvents && e.RowIndex >= 0)
            {
                InvalidateCalculation();
                statusLabel.Text = "Исходные данные изменены. Требуется повторный расчёт.";
            }
        }

        private void DataGridRowsChanged(object sender, DataGridViewRowsRemovedEventArgs e)
        {
            if (!suppressGridEvents)
            {
                InvalidateCalculation();
                statusLabel.Text = "Строки удалены. Требуется повторный расчёт.";
            }
        }

        private void DataGridUserDeletedRow(object sender, DataGridViewRowEventArgs e)
        {
            if (!suppressGridEvents)
                InvalidateCalculation();
        }

        private void DataGridCurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dataGrid.IsCurrentCellDirty)
                dataGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void ChartOptionsChanged(object sender, EventArgs e)
        {
            if (chart == null) return;
            chart.ShowLinear = showLinearCheckBox.Checked;
            chart.ShowQuadratic = showQuadraticCheckBox.Checked;
            chart.Invalidate();
        }

        private void AboutClick(object sender, EventArgs e)
        {
            MessageBox.Show(this,
                "Лабораторная работа №3 — Метод наименьших квадратов\r\n\r\n" +
                "Аппроксимация набора точек полиномами первой и второй степени:\r\n" +
                "f(x) = a₀ + a₁·x (n = 1)\r\n" +
                "f(x) = a₀ + a₁·x + a₂·x² (n = 2)\r\n\r\n" +
                "Импорт: Excel .xlsx, CSV/TSV и Google Sheets.",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
