#if PLAY_GAMES
using System.IO;
using GooglePlayGames.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only: runs the Google Play Games plugin's "Android setup" for you, once,
/// using the IDs in PlayGamesResources.xml (project root, copied from Play Console).
/// Same as Window > Google Play Games > Setup > Android setup > paste XML > Setup.
/// Run it again any time with the menu  Sky Dodge > Set Up Play Games.
/// </summary>
[InitializeOnLoad]
static class PlayGamesAutoSetup
{
    const string ResourcesFile = "PlayGamesResources.xml";

    static PlayGamesAutoSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!GPGSProjectSettings.Instance.GetBool(GPGSUtil.ANDROIDSETUPDONEKEY, false)) Run();
        };
    }

    [MenuItem("Sky Dodge/Set Up Play Games")]
    static void Run()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.LogWarning("[SkyDodge] Play Games setup skipped: switch the platform to Android first (File > Build Profiles), then use Sky Dodge > Set Up Play Games.");
            return;
        }
        if (!File.Exists(ResourcesFile))
        {
            Debug.LogError("[SkyDodge] " + ResourcesFile + " not found in the project folder.");
            return;
        }

        string xml = File.ReadAllText(ResourcesFile);
        bool ok = GPGSAndroidSetupUI.PerformSetup(null, "Assets/Scripts", "GPGSIds", xml, null);
        Debug.Log(ok
            ? "[SkyDodge] Play Games setup done (app ID + Top Scores leaderboard). Now run Force Resolve and build."
            : "[SkyDodge] Play Games setup failed - see the messages above, or use Window > Google Play Games > Setup > Android setup.");
    }
}
#endif
