using System.Collections.Generic;
using System.Linq;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// The rules every text cell must pass. The parser applies them to the whole CSV and the inspector to the one cell being
    /// edited, so an inspector edit is refused for exactly the reasons a sync would refuse the table.
    /// </summary>
    public static class LocTextRules
    {
        #region Public Methods

        /// <returns>Each reason the cell is invalid; empty when it is fine.</returns>
        public static IEnumerable<string> FindProblems(
            string key,
            IReadOnlyList<LocParameter> parameters,
            string localeCode,
            string text,
            bool isSourceLocale)
        {
            if (isSourceLocale && string.IsNullOrWhiteSpace(text))
            {
                yield return $"'{key}' has no {localeCode} text. The source locale column cannot be empty.";
            }

            if (SmartPlaceholderParser.HasIndexedPlaceholder(text))
            {
                yield return $"The {localeCode} text of '{key}' uses an indexed placeholder such as {{0}}. " +
                             $"Name it and declare it in {LocTableHeader.PARAMS_COLUMN}.";
            }

            foreach (string name in SmartPlaceholderParser.ExtractPlaceholderNames(text))
            {
                if (parameters.All(parameter => parameter.Name != name))
                {
                    yield return $"The {localeCode} text of '{key}' uses {FormatPlaceholder(name)}, " +
                                 $"which is not declared in {LocTableHeader.PARAMS_COLUMN}. {DescribeDeclaredParameters(parameters)}";
                }
            }
        }

        /// <returns>The parameters the source text never reads, which would be filled for nothing.</returns>
        public static IEnumerable<string> FindUnusedParameters(string key, IReadOnlyList<LocParameter> parameters, string sourceText)
        {
            List<string> usedNames = SmartPlaceholderParser.ExtractPlaceholderNames(sourceText);
            return parameters
                .Where(parameter => !usedNames.Contains(parameter.Name))
                .Select(parameter => $"Parameter '{parameter.Name}' of '{key}' is never used by its source text.");
        }

        #endregion

        #region Private Methods

        private static string DescribeDeclaredParameters(IReadOnlyList<LocParameter> parameters)
        {
            if (parameters.Count == 0)
            {
                return "The key takes no parameters.";
            }

            return $"It takes {string.Join(", ", parameters.Select(parameter => FormatPlaceholder(parameter.Name)))}.";
        }

        private static string FormatPlaceholder(string name) => $"{{{name}}}";

        #endregion
    }
}
