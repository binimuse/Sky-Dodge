using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple translations: English and Amharic (አማርኛ).
/// Use Loc.T("key") for text, or Loc.T("key", value) for text with numbers ({0}, {1}...).
///
/// FONT: Unity's built-in font has no Ethiopic letters (ፊደል). The game uses, in order:
///   1. A font file you add at Assets/Resources/Fonts/Amharic.ttf (e.g. Noto Sans Ethiopic, free OFL licence)
///   2. Otherwise an Ethiopic font already installed on the phone/PC (Android ships "Noto Sans Ethiopic",
///      Windows has "Nyala" and "Ebrima").
/// </summary>
public static class Loc
{
    public enum Lang { English, Amharic }

    public static Lang Current = Lang.English;
    public static bool IsAmharic => Current == Lang.Amharic;

    public static void Load() => Current = (Lang)Mathf.Clamp(PlayerPrefs.GetInt("lang", 0), 0, 1);

    public static void Toggle()
    {
        Current = IsAmharic ? Lang.English : Lang.Amharic;
        PlayerPrefs.SetInt("lang", (int)Current);
        PlayerPrefs.Save();
    }

    public static string T(string key)
    {
        if (IsAmharic && Amharic.TryGetValue(key, out var am)) return am;
        return English.TryGetValue(key, out var en) ? en : key;
    }

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    // ---------------- Font ----------------

    static Font amharicFont;
    static bool fontSearched;

    /// The font to use for the current language (null = Unity's default font).
    public static Font CurrentFont => IsAmharic ? AmharicFont : null;

    /// A font that has Ethiopic letters (used for Amharic text, and for the "አማርኛ" button in English mode).
    public static Font AmharicFont
    {
        get
        {
            if (fontSearched) return amharicFont;
            fontSearched = true;

            // Fallback OS fonts: Ethiopic first, then Latin fonts for numbers/English words
            string[] osFonts = { "Noto Sans Ethiopic", "Nyala", "Ebrima", "Abyssinica SIL", "Roboto", "Arial" };

            amharicFont = Resources.Load<Font>("Fonts/Amharic");
            if (amharicFont != null)
            {
                // Numbers/English letters come from the fallback set in AmharicFontImportSettings.cs
                Debug.Log("[SkyDodge] Using bundled Amharic font.");
            }
            else
            {
                amharicFont = Font.CreateDynamicFontFromOSFont(osFonts, 32);
                Debug.Log("[SkyDodge] Using the device's Ethiopic font. If Amharic shows as boxes, add Assets/Resources/Fonts/Amharic.ttf");
            }
            return amharicFont;
        }
    }

    // ---------------- Texts ----------------

    static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        // menu
        { "title", "SKY DODGE" },
        { "tagline", "Drag to dodge. Grab the gold!" },
        { "best", "Best: {0}" },
        { "daily", "DAILY GIFT: +{0} COINS" },
        { "streak", "Day {0} streak. Come back tomorrow for more!" },
        { "play", "PLAY" },
        { "missions", "MISSIONS" },
        { "top_scores", "TOP SCORES" },
        { "lb_not_ready", "Online scores are coming soon!" },
        { "lb_sign_in_failed", "Couldn't sign in to Google Play Games" },
        { "lb_kids", "Online scores are for players 13 and older" },
        { "age_title", "What year were you born?" },
        { "age_hint", "" },
        { "age_ok", "OK" },
        { "privacy", "PRIVACY POLICY" },
        { "equipped", "EQUIPPED" },
        { "equip", "EQUIP" },
        { "unlock", "UNLOCK {0} COINS" },
        { "shrink", "SHRINK {0} COINS" },
        { "smallest", "SMALLEST!" },
        { "skin", "Skin" },
        { "size_level", "Size level {0}/{1}" },
        { "made_by", "Made by binimuse" },
        { "sfx_on", "SFX ON" },
        { "sfx_off", "SFX OFF" },
        { "music_on", "MUSIC ON" },
        { "music_off", "MUSIC OFF" },
        { "lang_button", "አማርኛ" },   // shows the OTHER language, so people can find it

        // game over
        { "game_over", "GAME OVER" },
        { "new_best", "NEW BEST!" },
        { "score_best", "Score: {0}   Best: {1}" },
        { "run_coins", "Coins this run: {0}" },
        { "continue_ad", "WATCH AD TO CONTINUE (~30s)" },
        { "double_ad", "2X COINS (~30s AD)" },
        { "play_again", "PLAY AGAIN" },
        { "menu_skins", "MENU / SKINS" },

        // exit dialog
        { "exit_title", "EXIT GAME?" },
        { "exit_question", "Are you sure you want to exit?" },
        { "no_keep_playing", "NO, KEEP PLAYING" },
        { "no", "NO" },
        { "yes_exit", "YES, EXIT" },

        // missions screen
        { "missions_hint", "Finish a mission to earn coins. New ones get harder!" },
        { "single_run", "(in a single run)" },
        { "reward", "+{0} coins" },
        { "back", "BACK" },

        // popups and HUD
        { "close_call", "CLOSE! +1" },
        { "shield_popup", "SHIELD!" },
        { "slow_popup", "SLOW MOTION!" },
        { "magnet_popup", "MAGNET!" },
        { "saved", "SAVED!" },
        { "smaller", "SMALLER!" },
        { "plus_coins", "+{0} COINS!" },
        { "mission_done", "MISSION DONE! +{0}" },
        { "hud_shield", "SHIELD" },
        { "hud_slow", "SLOW {0}" },
        { "hud_magnet", "MAGNET {0}" },

