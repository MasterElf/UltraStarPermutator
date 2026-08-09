using System;
using System.Globalization;

namespace UltraStarPermutator
{
    /// <summary>
    /// Consistent parsing and formatting for numeric UltraStar tag values (#BPM, #GAP).
    /// Source files may use either '.' or ',' as the decimal separator; parsing always
    /// normalizes to invariant culture so the result does not depend on the machine's
    /// current UI culture. Formatting likewise always produces an invariant, stable
    /// representation instead of one that accidentally depends on the machine culture.
    /// </summary>
    internal static class UltraStarNumberFormat
    {
        internal static bool TryParse(string? value, out double result)
        {
            result = default;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string normalized = value.Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
        }

        /// <summary>
        /// Parses a required numeric UltraStar tag value, throwing a descriptive exception
        /// instead of letting NaN, infinity or another placeholder value flow into generated
        /// timing.
        /// </summary>
        internal static double ParseRequired(string? value, string fieldName)
        {
            if (!TryParse(value, out double result) || double.IsNaN(result) || double.IsInfinity(result))
            {
                throw new FormatException($"Could not parse required UltraStar value '{fieldName}' from '{value ?? "<missing>"}'.");
            }

            return result;
        }

        /// <summary>
        /// Formats a numeric UltraStar tag value using a stable, culture-independent
        /// representation. Whole numbers are written without a decimal point.
        /// </summary>
        internal static string Format(double value)
        {
            if (value == Math.Truncate(value) && !double.IsInfinity(value) && !double.IsNaN(value))
            {
                return ((long)value).ToString(CultureInfo.InvariantCulture);
            }

            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
