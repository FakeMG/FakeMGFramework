using System.Collections.Generic;
using System.Linq;
using FakeMG.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// Finds what would show the wrong text in a build: tables whose generated files no longer match their CSV, and
    /// <see cref="LocalizedText"/> references to keys that no longer exist. Builds fail on either.
    /// </summary>
    /// <remarks>The Find methods only collect; the menu command and the build step log what they find.</remarks>
    public sealed class LocalizationValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        #region Public Methods

        public void OnPreprocessBuild(BuildReport report)
        {
            List<LocalizationProblem> problems = FindAllProblems();
            LogProblems(problems);
            if (problems.Count > 0)
            {
                throw new BuildFailedException($"Localization has {problems.Count} problems; they are logged above.");
            }
        }

        [MenuItem(FakeMGEditorMenus.LOCALIZATION_VALIDATE_ALL_KEYS)]
        public static void LogAllProblems()
        {
            List<LocalizationProblem> problems = FindAllProblems();
            LogProblems(problems);
            if (problems.Count == 0)
            {
                Echo.Log("Localization is valid: every table matches its CSV and every localized text reference resolves.");
            }
        }

        public static List<LocalizationProblem> FindAllProblems()
        {
            List<LocalizationProblem> problems = FindTableProblems();
            problems.AddRange(FindBrokenReferences());
            return problems;
        }

        public static List<LocalizationProblem> FindTableProblems()
        {
            var problems = new List<LocalizationProblem>();
            foreach (LocTableFile file in LocTableFile.FindAll())
            {
                var csv = AssetDatabase.LoadAssetAtPath<TextAsset>(file.CsvPath);
                foreach (string problem in LocTableSynchronizer.FindProblems(file))
                {
                    problems.Add(new LocalizationProblem($"{file.CsvPath}: {problem} Run {FakeMGEditorMenus.LOCALIZATION_SYNC_ALL_TABLES}.", csv));
                }
            }

            return problems;
        }

        public static List<LocalizationProblem> FindBrokenReferences()
        {
            return LocalizedTextReferenceScanner.FindAll()
                .Where(IsBroken)
                .Select(DescribeBrokenReference)
                .ToList();
        }

        #endregion

        #region Private Methods

        private static bool IsBroken(LocalizedTextReference reference)
        {
            return !reference.Text.IsEmpty && !LocTableCache.TryGetRow(reference.Text.TableName, reference.Text.Key, out _);
        }

        private static LocalizationProblem DescribeBrokenReference(LocalizedTextReference reference)
        {
            return new LocalizationProblem($"{reference.Location} references '{reference.Text}', which no table CSV has.", reference.Asset);
        }

        private static void LogProblems(List<LocalizationProblem> problems)
        {
            foreach (LocalizationProblem problem in problems)
            {
                Echo.Error(problem.Message, context: problem.Context);
            }
        }

        #endregion
    }
}
