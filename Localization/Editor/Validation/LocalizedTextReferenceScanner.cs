using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FakeMG.Localization.Editor
{
    /// <summary>Finds every <see cref="LocalizedText"/> stored in the project's prefabs and ScriptableObjects.</summary>
    /// <remarks>Scenes are not opened, so localized text belongs in prefabs.</remarks>
    internal static class LocalizedTextReferenceScanner
    {
        private const string LOCALIZED_TEXT_TYPE_NAME = nameof(LocalizedText);
        private const string PREFAB_EXTENSION = ".prefab";
        private const int MAX_FIELD_NESTING_DEPTH = 4;
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        #region Public Methods

        public static IEnumerable<LocalizedTextReference> FindAll()
        {
            foreach (string assetPath in FindAssetsThatCanHoldLocalizedText())
            {
                foreach (Object asset in LoadInspectableObjects(assetPath))
                {
                    foreach (LocalizedTextReference reference in FindIn(asset, assetPath))
                    {
                        yield return reference;
                    }
                }
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Prefabs and ScriptableObjects that use a script with a <see cref="LocalizedText"/> field, directly or through a nested
        /// prefab. Loading only those keeps validation fast in a project full of third-party assets.
        /// </summary>
        private static HashSet<string> FindAssetsThatCanHoldLocalizedText()
        {
            HashSet<string> scriptPaths = FindScriptsWithLocalizedTextFields();
            Dictionary<string, string[]> dependenciesByPath = AssetDatabase
                .FindAssets("t:Prefab t:ScriptableObject", new[] { LocTableFile.ASSETS_FOLDER })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToDictionary(path => path, path => AssetDatabase.GetDependencies(path, false));

            var candidatePaths = new HashSet<string>();
            bool hasFoundMore = true;
            while (hasFoundMore)
            {
                hasFoundMore = false;
                foreach ((string path, string[] dependencies) in dependenciesByPath)
                {
                    bool usesLocalizedText = dependencies.Any(dependency => scriptPaths.Contains(dependency) || candidatePaths.Contains(dependency));
                    if (usesLocalizedText && candidatePaths.Add(path))
                    {
                        hasFoundMore = true;
                    }
                }
            }

            return candidatePaths;
        }

        private static HashSet<string> FindScriptsWithLocalizedTextFields()
        {
            return MonoImporter.GetAllRuntimeMonoScripts()
                .Where(script => script.GetClass() != null && CanHoldLocalizedText(script.GetClass(), 0))
                .Select(AssetDatabase.GetAssetPath)
                .ToHashSet();
        }

        private static bool CanHoldLocalizedText(Type type, int depth)
        {
            if (type == typeof(LocalizedText))
            {
                return true;
            }

            // A field holding another asset is a reference, not data this asset serializes.
            bool isReferenceToOtherAsset = depth > 0 && typeof(Object).IsAssignableFrom(type);
            if (depth > MAX_FIELD_NESTING_DEPTH || type.IsPrimitive || type == typeof(string) || isReferenceToOtherAsset)
            {
                return false;
            }

            Type elementType = GetCollectionElementType(type);
            if (elementType != null)
            {
                return CanHoldLocalizedText(elementType, depth + 1);
            }

            return type.GetFields(INSTANCE_FIELDS).Any(field => CanHoldLocalizedText(field.FieldType, depth + 1));
        }

        /// <returns>The element type of an array or generic list; null for any other type.</returns>
        private static Type GetCollectionElementType(Type type)
        {
            if (type.IsArray)
            {
                return type.GetElementType();
            }

            return type.IsGenericType ? type.GetGenericArguments().FirstOrDefault() : null;
        }

        private static IEnumerable<Object> LoadInspectableObjects(string assetPath)
        {
            if (!assetPath.EndsWith(PREFAB_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return AssetDatabase.LoadAllAssetsAtPath(assetPath).Where(asset => asset is ScriptableObject);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            return prefab.GetComponentsInChildren<MonoBehaviour>(true).Where(component => component);
        }

        private static IEnumerable<LocalizedTextReference> FindIn(Object asset, string assetPath)
        {
            SerializedProperty iterator = new SerializedObject(asset).GetIterator();
            while (iterator.Next(true))
            {
                // Unity gives an array the type name of its elements; the iterator reaches each element on its own.
                if (iterator.isArray || iterator.type != LOCALIZED_TEXT_TYPE_NAME)
                {
                    continue;
                }

                string tableName = iterator.FindPropertyRelative(LocalizedText.TABLE_NAME_FIELD).stringValue;
                string key = iterator.FindPropertyRelative(LocalizedText.KEY_FIELD).stringValue;
                string location = $"{assetPath} ({asset.name}, {iterator.propertyPath})";
                yield return new LocalizedTextReference(new LocalizedText(tableName, key), asset, location);
            }
        }

        #endregion
    }

    internal readonly struct LocalizedTextReference
    {
        public LocalizedText Text { get; }
        public Object Asset { get; }

        /// <summary>The asset path, object name and property path, so a log line leads straight to the field.</summary>
        public string Location { get; }

        public LocalizedTextReference(LocalizedText text, Object asset, string location)
        {
            Text = text;
            Asset = asset;
            Location = location;
        }
    }
}
