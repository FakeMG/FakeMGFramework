using FakeMG.Localization;

namespace FakeMG.Framework
{
    /// <summary>
    /// Where an <see cref="IdentitySO"/>'s display text lives: the "Identity" string table, under keys built from the asset's
    /// stable id (<c>brick.name</c>, <c>brick.description</c>). The id already never changes because saves depend on it, so it
    /// links the asset to its text without a second key to keep in step.
    /// </summary>
    public static class IdentityText
    {
        /// <remarks>Must match the name of the project's <c>Identity.loc.csv</c>; a project test fails when it does not.</remarks>
        public const string TABLE_NAME = "Identity";

        private const string DISPLAY_NAME_SUFFIX = ".name";
        private const string DESCRIPTION_SUFFIX = ".description";

        #region Public Methods

        public static string GetDisplayNameKey(string id) => id + DISPLAY_NAME_SUFFIX;

        public static string GetDescriptionKey(string id) => id + DESCRIPTION_SUFFIX;

        /// <returns>The id itself when the table has no name for it, so the gap is visible on screen instead of blank.</returns>
        public static string ResolveDisplayName(string id) => ResolveOrDefault(id, DISPLAY_NAME_SUFFIX, id);

        /// <returns>An empty string when the identity has no description.</returns>
        public static string ResolveDescription(string id) => ResolveOrDefault(id, DESCRIPTION_SUFFIX, string.Empty);

        #endregion

        #region Private Methods

        private static string ResolveOrDefault(string id, string keySuffix, string defaultText)
        {
            if (string.IsNullOrEmpty(id))
            {
                return defaultText ?? string.Empty;
            }

            return StringTableReader.TryGet(TABLE_NAME, id + keySuffix, out string text) ? text : defaultText;
        }

        #endregion
    }
}
