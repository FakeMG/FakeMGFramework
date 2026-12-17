using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace FakeMG.Localization
{
    /// <summary>
    /// The one place that reads Unity's string database. Generated table classes, <see cref="LocalizedText"/> and data-driven
    /// lookups all go through it, so they agree on which language is read.
    /// </summary>
    /// <remarks>
    /// Outside play mode Unity selects no locale, so lookups there read the project locale. That keeps editor tools and edit
    /// mode tests showing real text instead of nothing.
    /// </remarks>
    public static class StringTableReader
    {
        #region Public Methods

        public static string Get(string tableName, string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(tableName, key, GetReadLocale());
        }

        public static string Get(string tableName, string key, IDictionary<string, object> arguments)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(tableName, key, new object[] { arguments }, GetReadLocale());
        }

        /// <returns>False when the table has no entry for <paramref name="key"/> in the read language or its fallbacks.</returns>
        public static bool TryGet(string tableName, string key, out string text)
        {
            StringTableEntry entry = LocalizationSettings.StringDatabase.GetTableEntry(tableName, key, GetReadLocale()).Entry;
            text = entry?.GetLocalizedString();
            return entry != null;
        }

        /// <summary>Formats numbers and dates the way the read language writes them.</summary>
        public static IFormatProvider GetFormatProvider()
        {
            Locale locale = GetReadLocale();
            if (!locale)
            {
                return CultureInfo.InvariantCulture;
            }

            return locale.Formatter ?? locale.Identifier.CultureInfo ?? CultureInfo.InvariantCulture;
        }

        #endregion

        #region Private Methods

        private static Locale GetReadLocale()
        {
            Locale selectedLocale = LocalizationSettings.SelectedLocale;
            return selectedLocale ? selectedLocale : LocalizationSettings.ProjectLocale;
        }

        #endregion
    }
}
