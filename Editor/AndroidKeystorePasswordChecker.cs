#if UNITY_ANDROID
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace FakeMG.Framework.Editor
{
    [InitializeOnLoad]
    public sealed class AndroidKeystorePasswordChecker : BuildPlayerProcessor
    {
        private const string MISSING_PASSWORD_MESSAGE =
            "Android build cancelled. Enter both the Keystore and Key Alias passwords in " +
            "Project Settings > Player > Android > Publishing Settings.";

        public override int callbackOrder => int.MinValue;

        static AndroidKeystorePasswordChecker()
        {
            BuildPlayerWindow.RegisterGetBuildPlayerOptionsHandler(CheckPasswordsBeforeChoosingBuildLocation);
        }

        #region Public Methods

        public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
        {
            // Scripted builds bypass the window. Stop them before Addressables starts building content.
            BuildPlayerOptions options = buildPlayerContext.BuildPlayerOptions;
            if (IsMissingSigningPassword(options.target, options.options))
                throw new BuildFailedException(MISSING_PASSWORD_MESSAGE);
        }

        #endregion

        #region Private Methods

        private static BuildPlayerOptions CheckPasswordsBeforeChoosingBuildLocation(BuildPlayerOptions options)
        {
            // Unity fills in the target and development flag when it collects the default options.
            if (EditorUserBuildSettings.development || !IsMissingSigningPassword(EditorUserBuildSettings.activeBuildTarget, options.options))
                return BuildPlayerWindow.DefaultBuildMethods.GetBuildPlayerOptions(options);

            if (!Application.isBatchMode &&
                EditorUtility.DisplayDialog("Android Signing Password Missing", MISSING_PASSWORD_MESSAGE, "Open Player Settings", "Cancel"))
                SettingsService.OpenProjectSettings("Project/Player");

            throw new BuildPlayerWindow.BuildMethodException(MISSING_PASSWORD_MESSAGE);
        }

        private static bool IsMissingSigningPassword(BuildTarget target, BuildOptions options)
        {
            return target == BuildTarget.Android &&
                   (options & BuildOptions.Development) == 0 &&
                   PlayerSettings.Android.useCustomKeystore &&
                   (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass));
        }

        #endregion
    }
}
#endif
