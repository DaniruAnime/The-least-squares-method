using System;
using System.Globalization;

namespace LeastSquaresWinForms
{
    internal static class NumberParser
    {
        public static bool TryParse(string text, out double value)
        {
            value = 0.0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string normalized = text.Trim();
            if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
                return IsFinite(value);
            if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return IsFinite(value);

            // Accept a decimal comma even when the current culture uses a decimal point.
            if (normalized.IndexOf(',') >= 0 && normalized.IndexOf('.') < 0)
            {
                normalized = normalized.Replace(',', '.');
                if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    return IsFinite(value);
            }
            return false;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