        // mission descriptions
        { "m_coins_run", "Collect {0} coins in one run" },
        { "m_close_run", "Get {0} close calls in one run" },
        { "m_survive", "Survive {0} seconds" },
        { "m_powerups", "Pick up {0} power-ups" },
        { "m_games", "Play {0} games" },
        { "m_coins_total", "Collect {0} coins in total" },
        { "m_shield", "Get saved by a shield {0} times" },

        // skins
        { "skin_Ice", "Ice" },
        { "skin_Lime", "Lime" },
        { "skin_Bubble", "Bubble" },
        { "skin_Lava", "Lava" },
        { "skin_Ghost", "Ghost" },
        { "skin_Rainbow", "Rainbow" },
    };

    static readonly Dictionary<string, string> Amharic = new Dictionary<string, string>
    {
        // menu
        { "title", "SKY DODGE" },
        { "tagline", "ለማምለጥ ይጎትቱ። ወርቁን ይሰብስቡ!" },
        { "best", "ምርጥ ውጤት፦ {0}" },
        { "daily", "የዕለቱ ስጦታ፦ +{0} ሳንቲም" },
        { "streak", "ተከታታይ ቀን {0}። ለተጨማሪ ነገ ይመለሱ!" },
        { "play", "ተጫወት" },
        { "missions", "ተልዕኮዎች" },
        { "top_scores", "ከፍተኛ ውጤቶች" },
        { "lb_not_ready", "የመስመር ላይ ውጤቶች በቅርቡ ይመጣሉ!" },
        { "lb_sign_in_failed", "ወደ Google Play Games መግባት አልተቻለም" },
        { "lb_kids", "የመስመር ላይ ውጤቶች ዕድሜያቸው 13 እና ከዚያ በላይ ለሆኑ ብቻ ናቸው" },
        { "age_title", "የተወለዱት በየትኛው ዓመት ነው?" },
        { "age_hint", "በፈረንጅ አቆጣጠር (እ.ኤ.አ.)" },
        { "age_ok", "እሺ" },
        { "privacy", "የግላዊነት ፖሊሲ" },
        { "equipped", "ተመርጧል" },
        { "equip", "ምረጥ" },
        { "unlock", "በ{0} ሳንቲም ክፈት" },
        { "shrink", "በ{0} ሳንቲም አሳንስ" },
        { "smallest", "በጣም ትንሹ!" },
        { "skin", "መልክ" },
        { "size_level", "የመጠን ደረጃ {0}/{1}" },
        { "made_by", "በbinimuse የተሰራ" },
        { "sfx_on", "ድምፅ፦ አለ" },
        { "sfx_off", "ድምፅ፦ የለም" },
        { "music_on", "ሙዚቃ፦ አለ" },
        { "music_off", "ሙዚቃ፦ የለም" },
        { "lang_button", "ENGLISH" },

        // game over
        { "game_over", "ጨዋታው አበቃ" },
        { "new_best", "አዲስ ሪከርድ!" },
        { "score_best", "ውጤት፦ {0}   ምርጥ፦ {1}" },
        { "run_coins", "በዚህ ዙር የተሰበሰበ ሳንቲም፦ {0}" },
        { "continue_ad", "ለመቀጠል ማስታወቂያ ይመልከቱ (~30 ሰከንድ)" },
        { "double_ad", "2X ሳንቲም (~30 ሰከንድ ማስታወቂያ)" },
        { "play_again", "እንደገና ተጫወት" },
        { "menu_skins", "ዋና ገጽ / መልኮች" },

        // exit dialog
        { "exit_title", "ከጨዋታው ይውጡ?" },
        { "exit_question", "እርግጠኛ ነዎት መውጣት ይፈልጋሉ?" },
        { "no_keep_playing", "አይ፣ መጫወት እቀጥላለሁ" },
        { "no", "አይ" },
        { "yes_exit", "አዎ፣ ውጣ" },

        // missions screen
        { "missions_hint", "ተልዕኮ ጨርሰው ሳንቲም ያግኙ። አዳዲሶቹ እየከበዱ ይሄዳሉ!" },
        { "single_run", "(በአንድ ዙር)" },
        { "reward", "+{0} ሳንቲም" },
        { "back", "ተመለስ" },

        // popups and HUD
        { "close_call", "ለጥቂት! +1" },
        { "shield_popup", "ጋሻ!" },
        { "slow_popup", "ዝግታ!" },
        { "magnet_popup", "ማግኔት!" },
        { "saved", "ዳኑ!" },
        { "smaller", "አነሰ!" },
        { "plus_coins", "+{0} ሳንቲም!" },
        { "mission_done", "ተልዕኮ ተጠናቀቀ! +{0}" },
        { "hud_shield", "ጋሻ" },
        { "hud_slow", "ዝግታ {0}" },
        { "hud_magnet", "ማግኔት {0}" },

        // mission descriptions
        { "m_coins_run", "በአንድ ዙር {0} ሳንቲም ሰብስብ" },
        { "m_close_run", "በአንድ ዙር {0} ጊዜ ለጥቂት አምልጥ" },
        { "m_survive", "ለ{0} ሰከንድ ቆይ" },
        { "m_powerups", "{0} ልዩ ኃይሎችን ውሰድ" },
        { "m_games", "{0} ጨዋታዎችን ተጫወት" },
        { "m_coins_total", "በአጠቃላይ {0} ሳንቲም ሰብስብ" },
        { "m_shield", "በጋሻ {0} ጊዜ ዳን" },

        // skins
        { "skin_Ice", "በረዶ" },
        { "skin_Lime", "ሎሚ" },
        { "skin_Bubble", "አረፋ" },
        { "skin_Lava", "እሳተ ገሞራ" },
        { "skin_Ghost", "ጥላ" },
        { "skin_Rainbow", "ቀስተ ደመና" },
    };
}
