using System;
using UnityEngine.Localization.Settings;
using VContainer.Unity;

namespace FakeMG.Settings.Language
{
    /// <summary>Selects the saved language at boot, and again whenever the player changes it.</summary>
    public sealed class LanguageSettingSubscriber : IStartable, IDisposable
    {
        private readonly SettingsStateRepository _settings;
        private readonly LanguageOptionSettingSO _languageSettingSO;

        public LanguageSettingSubscriber(SettingsStateRepository settings, LanguageOptionSettingSO languageSettingSO)
        {
            _settings = settings;
            _languageSettingSO = languageSettingSO;
        }

        #region Public Methods

        public void Start()
        {
            SelectStoredLanguage();
            _settings.OnSettingChanged += SelectLanguageWhenItChanges;
        }

        public void Dispose()
        {
            _settings.OnSettingChanged -= SelectLanguageWhenItChanges;
        }

        #endregion

        #region Private Methods

        private void SelectLanguageWhenItChanges(SettingDefinitionSO changedSettingSO)
        {
            if (changedSettingSO == _languageSettingSO)
            {
                SelectStoredLanguage();
            }
        }

        /// <remarks>Unity raises its locale-changed event, which every localized label listens to, only when the locale differs.</remarks>
        private void SelectStoredLanguage()
        {
            LocalizationSettings.SelectedLocale = _languageSettingSO.GetLocale(_settings.GetValue(_languageSettingSO));
        }

        #endregion
    }
}
