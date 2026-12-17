using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace FakeMG.Localization.Editor
{
    /// <summary>Lists every key of every table and writes the picked one into a <see cref="LocalizedText"/>.</summary>
    internal sealed class LocalizedTextKeyDropdown : AdvancedDropdown
    {
        private const string NONE_LABEL = "None";
        private static readonly Vector2 MINIMUM_SIZE_PIXELS = new(320f, 360f);

        private readonly SerializedProperty _tableNameProperty;
        private readonly SerializedProperty _keyProperty;

        public LocalizedTextKeyDropdown(SerializedProperty tableNameProperty, SerializedProperty keyProperty)
            : base(new AdvancedDropdownState())
        {
            _tableNameProperty = tableNameProperty;
            _keyProperty = keyProperty;
            minimumSize = MINIMUM_SIZE_PIXELS;
        }

        #region Protected Methods

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Localized Text");
            root.AddChild(new KeyItem(string.Empty, string.Empty, NONE_LABEL));

            foreach (LocTable table in LocTableCache.GetTables())
            {
                var tableItem = new AdvancedDropdownItem(table.Name);
                foreach (LocTableRow row in table.Rows)
                {
                    tableItem.AddChild(new KeyItem(table.Name, row.Key, row.Key));
                }

                root.AddChild(tableItem);
            }

            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is not KeyItem keyItem)
            {
                return;
            }

            _tableNameProperty.serializedObject.Update();
            _tableNameProperty.stringValue = keyItem.TableName;
            _keyProperty.stringValue = keyItem.Key;
            _tableNameProperty.serializedObject.ApplyModifiedProperties();
        }

        #endregion

        private sealed class KeyItem : AdvancedDropdownItem
        {
            public string TableName { get; }
            public string Key { get; }

            public KeyItem(string tableName, string key, string displayName) : base(displayName)
            {
                TableName = tableName;
                Key = key;
            }
        }
    }
}
