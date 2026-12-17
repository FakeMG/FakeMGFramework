using System.Collections.Generic;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// One localization table as its CSV describes it. The CSV is the only source of truth: Unity's string tables and the typed
    /// accessor class are both generated from this.
    /// </summary>
    public sealed class LocTable
    {
        private readonly Dictionary<string, LocTableRow> _rowsByKey = new();

        public string Name { get; }

        /// <summary>In column order. The first one is the source locale every other column translates.</summary>
        public IReadOnlyList<string> LocaleCodes { get; }

        public IReadOnlyList<LocTableRow> Rows { get; }

        public string SourceLocaleCode => LocaleCodes[0];

        public LocTable(string name, IReadOnlyList<string> localeCodes, IReadOnlyList<LocTableRow> rows)
        {
            Name = name;
            LocaleCodes = localeCodes;
            Rows = rows;
            foreach (LocTableRow row in rows)
            {
                _rowsByKey[row.Key] = row;
            }
        }

        public bool TryGetRow(string key, out LocTableRow row) => _rowsByKey.TryGetValue(key, out row);
    }

    public sealed class LocTableRow
    {
        private readonly IReadOnlyDictionary<string, string> _textByLocaleCode;

        public string Key { get; }
        public IReadOnlyList<LocParameter> Parameters { get; }
        public int LineNumber { get; }

        /// <summary>Unity only runs smart-string formatting on entries flagged smart, and only entries with arguments need it.</summary>
        public bool IsSmart => Parameters.Count > 0;

        public bool HasAccessor => LocKeyRules.IsIdentifier(Key);

        public LocTableRow(string key, IReadOnlyList<LocParameter> parameters, IReadOnlyDictionary<string, string> textByLocaleCode, int lineNumber)
        {
            Key = key;
            Parameters = parameters;
            _textByLocaleCode = textByLocaleCode;
            LineNumber = lineNumber;
        }

        /// <returns>An empty string for an untranslated cell, which Unity then fills from the fallback locale.</returns>
        public string GetText(string localeCode) => _textByLocaleCode.TryGetValue(localeCode, out string text) ? text : string.Empty;
    }

    public readonly struct LocParameter
    {
        public string Name { get; }
        public string TypeName { get; }

        public LocParameter(string name, string typeName)
        {
            Name = name;
            TypeName = typeName;
        }
    }
}
