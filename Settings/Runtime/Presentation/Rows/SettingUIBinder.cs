using Alchemy.Inspector;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VContainer;

namespace FakeMG.Settings
{
    /// <summary>Connects one setting to the selectable of its row: shows the stored value and stores the player's changes.</summary>
    public abstract class SettingUIBinder : MonoBehaviour
    {
        [SerializeField, Required] private TMP_Text _labelText;

        protected SettingsStateRepository Settings { get; private set; }

        public abstract SettingDefinitionSO SettingSO { get; }

        #region Unity Lifecycle

        /// <remarks>Subscribes in Start and OnDestroy because subclasses own OnEnable and OnDisable.</remarks>
        private void Start()
        {
            ShowText();
            ShowStoredValue();
            LocalizationSettings.SelectedLocaleChanged += ShowTextInNewLanguage;
        }

        private void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= ShowTextInNewLanguage;
        }

        #endregion

        #region Public Methods

        [Inject]
        public void Construct(SettingsStateRepository settings)
        {
            Settings = settings;
        }

        #endregion

        #region Private Methods

        protected abstract void ShowStoredValue();

        /// <summary>Redraws text the binder writes besides the label, such as option names, in the selected language.</summary>
        protected virtual void ShowOwnText()
        {
        }

        private void ShowTextInNewLanguage(Locale _) => ShowText();

        private void ShowText()
        {
            _labelText.text = SettingSO.Label;
            ShowOwnText();
        }

        #endregion
    }
}
