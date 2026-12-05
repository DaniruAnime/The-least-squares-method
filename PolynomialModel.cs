using System;
using System.Globalization;
using System.Text;

namespace LeastSquaresWinForms
{
    public sealed class PolynomialModel
    {
        private readonly double[] coefficients;

        public int Degree { get; private set; }
        public double Center { get; private set; }
        public double Scale { get; private set; }
        public double SumSquaredErrors { get; private set; }
        public double RootMeanSquaredError { get; private set; }
        public double RSquared { get; private set; }
        public int PointCount { get; private set; }

        public double[] Coefficients
        {
            get { return (double[])coefficients.Clone(); }
        }

        internal PolynomialModel(int degree, double[] originalCoefficients, double center, double scale,
            double sumSquaredErrors, double rootMeanSquaredError, double rSquared, int pointCount)
        {
            Degree = degree;
            coefficients = (double[])originalCoefficients.Clone();
            Center = center;
            Scale = scale;
            SumSquaredErrors = sumSquaredErrors;
            RootMeanSquaredError = rootMeanSquaredError;
            RSquared = rSquared;
            PointCount = pointCount;
        }

        public double Evaluate(double x)
        {
            double value = 0.0;
            for (int i = coefficients.Length - 1; i >= 0; i--)
                value = value * x + coefficients[i];
            return value;
        }

        public string ToFormulaString(CultureInfo culture)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < coefficients.Length; i++)
            {
                double coefficient = coefficients[i];
                if (Math.Abs(coefficient) < 1e-12)
                    continue;

                bool negative = coefficient < 0.0;
                double magnitude = Math.Abs(coefficient);
                string term;

                if (i == 0)
                    term = magnitude.ToString("0.######", culture);
                else
                {
                    string power = i == 1 ? "x" : "x^" + i.ToString(culture);
                    string number = magnitude.ToString("0.######", culture);
                    term = number + " * " + power;
                }

                if (builder.Length == 0)
                    builder.Append(negative ? "-" : "");
                else
                    builder.Append(negative ? " - " : " + ");

                builder.Append(term);
            }

            if (builder.Length == 0)
                return "f(x) = 0";

            return "f(x) = " + builder.ToString();
        }
    }
}
