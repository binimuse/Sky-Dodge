using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Editor-only: turns plugin features on/off automatically, so you never edit
/// Scripting Define Symbols by hand.
/// - "Ads Mediation" (LevelPlay) installed            -> LEVELPLAY_ADS (AdsManager uses real ads)
/// - "Google Play Games plugin for Unity" imported    -> PLAY_GAMES (Leaderboard uses Play Games)
/// Remove a plugin and its define is removed again (back to the fake/off mode).
/// </summary>
[InitializeOnLoad]
static class LevelPlayDefineSetup
{
    // (define, a class that only exists when the plugin is installed, plugin name for the log)
    static readonly (string define, string type, string name)[] Plugins =
    {
        ("LEVELPLAY_ADS", "Unity.Services.LevelPlay.LevelPlay", "LevelPlay ads"),
        ("PLAY_GAMES", "GooglePlayGames.PlayGamesPlatform", "Google Play Games leaderboard"),
    };

    static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.Standalone, NamedBuildTarget.iOS };

    static LevelPlayDefineSetup()
    {
        EditorApplication.delayCall += Sync;
    }

    static bool TypeExists(string fullName)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Any(a => a.GetType(fullName, false) != null);
    }

    static void Sync()
    {
        foreach (var plugin in Plugins)
        {
            bool installed = TypeExists(plugin.type);
            foreach (var target in Targets)
            {
                string current = PlayerSettings.GetScriptingDefineSymbols(target);
                var defines = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                bool has = defines.Contains(plugin.define);

                if (installed && !has) defines.Add(plugin.define);
                else if (!installed && has) defines.Remove(plugin.define);
                else continue;

                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
                Debug.Log(installed
                    ? "[SkyDodge] " + plugin.name + " found: turned ON (" + plugin.define + " added for " + target.TargetName + ")."
                    : "[SkyDodge] " + plugin.name + " not found: turned OFF (" + plugin.define + " removed for " + target.TargetName + ").");
            }
        }
    }
}
