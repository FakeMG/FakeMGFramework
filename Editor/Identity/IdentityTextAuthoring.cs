using System.Collections.Generic;
using FakeMG.Localization.Editor;

namespace FakeMG.Framework.Editor
{
    /// <summary>
    /// Reads and writes an identity's display text in the project's Identity table CSV, for inspectors and content tools. The
    /// asset itself stores no text, so this is how tools give an identity a name.
    /// </summary>
    /// <remarks>
    /// Writes are batched by <see cref="LocTableTextAuthoring"/> and reads see them at once; call its SavePendingEdits to write
    /// them to disk now.
    /// </remarks>
    public static class IdentityTextAuthoring
    {
        private static bool _hasReportedMissingTable;

        #region Public Methods

        /// <remarks>Sees edits not yet written to the CSV, unlike <see cref="IdentitySO.DisplayName"/>, which reads the synced table.</remarks>
        public static string GetSourceDisplayName(string id)
        {
            return TryGetSourceLocaleCode(out string sourceLocaleCode) ? GetDisplayName(id, sourceLocaleCode) : string.Empty;
        }

        /// <remarks>Sees edits not yet written to the CSV, unlike <see cref="IdentitySO.Description"/>, which reads the synced table.</remarks>
        public static string GetSourceDescription(string id)
        {
            return TryGetSourceLocaleCode(out string sourceLocaleCode) ? GetDescription(id, sourceLocaleCode) : string.Empty;
        }

        /// <summary>Sets the source-locale name and description, as content builders do when they create an identity.</summary>
        public static void SetSourceText(string id, string displayName, string description)
        {
            SetSourceDisplayName(id, displayName);
            SetSourceDescription(id, description);
        }

        public static void SetSourceDisplayName(string id, string displayName)
        {
            if (TryGetSourceLocaleCode(out string sourceLocaleCode))
            {
                SetDisplayName(id, sourceLocaleCode, displayName);
            }
        }

        public static void SetSourceDescription(string id, string description)
        {
            if (TryGetSourceLocaleCode(out string sourceLocaleCode))
            {
                SetDescription(id, sourceLocaleCode, description);
            }
        }

        /// <returns>
        /// False when the project has no valid Identity table. The reason is logged once per script reload, because content
        /// builders ask for every asset they create.
        /// </returns>
        public static bool TryGetSourceLocaleCode(out string localeCode)
        {
            IReadOnlyList<string> localeCodes = GetLocaleCodes();
            if (localeCodes.Count == 0)
            {
                ReportMissingTableOnce();
                localeCode = string.Empty;
                return false;
            }

            localeCode = localeCodes[0];
            return true;
        }

        /// <returns>The locale codes of the Identity table's columns, source locale first.</returns>
        public static IReadOnlyList<string> GetLocaleCodes() => LocTableTextAuthoring.GetLocaleCodes(IdentityText.TABLE_NAME);

        public static string GetDisplayName(string id, string localeCode) => GetText(IdentityText.GetDisplayNameKey(id), localeCode);

        public static string GetDescription(string id, string localeCode) => GetText(IdentityText.GetDescriptionKey(id), localeCode);

        public static void SetDisplayName(string id, string localeCode, string displayName)
        {
            SetText(IdentityText.GetDisplayNameKey(id), localeCode, displayName);
        }

        public static void SetDescription(string id, string localeCode, string description)
        {
            SetText(IdentityText.GetDescriptionKey(id), localeCode, description);
        }

        #endregion

        #region Private Methods

        private static void ReportMissingTableOnce()
        {
            if (_hasReportedMissingTable)
            {
                return;
            }

            _hasReportedMissingTable = true;
            Echo.Error($"There is no valid {IdentityText.TABLE_NAME}{LocTableFile.EXTENSION}, so identity text cannot be read or written.");
        }

        private static string GetText(string key, string localeCode) => LocTableTextAuthoring.GetText(IdentityText.TABLE_NAME, key, localeCode);

        private static void SetText(string key, string localeCode, string text)
        {
            LocTableTextAuthoring.QueueTextEdit(IdentityText.TABLE_NAME, key, localeCode, text);
        }

        #endregion
    }
}
