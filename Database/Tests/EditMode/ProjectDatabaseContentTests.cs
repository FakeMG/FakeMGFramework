using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FakeMG.Framework.Database.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FakeMG.Framework.Database.Tests
{
    /// <summary>
    /// Covers every way an entry reaches a database: the rebuild skips test assets, but content builders also register entries
    /// directly.
    /// </summary>
    public sealed class ProjectDatabaseContentTests
    {
        private const string GET_ALL_ASSETS_METHOD = nameof(DatabaseSO<IdentitySO>.GetAllAssets);
        private const string FIX_GUIDANCE = "These databases list test assets, which would ship to players. Rebuild them or remove the entries.";

        #region Public Methods

        [Test]
        public void NoProjectDatabase_ListsATestAsset()
        {
            var problems = new List<string>();
            foreach (ScriptableObject database in LoadProjectDatabases())
            {
                var entries = (IEnumerable)database.GetType().GetMethod(GET_ALL_ASSETS_METHOD).Invoke(database, null);
                problems.AddRange(entries.Cast<Object>()
                    .Select(AssetDatabase.GetAssetPath)
                    .Where(DatabaseRebuilderUtility.IsTestAsset)
                    .Select(entryPath => $"{database.name}: {entryPath}"));
            }

            Assert.That(problems, Is.Empty, FIX_GUIDANCE);
        }

        #endregion

        #region Private Methods

        private static IEnumerable<ScriptableObject> LoadProjectDatabases()
        {
            foreach (Type databaseType in TypeCache.GetTypesDerivedFrom<ScriptableObject>().Where(IsConcreteDatabaseType))
            {
                foreach (string guid in AssetDatabase.FindAssets($"t:{databaseType.Name}", new[] { DatabaseRebuilderUtility.ASSETS_FOLDER }))
                {
                    string databasePath = AssetDatabase.GUIDToAssetPath(guid);
                    // A test's own database never ships, so it may list test assets.
                    if (DatabaseRebuilderUtility.IsTestAsset(databasePath)) continue;
                    yield return AssetDatabase.LoadAssetAtPath<ScriptableObject>(databasePath);
                }
            }
        }

        private static bool IsConcreteDatabaseType(Type type)
        {
            if (type.IsAbstract)
            {
                return false;
            }

            for (Type current = type; current != null; current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(DatabaseSO<>))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
