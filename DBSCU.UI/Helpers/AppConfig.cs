using System.Configuration;
using DBSCU.Business;

namespace DBSCU.UI.Helpers
{
    /// <summary>Parsing of values read from App.config.</summary>
    public static class AppConfig
    {
        /// <summary>Fallback used if the setting is missing (REQ 6 default).</summary>
        public const int FallbackSortCode = 101010;

        /// <summary>
        /// Converts the DefaultSortCode setting to a 6 digit number. A missing setting falls
        /// back to 101010; a malformed one is a configuration error.
        /// </summary>
        public static int ParseSortCode(string configured)
        {
            if (string.IsNullOrWhiteSpace(configured))
                return FallbackSortCode;

            int sortCode;
            if (!InputParser.TryParseDigits(configured, 6, out sortCode) || !AccountValidator.IsValidSortCode(sortCode))
                throw new ConfigurationErrorsException("DefaultSortCode in App.config must be a 6 digit number.");
            return sortCode;
        }
    }
}
