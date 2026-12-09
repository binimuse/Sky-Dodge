using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Editor-only: one click makes the file you upload to Google Play.
/// Menu:  Sky Dodge > Build Release (.aab)
///
/// What it does for you:
/// - Release build (Development Build OFF: no Test Suite, no debug messages)
/// - Android App Bundle (.aab), which Google Play needs
/// - Signed with YOUR keystore (it checks you've set it up first)
/// - Saves to the Builds folder and opens it
/// - After a successful build, raises the version code by 1, ready for the next upload
/// Your normal "Build And Run" test builds are left as they were.
/// </summary>
static class ReleaseBuild
{
    const string OutputFolder = "Builds";

    [MenuItem("Sky Dodge/Build Release (.aab)")]
    static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUtility.DisplayDialog("Sky Dodge", "Switch the platform to Android first (File > Build Profiles).", "OK");
            return;
        }

        // Google Play needs the app signed with your own upload key (not Unity's debug key).
        if (!PlayerSettings.Android.useCustomKeystore
            || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName)
            || !File.Exists(PlayerSettings.Android.keystoreName))
        {
            EditorUtility.DisplayDialog("Sky Dodge - keystore needed",
                "First create your keystore:\n\n" +
                "Edit > Project Settings > Player > Android tab > Publishing Settings >\n" +
                "Keystore Manager > Keystore... > Create New > Anywhere.\n\n" +
                "Save it OUTSIDE the project (e.g. D:\\Keys\\skydodge.keystore), fill in the " +
                "passwords and an alias, click Add Key, then pick the key in Project Key.\n\n" +
                "Back up the file and passwords: without them you can never update the game.",
                "OK");
            return;
        }
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
            || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName)
            || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
        {
            EditorUtility.DisplayDialog("Sky Dodge - passwords needed",
                "Unity forgets the keystore passwords every time it restarts.\n\n" +
                "Edit > Project Settings > Player > Android tab > Publishing Settings:\n" +
                "type the Keystore password, choose the Project Key alias and type its password, " +
                "then run Sky Dodge > Build Release (.aab) again.",
                "OK");
            return;
        }

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Sky Dodge", "No scenes are ticked in the build's scene list.", "OK");
            return;
        }

        string version = PlayerSettings.bundleVersion;
        int code = PlayerSettings.Android.bundleVersionCode;
        Directory.CreateDirectory(OutputFolder);
        string path = Path.Combine(OutputFolder, "SkyDodge-" + version + "-" + code + ".aab");

        // Switch to release + App Bundle just for this build, then put the old settings back.
        bool oldBundle = EditorUserBuildSettings.buildAppBundle;
        bool oldDev = EditorUserBuildSettings.development;
        BuildReport report;
        try
        {
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = oldBundle;
            EditorUserBuildSettings.development = oldDev;
        }

        if (report.summary.result == BuildResult.Succeeded && File.Exists(path))
        {
            PlayerSettings.Android.bundleVersionCode = code + 1;
            AssetDatabase.SaveAssets();
            Debug.Log("[SkyDodge] Release build ready: " + Path.GetFullPath(path) +
                      "  (version " + version + ", code " + code + "). Next build will use code " + (code + 1) + ".");
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            Debug.LogError("[SkyDodge] Release build failed (" + report.summary.result + "). See the red errors above in the Console.");
        }
    }
}
