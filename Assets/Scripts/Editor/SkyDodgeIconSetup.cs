using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Editor-only helper (it lives in an "Editor" folder, so it is NOT included in the game).
/// Puts the Sky Dodge icon into Player Settings:
///   - Default Icon            -> Assets/Icons/AppIcon.png
///   - Android Adaptive icon   -> AppIcon_Background.png + AppIcon_Foreground.png
/// It runs by itself once (when no icon is set yet). To run it again use the menu:
/// Sky Dodge > Apply App Icons.
/// </summary>
[InitializeOnLoad]
static class SkyDodgeIconSetup
{
    const string IconPath = "Assets/Icons/AppIcon.png";
    const string BackgroundPath = "Assets/Icons/AppIcon_Background.png";
    const string ForegroundPath = "Assets/Icons/AppIcon_Foreground.png";

    static SkyDodgeIconSetup()
    {
        // Wait until Unity has finished loading/importing, then apply if no icon is set yet
        EditorApplication.delayCall += () =>
        {
            var current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            bool hasIcon = current != null && current.Length > 0 && current[0] != null;
            if (!hasIcon) Apply();
        };
    }

    [MenuItem("Sky Dodge/Apply App Icons")]
    static void Apply()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        var background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
        var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);

        if (icon == null)
        {
            Debug.LogWarning("[SkyDodge] Couldn't find " + IconPath + " - icons not applied.");
            return;
        }

        // Default icon (used for every platform unless overridden)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        // Android: adaptive icon (all supported phones are Android 8+, which use adaptive icons)
        if (background != null && foreground != null)
            SetAndroidIcons(AndroidPlatformIconKind.Adaptive, background, foreground); // order: background, foreground

        AssetDatabase.SaveAssets();
        Debug.Log("[SkyDodge] App icons applied. Check them in Edit > Project Settings > Player > Android tab > Icon.");
    }

    static void SetAndroidIcons(PlatformIconKind kind, params Texture2D[] layers)
    {
        var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        foreach (var icon in icons) icon.SetTextures(layers);
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
    }
}
