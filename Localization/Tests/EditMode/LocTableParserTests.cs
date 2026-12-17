using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class LocTableParserTests
    {
        private const string TABLE_NAME = "MainMenu";

        #region Public Methods

        [Test]
        public void Parse_ValidTable_ReadsLocalesRowsAndParameters()
        {
            LocTableParseResult result = LocTableParser.Parse(TABLE_NAME,
                "Key,Params,en,vi,Comment\nDaysAgo,count:int,{count} days ago,{count} ngày trước,Shown on save rows");

            LocTableRow row = result.Table.Rows[0];
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.Table.LocaleCodes, Is.EqualTo(new[] { "en", "vi" }));
            Assert.That(result.Table.SourceLocaleCode, Is.EqualTo("en"));
            Assert.That(row.Parameters[0].Name, Is.EqualTo("count"));
            Assert.That(row.Parameters[0].TypeName, Is.EqualTo("int"));
            Assert.That(row.GetText("vi"), Is.EqualTo("{count} ngày trước"));
            Assert.That(row.IsSmart, Is.True);
        }

        [Test]
        public void Parse_RowWithoutParameters_IsNotSmart()
        {
            LocTableRow row = LocTableParser.Parse(TABLE_NAME, "Key,en\nWorlds,WORLDS").Table.Rows[0];

            Assert.That(row.IsSmart, Is.False);
            Assert.That(row.HasAccessor, Is.True);
        }

        [Test]
        public void Parse_DottedLookupKey_IsAcceptedWithoutAccessor()
        {
            LocTableRow row = LocTableParser.Parse("Identity", "Key,en\nbrick.name,Brick").Table.Rows[0];

            Assert.That(row.HasAccessor, Is.False);
        }

        [Test]
        public void Parse_UntranslatedCell_ReturnsEmptyText()
        {
            LocTableRow row = LocTableParser.Parse(TABLE_NAME, "Key,en,vi\nWorlds,WORLDS,").Table.Rows[0];

            Assert.That(row.GetText("vi"), Is.Empty);
        }

        [TestCase("Key,en\nWorlds,A\nWorlds,B", "more than once")]
        [TestCase("Key,en\nnew,New", "C# identifier")]
        [TestCase("Key,en\nhas space,Text", "C# identifier")]
        [TestCase("Key,en\n,Text", "key is empty")]
        [TestCase("Key,en,vi\nWorlds,,THẾ GIỚI", "no en text")]
        [TestCase("Key,en\nWorlds,\"   \"", "no en text")]
        [TestCase("Name,en\nWorlds,WORLDS", "first header cell")]
        [TestCase("Key,English\nWorlds,WORLDS", "neither a locale code")]
        [TestCase("Key,Comment\nWorlds,note", "no locale column")]
        [TestCase("Key,en,en\nWorlds,A,B", "more than once")]
        [TestCase("Key,en\nDay,Day {day}", "{day}, which is not declared")]
        [TestCase("Key,Params,en,vi\nDay,day:int,Day {day},Ngày {dya}", "vi text of 'Day' uses {dya}")]
        [TestCase("Key,Params,en\nDay,day,Day {day}", "'name:type'")]
        [TestCase("Key,Params,en\nDay,day:int,Day {0}", "indexed placeholder")]
        public void Parse_InvalidTable_ReportsTheProblemAndReturnsNoTable(string csv, string expectedMessagePart)
        {
            LocTableParseResult result = LocTableParser.Parse(TABLE_NAME, csv);

            Assert.That(result.Table, Is.Null);
            Assert.That(result.Errors, Has.Some.Contains(expectedMessagePart));
        }

        [Test]
        public void Parse_TableNameThatIsNotAnIdentifier_ReportsAnError()
        {
            Assert.That(LocTableParser.Parse("Main Menu", "Key,en\nWorlds,WORLDS").HasErrors, Is.True);
        }

        [Test]
        public void Parse_EmptyCsv_ReportsAnError()
        {
            Assert.That(LocTableParser.Parse(TABLE_NAME, string.Empty).Errors, Has.Some.Contains("empty"));
        }

        [Test]
        public void Parse_ErrorOnLaterRow_PointsAtItsSpreadsheetLine()
        {
            LocTableParseResult result = LocTableParser.Parse(TABLE_NAME, "Key,en\nA,\"multi\nline\"\nnew,New");

            Assert.That(result.Errors[0], Does.StartWith("Line 4:"));
        }

        [Test]
        public void Parse_ParameterUnusedBySourceText_WarnsButStillParses()
        {
            LocTableParseResult result = LocTableParser.Parse(TABLE_NAME, "Key,Params,en\nDay,day:int,Today");

            Assert.That(result.Table, Is.Not.Null);
            Assert.That(result.Warnings, Has.Some.Contains("never used"));
        }

        [Test]
        public void Parse_ParametersOnLookupKey_Warns()
        {
            LocTableParseResult result = LocTableParser.Parse("Identity", "Key,Params,en\nbrick.name,count:int,{count} Brick");

            Assert.That(result.Warnings, Has.Some.Contains("lookup key"));
        }

        [Test]
        public void Parse_HeaderNamesInAnyCase_AreRecognised()
        {
            LocTableParseResult result = LocTableParser.Parse(TABLE_NAME, "key,PARAMS,en,comment\nDay,day:int,Day {day},note");

            Assert.That(result.Errors, Is.Empty);
        }

        #endregion
    }
}
