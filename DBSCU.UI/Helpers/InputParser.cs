using System.Globalization;
using System.Linq;

namespace DBSCU.UI.Helpers
{
    /// <summary>
    /// Converts text typed by the user into numbers. Kept separate from the windows
    /// so that it can be unit tested.
    /// </summary>
    public static class InputParser
    {
        /// <summary>
        /// Parses a money amount such as "1250", "1,250.50" or "€1250.50".
        /// Returns false for empty or non-numeric text.
        /// </summary>
        public static bool TryParseMoney(string text, out decimal amount)
        {
            amount = 0m;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string cleaned = text.Trim().Replace("€", string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty);
            return decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                                    CultureInfo.InvariantCulture, out amount);
        }

        /// <summary>
        /// Parses a number that must have exactly <paramref name="digits"/> digits, such as an
        /// 8 digit account number or a 6 digit sort code. Spaces and hyphens are ignored so
        /// "10-10-10" is accepted as a sort code.
        /// </summary>
        public static bool TryParseDigits(string text, int digits, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string cleaned = new string(text.Where(c => c != ' ' && c != '-').ToArray());
            if (cleaned.Length != digits || !cleaned.All(char.IsDigit))
                return false;

            return int.TryParse(cleaned, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
