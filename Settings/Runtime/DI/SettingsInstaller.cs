using FakeMG.Settings.Display;
using FakeMG.Settings.Language;
using VContainer;
using VContainer.Unity;

namespace FakeMG.Settings
{
    public static class SettingsInstaller
    {
        #region Public Methods

        public static void InstallCore(IContainerBuilder builder)
        {
            builder.Register<SettingsStateRepository>(Lifetime.Singleton);
        }

        public static void InstallDisplay(IContainerBuilder builder, DisplaySettingsConfigSO configSO)
        {
            builder.RegisterInstance(configSO);
            builder.Register<DisplaySettingsApplier>(Lifetime.Singleton);
            builder.RegisterEntryPoint<DisplaySettingsSubscriber>();
        }

        public static void InstallLanguage(IContainerBuilder builder, LanguageOptionSettingSO languageSettingSO)
        {
            builder.RegisterInstance(languageSettingSO);
            builder.RegisterEntryPoint<LanguageSettingSubscriber>();
        }

        #endregion
    }
}
