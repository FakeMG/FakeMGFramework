using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Turns a table CSV into a <see cref="LocTable"/> and reports every problem that would otherwise surface later as a compile
    /// error, a wrong string on screen, or a smart string that formats nothing. The column layout is described by
    /// <see cref="LocTableHeader"/> and the cell rules by <see cref="LocTextRules"/>.
    /// </summary>
    public static class LocTableParser
    {
        private static readonly Regex TYPE_NAME_PATTERN = new(@"^[A-Za-z_][A-Za-z0-9_.]*\??$", RegexOptions.Compiled);

        #region Public Methods

        public static LocTableParseResult Parse(string tableName, string csvText)
        {
            var result = new LocTableParseResult();
            if (!LocKeyRules.IsIdentifier(tableName))
            {
                result.AddError($"Table name '{tableName}' must be a C# identifier, because the accessor class is named after it.");
            }

            List<CsvRecord> records = CsvReader.ReadRecords(csvText);
            if (records.Count == 0)
            {
                result.AddError("The CSV is empty. It needs at least the header row.");
                return result;
            }

            LocTableHeader header = LocTableHeader.Read(records[0].Fields);
            foreach (string error in header.Errors)
            {
                result.AddError(error);
            }

            if (result.HasErrors)
            {
                return result;
            }

            List<LocTableRow> rows = ReadRows(records, header, result);
            if (!result.HasErrors)
            {
                result.Table = new LocTable(tableName, header.LocaleCodes, rows);
            }

            return result;
        }

        #endregion

        #region Private Methods

        private static List<LocTableRow> ReadRows(List<CsvRecord> records, LocTableHeader header, LocTableParseResult result)
        {
            var rows = new List<LocTableRow>();
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 1; index < records.Count; index++)
            {
                LocTableRow row = ReadRow(records[index], header, result);
                if (row == null)
                {
                    continue;
                }

                if (!seenKeys.Add(row.Key))
                {
                    result.AddError($"Line {row.LineNumber}: key '{row.Key}' is used more than once.");
                    continue;
                }

                rows.Add(row);
            }

            return rows;
        }

        /// <returns>Null when the row is unusable; the reason is added to <paramref name="result"/>.</returns>
        private static LocTableRow ReadRow(CsvRecord record, LocTableHeader header, LocTableParseResult result)
        {
            int line = record.LineNumber;
            string key = record.GetFieldOrEmpty(0).Trim();
            if (key.Length == 0)
            {
                result.AddError($"Line {line}: the key is empty.");
                return null;
            }

            if (!LocKeyRules.IsValidKey(key))
            {
                result.AddError(
                    $"Line {line}: key '{key}' must be a C# identifier (gets a typed method) " +
                    "or dotted segments such as 'brick.name' (looked up by data).");
                return null;
            }

            List<LocParameter> parameters = ReadParameters(record, header, key, line, result);
            var textByLocaleCode = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int localeIndex = 0; localeIndex < header.LocaleCodes.Count; localeIndex++)
            {
                textByLocaleCode[header.LocaleCodes[localeIndex]] = record.GetFieldOrEmpty(header.LocaleColumnIndices[localeIndex]);
            }

            var row = new LocTableRow(key, parameters, textByLocaleCode, line);
            CheckTexts(row, header.LocaleCodes, result);
            return row;
        }

        private static List<LocParameter> ReadParameters(CsvRecord record, LocTableHeader header, string key, int line, LocTableParseResult result)
        {
            var parameters = new List<LocParameter>();
            string declaration = header.ParamsColumnIndex >= 0 ? record.GetFieldOrEmpty(header.ParamsColumnIndex).Trim() : string.Empty;
            if (declaration.Length == 0)
            {
                return parameters;
            }

            foreach (string part in declaration.Split(','))
            {
                string[] nameAndType = part.Split(':');
                string name = nameAndType[0].Trim();
                string typeName = nameAndType.Length == 2 ? nameAndType[1].Trim() : string.Empty;

                if (nameAndType.Length != 2 || !LocKeyRules.IsIdentifier(name) || !TYPE_NAME_PATTERN.IsMatch(typeName))
                {
                    result.AddError($"Line {line}: parameter '{part.Trim()}' of '{key}' must be written 'name:type', such as 'count:int'.");
                }
                else if (parameters.Exists(parameter => parameter.Name == name))
                {
                    result.AddError($"Line {line}: parameter '{name}' of '{key}' is declared twice.");
                }
                else
                {
                    parameters.Add(new LocParameter(name, typeName));
                }
            }

            if (!LocKeyRules.IsIdentifier(key))
            {
                result.AddWarning($"Line {line}: '{key}' is a lookup key, so it gets no typed method and its parameters are never filled.");
            }

            return parameters;
        }

        private static void CheckTexts(LocTableRow row, IReadOnlyList<string> localeCodes, LocTableParseResult result)
        {
            string sourceLocaleCode = localeCodes[0];
            foreach (string localeCode in localeCodes)
            {
                bool isSourceLocale = localeCode == sourceLocaleCode;
                foreach (string problem in LocTextRules.FindProblems(row.Key, row.Parameters, localeCode, row.GetText(localeCode), isSourceLocale))
                {
                    result.AddError($"Line {row.LineNumber}: {problem}");
                }
            }

            foreach (string warning in LocTextRules.FindUnusedParameters(row.Key, row.Parameters, row.GetText(sourceLocaleCode)))
            {
                result.AddWarning($"Line {row.LineNumber}: {warning}");
            }
        }

        #endregion
    }

    public sealed class LocTableParseResult
    {
        private readonly List<string> _errors = new();
        private readonly List<string> _warnings = new();

        /// <summary>Null whenever there are errors, so a broken CSV can never be half-applied.</summary>
        public LocTable Table { get; internal set; }

        public IReadOnlyList<string> Errors => _errors;
        public IReadOnlyList<string> Warnings => _warnings;
        public bool HasErrors => _errors.Count > 0;

        internal void AddError(string message) => _errors.Add(message);
        internal void AddWarning(string message) => _warnings.Add(message);
    }
}
