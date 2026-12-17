using System.Collections.Generic;
using FakeMG.Framework;
using UnityEditor;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Reads and writes cells of any table's CSV by table name, for inspectors and content tools. Reads see queued edits, so a
    /// field does not flash back to its old text before the CSV is saved.
    /// </summary>
    /// <remarks>
    /// Writes are queued: a tool that sets hundreds of cells in one go rewrites each CSV once, on the next editor update (an
    /// update subscription, because delayCall does not run while the editor is in the background) or right before a domain
    /// reload, which would otherwise drop the queue.
    /// </remarks>
    public static class LocTableTextAuthoring
    {
        private static readonly Dictionary<string, LocTableCsvEditor> _pendingEditorsByTableName = new();

        #region Public Methods

        /// <returns>The locale codes of the table's columns, source locale first; empty when the table has no valid CSV.</returns>
        public static IReadOnlyList<string> GetLocaleCodes(string tableName)
        {
            if (_pendingEditorsByTableName.TryGetValue(tableName, out LocTableCsvEditor pendingEditor))
            {
                return pendingEditor.LocaleCodes;
            }

            return LocTableCache.TryGetTable(tableName, out LocTable table) ? table.LocaleCodes : new List<string>();
        }

        /// <remarks>Reads the parsed cache unless the table has queued edits, because inspectors read on every repaint.</remarks>
        public static string GetText(string tableName, string key, string localeCode)
        {
            if (_pendingEditorsByTableName.TryGetValue(tableName, out LocTableCsvEditor pendingEditor))
            {
                return pendingEditor.GetText(key, localeCode);
            }

            return LocTableCache.TryGetRow(tableName, key, out LocTableRow row) ? row.GetText(localeCode) : string.Empty;
        }

        /// <summary>
        /// Queues a cell edit, written by <see cref="SavePendingEdits"/>. See <see cref="LocTableCsvEditor.SetText"/> for how
        /// missing rows and empty text behave.
        /// </summary>
        public static void QueueTextEdit(string tableName, string key, string localeCode, string text)
        {
            if (!TryGetEditor(tableName, out LocTableCsvEditor editor))
            {
                return;
            }

            _pendingEditorsByTableName[tableName] = editor;
            editor.SetText(key, localeCode, text);
            EditorApplication.update -= SavePendingEdits;
            EditorApplication.update += SavePendingEdits;
            AssemblyReloadEvents.beforeAssemblyReload -= SavePendingEdits;
            AssemblyReloadEvents.beforeAssemblyReload += SavePendingEdits;
        }

        /// <summary>Writes and imports queued edits now, for tools that need the CSVs on disk before they continue.</summary>
        public static void SavePendingEdits()
        {
            EditorApplication.update -= SavePendingEdits;
            AssemblyReloadEvents.beforeAssemblyReload -= SavePendingEdits;
            foreach (LocTableCsvEditor editor in _pendingEditorsByTableName.Values)
            {
                if (editor.Save())
                {
                    AssetDatabase.ImportAsset(editor.CsvPath);
                }
            }

            _pendingEditorsByTableName.Clear();
        }

        #endregion

        #region Private Methods

        private static bool TryGetEditor(string tableName, out LocTableCsvEditor editor)
        {
            if (_pendingEditorsByTableName.TryGetValue(tableName, out editor))
            {
                return true;
            }

            List<LocTableFile> files = LocTableFile.FindByTableName(tableName);
            if (files.Count != 1)
            {
                Echo.Error($"Editing the '{tableName}' table needs exactly one {tableName}{LocTableFile.EXTENSION}; found {files.Count}.");
                return false;
            }

            editor = LocTableCsvEditor.Open(files[0]);
            return true;
        }

        #endregion
    }
}
