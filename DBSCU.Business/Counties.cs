using System;
using System.Collections.Generic;
using System.Linq;

namespace DBSCU.Business
{
    /// <summary>
    /// The 32 counties of Ireland, used for the County drop-down list (REQ 6).
    /// </summary>
    public static class Counties
    {
        private static readonly string[] _all =
        {
            "Antrim", "Armagh", "Carlow", "Cavan", "Clare", "Cork", "Derry", "Donegal",
            "Down", "Dublin", "Fermanagh", "Galway", "Kerry", "Kildare", "Kilkenny", "Laois",
            "Leitrim", "Limerick", "Longford", "Louth", "Mayo", "Meath", "Monaghan", "Offaly",
            "Roscommon", "Sligo", "Tipperary", "Tyrone", "Waterford", "Westmeath", "Wexford", "Wicklow"
        };

        /// <summary>All counties in alphabetical order.</summary>
        public static IReadOnlyList<string> All
        {
            get { return _all; }
        }

        public static bool IsValid(string county)
        {
            return !string.IsNullOrWhiteSpace(county)
                && _all.Any(c => string.Equals(c, county.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
