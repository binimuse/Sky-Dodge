using System;
using UnityEngine;
#if LEVELPLAY_ADS
using Unity.Services.LevelPlay;
#endif

/// <summary>
/// Ads via Unity LevelPlay (banner + interstitial + rewarded).
///
/// HOW IT WORKS
/// - Without the LEVELPLAY_ADS scripting define, this runs in "fake ads" mode:
///   rewarded ads give the reward instantly, so you can test the game in the Editor
///   before setting up anything.
/// - After installing the "Ads Mediation" package, Editor/LevelPlayDefineSetup.cs adds
///   LEVELPLAY_ADS automatically and real ads are used. Fill in the IDs below from your
///   LevelPlay dashboard.
/// </summary>
public class AdsManager : MonoBehaviour
{
    // ====== PASTE YOUR IDs FROM THE LEVELPLAY DASHBOARD HERE ======
    const string AppKey = "2a3c2e54d";
    const string BannerAdUnitId = "4xs507gdf8lmgve1";
    const string InterstitialAdUnitId = "uu4cogyitobpfcwi";
    const string RewardedAdUnitId = "y8dw7vv2zymxr5u0";

    // LevelPlay's Test Suite (checks that every ad network works) is available in
    // Development Builds only: tap the SKY DODGE title 5 times on the menu to open it.
    // Release builds (Development Build unticked) never show it.
    static readonly bool TestSuiteAllowed = Debug.isDebugBuild && !Application.isEditor;
    // ===============================================================

    // Set to true to see ad messages ("Ads: banner loaded", "no ad"...) on screen
    // while testing. They only ever appear in Development Builds.
    static readonly bool ShowAdStatusOnScreen = false;

    /// Always logs the message (visible in Logcat). Shows it on screen only when
    /// ShowAdStatusOnScreen is true and this is a Development Build.
    static void Status(string message)
    {
        Debug.Log("[Ads] " + message);
        if (ShowAdStatusOnScreen && Debug.isDebugBuild && GameManager.I != null) GameManager.I.ShowToast("Ads: " + message);
    }

    public static AdsManager I;

    Action afterInterstitial;
    Action onRewarded, onSkipped;
    bool rewardEarned;

    public static void Create()
    {
        if (I != null) return;
        var go = new GameObject("AdsManager");
        DontDestroyOnLoad(go);
        I = go.AddComponent<AdsManager>();
    }

#if LEVELPLAY_ADS
    LevelPlayBannerAd banner;
    LevelPlayInterstitialAd interstitial;
    LevelPlayRewardedAd rewarded;
    bool initialized;

    void Start()
    {
        if (TestSuiteAllowed) LevelPlay.SetMetaData("is_test_suite", "enable"); // must be set before Init

        // Google Play Families policy (the game targets children too). Must be set before Init.
        // Children, or players who haven't answered the age question: child-safe ads only.
        bool child = AgeGate.IsChild;
        LevelPlayPrivacySettings.SetCOPPA(child);
        LevelPlay.SetMetaData("is_child_directed", child ? "true" : "false");
        if (child)
        {
            LevelPlay.SetMetaData("is_deviceid_optout", "true");               // don't use the advertising ID
            LevelPlay.SetMetaData("Google_Family_Self_Certified_SDKS", "true"); // only Families-certified ad networks
        }
        Debug.Log("[Ads] Audience: " + (child ? "child (child-safe ads)" : "13+ (normal ads)"));

        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += error => Status("init FAILED: " + error);
        LevelPlay.Init(AppKey);
    }

    /// Opens LevelPlay's Test Suite (Development Builds only).
    public void OpenTestSuite()
    {
        if (!TestSuiteAllowed) return;
        if (initialized) LevelPlay.LaunchTestSuite();
        else Status("not ready yet, try again in a few seconds");
    }

