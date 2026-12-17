using System.Collections.Generic;
using System.Linq;
using Alchemy.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace FakeMG.Framework.Editor
{
    /// <summary>
    /// Shows an identity's name and description in every locale of the Identity table, and writes edits back to the CSV.
    /// The text lives only in the table; this inspector is a window onto it.
    /// </summary>
    [CustomEditor(typeof(IdentitySO), true)]
    internal sealed class IdentitySOEditor : AlchemyEditor
    {
        private const string SECTION_TITLE = "Display Text (" + IdentityText.TABLE_NAME + " table)";
        private const float LOCALE_GROUP_MARGIN_PIXELS = 4f;

        private VisualElement _textSection;

        #region Unity Lifecycle

        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = base.CreateInspectorGUI();
            _textSection = new Foldout { text = SECTION_TITLE, value = true };
            root.Insert(FindIndexAfterIdentityFields(root), _textSection);
            RebuildTextSection();
            root.TrackPropertyValue(serializedObject.FindProperty(IdentitySO.ID_FIELD), RebuildTextSectionForNewId);
            return root;
        }

        #endregion

        #region Private Methods

        /// <returns>
        /// The index right after the top-level element that holds the icon field, the last of the identity fields, so the text
        /// sits with them whatever fields a subclass adds. The end of the inspector when no such element exists.
        /// </returns>
        private static int FindIndexAfterIdentityFields(VisualElement root)
        {
            VisualElement iconField = root.Query<VisualElement>().Where(IsIconField).First();
            VisualElement topLevelElement = iconField;
            while (topLevelElement != null && topLevelElement.parent != root)
            {
                topLevelElement = topLevelElement.parent;
            }

            return topLevelElement == null ? root.childCount : root.IndexOf(topLevelElement) + 1;
        }

        private static bool IsIconField(VisualElement element) => element is IBindable bindable && bindable.bindingPath == IdentitySO.ICON_FIELD;

        private void RebuildTextSectionForNewId(SerializedProperty _) => RebuildTextSection();

        private void RebuildTextSection()
        {
            _textSection.Clear();
            var identitySO = (IdentitySO)target;

            if (targets.Length > 1)
            {
                _textSection.Add(new HelpBox("Select a single identity to see and edit its text.", HelpBoxMessageType.Info));
                return;
            }

            if (!identitySO.HasOwnDisplayText)
            {
                _textSection.Add(new HelpBox("This type shows the text of the asset it represents; edit the text there.", HelpBoxMessageType.Info));
                return;
            }

            if (string.IsNullOrEmpty(identitySO.Id))
            {
                _textSection.Add(new HelpBox("Set an id first. The text is stored under keys built from it.", HelpBoxMessageType.Warning));
                return;
            }

            IReadOnlyList<string> localeCodes = IdentityTextAuthoring.GetLocaleCodes();
            foreach (string localeCode in localeCodes)
            {
                _textSection.Add(CreateLocaleFields(identitySO.Id, localeCode, localeCode == localeCodes.First()));
            }
        }

        private static VisualElement CreateLocaleFields(string id, string localeCode, bool isSourceLocale)
        {
            var group = new VisualElement();
            group.style.marginBottom = LOCALE_GROUP_MARGIN_PIXELS;

            var displayNameField = new TextField(isSourceLocale ? $"Name ({localeCode}, source)" : $"Name ({localeCode})")
            {
                isDelayed = true,
                value = IdentityTextAuthoring.GetDisplayName(id, localeCode),
                userData = new LocaleTextBinding(id, localeCode)
            };
            displayNameField.RegisterValueChangedCallback(WriteDisplayNameToTable);

            var descriptionField = new TextField($"Description ({localeCode})")
            {
                isDelayed = true,
                multiline = true,
                value = IdentityTextAuthoring.GetDescription(id, localeCode),
                userData = new LocaleTextBinding(id, localeCode)
            };
            descriptionField.style.whiteSpace = WhiteSpace.Normal;
            descriptionField.RegisterValueChangedCallback(WriteDescriptionToTable);

            group.Add(displayNameField);
            group.Add(descriptionField);
            return group;
        }

        private static void WriteDisplayNameToTable(ChangeEvent<string> changeEvent)
        {
            var binding = (LocaleTextBinding)((VisualElement)changeEvent.target).userData;
            IdentityTextAuthoring.SetDisplayName(binding.Id, binding.LocaleCode, changeEvent.newValue);
        }

        private static void WriteDescriptionToTable(ChangeEvent<string> changeEvent)
        {
            var binding = (LocaleTextBinding)((VisualElement)changeEvent.target).userData;
            IdentityTextAuthoring.SetDescription(binding.Id, binding.LocaleCode, changeEvent.newValue);
        }

        #endregion

        private sealed class LocaleTextBinding
        {
            public string Id { get; }
            public string LocaleCode { get; }

            public LocaleTextBinding(string id, string localeCode)
            {
                Id = id;
                LocaleCode = localeCode;
            }
        }
    }
}
