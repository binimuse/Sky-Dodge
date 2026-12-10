using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// SKY DODGE - a simple one-touch Android game.
/// Drag your finger left/right to dodge falling blocks and grab gold coins.
/// Spend coins on skins, get a daily gift, and chase your best score.
///
/// This script builds EVERYTHING from code (camera, player, UI, sounds), so you only need
/// an empty scene. It starts itself automatically when you press Play.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    enum State { Menu, Playing, GameOver, Missions }
    State state = State.Menu;

    // --- Tuning (change these to feel the difference!) ---
    const float StartFallSpeed = 4f;
    const float MaxFallSpeed = 11f;
    const float StartSpawnInterval = 0.9f;
    const float MinSpawnInterval = 0.3f;
    const float CoinSpawnInterval = 2.2f;
    const int InterstitialEveryNGameOvers = 5; // first one after the 5th game over, so new players get a few ad-free games
    const int StarCount = 50;

    // --- Skins: unlock with coins. Add your own! ---
    struct Skin
    {
        public string name;
        public int price;
        public Color color;
        public bool rainbow;
    }

    static readonly Skin[] Skins =
    {
        new Skin { name = "Ice",     price = 0,   color = new Color(0.3f, 0.9f, 1f) },
        new Skin { name = "Lime",    price = 30,  color = new Color(0.5f, 1f, 0.35f) },
        new Skin { name = "Bubble",  price = 60,  color = new Color(1f, 0.45f, 0.8f) },
        new Skin { name = "Lava",    price = 120, color = new Color(1f, 0.4f, 0.15f) },
        new Skin { name = "Ghost",   price = 200, color = new Color(1f, 1f, 1f, 0.55f) },
        new Skin { name = "Rainbow", price = 400, color = Color.white, rainbow = true },
    };

    // --- Runtime ---
    public float HalfWidth { get; private set; }
    public float HalfHeight { get; private set; }
    public bool IsPlaying => state == State.Playing;
    /// How fast things fall right now (slower while the Slow power-up is active).
    public float FallSpeed => baseFallSpeed * SpeedFactor;
    float SpeedFactor => slowTime > 0f ? SlowFactor : 1f;
    float baseFallSpeed;

    // --- Power-ups ---
    const float SlowDuration = 5f;
    const float SlowFactor = 0.5f;
    const float MagnetDuration = 7f;
    public const float MagnetRange = 4.5f;
    const float FirstPowerUpAfter = 8f;
    float slowTime, magnetTime, invulnerableTime, powerUpTimer;
    bool shieldOn;
    public bool MagnetActive => magnetTime > 0f;
    Sprite[] powerUpSprites;
    Sprite bubbleSprite;

    // --- Missions ---
    Missions missions;
    public Player Player => player;

    Sprite square, coinSprite;
    Transform spawnRoot;   // parent of obstacles and coins, so we can clear them in one go
    Camera cam;
    Vector3 camBasePos;
    Player player;

    float spawnTimer, coinTimer, surviveTime;
    int score, bonus, best, coins, runCoins;
    bool usedContinue, usedDoubleCoins, newBest;
    int gameOverCount;
    bool waitingForAd;

    int selectedSkin, viewedSkin;

    // --- Shrink upgrade: buy a smaller block with coins (smaller = easier to dodge) ---
    static readonly float[] SizeLevels = { 0.9f, 0.82f, 0.75f, 0.68f, 0.62f };
    static readonly int[] SizePrices = { 0, 50, 120, 250, 450 }; // price to reach each level
    int sizeLevel;
    bool soundOn, musicOn;
    bool exitDialog;   // "Are you sure you want to exit?" is showing
    AudioSource musicSource;
    AudioClip[] playlist;
    int trackIndex;
    float trackStartedAt;

    bool dailyAvailable;
    int dailyStreak, dailyReward;

    float shakeTime, shakeStrength;

    Transform[] stars;
    float[] starSpeeds;

    class Popup { public string text; public Vector3 pos; public float age; public Color color; }
    readonly List<Popup> popups = new List<Popup>();

    GUIStyle titleStyle, textStyle, smallStyle, tinyStyle, popupStyle, coinStyle;
    GUIStyle buttonStyle, goldButtonStyle, smallButtonStyle, panelStyle;
    int stylesForWidth, stylesForHeight;
    Loc.Lang stylesForLang;
    GUIStyle langButtonStyle;
    GUIStyle playButtonStyle, bestStyle, captionStyle, doneStyle, lockedStyle, yearStyle;
    static readonly GUIContent measure = new GUIContent();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        best = PlayerPrefs.GetInt("best", 0);
        coins = PlayerPrefs.GetInt("coins", 0);
        selectedSkin = Mathf.Clamp(PlayerPrefs.GetInt("skin", 0), 0, Skins.Length - 1);
        viewedSkin = selectedSkin;
        soundOn = PlayerPrefs.GetInt("sound", 1) == 1;
        musicOn = PlayerPrefs.GetInt("music", 1) == 1;
        Loc.Load();

        SetupCamera();
        square = MakeSquareSprite();
        coinSprite = Coin.MakeSprite();
        spawnRoot = new GameObject("Spawned").transform;
        CreateStars();

        player = Player.Create(square, new Vector2(0, -HalfHeight + 2.2f));
        ShowSkin(selectedSkin);
        sizeLevel = Mathf.Clamp(PlayerPrefs.GetInt("size_level", 0), 0, SizeLevels.Length - 1);
        player.SetSize(SizeLevels[sizeLevel]);

        Sfx.Init(gameObject);
        Sfx.Enabled = soundOn;
        SetupMusic();

        // First launch: ask the (neutral) age question before ads / Play Games start
        if (AgeGate.Answered) StartOnlineServices();
        else { ageGateOpen = true; ageYear = DateTime.Now.Year; }
        GiveDailyGiftIfDue();

        powerUpSprites = new[]
        {
            PowerUp.MakeSprite(PowerUp.Kind.Shield),
            PowerUp.MakeSprite(PowerUp.Kind.Slow),
            PowerUp.MakeSprite(PowerUp.Kind.Magnet),
        };
        bubbleSprite = PowerUp.MakeBubbleSprite();

        missions = new Missions();
        missions.Completed += OnMissionCompleted;
    }

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.16f);
        camBasePos = cam.transform.position;

        HalfHeight = cam.orthographicSize;
        HalfWidth = HalfHeight * cam.aspect;
    }

    static Sprite MakeSquareSprite()
    {
        var tex = new Texture2D(4, 4);
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        // 4 pixels per unit => sprite is exactly 1x1 world unit
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    // ---------------- Background stars ----------------

    void CreateStars()
    {
        var parent = new GameObject("Stars").transform;
        stars = new Transform[StarCount];
        starSpeeds = new float[StarCount];
        for (int i = 0; i < StarCount; i++)
        {
            float size = Random.Range(0.03f, 0.07f);
            var go = new GameObject("Star");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(Random.Range(-HalfWidth, HalfWidth), Random.Range(-HalfHeight, HalfHeight), 0);
            go.transform.localScale = new Vector3(size, size, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(1f, 1f, 1f, Random.Range(0.12f, 0.35f)); // dim, so text stays easy to read
            sr.sortingOrder = -10;

            stars[i] = go.transform;
            starSpeeds[i] = size * 3f; // bigger stars = closer = faster (parallax)
        }
    }

    void UpdateStars()
    {
        float speed = IsPlaying ? FallSpeed : 1f;
        for (int i = 0; i < stars.Length; i++)
        {
            Vector3 p = stars[i].position;
            p.y -= speed * starSpeeds[i] * Time.deltaTime;
            if (p.y < -HalfHeight - 0.2f)
            {
                p.y = HalfHeight + 0.2f;
                p.x = Random.Range(-HalfWidth, HalfWidth);
            }
            stars[i].position = p;
        }
    }

    // ---------------- Update loop ----------------

    void Update()
    {
        // Android back button (Escape on PC): open or close the exit dialog
        if (BackPressed())
        {
            if (ageGateOpen) QuitGame(); // back on the age question just closes the game
            else if (exitDialog) CloseExitDialog();
            else if (state == State.Missions) state = State.Menu; // back from the missions screen
            else OpenExitDialog();
        }
        UpdateMusic();

        if (exitDialog) return; // everything is frozen while the dialog is open

        UpdateStars();
        UpdatePopups();

        if (state != State.Playing) return;

        // Score = seconds survived + near-miss bonuses
        surviveTime += Time.deltaTime;
        score = Mathf.FloorToInt(surviveTime) + bonus;

        // Difficulty ramps up over ~60 seconds
        float t = Mathf.Clamp01(surviveTime / 60f);
        baseFallSpeed = Mathf.Lerp(StartFallSpeed, MaxFallSpeed, t);
        float interval = Mathf.Lerp(StartSpawnInterval, MinSpawnInterval, t);

        missions.ReportMax(Missions.Type.SurviveSeconds, Mathf.FloorToInt(surviveTime));

        // Spawning slows down together with the Slow power-up, so the spacing stays the same
        float spawnDelta = Time.deltaTime * SpeedFactor;

        spawnTimer -= spawnDelta;
        if (spawnTimer <= 0f)
        {
            spawnTimer = interval;
            SpawnObstacle();
        }

        coinTimer -= spawnDelta;
        if (coinTimer <= 0f)
        {
            coinTimer = CoinSpawnInterval * Random.Range(0.7f, 1.3f);
            SpawnCoin();
        }

        powerUpTimer -= spawnDelta;
        if (powerUpTimer <= 0f)
        {
            powerUpTimer = Random.Range(9f, 14f);
            SpawnPowerUp();
        }

        UpdatePowerUps();
    }

    // ---------------- Power-ups ----------------

    void SpawnPowerUp()
    {
        var kind = (PowerUp.Kind)Random.Range(0, 3);
        if (kind == PowerUp.Kind.Shield && shieldOn) kind = PowerUp.Kind.Magnet; // already shielded
        float x = Random.Range(-HalfWidth + 0.6f, HalfWidth - 0.6f);
        PowerUp.Create(powerUpSprites[(int)kind], kind, new Vector2(x, HalfHeight + 1f), spawnRoot);
    }

    void UpdatePowerUps()
    {
        if (invulnerableTime > 0f) invulnerableTime -= Time.deltaTime;
        if (magnetTime > 0f) magnetTime -= Time.deltaTime;
        if (slowTime > 0f)
        {
            slowTime -= Time.deltaTime;
            if (slowTime <= 0f) musicSource.pitch = 1f;
        }
    }

    public void OnPowerUpCollected(PowerUp.Kind kind, Vector3 pos)
    {
        Color c = PowerUp.ColorOf(kind);
        Fx.Burst(square, pos, c, 14, 5f);
        Sfx.Play(Sfx.NewBest, 0.7f);
        missions.Add(Missions.Type.PowerUpsTotal);

        switch (kind)
        {
            case PowerUp.Kind.Shield:
                shieldOn = true;
                player.SetShield(true, bubbleSprite);
                AddPopup(Loc.T("shield_popup"), pos, c);
                break;
            case PowerUp.Kind.Slow:
                slowTime = SlowDuration;
                musicSource.pitch = 0.85f; // music slows down too
                AddPopup(Loc.T("slow_popup"), pos, c);
                break;
            case PowerUp.Kind.Magnet:
                magnetTime = MagnetDuration;
                AddPopup(Loc.T("magnet_popup"), pos, c);
                break;
        }
    }

    void ClearPowerUps()
    {
        shieldOn = false;
        player.SetShield(false, bubbleSprite);
        slowTime = 0f;
        magnetTime = 0f;
        invulnerableTime = 0f;
        musicSource.pitch = 1f;
    }

    /// Text like "SHIELD   SLOW 3   MAGNET 5" shown under the score.
    string ActivePowerUpsText()
    {
        string s = "";
        if (shieldOn) s += Loc.T("hud_shield") + "   ";
        if (slowTime > 0f) s += Loc.T("hud_slow", Mathf.CeilToInt(slowTime)) + "   ";
        if (magnetTime > 0f) s += Loc.T("hud_magnet", Mathf.CeilToInt(magnetTime));
        return s.Trim();
    }

    // ---------------- Missions ----------------

    void OnMissionCompleted(Missions.Mission m)
    {
        coins += m.reward;
        SaveProgress();
        AddPopup(Loc.T("mission_done", m.reward), player.transform.position + Vector3.up * 2.5f, Coin.Gold);
        Sfx.Play(Sfx.NewBest);
    }

    void LateUpdate()
    {
        // Screen shake
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float k = Mathf.Clamp01(shakeTime / 0.4f);
            cam.transform.position = camBasePos + (Vector3)(Random.insideUnitCircle * shakeStrength * k);
        }
        else
        {
            cam.transform.position = camBasePos;
        }
    }

    void SpawnObstacle()
    {
        float size = Random.Range(0.6f, 1.4f);
        float x = Random.Range(-HalfWidth + size / 2, HalfWidth - size / 2);
        Color c = Color.HSVToRGB(Random.Range(0f, 1f), 0.6f, 1f);
        Obstacle.Create(square, new Vector2(x, HalfHeight + size), size, c, spawnRoot);
    }

    void SpawnCoin()
    {
        float x = Random.Range(-HalfWidth + 0.5f, HalfWidth - 0.5f);
        Coin.Create(coinSprite, new Vector2(x, HalfHeight + 1f), spawnRoot);
    }

    void ClearSpawned()
    {
        foreach (Transform child in spawnRoot) Destroy(child.gameObject);
    }

    void Shake(float duration, float strength)
    {
        shakeTime = duration;
        shakeStrength = strength;
    }

    // ---------------- Events from Player / Obstacle / Coin ----------------

    public void OnPlayerHit(Obstacle obstacle)
    {
        if (state != State.Playing) return;
        if (invulnerableTime > 0f) return; // just lost a shield: short safe moment

        if (shieldOn)
        {
            // The shield takes the hit instead of the player
            shieldOn = false;
            player.SetShield(false, bubbleSprite);
            invulnerableTime = 0.6f;
            Fx.Burst(square, obstacle.transform.position, PowerUp.ShieldColor, 20, 6f);
            Destroy(obstacle.gameObject);
            Shake(0.2f, 0.15f);
            Sfx.Play(Sfx.Crash, 0.5f);
            AddPopup(Loc.T("saved"), player.transform.position + Vector3.up, PowerUp.ShieldColor);
            missions.Add(Missions.Type.ShieldSaves);
            return;
        }

        state = State.GameOver;
        ClearPowerUps();
        gameOverCount++;

        // Boom!
        Vector2 pos = player.transform.position;
        Fx.Burst(square, pos, player.CurrentColor, 30, 7f);
        Fx.Burst(square, pos, Color.white, 10, 4f);
        player.SetVisible(false);
        Shake(0.4f, 0.35f);
        Sfx.Play(Sfx.Crash);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif

        newBest = score > best;
        if (newBest)
        {
            best = score;
            PlayerPrefs.SetInt("best", best);
            Invoke(nameof(PlayNewBestSound), 0.5f);
        }
        SaveProgress();
        Leaderboard.Report(score); // online TOP SCORES (Google keeps each player's highest)
    }

    void PlayNewBestSound() => Sfx.Play(Sfx.NewBest);

    public void OnNearMiss(Vector3 pos)
    {
        bonus++;
        missions.Add(Missions.Type.CloseCallsInRun);
        AddPopup(Loc.T("close_call"), pos, new Color(0.6f, 1f, 1f));
        Sfx.Play(Sfx.NearMiss, 0.8f);
    }

    public void OnCoinCollected(Vector3 pos)
    {
        coins++;
        runCoins++;
        PlayerPrefs.SetInt("coins", coins);
        missions.Add(Missions.Type.CoinsInRun);
        missions.Add(Missions.Type.CoinsTotal);
        Fx.Burst(square, pos, Coin.Gold, 8, 4f);
        AddPopup("+1", pos, Coin.Gold);
        Sfx.Play(Sfx.Coin);
    }

    // ---------------- Game flow ----------------

    void StartGame()
    {
        ClearSpawned();
        popups.Clear();
        score = 0;
        bonus = 0;
        runCoins = 0;
        surviveTime = 0f;
        spawnTimer = 0.5f;
        coinTimer = 1.5f;
        powerUpTimer = FirstPowerUpAfter;
        usedContinue = false;
        usedDoubleCoins = false;
        newBest = false;
        baseFallSpeed = StartFallSpeed;
        ClearPowerUps();

        missions.ResetRunMissions();
        missions.Add(Missions.Type.GamesPlayed);

        viewedSkin = selectedSkin;
        ShowSkin(selectedSkin);
        player.ResetPosition();
        player.SetVisible(true);
        state = State.Playing;
    }

    void ContinueAfterReward()
    {
        // Keep score, clear the screen, carry on
        ClearSpawned();
        ClearPowerUps();
        usedContinue = true;
        spawnTimer = 1f;
        player.SetVisible(true);
        state = State.Playing;
    }

    void DoubleCoinsAfterReward()
    {
        usedDoubleCoins = true;
        coins += runCoins;
        SaveProgress();
        AddPopup(Loc.T("plus_coins", runCoins), player.transform.position + Vector3.up * 2f, Coin.Gold);
        Sfx.Play(Sfx.Coin);
    }

    void PlayAgain()
    {
        // Show an interstitial every N game overs (not every time - players hate that)
        if (gameOverCount % InterstitialEveryNGameOvers == 0)
        {
            waitingForAd = true;
            AdsManager.I.ShowInterstitial(() => { waitingForAd = false; StartGame(); });
        }
        else
        {
            StartGame();
        }
    }

    void GoToMenu()
    {
        ClearSpawned();
        popups.Clear();
        viewedSkin = selectedSkin;
        ShowSkin(selectedSkin);
        player.ResetPosition();
        player.SetVisible(true);
        state = State.Menu;
    }

    void SaveProgress()
    {
        PlayerPrefs.SetInt("coins", coins);
        PlayerPrefs.Save();
    }

    void OnApplicationPause(bool paused)
    {
        // Back in the app on a new day (it stayed open in the background): give today's gift
        if (!paused) { GiveDailyGiftIfDue(); return; }
        SaveProgress();
        // Phone call / home button during a run: show the dialog so the game is paused when they come back
        if (state == State.Playing) OpenExitDialog();
    }

    // ---------------- Exit dialog (Android back button) ----------------

    static bool BackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        // The new Input System reports Android's back button as the Escape key
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    void OpenExitDialog()
    {
        if (exitDialog) return;
        exitDialog = true;
        Time.timeScale = 0f; // pause the game
    }

    void CloseExitDialog()
    {
        exitDialog = false;
        Time.timeScale = 1f;
    }

    void QuitGame()
    {
        SaveProgress();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Application.Quit does nothing in the Editor
#else
        Application.Quit();
#endif
    }

    void DrawExitDialog(float w, float h)
    {
        float pw = Mathf.Min(w * 0.86f, h * 0.46f), ph = h * 0.3f;
        float px = (w - pw) / 2, py = (h - ph) / 2;
        GUI.Box(new Rect(px, py, pw, ph), GUIContent.none, panelStyle);

        Label(new Rect(px, py + ph * 0.07f, pw, ph * 0.18f), Loc.T("exit_title"), titleStyle);
        Label(new Rect(px, py + ph * 0.28f, pw, ph * 0.12f), Loc.T("exit_question"), smallStyle);

        float bw = pw * 0.84f, bh = ph * 0.19f, bx = px + (pw - bw) / 2;
        string stay = state == State.Playing ? Loc.T("no_keep_playing") : Loc.T("no");
        if (Button(new Rect(bx, py + ph * 0.48f, bw, bh), stay, goldButtonStyle)) CloseExitDialog();
        if (Button(new Rect(bx, py + ph * 0.73f, bw, bh), Loc.T("yes_exit"))) QuitGame();
    }

    // ---------------- Skins ----------------

    static bool IsOwned(int i) => i == 0 || PlayerPrefs.GetInt("skin_owned_" + i, 0) == 1;

    void ShowSkin(int i) => player.SetSkin(Skins[i].color, Skins[i].rainbow);

    void BrowseSkin(int dir)
    {
        viewedSkin = (viewedSkin + dir + Skins.Length) % Skins.Length;
        ShowSkin(viewedSkin); // preview it on the player
    }

    void EquipSkin(int i)
    {
        selectedSkin = i;
        PlayerPrefs.SetInt("skin", i);
        PlayerPrefs.Save();
    }

    void BuySkin(int i)
    {
        if (coins < Skins[i].price) return;
        coins -= Skins[i].price;
        PlayerPrefs.SetInt("skin_owned_" + i, 1);
        EquipSkin(i);
        SaveProgress();
        Fx.Burst(square, player.transform.position, Coin.Gold, 20, 5f);
        Sfx.Play(Sfx.NewBest);
    }

    // ---------------- Shrink upgrade ----------------

    bool IsSmallest => sizeLevel >= SizeLevels.Length - 1;

    void BuyShrink()
    {
        if (IsSmallest) return;
        int price = SizePrices[sizeLevel + 1];
        if (coins < price) return;

        coins -= price;
        sizeLevel++;
        PlayerPrefs.SetInt("size_level", sizeLevel);
        SaveProgress();

        player.SetSize(SizeLevels[sizeLevel]);
        Fx.Burst(square, player.transform.position, player.CurrentColor, 20, 5f);
        AddPopup(Loc.T("smaller"), player.transform.position + Vector3.up * 1.2f, Color.white);
        Sfx.Play(Sfx.NewBest);
    }

    // ---------------- Daily gift ----------------

    void CheckDailyGift()
    {
        string today = DateTime.Today.ToString("yyyyMMdd");
        string last = PlayerPrefs.GetString("daily_last", "");
        if (last == today) return; // already claimed today

        string yesterday = DateTime.Today.AddDays(-1).ToString("yyyyMMdd");
        dailyStreak = last == yesterday ? PlayerPrefs.GetInt("daily_streak", 0) + 1 : 1;
        dailyReward = Mathf.Min(dailyStreak, 5) * 10; // 10, 20, 30, 40, 50 coins...
        dailyAvailable = true;
    }

    /// The daily gift is given automatically (no button to tap) the first time
    /// the game is opened each day, with a short message saying what they got.
    void GiveDailyGiftIfDue()
    {
        if (player == null) return; // game not set up yet (Unity can call OnApplicationPause before Start)
        CheckDailyGift();
        if (!dailyAvailable) return;
        ClaimDailyGift();
        ShowToast(Loc.T("daily", dailyReward) + "\n" + Loc.T("streak", dailyStreak));
    }

    void ClaimDailyGift()
    {
        dailyAvailable = false;
        coins += dailyReward;
        PlayerPrefs.SetString("daily_last", DateTime.Today.ToString("yyyyMMdd"));
        PlayerPrefs.SetInt("daily_streak", dailyStreak);
        SaveProgress();
        Fx.Burst(square, player.transform.position, Coin.Gold, 25, 6f);
        AddPopup(Loc.T("plus_coins", dailyReward), player.transform.position + Vector3.up * 2f, Coin.Gold);
        Sfx.Play(Sfx.Coin);
    }

    // ---------------- Short message at the bottom ("toast") ----------------

    string toastText;
    float toastUntil;
    int titleTaps;
    float lastTitleTap;

    /// Shows a message near the bottom of the screen for a few seconds.
    public void ShowToast(string text)
    {
        // If a message is still showing, add the new one under it (keep the last 3 lines)
        if (!string.IsNullOrEmpty(toastText) && Time.unscaledTime < toastUntil)
        {
            var lines = new List<string>(toastText.Split('\n')) { text };
            if (lines.Count > 3) lines.RemoveRange(0, lines.Count - 3);
            toastText = string.Join("\n", lines);
        }
        else toastText = text;
        toastUntil = Time.unscaledTime + 4f;
    }

    void DrawToast(float w, float h)
    {
        if (string.IsNullOrEmpty(toastText) || Time.unscaledTime > toastUntil) return;
        int lineCount = toastText.Split('\n').Length;
        float tw = w * 0.94f, th = h * (0.02f + 0.035f * lineCount);
        var r = new Rect((w - tw) / 2, h - Screen.safeArea.yMin - h * 0.14f - th, tw, th);
        GUI.Box(r, GUIContent.none, panelStyle);
        Label(r, toastText, smallStyle);
    }

    // ---------------- Floating text popups ----------------

    void AddPopup(string text, Vector3 pos, Color color)
    {
        popups.Add(new Popup { text = text, pos = pos, color = color });
    }

    void UpdatePopups()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += Time.deltaTime;
            if (popups[i].age > 0.9f) popups.RemoveAt(i);
        }
    }

    void DrawPopups(float w, float h)
    {
        foreach (var p in popups)
        {
            Vector3 world = p.pos + Vector3.up * (p.age * 1.5f); // float upwards
            Vector3 screen = cam.WorldToScreenPoint(world);
            Color c = p.color;
            c.a = 1f - p.age / 0.9f;
            GUI.color = c;
            GUI.Label(new Rect(screen.x - w / 2, h - screen.y - h * 0.03f, w, h * 0.06f), p.text, popupStyle);
        }
        GUI.color = Color.white;
    }

    // ---------------- Music ----------------

    void SetupMusic()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.45f;

        // Every audio file in Assets/Resources/Music/ becomes a track (played in name order).
        // No files there? Use the generated Ethiopian-style loop instead.
        playlist = Resources.LoadAll<AudioClip>("Music");
        Array.Sort(playlist, (a, b) => string.CompareOrdinal(a.name, b.name));
        if (playlist.Length == 0) playlist = new[] { Music.Generate() };

        // One track: loop it. Several: play them one after another (see UpdateMusic).
        musicSource.loop = playlist.Length == 1;
        trackIndex = 0;
        if (musicOn) PlayTrack(trackIndex);
    }

    void PlayTrack(int index)
    {
        trackIndex = index % playlist.Length;
        musicSource.clip = playlist[trackIndex];
        musicSource.Play();
        trackStartedAt = Time.unscaledTime;
    }

    void UpdateMusic()
    {
        // When a track ends, start the next one
        if (!musicOn || playlist.Length < 2 || musicSource.isPlaying) return;
        if (Time.unscaledTime - trackStartedAt < 1f) return; // give a streamed track time to start
        PlayTrack(trackIndex + 1);
    }

    void ToggleSound()
    {
        soundOn = !soundOn;
        Sfx.Enabled = soundOn;
        PlayerPrefs.SetInt("sound", soundOn ? 1 : 0);
        PlayerPrefs.Save();
        Sfx.Play(Sfx.Click);
    }

    void ToggleMusic()
    {
        musicOn = !musicOn;
        if (musicOn) PlayTrack(trackIndex); else musicSource.Stop();
        PlayerPrefs.SetInt("music", musicOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ---------------- Simple UI (IMGUI, no setup needed) ----------------

    /// Makes a small texture with rounded corners, used as a stretchable button background.
    static Texture2D MakeRoundedTexture(Color color)
    {
        const int size = 32;
        const float radius = 12f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // distance from the nearest "inner corner" point: > radius means outside the rounded corner
            float px = x + 0.5f, py = y + 0.5f;
            float cx = Mathf.Clamp(px, radius, size - radius);
            float cy = Mathf.Clamp(py, radius, size - radius);
            float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
            Color c = color;
            c.a *= Mathf.Clamp01(radius - d);
            pixels[y * size + x] = c;
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    static GUIStyle MakeButtonStyle(Color normal, Color pressed, Color textColor, int fontSize)
    {
        var s = new GUIStyle(GUI.skin.button)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            border = new RectOffset(13, 13, 13, 13),
            padding = new RectOffset(16, 16, 8, 8),
        };
        var normalTex = MakeRoundedTexture(normal);
        var pressedTex = MakeRoundedTexture(pressed);
        s.normal.background = normalTex;
        s.hover.background = normalTex;
        s.focused.background = normalTex;
        s.active.background = pressedTex;
        s.normal.textColor = s.hover.textColor = s.focused.textColor = s.active.textColor = textColor;
        return s;
    }

    void BuildStyles()
    {
        // Rebuild only when the screen size changes
        // Rebuild only when the screen size or the language changes
        if (titleStyle != null && stylesForWidth == Screen.width && stylesForHeight == Screen.height && stylesForLang == Loc.Current) return;
        stylesForLang = Loc.Current;
        stylesForWidth = Screen.width;
        stylesForHeight = Screen.height;

        // Font size based on the SMALLER of width/height, so it fits narrow phones too
        int baseSize = Mathf.RoundToInt(Mathf.Min(Screen.height / 24f, Screen.width / 13f));

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(baseSize * 1.6f),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
        };
        titleStyle.normal.textColor = Color.white;

        textStyle = new GUIStyle(titleStyle) { fontSize = baseSize, fontStyle = FontStyle.Normal };
        smallStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(baseSize * 0.72f) };
        tinyStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(baseSize * 0.55f) };
        tinyStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        popupStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(baseSize * 0.8f), fontStyle = FontStyle.Bold };
        coinStyle = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        coinStyle.normal.textColor = Coin.Gold;

        int buttonFont = Mathf.RoundToInt(baseSize * 0.72f);
        buttonStyle = MakeButtonStyle(new Color(0.22f, 0.27f, 0.48f, 0.95f), new Color(0.15f, 0.18f, 0.33f, 0.95f), Color.white, buttonFont);
        goldButtonStyle = MakeButtonStyle(new Color(1f, 0.8f, 0.2f, 0.95f), new Color(0.8f, 0.6f, 0.1f, 0.95f), new Color(0.15f, 0.1f, 0f), buttonFont);
        smallButtonStyle = MakeButtonStyle(new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.25f), Color.white, Mathf.RoundToInt(baseSize * 0.5f));
        smallButtonStyle.padding = new RectOffset(8, 8, 4, 4);

        panelStyle = new GUIStyle { border = new RectOffset(13, 13, 13, 13) };
        panelStyle.normal.background = MakeRoundedTexture(new Color(0.12f, 0.14f, 0.27f, 0.98f));

        // Menu styles: one bright PLAY button, clear captions, grey "can't afford yet" boxes
        playButtonStyle = MakeButtonStyle(new Color(1f, 0.8f, 0.2f, 1f), new Color(0.8f, 0.6f, 0.1f, 1f), new Color(0.15f, 0.1f, 0f), Mathf.RoundToInt(baseSize * 1.05f));
        bestStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(baseSize * 0.85f), fontStyle = FontStyle.Bold };
        bestStyle.normal.textColor = Coin.Gold;
        // Year on the age question: bold, normal text size (the big title size was too large)
        yearStyle = new GUIStyle(textStyle) { fontStyle = FontStyle.Bold };
        captionStyle = new GUIStyle(tinyStyle);
        captionStyle.normal.textColor = new Color(0.7f, 0.75f, 0.9f);
        doneStyle = new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold };
        doneStyle.normal.textColor = new Color(0.5f, 1f, 0.6f);
        lockedStyle = new GUIStyle(smallStyle) { fontSize = Mathf.RoundToInt(baseSize * 0.55f), fontStyle = FontStyle.Bold, border = new RectOffset(13, 13, 13, 13) };
        lockedStyle.normal.background = MakeRoundedTexture(new Color(1f, 1f, 1f, 0.08f));
        lockedStyle.normal.textColor = new Color(1f, 1f, 1f, 0.45f);

        // Amharic needs a font with Ethiopic letters (null = Unity's default font)
        Font font = Loc.CurrentFont;
        foreach (var s in new[] { titleStyle, textStyle, smallStyle, tinyStyle, popupStyle, coinStyle, buttonStyle, goldButtonStyle, smallButtonStyle,
                                  playButtonStyle, bestStyle, captionStyle, doneStyle, lockedStyle, yearStyle })
            s.font = font;

        // The language button always shows the other language, so it always needs the Ethiopic font
        langButtonStyle = new GUIStyle(smallButtonStyle) { font = Loc.AmharicFont };
    }

    /// Font size that makes `text` fit inside `maxWidth` (shrinks long text instead of cutting it off).
    static int FitFontSize(GUIStyle style, string text, float maxWidth)
    {
        measure.text = text;
        float needed = style.CalcSize(measure).x;
        if (needed <= maxWidth) return style.fontSize;
        return Mathf.Max(8, Mathf.FloorToInt(style.fontSize * maxWidth / needed));
    }

    void Label(Rect r, string text, GUIStyle style)
    {
        int original = style.fontSize;
        style.fontSize = FitFontSize(style, text, r.width * 0.94f);
        GUI.Label(r, text, style);
        style.fontSize = original;
    }

    /// A button that shrinks its text to fit and plays a click sound.
    bool Button(Rect r, string text, GUIStyle style = null)
    {
        style = style ?? buttonStyle;
        int original = style.fontSize;
        style.fontSize = FitFontSize(style, text, r.width * 0.9f);
        bool clicked = GUI.Button(r, text, style);
        style.fontSize = original;
        if (clicked) Sfx.Play(Sfx.Click);
        return clicked;
    }

    void DimScreen(float alpha)
    {
        GUI.color = new Color(0.03f, 0.04f, 0.1f, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // ---------------- Age question (first launch only) ----------------

    const string PrivacyPolicyUrl = "https://sites.google.com/view/codewave-skydodge-privacy";
    bool ageGateOpen;
    int ageYear;

    void StartOnlineServices()
    {
        AdsManager.Create();   // child-safe ads for under-13s (see AgeGate / AdsManager)
        Leaderboard.Init();    // Play Games is skipped for under-13s
    }

    /// Neutral age screen: doesn't say which answer "unlocks" anything, and starts at this year.
    void DrawAgeGate(float w, float h)
    {
        DimScreen(0.9f);
        float top = h - Screen.safeArea.yMax;

        // Language button, so Amharic speakers can read the question
        float barH = h * 0.045f;
        if (Button(new Rect(w * 0.03f, top + h * 0.012f, w * 0.19f, barH), Loc.T("lang_button"), langButtonStyle)) Loc.Toggle();

        float pw = Mathf.Min(w * 0.88f, h * 0.48f), ph = h * 0.42f;
        float px = (w - pw) / 2, py = (h - ph) / 2;
        GUI.Box(new Rect(px, py, pw, ph), GUIContent.none, panelStyle);

        Label(new Rect(px, py + ph * 0.06f, pw, ph * 0.14f), Loc.T("age_title"), textStyle);
        string hint = Loc.T("age_hint");
        if (hint.Length > 0) Label(new Rect(px, py + ph * 0.2f, pw, ph * 0.08f), hint, tinyStyle);

        // [<<] [<]  1999  [>] [>>]
        int thisYear = DateTime.Now.Year;
        float rowY = py + ph * 0.32f, rowH = ph * 0.2f;
        float sb = pw * 0.14f, gap = pw * 0.02f, edge = pw * 0.05f;
        if (Button(new Rect(px + edge, rowY, sb, rowH), "<<")) ageYear -= 10;
        if (Button(new Rect(px + edge + sb + gap, rowY, sb, rowH), "<")) ageYear -= 1;
        if (Button(new Rect(px + pw - edge - sb * 2 - gap, rowY, sb, rowH), ">")) ageYear += 1;
        if (Button(new Rect(px + pw - edge - sb, rowY, sb, rowH), ">>")) ageYear += 10;
        ageYear = Mathf.Clamp(ageYear, 1920, thisYear);
        // The year sits in the gap between [<] and [>], never over the buttons
        float side = edge + sb * 2 + gap * 2;
        Label(new Rect(px + side, rowY, pw - side * 2, rowH), ageYear.ToString(), yearStyle);

        // OK works once a believable year is picked (not this year)
        bool ok = ageYear <= thisYear - 3;
        GUI.enabled = ok;
        if (Button(new Rect(px + pw * 0.15f, py + ph * 0.66f, pw * 0.7f, ph * 0.2f), Loc.T("age_ok"), goldButtonStyle))
        {
            AgeGate.Save(ageYear);
            ageGateOpen = false;
            StartOnlineServices();
        }
        GUI.enabled = true;
    }

    void OnGUI()
    {
        BuildStyles();

        if (ageGateOpen)
        {
            DrawAgeGate(Screen.width, Screen.height);
            return;
        }

        // While the exit dialog is open, the screen behind it can't be clicked
        GUI.enabled = !exitDialog;
        DrawScreens();
        GUI.enabled = true;
        DrawToast(Screen.width, Screen.height);

        if (exitDialog)
        {
            DimScreen(0.7f);
            DrawExitDialog(Screen.width, Screen.height);
        }
    }

    void DrawScreens()
    {
        BuildStyles();
        float w = Screen.width, h = Screen.height;

        // Keep clear of the notch / camera cut-out at the top
        float top = h - Screen.safeArea.yMax;

        float bw = Mathf.Min(w * 0.84f, h * 0.45f);
        float bh = h * 0.068f;
        float bx = (w - bw) / 2;

        if (state == State.GameOver) DimScreen(0.65f);
        if (state == State.Missions) DimScreen(0.85f);

        DrawPopups(w, h);

        // --- Top bar: sound/music toggles (left) and coins (right) ---
        float barY = top + h * 0.012f, barH = h * 0.045f;
        // coin icon + number
        string coinText = coins.ToString();
        measure.text = coinText;
        float textW = coinStyle.CalcSize(measure).x;
        float iconSize = barH * 0.75f;
        Label(new Rect(w * 0.7f, barY, w * 0.27f, barH), coinText, coinStyle);
        GUI.DrawTexture(new Rect(w * 0.97f - textW - iconSize - w * 0.01f, barY + (barH - iconSize) / 2, iconSize, iconSize), coinSprite.texture);
        if (state != State.Playing)
        {
            // [SFX] [MUSIC] [LANGUAGE]
            float tw = w * 0.19f, gapX = w * 0.015f, x = w * 0.03f;
            if (Button(new Rect(x, barY, tw, barH), soundOn ? Loc.T("sfx_on") : Loc.T("sfx_off"), smallButtonStyle)) ToggleSound();
            x += tw + gapX;
            if (Button(new Rect(x, barY, tw, barH), musicOn ? Loc.T("music_on") : Loc.T("music_off"), smallButtonStyle)) ToggleMusic();
            x += tw + gapX;
            if (Button(new Rect(x, barY, tw, barH), Loc.T("lang_button"), langButtonStyle)) Loc.Toggle(); // styles rebuild next frame
        }

        if (state == State.Playing)
        {
            Label(new Rect(0, top + h * 0.06f, w, h * 0.08f), score.ToString(), titleStyle);

            // Active power-ups under the score
            string active = ActivePowerUpsText();
            if (active.Length > 0)
            {
                GUI.color = shieldOn ? PowerUp.ShieldColor : slowTime > 0f ? PowerUp.SlowColor : PowerUp.MagnetColor;
                Label(new Rect(0, top + h * 0.14f, w, h * 0.035f), active, smallStyle);
                GUI.color = Color.white;
            }
            return;
        }

        if (state == State.Missions)
        {
            DrawMissionsScreen(w, h, top, bx, bw, bh);
            return;
        }

        if (state == State.Menu)
        {
            DrawMenu(w, h, top, bx, bw, bh);
            return;
        }

        DrawGameOver(w, h, top, bx, bw, bh);
    }

    /// Main menu, top to bottom: title, best score, PLAY, MISSIONS, and one
    /// "shop" card (skin + size). The player block below the card shows the chosen skin.
    void DrawMenu(float w, float h, float top, float bx, float bw, float bh)
    {
        // --- Title ---
        var titleRect = new Rect(0, top + h * 0.075f, w, h * 0.08f);
        Label(titleRect, Loc.T("title"), titleStyle);

        // Development Builds only: tap the title 5 times to open the ads Test Suite
        if (Debug.isDebugBuild && GUI.Button(titleRect, GUIContent.none, GUIStyle.none))
        {
            titleTaps = Time.unscaledTime - lastTitleTap < 1f ? titleTaps + 1 : 1;
            lastTitleTap = Time.unscaledTime;
            if (titleTaps >= 5) { titleTaps = 0; AdsManager.I.OpenTestSuite(); }
        }
        Label(new Rect(0, top + h * 0.155f, w, h * 0.032f), Loc.T("tagline"), tinyStyle);
        Label(new Rect(0, top + h * 0.192f, w, h * 0.04f), Loc.T("best", best), bestStyle);

        // Credit at the bottom of the screen (above the banner ad area)
        float bottom = Screen.safeArea.yMin; // gap at the bottom (gesture bar)
        Label(new Rect(0, h - bottom - h * 0.12f, w, h * 0.028f), Loc.T("made_by"), tinyStyle);
        // Privacy policy link (Google Play requires it inside the app)
        if (Button(new Rect(w * 0.33f, h - bottom - h * 0.088f, w * 0.34f, h * 0.03f), Loc.T("privacy"), smallButtonStyle))
            Application.OpenURL(PrivacyPolicyUrl);

        float y = top + h * 0.255f;

        // --- PLAY (biggest thing on screen) and MISSIONS under it ---
        if (Button(new Rect(bx, y, bw, bh * 1.3f), Loc.T("play"), playButtonStyle)) StartGame();
        y += bh * 1.3f + h * 0.012f;
        // [MISSIONS] [TOP SCORES] side by side
        float halfW = (bw - bw * 0.03f) / 2;
        if (Button(new Rect(bx, y, halfW, bh * 0.85f), Loc.T("missions"))) state = State.Missions;
        if (Button(new Rect(bx + bw - halfW, y, halfW, bh * 0.85f), Loc.T("top_scores"))) Leaderboard.Show(ShowToast);
        y += bh * 0.85f + h * 0.025f;

        // --- Shop card ---
        float pad = bw * 0.04f;
        float rowH = bh * 0.85f, capH = h * 0.026f;
        float cardH = pad + rowH + h * 0.012f + capH + rowH + pad;
        GUI.Box(new Rect(bx, y, bw, cardH), GUIContent.none, panelStyle);

        float ix = bx + pad, iw = bw - 2 * pad;
        float iy = y + pad;

        // Row 1:  <   Lime   >
        float ab = rowH * 1.2f;
        if (Button(new Rect(ix, iy, ab, rowH), "<")) BrowseSkin(-1);
        if (Button(new Rect(ix + iw - ab, iy, ab, rowH), ">")) BrowseSkin(1);
        Label(new Rect(ix + ab, iy, iw - 2 * ab, rowH), Loc.T("skin_" + Skins[viewedSkin].name), textStyle);
        iy += rowH + h * 0.012f;

        // Row 2: captions
        float gap = iw * 0.04f, half = (iw - gap) / 2;
        Label(new Rect(ix, iy, half, capH), Loc.T("skin"), captionStyle);
        Label(new Rect(ix + half + gap, iy, half, capH), Loc.T("size_level", sizeLevel + 1, SizeLevels.Length), captionStyle);
        iy += capH;

        // Row 3: [skin action]  [shrink]
        var skinRect = new Rect(ix, iy, half, rowH);
        var sizeRect = new Rect(ix + half + gap, iy, half, rowH);

        var skin = Skins[viewedSkin];
        if (IsOwned(viewedSkin))
        {
            if (viewedSkin == selectedSkin) Label(skinRect, Loc.T("equipped"), doneStyle);
            else if (Button(skinRect, Loc.T("equip"))) EquipSkin(viewedSkin);
        }
        else ShopButton(skinRect, Loc.T("unlock", skin.price), coins >= skin.price, () => BuySkin(viewedSkin));

        if (IsSmallest) Label(sizeRect, Loc.T("smallest"), doneStyle);
        else
        {
            int price = SizePrices[sizeLevel + 1];
            ShopButton(sizeRect, Loc.T("shrink", price), coins >= price, BuyShrink);
        }
    }

    /// Gold button if you can afford it, otherwise a plain grey box (clearly "not yet").
    void ShopButton(Rect r, string text, bool affordable, System.Action buy)
    {
        if (affordable)
        {
            if (Button(r, text, goldButtonStyle)) buy();
            return;
        }
        Label(r, text, lockedStyle); // the style has its own grey background
    }

    void DrawGameOver(float w, float h, float top, float bx, float bw, float bh)
    {
        Label(new Rect(0, top + h * 0.10f, w, h * 0.1f), Loc.T("game_over"), titleStyle);

        if (newBest)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
            int original = textStyle.fontSize;
            textStyle.fontStyle = FontStyle.Bold;
            textStyle.fontSize = Mathf.RoundToInt(original * pulse);
            GUI.color = Coin.Gold;
            Label(new Rect(0, top + h * 0.195f, w, h * 0.05f), Loc.T("new_best"), textStyle);
            GUI.color = Color.white;
            textStyle.fontSize = original;
            textStyle.fontStyle = FontStyle.Normal;
        }

        Label(new Rect(0, top + h * 0.25f, w, h * 0.05f), Loc.T("score_best", score, best), textStyle);
        Label(new Rect(0, top + h * 0.30f, w, h * 0.04f), Loc.T("run_coins", runCoins), smallStyle);

        if (waitingForAd) return;

        float y = top + h * 0.37f;
        float step = bh + h * 0.018f;

        if (!usedContinue && AdsManager.I.IsRewardedReady())
        {
            if (Button(new Rect(bx, y, bw, bh), Loc.T("continue_ad")))
            {
                waitingForAd = true;
                AdsManager.I.ShowRewarded(
                    onRewarded: () => { waitingForAd = false; ContinueAfterReward(); },
                    onSkipped: () => { waitingForAd = false; });
            }
            y += step;
        }

        if (!usedDoubleCoins && runCoins > 0 && AdsManager.I.IsRewardedReady())
        {
            if (Button(new Rect(bx, y, bw, bh), Loc.T("double_ad"), goldButtonStyle))
            {
                waitingForAd = true;
                AdsManager.I.ShowRewarded(
                    onRewarded: () => { waitingForAd = false; DoubleCoinsAfterReward(); },
                    onSkipped: () => { waitingForAd = false; });
            }
            y += step;
        }

        if (Button(new Rect(bx, y, bw, bh), Loc.T("play_again"))) PlayAgain();
        y += step;
        if (Button(new Rect(bx, y, bw, bh), Loc.T("menu_skins"))) GoToMenu();
        y += bh + h * 0.03f;

        // Mission progress, so players see how close they are
        Label(new Rect(0, y, w, h * 0.03f), Loc.T("missions"), tinyStyle);
        y += h * 0.032f;
        for (int i = 0; i < Missions.Count; i++)
        {
            var m = missions.active[i];
            DrawProgressBar(new Rect(bx, y, bw, h * 0.03f), m.Fraction, Coin.Gold);
            Label(new Rect(bx, y, bw, h * 0.03f), m.Description + "  (" + m.progress + "/" + m.target + ")", tinyStyle);
            y += h * 0.036f;
        }
    }

    // ---------------- Missions screen ----------------

    void DrawMissionsScreen(float w, float h, float top, float bx, float bw, float bh)
    {
        Label(new Rect(0, top + h * 0.09f, w, h * 0.09f), Loc.T("missions"), titleStyle);
        Label(new Rect(0, top + h * 0.18f, w, h * 0.035f), Loc.T("missions_hint"), tinyStyle);

        float y = top + h * 0.25f;
        float cardH = h * 0.12f;
        for (int i = 0; i < Missions.Count; i++)
        {
            var m = missions.active[i];
            var card = new Rect(bx, y, bw, cardH);
            GUI.Box(card, GUIContent.none, panelStyle);

            float pad = bw * 0.05f;
            Label(new Rect(card.x + pad, card.y + cardH * 0.08f, bw - 2 * pad, cardH * 0.3f), m.Description, smallStyle);
            if (m.IsPerRun) Label(new Rect(card.x + pad, card.y + cardH * 0.36f, bw - 2 * pad, cardH * 0.2f), Loc.T("single_run"), tinyStyle);

            var bar = new Rect(card.x + pad, card.y + cardH * 0.62f, (bw - 2 * pad) * 0.62f, cardH * 0.24f);
            DrawProgressBar(bar, m.Fraction, Coin.Gold);
            Label(bar, m.progress + " / " + m.target, tinyStyle);

            GUI.color = Coin.Gold;
            Label(new Rect(bar.xMax, bar.y, card.xMax - pad - bar.xMax, bar.height), Loc.T("reward", m.reward), tinyStyle);
            GUI.color = Color.white;

            y += cardH + h * 0.02f;
        }

        if (Button(new Rect(bx, y + h * 0.02f, bw, bh), Loc.T("back"))) state = State.Menu;
    }

    void DrawProgressBar(Rect r, float fraction, Color fill)
    {
        GUI.color = new Color(1f, 1f, 1f, 0.12f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(fill.r, fill.g, fill.b, 0.55f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * fraction, r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
