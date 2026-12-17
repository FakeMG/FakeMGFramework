using System;
using UnityEngine;

namespace FakeMG.Localization
{
    /// <summary>
    /// A reference to one table entry, picked from a dropdown in the inspector, for text that designers attach to assets and
    /// prefabs. Code reads its text through the generated table classes instead.
    /// </summary>
    /// <remarks>The reference is kept by key name, so the localization validator reports any reference a key rename breaks.</remarks>
    [Serializable]
    public struct LocalizedText
    {
        /// <summary>The serialized field names, for editor tools that read the struct through SerializedProperty.</summary>
        public const string TABLE_NAME_FIELD = nameof(_tableName);

        public const string KEY_FIELD = nameof(_key);

        [SerializeField] private string _tableName;
        [SerializeField] private string _key;

        public string TableName => _tableName;
        public string Key => _key;
        public bool IsEmpty => string.IsNullOrEmpty(_key);

        public LocalizedText(string tableName, string key)
        {
            _tableName = tableName;
            _key = key;
        }

        /// <returns>The text in the selected language, or an empty string when nothing is referenced.</returns>
        public string Resolve()
        {
            return IsEmpty ? string.Empty : StringTableReader.Get(_tableName, _key);
        }

        public override string ToString() => $"{_tableName}/{_key}";
    }
}
