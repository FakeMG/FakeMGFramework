using System.Collections.Generic;
using System.Globalization;
using FakeMG.Framework;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace FakeMG.Settings.Language
{
    /// <summary>
    /// The language setting. Its options are the project's locales, so adding a locale in the Localization settings adds it
    /// here too. The saved id is the locale code.
    /// </summary>
    [CreateAssetMenu(menuName = FakeMGEditorMenus.SETTINGS_LANGUAGE + "/Language Option Setting SO")]
    public sealed class LanguageOptionSettingSO : OptionSettingSO
    {
        #region Public Methods

        public Locale GetLocale(string optionId)
        {
            return LocalizationSettings.AvailableLocales.GetLocale(GetOptions()[IndexOfOptionOrDefault(optionId)].Id);
        }

        public override IReadOnlyList<SettingOption> GetOptions()
        {
            IList<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
            var options = new List<SettingOption>(locales.Count);
            foreach (Locale locale in locales)
            {
                options.Add(new SettingOption(locale.Identifier.Code, DescribeInOwnLanguage(locale)));
            }

            return options;
        }

        /// <summary>The player's system language when the game has it, otherwise the project's source language.</summary>
        public override string GetDefaultValue()
        {
            Locale systemLocale = LocalizationSettings.AvailableLocales.GetLocale(Application.systemLanguage);
            Locale defaultLocale = systemLocale ? systemLocale : LocalizationSettings.ProjectLocale;
            return defaultLocale ? defaultLocale.Identifier.Code : string.Empty;
        }

        #endregion

        #region Private Methods

        /// <remarks>Each language is listed by its own name, so a player who cannot read the current one can still find theirs.</remarks>
        private static string DescribeInOwnLanguage(Locale locale)
        {
            CultureInfo cultureInfo = locale.Identifier.CultureInfo;
            if (cultureInfo == null || string.IsNullOrEmpty(cultureInfo.NativeName))
            {
                return locale.LocaleName;
            }

            string nativeName = cultureInfo.NativeName;
            return char.ToUpper(nativeName[0], cultureInfo) + nativeName.Substring(1);
        }

        #endregion
    }
}
