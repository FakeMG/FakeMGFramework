using System.Collections.Generic;
using System.IO;
using System.Linq;
using FakeMG.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;

namespace FakeMG.Localization.Editor
{
    /// <summary>Regenerates everything derived from a table CSV: its Unity string tables and its typed accessor class.</summary>
    public static class LocTableSynchronizer
    {
        #region Public Methods

        [MenuItem(FakeMGEditorMenus.LOCALIZATION_SYNC_ALL_TABLES)]
        public static void SyncAllTables()
        {
            List<LocTableFile> files = LocTableFile.FindAll();
            foreach (LocTableFile file in files)
            {
                SyncTable(file);
            }

            Echo.Log($"Synced {files.Count} localization tables.");
        }

        /// <summary>
        /// Writes the table's string tables and accessor class, or logs every reason it cannot. A CSV that lacks a project
        /// locale's column gets the column added instead, and syncs again when that save is imported.
        /// </summary>
        public static void SyncTable(LocTableFile file)
        {
            TextAsset csv = LoadCsv(file);
            IReadOnlyList<Locale> locales = LocalizationEditorSettings.GetLocales();
            LocTableParseResult parseResult = file.Parse();
            foreach (string warning in parseResult.Warnings)
            {
                Echo.Warning($"{file.CsvPath}: {warning}", context: csv);
            }

            List<string> errors = FindErrors(file, parseResult, locales);
            foreach (string error in errors)
            {
                Echo.Error($"{file.CsvPath}: {error} The table was not synced.", context: csv);
            }

            if (errors.Count > 0 || AddMissingLocaleColumns(file, parseResult.Table, locales))
            {
                return;
            }

            WriteGeneratedFiles(file, parseResult.Table, locales, csv);
        }

        /// <returns>
        /// Every reason the generated string tables and accessor class are not what a sync of the CSV would write, including
        /// a CSV the sync would refuse. Empty means they match.
        /// </returns>
        public static List<string> FindProblems(LocTableFile file)
        {
            IReadOnlyList<Locale> locales = LocalizationEditorSettings.GetLocales();
            LocTableParseResult parseResult = file.Parse();
            List<string> problems = FindErrors(file, parseResult, locales);
            if (problems.Count > 0)
            {
                return problems;
            }

            LocTable table = parseResult.Table;
            problems.AddRange(StringTableCollectionWriter.FindDifferences(table, file.StringTablesFolderPath, locales));
            string currentCode = File.Exists(file.GeneratedCodePath) ? File.ReadAllText(file.GeneratedCodePath) : null;
            if (GenerateAccessorCode(file, table) != currentCode)
            {
                problems.Add($"{file.GeneratedCodePath} is not what the CSV generates.");
            }

            return problems;
        }

        /// <summary>
        /// Deletes the accessor class generated from a table CSV that no longer exists at <paramref name="removedCsvPath"/>, and
        /// its string table collection unless another CSV still defines the table.
        /// </summary>
        public static void DeleteGeneratedAssets(string removedCsvPath)
        {
            LocTableFile removedFile = LocTableFile.FromPath(removedCsvPath);
            AssetDatabase.DeleteAsset(removedFile.GeneratedCodePath);

            bool isTableStillDefined = LocTableFile.FindByTableName(removedFile.TableName).Count > 0;
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(removedFile.TableName);
            if (!isTableStillDefined && collection)
            {
                DeleteCollection(collection);
            }
        }

        #endregion

        #region Private Methods

        private static List<string> FindErrors(LocTableFile file, LocTableParseResult parseResult, IReadOnlyList<Locale> locales)
        {
            var errors = new List<string>(parseResult.Errors);
            if (parseResult.Table != null)
            {
                errors.AddRange(LocTableProjectRules.FindErrors(file, parseResult.Table, locales));
            }

            return errors;
        }

        /// <returns>Whether columns were added, in which case the import of the saved CSV syncs it again.</returns>
        private static bool AddMissingLocaleColumns(LocTableFile file, LocTable table, IReadOnlyList<Locale> locales)
        {
            List<string> missingLocaleCodes = LocTableProjectRules.FindMissingLocaleCodes(table, locales);
            if (missingLocaleCodes.Count == 0 || !file.IsProjectAsset)
            {
                return false;
            }

            LocTableCsvEditor editor = LocTableCsvEditor.Open(file);
            foreach (string localeCode in missingLocaleCodes)
            {
                editor.AddLocaleColumn(localeCode);
            }

            editor.Save();
            Echo.Log($"{file.CsvPath}: added empty columns for {string.Join(", ", missingLocaleCodes)}.", context: LoadCsv(file));
            AssetDatabase.ImportAsset(file.CsvPath);
            return true;
        }

        private static void WriteGeneratedFiles(LocTableFile file, LocTable table, IReadOnlyList<Locale> locales, TextAsset csv)
        {
            List<string> changes = StringTableCollectionWriter.Sync(table, file.StringTablesFolderPath, locales);
            bool hasCodeChanged = WriteAccessorCodeIfChanged(file, table);
            if (changes.Count > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (changes.Count > 0 || hasCodeChanged)
            {
                Echo.Log($"Synced localization table '{table.Name}': {changes.Count} string table changes.", context: csv);
            }
        }

        /// <returns>Whether the file on disk changed.</returns>
        private static bool WriteAccessorCodeIfChanged(LocTableFile file, LocTable table)
        {
            string code = GenerateAccessorCode(file, table);
            bool isOnDisk = File.Exists(file.GeneratedCodePath);
            if (code == null)
            {
                return isOnDisk && AssetDatabase.DeleteAsset(file.GeneratedCodePath);
            }

            if (isOnDisk && File.ReadAllText(file.GeneratedCodePath) == code)
            {
                return false;
            }

            File.WriteAllText(file.GeneratedCodePath, code);
            AssetDatabase.ImportAsset(file.GeneratedCodePath);
            return true;
        }

        /// <returns>Null for a table with no accessor keys, which gets no class.</returns>
        /// <remarks>Only called for tables that passed <see cref="LocTableProjectRules"/>, so a root namespace exists.</remarks>
        private static string GenerateAccessorCode(LocTableFile file, LocTable table)
        {
            if (!LocAccessorCodeGenerator.HasAccessors(table))
            {
                return null;
            }

            string namespaceName = LocTableProjectRules.GetAccessorNamespace(file);
            return LocAccessorCodeGenerator.Generate(table, namespaceName, Path.GetFileName(file.CsvPath));
        }

        private static void DeleteCollection(StringTableCollection collection)
        {
            var assetPaths = new List<string> { AssetDatabase.GetAssetPath(collection), AssetDatabase.GetAssetPath(collection.SharedData) };
            assetPaths.AddRange(collection.StringTables.Select(AssetDatabase.GetAssetPath));
            foreach (string assetPath in assetPaths.Where(path => !string.IsNullOrEmpty(path)).Distinct())
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private static TextAsset LoadCsv(LocTableFile file) => AssetDatabase.LoadAssetAtPath<TextAsset>(file.CsvPath);

        #endregion
    }
}
