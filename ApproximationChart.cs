using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace LeastSquaresWinForms
{
    public sealed class ApproximationChart : Panel
    {
        private IList<PointData> points = new List<PointData>();
        private PolynomialModel linearModel;
        private PolynomialModel quadraticModel;

        public bool ShowLinear { get; set; }
        public bool ShowQuadratic { get; set; }

        public ApproximationChart()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            ResizeRedraw = true;
            ShowLinear = true;
            ShowQuadratic = true;
            MinimumSize = new Size(300, 240);
        }

        public void SetData(IList<PointData> source, PolynomialModel linear, PolynomialModel quadratic)
        {
            points = source == null ? new List<PointData>() : new List<PointData>(source);
            linearModel = linear;
            quadraticModel = quadratic;
            Invalidate();
        }

        public void ClearData()
        {
            points = new List<PointData>();
            linearModel = null;
            quadraticModel = null;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.White);

            Rectangle plot = new Rectangle(62, 38, Math.Max(20, ClientSize.Width - 92), Math.Max(20, ClientSize.Height - 92));
            if (points.Count == 0)
            {
                using (StringFormat format = new StringFormat())
                using (Brush brush = new SolidBrush(Color.Gray))
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    graphics.DrawString("Добавьте точки в таблицу и выберите «Рассчитать»", Font, brush,
                        new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), format);
                }
                return;
            }

            double minX = double.PositiveInfinity;
            double maxX = double.NegativeInfinity;
            double minY = double.PositiveInfinity;
            double maxY = double.NegativeInfinity;
            for (int i = 0; i < points.Count; i++)
            {
                minX = Math.Min(minX, points[i].X);
                maxX = Math.Max(maxX, points[i].X);
                minY = Math.Min(minY, points[i].Y);
                maxY = Math.Max(maxY, points[i].Y);
            }

            IncludeModelRange(linearModel, minX, maxX, ref minY, ref maxY);
            IncludeModelRange(quadraticModel, minX, maxX, ref minY, ref maxY);

            double xPadding = (maxX - minX) * 0.06;
            if (xPadding <= 0.0) xPadding = 1.0;
            minX -= xPadding;
            maxX += xPadding;
            double yPadding = (maxY - minY) * 0.10;
            if (yPadding <= 0.0) yPadding = Math.Max(1.0, Math.Abs(maxY) * 0.1);
            minY -= yPadding;
            maxY += yPadding;
            if (Math.Abs(maxY - minY) < 1e-14)
            {
                minY -= 1.0;
                maxY += 1.0;
            }

            DrawGridAndAxes(graphics, plot, minX, maxX, minY, maxY);

            if (ShowLinear && linearModel != null)
                DrawModel(graphics, plot, minX, maxX, minY, maxY, linearModel, Color.FromArgb(35, 105, 190), 2.2f);
            if (ShowQuadratic && quadraticModel != null)
                DrawModel(graphics, plot, minX, maxX, minY, maxY, quadraticModel, Color.FromArgb(220, 95, 55), 2.2f);

            using (Brush pointBrush = new SolidBrush(Color.FromArgb(25, 45, 70)))
            using (Pen pointOutline = new Pen(Color.White, 1.0f))
            {
                for (int i = 0; i < points.Count; i++)
                {
                    float px = MapX(points[i].X, plot, minX, maxX);
                    float py = MapY(points[i].Y, plot, minY, maxY);
                    RectangleF marker = new RectangleF(px - 4.2f, py - 4.2f, 8.4f, 8.4f);
                    graphics.FillEllipse(pointBrush, marker);
                    graphics.DrawEllipse(pointOutline, marker);
                }
            }

            DrawLegend(graphics);
        }

        private static void IncludeModelRange(PolynomialModel model, double minX, double maxX, ref double minY, ref double maxY)
        {
            if (model == null) return;
            for (int i = 0; i <= 80; i++)
            {
                double x = minX + (maxX - minX) * i / 80.0;
                double y = model.Evaluate(x);
                if (double.IsNaN(y) || double.IsInfinity(y)) continue;
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }
        }

        private void DrawGridAndAxes(Graphics graphics, Rectangle plot, double minX, double maxX, double minY, double maxY)
        {
            using (Pen gridPen = new Pen(Color.FromArgb(232, 235, 239), 1.0f))
            using (Pen axisPen = new Pen(Color.FromArgb(110, 120, 132), 1.2f))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(80, 88, 98)))
            using (StringFormat xFormat = new StringFormat())
            using (StringFormat yFormat = new StringFormat())
            {
                xFormat.Alignment = StringAlignment.Center;
                yFormat.Alignment = StringAlignment.Far;
                yFormat.LineAlignment = StringAlignment.Center;
                for (int i = 0; i <= 5; i++)
                {
                    float x = plot.Left + plot.Width * i / 5.0f;
                    float y = plot.Top + plot.Height * i / 5.0f;
                    graphics.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                    graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);

                    double xValue = minX + (maxX - minX) * i / 5.0;
                    double yValue = maxY - (maxY - minY) * i / 5.0;
                    graphics.DrawString(xValue.ToString("G4", CultureInfo.CurrentCulture), Font, textBrush,
                        new RectangleF(x - 32, plot.Bottom + 7, 64, 18), xFormat);
                    graphics.DrawString(yValue.ToString("G4", CultureInfo.CurrentCulture), Font, textBrush,
                        new RectangleF(2, y - 9, plot.Left - 10, 18), yFormat);
                }

                graphics.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
                graphics.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                graphics.DrawString("X", Font, textBrush, new PointF(plot.Right - 8, plot.Bottom + 29));
                graphics.DrawString("Y", Font, textBrush, new PointF(10, plot.Top - 23));
            }
        }

        private static void DrawModel(Graphics graphics, Rectangle plot, double minX, double maxX,
            double minY, double maxY, PolynomialModel model, Color color, float width)
        {
            using (Pen pen = new Pen(color, width))
            using (GraphicsPath path = new GraphicsPath())
            {
                const int segments = 240;
                PointF previous = PointF.Empty;
                bool hasPrevious = false;
                for (int i = 0; i <= segments; i++)
                {
                    double x = minX + (maxX - minX) * i / segments;
                    double y = model.Evaluate(x);
                    if (double.IsNaN(y) || double.IsInfinity(y))
                    {
                        hasPrevious = false;
                        continue;
                    }
                    PointF current = new PointF(MapX(x, plot, minX, maxX), MapY(y, plot, minY, maxY));
                    if (hasPrevious)
                        path.AddLine(previous, current);
                    previous = current;
                    hasPrevious = true;
                }
                if (path.PointCount > 0)
                    graphics.DrawPath(pen, path);
            }
        }

        private void DrawLegend(Graphics graphics)
        {
            int x = 76;
            int y = 10;
            using (Brush pointBrush = new SolidBrush(Color.FromArgb(25, 45, 70)))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(55, 62, 70)))
            using (Pen pointPen = new Pen(Color.FromArgb(25, 45, 70), 1.4f))
            using (Pen linearPen = new Pen(Color.FromArgb(35, 105, 190), 2.2f))
            using (Pen quadraticPen = new Pen(Color.FromArgb(220, 95, 55), 2.2f))
            {
                graphics.FillEllipse(pointBrush, x, y + 3, 8, 8);
                graphics.DrawString("Исходные точки", Font, textBrush, x + 13, y);
                x += 132;
                if (ShowLinear && linearModel != null)
                {
                    graphics.DrawLine(linearPen, x, y + 7, x + 22, y + 7);
                    graphics.DrawString("n = 1", Font, textBrush, x + 27, y);
                    x += 90;
                }
                if (ShowQuadratic && quadraticModel != null)
                {
                    graphics.DrawLine(quadraticPen, x, y + 7, x + 22, y + 7);
                    graphics.DrawString("n = 2", Font, textBrush, x + 27, y);
                }
            }
        }

        private static float MapX(double x, Rectangle plot, double minX, double maxX)
        {
            return plot.Left + (float)((x - minX) / (maxX - minX) * plot.Width);
        }

        private static float MapY(double y, Rectangle plot, double minY, double maxY)
        {
            return plot.Bottom - (float)((y - minY) / (maxY - minY) * plot.Height);
        }
    }
}
