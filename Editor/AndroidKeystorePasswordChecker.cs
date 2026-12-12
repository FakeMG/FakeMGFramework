#if UNITY_ANDROID
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace FakeMG.Framework.Editor
{
    [InitializeOnLoad]
    public class AndroidKeystorePasswordChecker : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        static AndroidKeystorePasswordChecker()
        {
#if !UNITY_6000_0_OR_NEWER
            // For Unity 2022–2023 and earlier (Register custom build handler)
            BuildPlayerWindow.RegisterBuildPlayerHandler(OnBuildPlayer);
#endif
        }

        // Unity 6+ build pipeline automatically calls this before a build starts
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android &&
                !EditorUserBuildSettings.development &&
                PlayerSettings.Android.useCustomKeystore)
            {
                ValidateKeystorePasswords();
            }
        }

#if !UNITY_6000_0_OR_NEWER
        private static void OnBuildPlayer(BuildPlayerOptions options)
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android &&
                (options.options & BuildOptions.Development) == 0 &&
                PlayerSettings.Android.useCustomKeystore)
            {
                if (!ValidateKeystorePasswords())
                    return;
            }

            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        }
#endif

        private static bool ValidateKeystorePasswords()
        {
            string keystorePassword = PlayerSettings.Android.keystorePass;
            string keyaliasPassword = PlayerSettings.Android.keyaliasPass;

            if (string.IsNullOrEmpty(keystorePassword) || string.IsNullOrEmpty(keyaliasPassword))
            {
                // Modal, even when the build was started from code: it freezes the editor, MCP tool calls included, until someone
                // clicks it. Automation must not start an Android release build until both passwords are set.
                EditorUtility.DisplayDialog(
                    "Keystore Password Missing",
                    "Please set both the Keystore and Key Alias passwords in " +
                    "Project Settings > Player > Publishing Settings before building.",
                    "OK"
                );

                throw new BuildFailedException("Keystore or Key Alias password missing.");
            }

            return true;
        }
    }
}
#endif