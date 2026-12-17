using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FakeMG.Localization.Editor
{
    /// <summary>Finds the placeholders a Unity smart string reads, such as <c>name</c> in <c>{name}</c> or <c>{count:plural:...}</c>.</summary>
    public static class SmartPlaceholderParser
    {
        // A '{' not escaped by '\', then the argument name, ended by '}', a formatter ':', an alignment ',' or a member '.'.
        // Nested placeholders inside formats, such as the second {name} in {gender:choose(m|f):{name}|{name}}, match too.
        private static readonly Regex NAMED_PLACEHOLDER_PATTERN = new(@"(?<!\\)\{([A-Za-z_][A-Za-z0-9_]*)(?=[}:,.])", RegexOptions.Compiled);
        private static readonly Regex INDEXED_PLACEHOLDER_PATTERN = new(@"(?<!\\)\{\d+(?=[}:,.])", RegexOptions.Compiled);

        #region Public Methods

        /// <returns>Each placeholder name once, in order of first use.</returns>
        public static List<string> ExtractPlaceholderNames(string text)
        {
            var names = new List<string>();
            foreach (Match match in NAMED_PLACEHOLDER_PATTERN.Matches(text))
            {
                string name = match.Groups[1].Value;
                if (!names.Contains(name))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        /// <remarks>Indexed placeholders such as {0} break silently when a translation reorders words, so tables refuse them.</remarks>
        public static bool HasIndexedPlaceholder(string text) => INDEXED_PLACEHOLDER_PATTERN.IsMatch(text);

        #endregion
    }
}
