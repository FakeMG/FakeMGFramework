using FakeMG.Localization;

namespace FakeMG.Settings
{
    /// <summary>
    /// Where a setting's player-facing text is translated: the project's optional "Settings" string table, under keys built
    /// from the stable setting id (<c>language.label</c>, <c>language.description</c>, <c>display.windowMode.Windowed</c>).
    /// </summary>
    /// <remarks>
    /// The text on the setting asset is the source text and the fallback, so a project with no Settings table, or a key the
    /// table lacks, shows that text instead of nothing. The table only adds translations.
    /// </remarks>
    public static class SettingText
    {
        public const string TABLE_NAME = "Settings";

        private const string LABEL_SUFFIX = ".label";
        private const string DESCRIPTION_SUFFIX = ".description";

        #region Public Methods

        public static string GetLabelKey(string settingId) => settingId + LABEL_SUFFIX;

        public static string GetDescriptionKey(string settingId) => settingId + DESCRIPTION_SUFFIX;

        public static string GetOptionLabelKey(string settingId, string optionId) => $"{settingId}.{optionId}";

        public static string ResolveLabel(string settingId, string sourceLabel) => ResolveOrSource(GetLabelKey(settingId), sourceLabel);

        public static string ResolveDescription(string settingId, string sourceDescription)
        {
            return ResolveOrSource(GetDescriptionKey(settingId), sourceDescription);
        }

        public static string ResolveOptionLabel(string settingId, SettingOption option)
        {
            return ResolveOrSource(GetOptionLabelKey(settingId, option.Id), option.Label);
        }

        #endregion

        #region Private Methods

        private static string ResolveOrSource(string key, string sourceText)
        {
            return StringTableReader.TryGet(TABLE_NAME, key, out string text) ? text : sourceText;
        }

        #endregion
    }
}
