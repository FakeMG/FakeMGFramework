using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class SmartPlaceholderParserTests
    {
        #region Public Methods

        [Test]
        public void ExtractPlaceholderNames_PlainPlaceholders_ReturnsEachNameOnceInOrder()
        {
            Assert.That(SmartPlaceholderParser.ExtractPlaceholderNames("{name} has {count} {name}"), Is.EqualTo(new[] { "name", "count" }));
        }

        [Test]
        public void ExtractPlaceholderNames_FormattersAndNestedPlaceholders_ReturnsEveryArgument()
        {
            string text = "{count:plural:{count} day|{count} days} {gender:choose(m|f):Mr|Mrs} {player.Name} {age,5}";

            Assert.That(SmartPlaceholderParser.ExtractPlaceholderNames(text), Is.EqualTo(new[] { "count", "gender", "player", "age" }));
        }

        [Test]
        public void ExtractPlaceholderNames_EscapedBraceAndNamelessPlaceholder_AreNotArguments()
        {
            Assert.That(SmartPlaceholderParser.ExtractPlaceholderNames(@"\{literal} {count:plural:{} item|{} items}"), Is.EqualTo(new[] { "count" }));
        }

        [Test]
        public void ExtractPlaceholderNames_NoPlaceholders_ReturnsEmpty()
        {
            Assert.That(SmartPlaceholderParser.ExtractPlaceholderNames("Just text with <b>tags</b>"), Is.Empty);
        }

        [TestCase("Day {0}", true)]
        [TestCase("{1:plural:a|b}", true)]
        [TestCase("Day {day}", false)]
        [TestCase(@"\{0}", false)]
        public void HasIndexedPlaceholder_DetectsOnlyUnescapedIndexes(string text, bool expected)
        {
            Assert.That(SmartPlaceholderParser.HasIndexedPlaceholder(text), Is.EqualTo(expected));
        }

        #endregion
    }
}
