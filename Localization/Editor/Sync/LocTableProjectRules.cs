using System.Collections.Generic;
using System.Linq;
using UnityEditor.Compilation;
using UnityEngine.Localization;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// What a table must satisfy in this project beyond a valid CSV: its columns are project locales, its name is unique, and a
    /// table with accessor keys can be compiled. The sync refuses a table that breaks them and the drift check reports it, from
    /// this one place.
    /// </summary>
    public static class LocTableProjectRules
    {
        #region Public Methods

        public static List<string> FindErrors(LocTableFile file, LocTable table, IReadOnlyList<Locale> locales)
        {
            var errors = new List<string>();
            if (locales.Count == 0)
            {
                errors.Add("The project has no locales. Add them in Project Settings > Localization.");
            }

            HashSet<string> projectLocaleCodes = GetLocaleCodes(locales);
            foreach (string localeCode in table.LocaleCodes.Where(code => !projectLocaleCodes.Contains(code)))
            {
                errors.Add($"Column '{localeCode}' is not a project locale, so its text would never reach the game.");
            }

            List<LocTableFile> namesakes = LocTableFile.FindByTableName(table.Name);
            if (namesakes.Count > 1)
            {
                IEnumerable<string> otherPaths = namesakes.Select(other => other.CsvPath).Where(path => path != file.CsvPath);
                errors.Add($"Table name '{table.Name}' is also used by {string.Join(", ", otherPaths)}.");
            }

            if (LocAccessorCodeGenerator.HasAccessors(table) && string.IsNullOrEmpty(GetAccessorNamespace(file)))
            {
                errors.Add("It has accessor keys, so it must sit in a folder whose assembly definition sets a root namespace.");
            }

            return errors;
        }

        /// <returns>The project locales the CSV has no column for. The sync adds those columns, empty, so they fall back.</returns>
        public static List<string> FindMissingLocaleCodes(LocTable table, IReadOnlyList<Locale> locales)
        {
            return GetLocaleCodes(locales).Where(code => !table.LocaleCodes.Contains(code)).OrderBy(code => code).ToList();
        }

        public static string GetAccessorNamespace(LocTableFile file)
        {
            return CompilationPipeline.GetAssemblyRootNamespaceFromScriptPath(file.GeneratedCodePath);
        }

        #endregion

        #region Private Methods

        private static HashSet<string> GetLocaleCodes(IReadOnlyList<Locale> locales)
        {
            return new HashSet<string>(locales.Select(locale => locale.Identifier.Code));
        }

        #endregion
    }
}
