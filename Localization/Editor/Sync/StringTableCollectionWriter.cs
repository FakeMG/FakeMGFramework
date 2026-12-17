using System.Collections.Generic;
using System.IO;
using System.Linq;
using FakeMG.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Makes a Unity string table collection match a <see cref="LocTable"/> exactly. The collection is a generated cache of the
    /// CSV: keys missing from the CSV are removed, hand edits are overwritten, and the assets follow the CSV when it moves.
    /// </summary>
    /// <remarks>
    /// <see cref="Sync"/> and <see cref="FindDifferences"/> run the same private path, one writing and one only listing, so the
    /// drift check can never disagree with what a sync writes.
    /// </remarks>
    public static class StringTableCollectionWriter
    {
        #region Public Methods

        /// <returns>A line per change made.</returns>
        public static List<string> Sync(LocTable table, string folderPath, IReadOnlyList<Locale> locales)
        {
            return Reconcile(table, folderPath, locales, false);
        }

        /// <returns>A line per difference a sync would remove; empty when the collection matches the CSV.</returns>
        public static List<string> FindDifferences(LocTable table, string folderPath, IReadOnlyList<Locale> locales)
        {
            return Reconcile(table, folderPath, locales, true);
        }

        #endregion

        #region Private Methods

        private static List<string> Reconcile(LocTable table, string folderPath, IReadOnlyList<Locale> locales, bool isDryRun)
        {
            var differences = new List<string>();
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(table.Name);
            if (!collection)
            {
                differences.Add($"String table collection '{table.Name}' does not exist.");
                if (isDryRun)
                {
                    return differences;
                }

                collection = CreateCollection(table.Name, folderPath, locales);
            }

            SyncFolder(collection, folderPath, differences, isDryRun);
            SyncKeys(collection, table, differences, isDryRun);
            foreach (Locale locale in locales)
            {
                SyncLocaleTable(collection, table, locale, differences, isDryRun);
            }

            if (!collection.IsPreloadTableFlagSet())
            {
                differences.Add($"'{table.Name}' is not preloaded.");
                if (!isDryRun)
                {
                    collection.SetPreloadTableFlag(true, false);
                }
            }

            return differences;
        }

        private static StringTableCollection CreateCollection(string tableName, string folderPath, IReadOnlyList<Locale> locales)
        {
            Directory.CreateDirectory(folderPath);
            AssetDatabase.ImportAsset(folderPath);
            return LocalizationEditorSettings.CreateStringTableCollection(tableName, folderPath, locales.ToList());
        }

        /// <summary>Moves the collection's assets into the CSV's tables folder when the CSV has moved.</summary>
        private static void SyncFolder(StringTableCollection collection, string folderPath, List<string> differences, bool isDryRun)
        {
            List<Object> assets = GetAssets(collection);
            List<Object> strayAssets = assets.Where(asset => GetFolderPath(asset) != folderPath).ToList();
            if (strayAssets.Count == 0)
            {
                return;
            }

            differences.Add($"'{collection.TableCollectionName}' has {strayAssets.Count} assets outside {folderPath}.");
            if (isDryRun)
            {
                return;
            }

            Directory.CreateDirectory(folderPath);
            AssetDatabase.ImportAsset(folderPath);
            foreach (Object strayAsset in strayAssets)
            {
                string assetPath = AssetDatabase.GetAssetPath(strayAsset);
                string error = AssetDatabase.MoveAsset(assetPath, $"{folderPath}/{Path.GetFileName(assetPath)}");
                if (!string.IsNullOrEmpty(error))
                {
                    Echo.Error($"Could not move {assetPath} next to its CSV: {error}", context: strayAsset);
                }
            }
        }

        private static string GetFolderPath(Object asset) => Path.GetDirectoryName(AssetDatabase.GetAssetPath(asset))?.Replace('\\', '/');

        private static List<Object> GetAssets(StringTableCollection collection)
        {
            var assets = new List<Object> { collection, collection.SharedData };
            assets.AddRange(collection.StringTables);
            return assets.Where(asset => asset).ToList();
        }

        private static void SyncKeys(StringTableCollection collection, LocTable table, List<string> differences, bool isDryRun)
        {
            SharedTableData sharedData = collection.SharedData;
            int differenceCountBefore = differences.Count;
            var csvKeys = new HashSet<string>(table.Rows.Select(row => row.Key));
            List<SharedTableData.SharedTableEntry> staleEntries = sharedData.Entries.Where(entry => !csvKeys.Contains(entry.Key)).ToList();
            foreach (SharedTableData.SharedTableEntry staleEntry in staleEntries)
            {
                differences.Add($"'{table.Name}' has key '{staleEntry.Key}', which the CSV does not.");
                if (!isDryRun)
                {
                    // Removes the key from the shared data and its entry from every locale table, so none is left orphaned.
                    collection.RemoveEntry(staleEntry.Id);
                }
            }

            foreach (LocTableRow row in table.Rows.Where(row => sharedData.GetEntry(row.Key) == null))
            {
                differences.Add($"'{table.Name}' is missing key '{row.Key}'.");
                if (!isDryRun)
                {
                    sharedData.AddKey(row.Key);
                }
            }

            if (differences.Count > differenceCountBefore && !isDryRun)
            {
                EditorUtility.SetDirty(sharedData);
            }
        }

        private static void SyncLocaleTable(StringTableCollection collection, LocTable table, Locale locale, List<string> differences, bool isDryRun)
        {
            string localeCode = locale.Identifier.Code;
            var stringTable = collection.GetTable(locale.Identifier) as StringTable;
            if (!stringTable)
            {
                differences.Add($"'{table.Name}' has no {localeCode} table.");
                if (isDryRun)
                {
                    return;
                }

                stringTable = (StringTable)collection.AddNewTable(locale.Identifier);
            }

            int differenceCountBefore = differences.Count;
            foreach (LocTableRow row in table.Rows)
            {
                SyncEntry(stringTable, row, row.GetText(localeCode), differences, isDryRun);
            }

            if (differences.Count > differenceCountBefore && !isDryRun)
            {
                EditorUtility.SetDirty(stringTable);
            }
        }

        /// <remarks>
        /// An untranslated cell removes the entry instead of storing an empty string, because Unity only falls back to the
        /// fallback locale for a missing entry.
        /// </remarks>
        private static void SyncEntry(StringTable stringTable, LocTableRow row, string text, List<string> differences, bool isDryRun)
        {
            string localeCode = stringTable.LocaleIdentifier.Code;
            StringTableEntry entry = stringTable.GetEntry(row.Key);
            if (text.Length == 0)
            {
                if (entry == null)
                {
                    return;
                }

                differences.Add($"{localeCode} '{row.Key}' has text, but its CSV cell is empty.");
                if (!isDryRun)
                {
                    stringTable.RemoveEntry(row.Key);
                }

                return;
            }

            if (entry != null && entry.Value == text && entry.IsSmart == row.IsSmart)
            {
                return;
            }

            differences.Add($"{localeCode} '{row.Key}' differs from the CSV.");
            if (isDryRun)
            {
                return;
            }

            entry ??= stringTable.AddEntry(row.Key, text);
            entry.Value = text;
            entry.IsSmart = row.IsSmart;
        }

        #endregion
    }
}
