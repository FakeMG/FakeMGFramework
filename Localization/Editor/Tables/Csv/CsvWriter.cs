using System.Collections.Generic;
using System.Text;

namespace FakeMG.Localization.Editor
{
    /// <summary>Writes RFC 4180 CSV that <see cref="CsvReader"/> and spreadsheet apps read back unchanged.</summary>
    public static class CsvWriter
    {
        private const string LINE_BREAK = "\r\n";

        #region Public Methods

        public static string Write(IEnumerable<IReadOnlyList<string>> records)
        {
            var builder = new StringBuilder();
            foreach (IReadOnlyList<string> record in records)
            {
                for (int index = 0; index < record.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }

                    AppendField(builder, record[index] ?? string.Empty);
                }

                builder.Append(LINE_BREAK);
            }

            return builder.ToString();
        }

        #endregion

        #region Private Methods

        private static void AppendField(StringBuilder builder, string field)
        {
            bool isQuoted = field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || field.Trim().Length != field.Length;
            if (!isQuoted)
            {
                builder.Append(field);
                return;
            }

            builder.Append('"').Append(field.Replace("\"", "\"\"")).Append('"');
        }

        #endregion
    }
}
