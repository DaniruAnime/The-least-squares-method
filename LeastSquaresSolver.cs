using System;
using System.Collections.Generic;

namespace LeastSquaresWinForms
{
    /// <summary>
    /// Polynomial least-squares fit (degrees 1 and 2) using Householder QR.
    /// The x values are centered and scaled before solving to improve conditioning.
    /// </summary>
    public static class LeastSquaresSolver
    {
        public static PolynomialModel Fit(IList<PointData> points, int degree)
        {
            if (points == null)
                throw new ArgumentNullException("points");
            if (degree != 1 && degree != 2)
                throw new ArgumentOutOfRangeException("degree", "Поддерживаются только степени 1 и 2.");

            int columnCount = degree + 1;
            if (points.Count < columnCount)
                throw new InvalidOperationException("Для полинома степени " + degree + " требуется не менее " + columnCount + " точек.");

            double minX = double.PositiveInfinity;
            double maxX = double.NegativeInfinity;
            double meanY = 0.0;

            for (int i = 0; i < points.Count; i++)
            {
                PointData point = points[i];
                if (point == null || !IsFinite(point.X) || !IsFinite(point.Y))
                    throw new ArgumentException("Набор содержит пустую или некорректную точку.");
                if (point.X < minX) minX = point.X;
                if (point.X > maxX) maxX = point.X;
                meanY += point.Y;
            }
            meanY /= points.Count;

            double center = minX + (maxX - minX) / 2.0;
            double scale = Math.Max(Math.Abs(maxX - center), Math.Abs(minX - center));
            if (!IsFinite(scale) || scale <= 1e-14 * Math.Max(1.0, Math.Abs(center)))
                throw new InvalidOperationException("Невозможно построить аппроксимацию: все значения X одинаковы или слишком близки.");

            int rowCount = points.Count;
            double[,] matrix = new double[rowCount, columnCount];
            double[] right = new double[rowCount];

            for (int row = 0; row < rowCount; row++)
            {
                double t = (points[row].X - center) / scale;
                double power = 1.0;
                for (int col = 0; col < columnCount; col++)
                {
                    matrix[row, col] = power;
                    power *= t;
                }
                right[row] = points[row].Y;
            }

            double[] scaledCoefficients = SolveByHouseholderQr(matrix, right, rowCount, columnCount);
            double[] originalCoefficients = ConvertToOriginalX(scaledCoefficients, degree, center, scale);

            double sse = 0.0;
            double total = 0.0;
            for (int i = 0; i < rowCount; i++)
            {
                double predicted = Evaluate(originalCoefficients, points[i].X);
                double residual = points[i].Y - predicted;
                sse += residual * residual;
                double delta = points[i].Y - meanY;
                total += delta * delta;
            }

            double rmse = Math.Sqrt(sse / rowCount);
            double rSquared;
            if (total <= 1e-28)
                rSquared = sse <= 1e-28 ? 1.0 : 0.0;
            else
                rSquared = 1.0 - sse / total;

            if (!IsFinite(rmse) || !IsFinite(rSquared))
                throw new InvalidOperationException("Получен некорректный результат. Проверьте диапазон и значения исходных данных.");

            return new PolynomialModel(degree, originalCoefficients, center, scale, sse, rmse, rSquared, rowCount);
        }

        private static double[] SolveByHouseholderQr(double[,] a, double[] b, int rows, int columns)
        {
            double[] rhs = (double[])b.Clone();

            for (int k = 0; k < columns; k++)
            {
                double norm = 0.0;
                for (int i = k; i < rows; i++)
                    norm = Hypotenuse(norm, a[i, k]);

                if (norm < 1e-12)
                    throw new InvalidOperationException("Недостаточно независимых значений X для построения полинома. Добавьте точки с различными X.");

                double alpha = a[k, k] >= 0.0 ? -norm : norm;
                double[] vector = new double[rows - k];
                vector[0] = a[k, k] - alpha;
                for (int i = k + 1; i < rows; i++)
                    vector[i - k] = a[i, k];

                double vectorNormSquared = 0.0;
                for (int i = 0; i < vector.Length; i++)
                    vectorNormSquared += vector[i] * vector[i];

                if (vectorNormSquared < 1e-28)
                    throw new InvalidOperationException("Матрица исходных данных вырождена. Проверьте значения X.");

                double beta = 2.0 / vectorNormSquared;

                for (int col = k; col < columns; col++)
                {
                    double dot = 0.0;
                    for (int i = k; i < rows; i++)
                        dot += vector[i - k] * a[i, col];
                    dot *= beta;
                    for (int i = k; i < rows; i++)
                        a[i, col] -= dot * vector[i - k];
                }

                double rhsDot = 0.0;
                for (int i = k; i < rows; i++)
                    rhsDot += vector[i - k] * rhs[i];
                rhsDot *= beta;
                for (int i = k; i < rows; i++)
                    rhs[i] -= rhsDot * vector[i - k];

                a[k, k] = alpha;
                for (int i = k + 1; i < rows; i++)
                    a[i, k] = 0.0;
            }

            double[] solution = new double[columns];
            for (int row = columns - 1; row >= 0; row--)
            {
                double diagonal = a[row, row];
                if (Math.Abs(diagonal) < 1e-12)
                    throw new InvalidOperationException("Матрица вырождена: невозможно однозначно определить коэффициенты.");

                double value = rhs[row];
                for (int col = row + 1; col < columns; col++)
                    value -= a[row, col] * solution[col];
                solution[row] = value / diagonal;
                if (!IsFinite(solution[row]))
                    throw new InvalidOperationException("Коэффициенты вышли за допустимый числовой диапазон.");
            }
            return solution;
        }

        private static double[] ConvertToOriginalX(double[] c, int degree, double center, double scale)
        {
            double[] result = new double[degree + 1];
            if (degree == 1)
            {
                result[1] = c[1] / scale;
                result[0] = c[0] - c[1] * center / scale;
            }
            else
            {
                double scaleSquared = scale * scale;
                result[2] = c[2] / scaleSquared;
                result[1] = c[1] / scale - 2.0 * center * c[2] / scaleSquared;
                result[0] = c[0] - center * c[1] / scale + center * center * c[2] / scaleSquared;
            }

            for (int i = 0; i < result.Length; i++)
                if (!IsFinite(result[i]))
                    throw new InvalidOperationException("Не удалось получить конечные коэффициенты. Попробуйте уменьшить диапазон X.");
            return result;
        }

        private static double Evaluate(double[] coefficients, double x)
        {
            double value = 0.0;
            for (int i = coefficients.Length - 1; i >= 0; i--)
                value = value * x + coefficients[i];
            return value;
        }

        private static double Hypotenuse(double a, double b)
        {
            double absA = Math.Abs(a);
            double absB = Math.Abs(b);
            if (absA > absB)
            {
                double ratio = absB / absA;
                return absA * Math.Sqrt(1.0 + ratio * ratio);
            }
            if (absB == 0.0)
                return 0.0;
            double otherRatio = absA / absB;
            return absB * Math.Sqrt(1.0 + otherRatio * otherRatio);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
