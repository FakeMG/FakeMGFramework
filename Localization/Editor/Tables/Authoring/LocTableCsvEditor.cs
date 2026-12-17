using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Edits cells of a table CSV in place, so tools can write text into the single source of truth. Column order, comments
    /// and untouched rows are kept as they are. Only the file is written; importing it is the caller's choice.
    /// </summary>
    public sealed class LocTableCsvEditor
    {
        private static readonly UTF8Encoding UTF8_WITH_BYTE_ORDER_MARK = new(true);

        private readonly List<List<string>> _records;
        private LocTableHeader _header;
        private bool _hasChanges;

        public string CsvPath { get; }

        /// <summary>In column order. The first one is the source locale every other column translates.</summary>
        public IReadOnlyList<string> LocaleCodes => _header.LocaleCodes;

        public string SourceLocaleCode => _header.LocaleCodes[0];

        private LocTableCsvEditor(string csvPath, List<List<string>> records, LocTableHeader header)
        {
            CsvPath = csvPath;
            _records = records;
            _header = header;
        }

        #region Public Methods

        /// <exception cref="InvalidDataException">The CSV header is not one the parser accepts.</exception>
        public static LocTableCsvEditor Open(LocTableFile file)
        {
            List<List<string>> records = CsvReader.ReadRecords(File.ReadAllText(file.CsvPath))
                .Select(record => record.Fields.ToList())
                .ToList();
            LocTableHeader header = LocTableHeader.Read(records.Count > 0 ? records[0] : new List<string>());
            if (header.HasErrors)
            {
                throw new InvalidDataException($"{file.CsvPath}: {string.Join(" ", header.Errors)}");
            }

            return new LocTableCsvEditor(file.CsvPath, records, header);
        }

        /// <returns>An empty string when the key or the column does not exist.</returns>
        public string GetText(string key, string localeCode)
        {
            int columnIndex = _header.FindLocaleColumnIndex(localeCode);
            List<string> record = FindRecord(key);
            bool isCellPresent = columnIndex >= 0 && record != null && columnIndex < record.Count;
            return isCellPresent ? record[columnIndex] : string.Empty;
        }

        /// <summary>
        /// Adds the row when it is missing. Clearing the source-locale text removes the whole row, because a row without
        /// source text means the key has no text at all. Whitespace-only text counts as cleared, as it does for the parser,
        /// so no tool can write a cell that makes the sync refuse the whole table.
        /// </summary>
        /// <exception cref="ArgumentException">The CSV has no column for <paramref name="localeCode"/>.</exception>
        public void SetText(string key, string localeCode, string text)
        {
            int columnIndex = _header.FindLocaleColumnIndex(localeCode);
            if (columnIndex < 0)
            {
                throw new ArgumentException($"{CsvPath} has no '{localeCode}' column.", nameof(localeCode));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = string.Empty;
            }

            List<string> record = FindRecord(key);
            if (localeCode == SourceLocaleCode && text.Length == 0)
            {
                _hasChanges |= record != null && _records.Remove(record);
                return;
            }

            if (record == null)
            {
                if (text.Length == 0)
                {
                    return;
                }

                record = InsertRecord(key);
            }

            PadToColumn(record, columnIndex);
            if (record[columnIndex] == text)
            {
                return;
            }

            record[columnIndex] = text;
            _hasChanges = true;
        }

        /// <summary>Appends an empty column for <paramref name="localeCode"/>; its cells then fall back to the source locale.</summary>
        public void AddLocaleColumn(string localeCode)
        {
            if (_header.FindLocaleColumnIndex(localeCode) >= 0)
            {
                return;
            }

            _records[0].Add(localeCode);
            _header = LocTableHeader.Read(_records[0]);
            _hasChanges = true;
        }

        /// <returns>Whether the file was written, which it is only when something changed.</returns>
        public bool Save()
        {
            if (!_hasChanges)
            {
                return false;
            }

            File.WriteAllText(CsvPath, CsvWriter.Write(_records), UTF8_WITH_BYTE_ORDER_MARK);
            _hasChanges = false;
            return true;
        }

        #endregion

        #region Private Methods

        private List<string> FindRecord(string key)
        {
            for (int index = 1; index < _records.Count; index++)
            {
                if (string.Equals(_records[index][0].Trim(), key, StringComparison.Ordinal))
                {
                    return _records[index];
                }
            }

            return null;
        }

        /// <summary>Inserts before the first row whose key sorts after it, so a sorted table stays sorted.</summary>
        private List<string> InsertRecord(string key)
        {
            var record = new List<string> { key };
            int insertIndex = _records.FindIndex(1, existing => string.CompareOrdinal(existing[0].Trim(), key) > 0);
            _records.Insert(insertIndex < 0 ? _records.Count : insertIndex, record);
            _hasChanges = true;
            return record;
        }

        private static void PadToColumn(List<string> record, int columnIndex)
        {
            while (record.Count <= columnIndex)
            {
                record.Add(string.Empty);
            }
        }

        #endregion
    }
}
