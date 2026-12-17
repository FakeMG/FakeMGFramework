using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace FakeMG.Localization.Editor
{
    /// <summary>
    /// The inspector for one <see cref="LocalizedText"/>: a table/key picker, then the entry's text in every locale of its
    /// table, edited in place and written back to the table's CSV. The CSV stays the only place the text is stored.
    /// </summary>
    internal sealed class LocalizedTextElement : VisualElement
    {
        private const string NONE_LABEL = "None";
        private const string MIXED_VALUES_LABEL = "—";
        private static readonly Color MISSING_KEY_COLOR = new(0.5f, 0.16f, 0.16f);

        private readonly SerializedObject _serializedObject;
        private readonly string _propertyPath;
        private readonly Button _keyButton;
        private readonly VisualElement _textFields;
        private readonly HelpBox _messageBox;

        public LocalizedTextElement(SerializedProperty property, string label)
        {
            _serializedObject = property.serializedObject;
            _propertyPath = property.propertyPath;

            _keyButton = new Button(ShowKeyDropdown);
            _keyButton.style.unityTextAlign = TextAnchor.MiddleLeft;
            var keyPicker = new KeyPickerElement(label, _keyButton);
            keyPicker.AddToClassList(BaseField<string>.alignedFieldUssClassName);

            _textFields = new VisualElement();
            _messageBox = new HelpBox(string.Empty, HelpBoxMessageType.Warning);

            Add(keyPicker);
            Add(_textFields);
            Add(_messageBox);
            RebuildTextFields();
            this.TrackPropertyValue(property, RebuildTextFieldsForNewKey);
        }

        #region Private Methods

        private void RebuildTextFieldsForNewKey(SerializedProperty _) => RebuildTextFields();

        private void RebuildTextFields()
        {
            _textFields.Clear();
            HideMessage();

            SerializedProperty tableNameProperty = FindRelativeProperty(LocalizedText.TABLE_NAME_FIELD);
            SerializedProperty keyProperty = FindRelativeProperty(LocalizedText.KEY_FIELD);
            if (tableNameProperty.hasMultipleDifferentValues || keyProperty.hasMultipleDifferentValues)
            {
                _keyButton.text = MIXED_VALUES_LABEL;
                _keyButton.style.backgroundColor = StyleKeyword.Null;
                return;
            }

            string tableName = tableNameProperty.stringValue;
            string key = keyProperty.stringValue;
            bool isEmpty = string.IsNullOrEmpty(key);
            bool isFound = LocTableCache.TryGetRow(tableName, key, out _);
            _keyButton.text = isEmpty ? NONE_LABEL : $"{tableName} / {key}";
            _keyButton.style.backgroundColor = isEmpty || isFound ? StyleKeyword.Null : new StyleColor(MISSING_KEY_COLOR);

            if (isEmpty)
            {
                return;
            }

            if (!isFound)
            {
                ShowMessage("Missing: this key is not in the table's CSV.", HelpBoxMessageType.Error);
                return;
            }

            IReadOnlyList<string> localeCodes = LocTableTextAuthoring.GetLocaleCodes(tableName);
            for (int index = 0; index < localeCodes.Count; index++)
            {
                _textFields.Add(CreateLocaleField(tableName, key, localeCodes[index], index == 0));
            }
        }

        private TextField CreateLocaleField(string tableName, string key, string localeCode, bool isSourceLocale)
        {
            var field = new TextField(isSourceLocale ? $"{localeCode} (source)" : localeCode)
            {
                isDelayed = true,
                multiline = true,
                value = LocTableTextAuthoring.GetText(tableName, key, localeCode),
                userData = localeCode
            };
            field.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            field.style.whiteSpace = WhiteSpace.Normal;
            field.RegisterValueChangedCallback(WriteTextToTable);
            return field;
        }

        /// <remarks>
        /// Refuses what would make the sync refuse the whole table, before it reaches the CSV. Clearing the source text is
        /// refused too: it would delete the row, and with it the generated method code may call.
        /// </remarks>
        private void WriteTextToTable(ChangeEvent<string> changeEvent)
        {
            var field = (TextField)changeEvent.target;
            var localeCode = (string)field.userData;
            string tableName = FindRelativeProperty(LocalizedText.TABLE_NAME_FIELD).stringValue;
            string key = FindRelativeProperty(LocalizedText.KEY_FIELD).stringValue;
            if (!LocTableCache.TryGetTable(tableName, out LocTable table) || !table.TryGetRow(key, out LocTableRow row))
            {
                RebuildTextFields();
                return;
            }

            bool isSourceLocale = localeCode == table.SourceLocaleCode;
            string problem = LocTextRules.FindProblems(key, row.Parameters, localeCode, changeEvent.newValue, isSourceLocale).FirstOrDefault();
            if (problem != null)
            {
                field.SetValueWithoutNotify(changeEvent.previousValue);
                ShowMessage(problem, HelpBoxMessageType.Warning);
                return;
            }

            HideMessage();
            LocTableTextAuthoring.QueueTextEdit(tableName, key, localeCode, changeEvent.newValue);
        }

        private void ShowKeyDropdown()
        {
            SerializedProperty tableNameProperty = FindRelativeProperty(LocalizedText.TABLE_NAME_FIELD);
            var dropdown = new LocalizedTextKeyDropdown(tableNameProperty, FindRelativeProperty(LocalizedText.KEY_FIELD));
            dropdown.Show(_keyButton.worldBound);
        }

        private SerializedProperty FindRelativeProperty(string fieldName) => _serializedObject.FindProperty($"{_propertyPath}.{fieldName}");

        private void ShowMessage(string message, HelpBoxMessageType messageType)
        {
            _messageBox.text = message;
            _messageBox.messageType = messageType;
            _messageBox.style.display = DisplayStyle.Flex;
        }

        private void HideMessage() => _messageBox.style.display = DisplayStyle.None;

        #endregion

        /// <summary>
        /// Wraps the picker button in a field so its label lines up with the inspector's other labels. A subclass because
        /// <see cref="BaseField{T}"/> is abstract.
        /// </summary>
        private sealed class KeyPickerElement : BaseField<string>
        {
            public KeyPickerElement(string label, Button button) : base(label, button)
            {
            }
        }
    }
}
