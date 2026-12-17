using System;
using System.IO;
using FakeMG.Localization.Editor;
using NUnit.Framework;
using UnityEditor;

namespace FakeMG.Localization.Tests
{
    /// <remarks>Works on a CSV in a temporary folder outside Assets, so no table is imported or synced.</remarks>
    public sealed class LocTableCsvEditorTests
    {
        private string _folderPath;
        private string _csvPath;

        #region Test Lifecycle

        [SetUp]
        public void SetUp()
        {
            _folderPath = FileUtil.GetUniqueTempPathInProject();
            Directory.CreateDirectory(_folderPath);
            _csvPath = Path.Combine(_folderPath, "Items" + LocTableFile.EXTENSION).Replace('\\', '/');
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_folderPath, true);

        #endregion

        #region Public Methods

        [Test]
        public void SetText_NewKey_InsertsItInSortedPositionAndKeepsOtherColumns()
        {
            LocTableCsvEditor editor = OpenWith("Key,en,vi,Comment\na.name,A,Ă,first\nc.name,C,,third\n");

            editor.SetText("b.name", "en", "B");
            editor.Save();

            LocTable table = ReadBack();
            Assert.That(table.Rows[1].Key, Is.EqualTo("b.name"));
            Assert.That(table.Rows[0].GetText("vi"), Is.EqualTo("Ă"));
            Assert.That(File.ReadAllText(_csvPath), Does.Contain("a.name,A,Ă,first"));
        }

        [Test]
        public void SetText_ExistingKeyInAnotherLocale_ChangesOnlyThatCell()
        {
            LocTableCsvEditor editor = OpenWith("Key,en,vi\na.name,A,\n");

            editor.SetText("a.name", "vi", "Ă");
            editor.Save();

            Assert.That(ReadBack().Rows[0].GetText("vi"), Is.EqualTo("Ă"));
            Assert.That(ReadBack().Rows[0].GetText("en"), Is.EqualTo("A"));
        }

        [Test]
        public void SetText_EmptySourceText_RemovesTheRow()
        {
            LocTableCsvEditor editor = OpenWith("Key,en,vi\na.name,A,Ă\nb.name,B,\n");

            editor.SetText("a.name", "en", string.Empty);
            editor.Save();

            Assert.That(ReadBack().Rows, Has.Count.EqualTo(1));
            Assert.That(ReadBack().TryGetRow("a.name", out _), Is.False);
        }

        /// <summary>Regression: spaces typed into a source cell used to reach the CSV, and the parser then refused the table.</summary>
        [Test]
        public void SetText_WhitespaceOnlySourceText_RemovesTheRowLikeEmptyText()
        {
            LocTableCsvEditor editor = OpenWith("Key,en,vi\na.name,A,Ă\nb.name,B,\n");

            editor.SetText("a.name", "en", "   ");
            editor.Save();

            LocTableParseResult result = LocTableFile.FromPath(_csvPath).Parse();
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.Table.TryGetRow("a.name", out _), Is.False);
        }

        [Test]
        public void SetText_EmptyTextForMissingKey_AddsNothing()
        {
            LocTableCsvEditor editor = OpenWith("Key,en,vi\na.name,A,\n");

            editor.SetText("b.name", "vi", string.Empty);
            editor.Save();

            Assert.That(ReadBack().Rows, Has.Count.EqualTo(1));
        }

        [Test]
        public void SetText_TextWithCommasQuotesAndLineBreaks_RoundTrips()
        {
            LocTableCsvEditor editor = OpenWith("Key,en\na.description,old\n");
            const string text = "Hot, \"sharp\"\nand heavy";

            editor.SetText("a.description", "en", text);
            editor.Save();

            Assert.That(ReadBack().Rows[0].GetText("en"), Is.EqualTo(text));
        }

        [Test]
        public void SetText_UnknownLocaleColumn_Throws()
        {
            LocTableCsvEditor editor = OpenWith("Key,en\na.name,A\n");

            Assert.Throws<ArgumentException>(() => editor.SetText("a.name", "fr", "Un"));
        }

        [Test]
        public void GetText_MissingKeyOrColumn_ReturnsEmpty()
        {
            LocTableCsvEditor editor = OpenWith("Key,en\na.name,A\n");

            Assert.That(editor.GetText("missing", "en"), Is.Empty);
            Assert.That(editor.GetText("a.name", "fr"), Is.Empty);
        }

        [Test]
        public void SourceLocaleCode_IsTheFirstLocaleColumnAfterReservedOnes()
        {
            LocTableCsvEditor editor = OpenWith("Key,Params,Comment,vi,en\na,,,Ă,A\n");

            Assert.That(editor.SourceLocaleCode, Is.EqualTo("vi"));
        }

        [Test]
        public void Open_CsvWithoutLocaleColumn_Throws()
        {
            File.WriteAllText(_csvPath, "Key,Comment\na,note\n");

            Assert.Throws<InvalidDataException>(() => LocTableCsvEditor.Open(LocTableFile.FromPath(_csvPath)));
        }

        /// <summary>Regression: the editor used to take any unreserved column, such as Notes, as the source locale.</summary>
        [Test]
        public void Open_HeaderColumnTheParserRejects_Throws()
        {
            File.WriteAllText(_csvPath, "Key,Notes,en\na,note,A\n");

            Assert.Throws<InvalidDataException>(() => LocTableCsvEditor.Open(LocTableFile.FromPath(_csvPath)));
        }

        [Test]
        public void AddLocaleColumn_NewLocale_AppendsAnEmptyColumnThatFallsBack()
        {
            LocTableCsvEditor editor = OpenWith("Key,en\na.name,A\n");

            editor.AddLocaleColumn("vi");
            editor.Save();

            Assert.That(ReadBack().LocaleCodes, Is.EqualTo(new[] { "en", "vi" }));
            Assert.That(ReadBack().Rows[0].GetText("vi"), Is.Empty);
        }

        [Test]
        public void Save_NothingChanged_DoesNotWrite()
        {
            LocTableCsvEditor editor = OpenWith("Key,en\na.name,A\n");

            editor.SetText("a.name", "en", "A");

            Assert.That(editor.Save(), Is.False);
        }

        #endregion

        #region Private Methods

        private LocTableCsvEditor OpenWith(string csv)
        {
            File.WriteAllText(_csvPath, csv);
            return LocTableCsvEditor.Open(LocTableFile.FromPath(_csvPath));
        }

        private LocTable ReadBack() => LocTableFile.FromPath(_csvPath).Parse().Table;

        #endregion
    }
}
