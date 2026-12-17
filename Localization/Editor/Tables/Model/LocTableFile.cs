using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// A table CSV on disk and the paths of what is generated from it. Everything is derived from the CSV's own path, so moving
    /// or renaming the CSV folder moves the table with it and no settings asset has to be kept in step.
    /// </summary>
    /// <remarks>
    /// <c>Folder/MainMenu.loc.csv</c> is the table "MainMenu". Its accessor class goes to <c>Folder/MainMenuText.g.cs</c> and
    /// its Unity string tables to <c>Folder/Tables/</c>.
    /// </remarks>
    public sealed class LocTableFile
    {
        public const string EXTENSION = ".loc.csv";
        public const string ASSETS_FOLDER = "Assets";
        private const string STRING_TABLES_FOLDER_NAME = "Tables";
        private const string GENERATED_CODE_SUFFIX = ".g.cs";

        public string CsvPath { get; }
        public string TableName { get; }
        public string FolderPath { get; }

        public string GeneratedCodePath => $"{FolderPath}/{LocAccessorCodeGenerator.GetClassName(TableName)}{GENERATED_CODE_SUFFIX}";
        public string StringTablesFolderPath => $"{FolderPath}/{STRING_TABLES_FOLDER_NAME}";
        public bool IsProjectAsset => CsvPath.StartsWith(ASSETS_FOLDER + "/", StringComparison.Ordinal);

        private LocTableFile(string csvPath)
        {
            CsvPath = csvPath.Replace('\\', '/');
            string fileName = Path.GetFileName(CsvPath);
            TableName = fileName.Substring(0, fileName.Length - EXTENSION.Length);
            FolderPath = Path.GetDirectoryName(CsvPath)?.Replace('\\', '/');
        }

        #region Public Methods

        public static bool IsTablePath(string assetPath) => assetPath.EndsWith(EXTENSION, StringComparison.OrdinalIgnoreCase);

        public static LocTableFile FromPath(string csvPath) => new(csvPath);

        /// <returns>Every CSV that defines <paramref name="tableName"/>. More than one is an error the sync reports.</returns>
        public static List<LocTableFile> FindByTableName(string tableName) => FindAll().Where(file => file.TableName == tableName).ToList();

        public static List<LocTableFile> FindAll()
        {
            return AssetDatabase.FindAssets("t:TextAsset", new[] { ASSETS_FOLDER })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(IsTablePath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(FromPath)
                .ToList();
        }

        public LocTableParseResult Parse() => LocTableParser.Parse(TableName, File.ReadAllText(CsvPath));

        #endregion
    }
}
