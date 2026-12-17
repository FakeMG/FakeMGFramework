using System.Collections.Generic;
using TMPro;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.Settings
{
    /// <summary>Shows an option setting's labels in a dropdown and stores the chosen option's id.</summary>
    public sealed class DropdownSettingUIBinder : SettingUIBinder
    {
        [SerializeField, Required] private OptionSettingSO _optionSettingSO;
        [SerializeField, Required] private TMP_Dropdown _dropdown;

        private IReadOnlyList<SettingOption> _options;

        public override SettingDefinitionSO SettingSO => _optionSettingSO;

        #region Unity Lifecycle

        private void OnEnable()
        {
            _dropdown.onValueChanged.AddListener(StoreSelectedOption);
        }

        private void OnDisable()
        {
            _dropdown.onValueChanged.RemoveListener(StoreSelectedOption);
        }

        #endregion

        #region Private Methods

        /// <remarks>An unknown stored id shows the first option, and that option is stored so the save matches what is shown.</remarks>
        protected override void ShowStoredValue()
        {
            string storedOptionId = Settings.GetValue(_optionSettingSO);
            int shownOptionIndex = _optionSettingSO.IndexOfOptionOrDefault(storedOptionId);
            if (shownOptionIndex == OptionSettingSO.NO_OPTION_INDEX)
            {
                return;
            }

            _dropdown.SetValueWithoutNotify(shownOptionIndex);
            StoreSelectedOption(shownOptionIndex);
        }

        /// <remarks>Keeps the shown option, so a language change only renames the options.</remarks>
        protected override void ShowOwnText()
        {
            _options = _optionSettingSO.GetOptions();
            List<string> optionLabels = new(_options.Count);
            foreach (SettingOption option in _options)
            {
                optionLabels.Add(SettingText.ResolveOptionLabel(_optionSettingSO.SettingId, option));
            }

            int shownOptionIndex = _dropdown.value;
            _dropdown.ClearOptions();
            _dropdown.AddOptions(optionLabels);
            _dropdown.SetValueWithoutNotify(shownOptionIndex);
        }

        private void StoreSelectedOption(int selectedOptionIndex)
        {
            Settings.SetValue(_optionSettingSO, _options[selectedOptionIndex].Id);
        }

        #endregion
    }
}