    void OnInitSuccess(LevelPlayConfiguration config)
    {
        Status("connected, loading ads...");
        initialized = true;

        // --- Banner (bottom of screen, always visible) ---
        var bannerConfig = new LevelPlayBannerAd.Config.Builder()
            .SetSize(LevelPlayAdSize.BANNER)
            .SetPosition(LevelPlayBannerPosition.BottomCenter)
            .SetDisplayOnLoad(true)
            .SetRespectSafeArea(true) // stay above the gesture bar on Android
            .Build();
        banner = new LevelPlayBannerAd(BannerAdUnitId, bannerConfig);
        banner.OnAdLoadFailed += e => Status("banner: no ad (" + e + ")");
        banner.OnAdLoaded += info => Status("banner loaded");
        banner.LoadAd();

        // --- Interstitial ---
        interstitial = new LevelPlayInterstitialAd(InterstitialAdUnitId);
        interstitial.OnAdLoadFailed += e => { Status("interstitial: no ad (" + e + ")"); Invoke(nameof(LoadInterstitial), 15f); };
        interstitial.OnAdClosed += info => { LoadInterstitial(); FinishInterstitial(); };
        // If the ad can't be shown, carry on anyway (never leave the player stuck)
        interstitial.OnAdDisplayFailed += (info, e) => { Debug.LogWarning("[Ads] Interstitial display failed: " + e); LoadInterstitial(); FinishInterstitial(); };
        LoadInterstitial();

        // --- Rewarded ---
        rewarded = new LevelPlayRewardedAd(RewardedAdUnitId);
        rewarded.OnAdLoadFailed += e => { Status("rewarded: no ad (" + e + ")"); Invoke(nameof(LoadRewarded), 15f); };
        rewarded.OnAdRewarded += (info, reward) => { rewardEarned = true; if (rewardedClosed) FinishRewarded(); };
        rewarded.OnAdClosed += info =>
        {
            LoadRewarded();
            // The "rewarded" event can arrive AFTER "closed", so wait a moment before deciding
            rewardedClosed = true;
            if (rewardEarned) FinishRewarded();
            else waitForReward = StartCoroutine(FinishRewardedSoon());
        };
        rewarded.OnAdDisplayFailed += (info, e) => { Debug.LogWarning("[Ads] Rewarded display failed: " + e); LoadRewarded(); FinishRewarded(); };
        LoadRewarded();
    }

    bool rewardedClosed;
    Coroutine waitForReward;

    System.Collections.IEnumerator FinishRewardedSoon()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        FinishRewarded(); // gives the reward if it arrived meanwhile, otherwise counts as skipped
    }

    void LoadInterstitial() => interstitial?.LoadAd();
    void LoadRewarded() => rewarded?.LoadAd();

    public bool IsRewardedReady() => initialized && rewarded != null && rewarded.IsAdReady();

    public void ShowInterstitial(Action after)
    {
        if (initialized && interstitial != null && interstitial.IsAdReady())
        {
            afterInterstitial = after;
            interstitial.ShowAd();
        }
        else
        {
            after?.Invoke(); // no ad ready - never block the player
        }
    }

    public void ShowRewarded(Action onRewarded, Action onSkipped)
    {
        if (!IsRewardedReady()) { onSkipped?.Invoke(); return; }
        this.onRewarded = onRewarded;
        this.onSkipped = onSkipped;
        rewardEarned = false;
        rewardedClosed = false;
        if (waitForReward != null) StopCoroutine(waitForReward); // don't let an old wait end this new ad
        rewarded.ShowAd();
    }

#else
    // ---------- FAKE ADS (Editor testing, no SDK installed) ----------
    public bool IsRewardedReady() => true;

    public void OpenTestSuite() => Debug.Log("[Ads] (fake) Test Suite needs the Ads Mediation package");

    public void ShowInterstitial(Action after)
    {
        Debug.Log("[Ads] (fake) Interstitial would show here");
        afterInterstitial = after;
        FinishInterstitial();
    }

    public void ShowRewarded(Action onRewarded, Action onSkipped)
    {
        Debug.Log("[Ads] (fake) Rewarded ad watched - granting reward");
        this.onRewarded = onRewarded;
        this.onSkipped = onSkipped;
        rewardEarned = true;
        FinishRewarded();
    }
#endif

    void FinishInterstitial()
    {
        var cb = afterInterstitial;
        afterInterstitial = null;
        cb?.Invoke();
    }

    void FinishRewarded()
    {
        var ok = onRewarded;
        var skip = onSkipped;
        onRewarded = null;
        onSkipped = null;
        if (rewardEarned) ok?.Invoke(); else skip?.Invoke();
    }
}
