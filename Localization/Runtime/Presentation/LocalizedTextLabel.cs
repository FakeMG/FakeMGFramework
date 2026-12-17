using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace FakeMG.Localization
{
    /// <summary>Shows a fixed piece of localized text, such as a button caption, and swaps it when the language changes.</summary>
    /// <remarks>Text that code fills in should not use this; the view that writes it re-renders on a language change instead.</remarks>
    public sealed class LocalizedTextLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private LocalizedText _localizedText;

        #region Unity Lifecycle

        private void OnEnable()
        {
            ShowText();
            LocalizationSettings.SelectedLocaleChanged += ShowTextInNewLanguage;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= ShowTextInNewLanguage;
        }

        #endregion

        #region Private Methods

        private void ShowTextInNewLanguage(Locale _) => ShowText();

        private void ShowText() => _label.text = _localizedText.Resolve();

        #endregion
    }
}
