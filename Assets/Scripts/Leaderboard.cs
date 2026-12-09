using System;
using UnityEngine;
#if PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

/// <summary>
/// Online "TOP SCORES" leaderboard with Google Play Games Services (Google stores the scores,
/// players appear with their Play Games name - no server of your own needed).
///
/// HOW IT WORKS
/// - Without the PLAY_GAMES scripting define, this runs in "not set up" mode: the game works,
///   the TOP SCORES button just shows a short message.
/// - After importing the "Google Play Games plugin for Unity", Editor/LevelPlayDefineSetup.cs adds
///   PLAY_GAMES automatically. Paste your leaderboard ID below (Play Console -> Play Games
///   Services -> Leaderboards).
/// </summary>
public static class Leaderboard
{
    // ====== PASTE YOUR LEADERBOARD ID FROM PLAY CONSOLE HERE (looks like "CgkI...EAIQAQ") ======
    const string LeaderboardId = "CgkI0NPCqYMfEAIQAQ"; // "Top Scores" (Play Games project 1066044271056)
    // ==========================================================================================

    static bool IdMissing => LeaderboardId.StartsWith("PASTE");

#if PLAY_GAMES
    static bool signedIn;

    /// Call once at game start. Play Games signs the player in silently if they used it before.
    /// Children (under 13) don't use Play Games, to follow Google Play's Families policy.
    public static void Init()
    {
        if (AgeGate.IsChild) { Debug.Log("[Leaderboard] Player is under 13 - Play Games is off."); return; }
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.Authenticate(OnSignIn);
    }

    static void OnSignIn(SignInStatus status)
    {
        signedIn = status == SignInStatus.Success;
        Debug.Log("[Leaderboard] Sign-in: " + status);
        // Send the saved best score, in case it was set while offline / signed out
        if (signedIn) Report(PlayerPrefs.GetInt("best", 0));
    }

    /// Sends a score. Google keeps only each player's highest, so sending every run is fine.
    public static void Report(int score)
    {
        if (!signedIn || IdMissing || score <= 0) return;
        PlayGamesPlatform.Instance.ReportScore(score, LeaderboardId,
            ok => Debug.Log("[Leaderboard] Score " + score + (ok ? " sent" : " NOT sent")));
    }

    /// Opens Google's leaderboard screen (signs in first if needed).
    /// onError gets a short message to show the player.
    public static void Show(Action<string> onError)
    {
        if (AgeGate.IsChild) { onError?.Invoke(Loc.T("lb_kids")); return; }
        if (IdMissing) { onError?.Invoke(Loc.T("lb_not_ready")); return; }
        if (signedIn) { PlayGamesPlatform.Instance.ShowLeaderboardUI(LeaderboardId); return; }

        // Not signed in yet: ask now (shows Google's sign-in popup)
        PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
        {
            OnSignIn(status);
            if (signedIn) PlayGamesPlatform.Instance.ShowLeaderboardUI(LeaderboardId);
            else onError?.Invoke(Loc.T("lb_sign_in_failed"));
        });
    }

#else
    // ---------- NOT SET UP (Editor testing, no plugin installed) ----------
    public static void Init() => Debug.Log("[Leaderboard] Play Games plugin not installed - leaderboard is off.");

    public static void Report(int score) => Debug.Log("[Leaderboard] (off) would send score " + score);

    public static void Show(Action<string> onError)
    {
        Debug.Log("[Leaderboard] (off) would open the TOP SCORES screen");
        onError?.Invoke(Loc.T("lb_not_ready"));
    }
#endif
}
