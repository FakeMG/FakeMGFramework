using System.Collections.Generic;
using System.Linq;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// The project's tables parsed from their CSVs, for inspectors and validation. Parsed once and kept until a CSV is
    /// imported, moved or deleted, because inspectors ask on every repaint.
    /// </summary>
    /// <remarks>
    /// <see cref="LocTableSyncQueue"/> clears it on every CSV import, whether or not the sync then accepts the table, so a CSV
    /// saved in a broken state never keeps showing its last good text.
    /// </remarks>
    public static class LocTableCache
    {
        private static Dictionary<string, LocTable> _tablesByName;

        #region Public Methods

        /// <remarks>A table whose CSV has errors is left out; the sync reports those errors.</remarks>
        public static IReadOnlyCollection<LocTable> GetTables() => GetTablesByName().Values;

        public static bool TryGetRow(string tableName, string key, out LocTableRow row)
        {
            row = null;
            return TryGetTable(tableName, out LocTable table) && table.TryGetRow(key ?? string.Empty, out row);
        }

        public static bool TryGetTable(string tableName, out LocTable table)
        {
            return GetTablesByName().TryGetValue(tableName ?? string.Empty, out table);
        }

        #endregion

        #region Internal Methods

        internal static void Clear() => _tablesByName = null;

        #endregion

        #region Private Methods

        private static Dictionary<string, LocTable> GetTablesByName()
        {
            if (_tablesByName != null)
            {
                return _tablesByName;
            }

            _tablesByName = new Dictionary<string, LocTable>();
            foreach (LocTable table in LocTableFile.FindAll().Select(file => file.Parse().Table).Where(table => table != null))
            {
                _tablesByName.TryAdd(table.Name, table);
            }

            return _tablesByName;
        }

        #endregion
    }
}
