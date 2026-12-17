using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// The header row of a table CSV: <c>Key</c> first, then one column per locale code (the first is the source locale), plus
    /// the optional <c>Params</c> column (<c>count:int, name:string</c>) and <c>Comment</c> column (notes for translators)
    /// anywhere. The parser and the cell editor both read headers through this, so they always agree on which column is which.
    /// </summary>
    public sealed class LocTableHeader
    {
        public const string KEY_COLUMN = "Key";
        public const string PARAMS_COLUMN = "Params";
        public const string COMMENT_COLUMN = "Comment";

        private static readonly Regex LOCALE_CODE_PATTERN = new(@"^[A-Za-z]{2,3}(-[A-Za-z0-9]+)*$", RegexOptions.Compiled);

        private readonly List<string> _localeCodes = new();
        private readonly List<int> _localeColumnIndices = new();
        private readonly List<string> _errors = new();

        /// <summary>In column order. The first one is the source locale every other column translates.</summary>
        public IReadOnlyList<string> LocaleCodes => _localeCodes;

        public IReadOnlyList<int> LocaleColumnIndices => _localeColumnIndices;
        public int ParamsColumnIndex { get; private set; } = -1;
        public int CommentColumnIndex { get; private set; } = -1;
        public IReadOnlyList<string> Errors => _errors;
        public bool HasErrors => _errors.Count > 0;

        private LocTableHeader()
        {
        }

        #region Public Methods

        public static LocTableHeader Read(IReadOnlyList<string> cells)
        {
            var header = new LocTableHeader();
            header.ReadCells(cells);
            return header;
        }

        /// <returns>-1 when the header has no column for <paramref name="localeCode"/>.</returns>
        public int FindLocaleColumnIndex(string localeCode)
        {
            int localeIndex = _localeCodes.FindIndex(code => string.Equals(code, localeCode, StringComparison.OrdinalIgnoreCase));
            return localeIndex < 0 ? -1 : _localeColumnIndices[localeIndex];
        }

        #endregion

        #region Private Methods

        private void ReadCells(IReadOnlyList<string> cells)
        {
            if (cells.Count == 0 || !IsColumn(cells[0], KEY_COLUMN))
            {
                _errors.Add($"The first header cell must be '{KEY_COLUMN}'.");
            }

            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 1; index < cells.Count; index++)
            {
                ReadCell(cells[index].Trim(), index, seenNames);
            }

            if (_localeCodes.Count == 0)
            {
                _errors.Add("The header has no locale column. Add at least the source locale, such as 'en'.");
            }
        }

        private void ReadCell(string name, int index, HashSet<string> seenNames)
        {
            if (!seenNames.Add(name))
            {
                _errors.Add($"Header column '{name}' appears more than once.");
            }
            else if (IsColumn(name, PARAMS_COLUMN))
            {
                ParamsColumnIndex = index;
            }
            else if (IsColumn(name, COMMENT_COLUMN))
            {
                CommentColumnIndex = index;
            }
            else if (LOCALE_CODE_PATTERN.IsMatch(name))
            {
                _localeCodes.Add(name);
                _localeColumnIndices.Add(index);
            }
            else
            {
                _errors.Add(
                    $"Header column '{name}' is neither a locale code (such as 'en' or 'pt-BR') nor '{PARAMS_COLUMN}' or '{COMMENT_COLUMN}'.");
            }
        }

        private static bool IsColumn(string headerCell, string columnName)
        {
            return string.Equals(headerCell.Trim(), columnName, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
