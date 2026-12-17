using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class LocTableHeaderTests
    {
        #region Public Methods

        [Test]
        public void Read_ReservedColumnsAnywhere_FindsLocalesInOrder()
        {
            LocTableHeader header = LocTableHeader.Read(new[] { "Key", "Comment", "vi", "Params", "en" });

            Assert.That(header.HasErrors, Is.False);
            Assert.That(header.LocaleCodes, Is.EqualTo(new[] { "vi", "en" }));
            Assert.That(header.ParamsColumnIndex, Is.EqualTo(3));
            Assert.That(header.CommentColumnIndex, Is.EqualTo(1));
        }

        [Test]
        public void FindLocaleColumnIndex_IgnoresCaseAndReturnsMinusOneWhenMissing()
        {
            LocTableHeader header = LocTableHeader.Read(new[] { "Key", "Params", "en" });

            Assert.That(header.FindLocaleColumnIndex("EN"), Is.EqualTo(2));
            Assert.That(header.FindLocaleColumnIndex("vi"), Is.EqualTo(-1));
        }

        [Test]
        public void Read_UnknownColumn_IsAnError()
        {
            Assert.That(LocTableHeader.Read(new[] { "Key", "Notes", "en" }).Errors, Has.Some.Contains("'Notes'"));
        }

        #endregion
    }
}
