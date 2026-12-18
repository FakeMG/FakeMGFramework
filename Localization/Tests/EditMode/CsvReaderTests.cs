using System.Collections.Generic;
using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class CsvReaderTests
    {
        #region Public Methods

        [Test]
        public void ReadRecords_PlainFields_SplitsOnCommas()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("Key,en\nHello,Hi");

            Assert.That(records, Has.Count.EqualTo(2));
            Assert.That(records[1].Fields, Is.EqualTo(new[] { "Hello", "Hi" }));
        }

        [Test]
        public void ReadRecords_QuotedFieldWithCommaQuoteAndLineBreak_KeepsThemInsideTheField()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("Key,en\nTip,\"Eat, sleep \"\"well\"\"\nrepeat\"");

            Assert.That(records[1].Fields[1], Is.EqualTo("Eat, sleep \"well\"\nrepeat"));
        }

        [Test]
        public void ReadRecords_LineBreakInsideQuotes_ReportsTheLineTheNextRecordStartsOn()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("Key,en\nA,\"one\ntwo\"\nB,three");

            Assert.That(records[2].LineNumber, Is.EqualTo(4));
        }

        [Test]
        public void ReadRecords_ByteOrderMarkAndWindowsLineEndings_AreNotPartOfTheFields()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("﻿Key,en\r\nHello,Hi\r\n");

            Assert.That(records[0].Fields[0], Is.EqualTo("Key"));
            Assert.That(records[1].Fields[1], Is.EqualTo("Hi"));
        }

        [Test]
        public void ReadRecords_WindowsLineBreakInsideQuotes_BecomesALineFeed()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("Key,en\r\nTip,\"one\r\ntwo\"\r\n");

            Assert.That(records[1].Fields[1], Is.EqualTo("one\ntwo"));
        }

        [Test]
        public void ReadRecords_BlankAndCommaOnlyLines_AreSkipped()
        {
            List<CsvRecord> records = CsvReader.ReadRecords("Key,en\n\n,,\nHello,Hi\n");

            Assert.That(records, Has.Count.EqualTo(2));
        }

        [Test]
        public void ReadRecords_EmptyText_ReturnsNoRecords()
        {
            Assert.That(CsvReader.ReadRecords(string.Empty), Is.Empty);
        }

        [Test]
        public void GetFieldOrEmpty_IndexPastTheRecord_ReturnsEmpty()
        {
            CsvRecord record = CsvReader.ReadRecords("Hello")[0];

            Assert.That(record.GetFieldOrEmpty(3), Is.Empty);
        }

        [Test]
        public void WriteThenRead_FieldsNeedingQuotes_RoundTripUnchanged()
        {
            var fields = new[] { "Key", "a, b", "say \"hi\"", "line\nbreak", " padded ", "" };

            string text = CsvWriter.Write(new[] { fields });

            Assert.That(CsvReader.ReadRecords(text)[0].Fields, Is.EqualTo(fields));
        }

        #endregion
    }
}
