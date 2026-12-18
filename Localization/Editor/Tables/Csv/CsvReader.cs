using System.Collections.Generic;
using System.Text;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Reads RFC 4180 CSV, the format spreadsheet apps save: quoted fields may hold commas, line breaks and doubled quotes.
    /// </summary>
    public static class CsvReader
    {
        private const char BYTE_ORDER_MARK = '\uFEFF';

        #region Public Methods

        /// <returns>One list of fields per record. Records made only of empty fields are dropped.</returns>
        public static List<CsvRecord> ReadRecords(string text)
        {
            var records = new List<CsvRecord>();
            var fields = new List<string>();
            var field = new StringBuilder();
            bool isInsideQuotes = false;
            int lineNumber = 1;
            int recordLineNumber = 1;
            int start = text.Length > 0 && text[0] == BYTE_ORDER_MARK ? 1 : 0;

            for (int index = start; index < text.Length; index++)
            {
                char character = text[index];

                if (isInsideQuotes)
                {
                    if (character == '"' && IsNext(text, index, '"'))
                    {
                        field.Append('"');
                        index++;
                    }
                    else if (character == '"')
                    {
                        isInsideQuotes = false;
                    }
                    else if (character == '\r' && IsNext(text, index, '\n'))
                    {
                        // Git's autocrlf rewrites line breaks inside quoted cells too; the text must not depend on checkout.
                    }
                    else
                    {
                        if (character == '\n')
                        {
                            lineNumber++;
                        }

                        field.Append(character);
                    }

                    continue;
                }

                switch (character)
                {
                    case '"':
                        isInsideQuotes = true;
                        break;
                    case ',':
                        fields.Add(field.ToString());
                        field.Clear();
                        break;
                    case '\r':
                        break;
                    case '\n':
                        AddRecordIfNotBlank(records, fields, field, recordLineNumber);
                        lineNumber++;
                        recordLineNumber = lineNumber;
                        break;
                    default:
                        field.Append(character);
                        break;
                }
            }

            AddRecordIfNotBlank(records, fields, field, recordLineNumber);
            return records;
        }

        #endregion

        #region Private Methods

        private static bool IsNext(string text, int index, char expected)
        {
            return index + 1 < text.Length && text[index + 1] == expected;
        }

        private static void AddRecordIfNotBlank(List<CsvRecord> records, List<string> fields, StringBuilder field, int lineNumber)
        {
            fields.Add(field.ToString());
            field.Clear();

            if (fields.Exists(value => value.Length > 0))
            {
                records.Add(new CsvRecord(new List<string>(fields), lineNumber));
            }

            fields.Clear();
        }

        #endregion
    }

    public sealed class CsvRecord
    {
        public IReadOnlyList<string> Fields { get; }

        /// <summary>The line the record starts on, counted from 1, so errors can point at the row a person sees.</summary>
        public int LineNumber { get; }

        public CsvRecord(IReadOnlyList<string> fields, int lineNumber)
        {
            Fields = fields;
            LineNumber = lineNumber;
        }

        public string GetFieldOrEmpty(int index) => index < Fields.Count ? Fields[index] : string.Empty;
    }
}
