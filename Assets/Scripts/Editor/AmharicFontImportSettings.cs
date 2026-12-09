using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only: the Amharic font (Noto Sans Ethiopic) has Ethiopic letters but no numbers or
/// English letters. When it's imported, this adds Unity's built-in font as a fallback, so mixed
/// text like "ውጤት፦ 47" shows correctly in the Editor AND on the phone.
/// </summary>
class AmharicFontImportSettings : AssetPostprocessor
{
    const string FontPath = "Assets/Resources/Fonts/Amharic.ttf";

    void OnPreprocessAsset()
    {
        if (assetPath != FontPath) return;
        if (!(assetImporter is TrueTypeFontImporter importer)) return;

        var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtin != null) importer.fontReferences = new[] { builtin };   // bundled fallback (works on phones)
        importer.fontNames = new[] { "Noto Sans Ethiopic", "Roboto", "Arial" }; // extra OS fallbacks
        importer.includeFontData = true;
    }
}
