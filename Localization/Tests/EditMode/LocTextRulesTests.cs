using System.Collections.Generic;
using System.Linq;
using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class LocTextRulesTests
    {
        private static readonly IReadOnlyList<LocParameter> COUNT_PARAMETER = new[] { new LocParameter("count", "int") };

        #region Public Methods

        [Test]
        public void FindProblems_DeclaredPlaceholder_IsFine()
        {
            Assert.That(LocTextRules.FindProblems("Days", COUNT_PARAMETER, "vi", "{count} ngày", false), Is.Empty);
        }

        [TestCase("")]
        [TestCase("   ")]
        public void FindProblems_BlankSourceText_IsRefused(string text)
        {
            Assert.That(LocTextRules.FindProblems("Days", COUNT_PARAMETER, "en", text, true), Has.Some.Contains("cannot be empty"));
        }

        [Test]
        public void FindProblems_BlankTranslation_IsFineBecauseItFallsBack()
        {
            Assert.That(LocTextRules.FindProblems("Days", COUNT_PARAMETER, "vi", string.Empty, false), Is.Empty);
        }

        [Test]
        public void FindProblems_UndeclaredPlaceholder_NamesItAndTheDeclaredOnes()
        {
            string problem = LocTextRules.FindProblems("Days", COUNT_PARAMETER, "vi", "{cuont} ngày", false).Single();

            Assert.That(problem, Does.Contain("{cuont}"));
            Assert.That(problem, Does.Contain("It takes {count}."));
        }

        [Test]
        public void FindProblems_IndexedPlaceholder_IsRefused()
        {
            Assert.That(LocTextRules.FindProblems("Days", COUNT_PARAMETER, "en", "{0} days", true), Has.Some.Contains("indexed placeholder"));
        }

        [Test]
        public void FindUnusedParameters_ParameterMissingFromSource_IsReported()
        {
            Assert.That(LocTextRules.FindUnusedParameters("Days", COUNT_PARAMETER, "Some days"), Has.Some.Contains("'count'"));
        }

        #endregion
    }
}
