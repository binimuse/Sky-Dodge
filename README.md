# Sky Dodge – a simple Android game with ads (Unity)

Drag your finger left and right to dodge the falling blocks. Your score is the number of seconds you survive plus near-miss bonuses, and the game gets faster as you go.

**Features that keep players coming back:**
- **Coins**: grab the falling, spinning gold coins. Coins are saved between sessions.
- **Shrink upgrade**: spend coins to make your block smaller (5 levels: 50, 120, 250, 450 coins). Smaller = easier to dodge.
- **Skins shop**: spend coins to unlock player colours (up to a Rainbow skin). Use the `<` `>` buttons on the menu.
- **Power-ups**: Shield (survive one hit), Slow motion (5 s, music slows too) and Magnet (7 s, pulls coins). One falls every 9–14 seconds.
- **Missions**: 3 goals at a time (e.g. "Collect 10 coins in one run"). Finish one to earn coins and get a new, harder one. MISSIONS button next to PLAY; progress also shows on the Game Over screen.
- **Amharic (አማርኛ)**: language button in the top bar. All text is in `Loc.cs`. It uses an Ethiopic font from the device, or `Assets/Resources/Fonts/Amharic.ttf` if you add one (e.g. Noto Sans Ethiopic, free OFL licence).
- **Daily gift**: free coins once a day, and more for each day in a row (up to 50).
- **Near misses**: "CLOSE! +1" bonus points when a block only just misses you.
- **Juice**: crash explosion, screen shake, glowing trail, moving starfield, "NEW BEST!" celebration, and vibration on phones.
- **Sounds**: generated from code (`Sfx.cs`), with SFX on/off and MUSIC on/off buttons.
- **Music**: an original Ethiopian-style loop generated in code (`Music.cs`): a krar-like plucked string on the Tizita minor scale, kebero-style drums in 6/8, and a soft drone. To use your own songs instead, put audio files you have the rights to in `Assets/Resources/Music/` (`.mp3`, `.ogg` or `.wav`). One file loops; several files play one after another, in name order. Current tracks: "Atlas Ethiopia" by vadim_makes_sound, and "Fikre Lemehonish" by Mahmoud Ahmed (used with permission - keep the written permission somewhere safe).

**Ads included:**
- **Banner** at the bottom of the screen.
- **Rewarded ad**: "Watch ad to continue" after a crash, once per run. This kind of ad usually earns the most, and players don't mind it because it's their choice.
- **Rewarded ad**: "2X Coins" after a run where you collected coins.
- **Interstitial** (full-screen ad) on every 3rd "Play again". This isn't shown every time, because ads after every game make players quit.

---

## Part 1 – Get the game running (about 10 minutes, no ads needed yet)

1. Install **Unity Hub**. Then install **Unity 6 LTS** and tick **Android Build Support** (with OpenJDK and the Android SDK & NDK) when you install it.
2. In Unity Hub, create a new project from the **Universal 2D** (or plain **2D**) template.
3. Copy the `Assets/Scripts` folder from this zip into your project's `Assets` folder.
4. Open any scene (the default `SampleScene` is fine) and press **Play**.
   - The game builds itself from code. You don't need to drag anything into the scene.
   - In the Editor, ads are faked: "Watch ad to continue" gives the reward right away, so you can test.
5. Use the mouse to drag the player. Tweak the numbers at the top of `GameManager.cs` (speed, spawn rate) to learn how they change the game.

## Part 2 – Build for your Android phone

1. Go to **File > Build Profiles** (called **Build Settings** in older versions), select **Android**, and click **Switch Platform**.
2. Go to **Edit > Project Settings > Player**:
   - Set the **Company Name** and **Product Name** (for example, "Sky Dodge").
   - Under **Other Settings**:
     - **Package Name**: for example, `com.yourname.skydodge`. This must be unique and can't be changed after you publish.
     - **Scripting Backend**: **IL2CPP**.
     - **Target Architectures**: tick **ARM64**. Google Play requires it.
   - Under **Resolution and Presentation**: set the orientation to **Portrait**.
3. On your phone, turn on **Developer options** and then **USB debugging**, and plug the phone in.
4. Click **Build And Run**.

## Part 3 – Turn on real ads (LevelPlay)

> Note: The old Unity Ads package ("Advertisement Legacy") no longer supports direct integration since January 2026. LevelPlay is Unity's current ad system, and it can also show ads from Unity Ads, Google AdMob and others to get you better prices.

1. Create an account at **unity.com/products/levelplay**, sign in to the LevelPlay dashboard, and click **Add App**. Choose Android, and enter your package name (the app doesn't need to be on Google Play yet).
2. In the dashboard, copy your **App Key**. Then go to **Ad Units** and create 3 units: **Banner**, **Interstitial** and **Rewarded**. Copy each **Ad Unit ID**.
3. In Unity, go to **Window > Package Manager > Unity Registry**, search for **Ads Mediation**, and click **Install**. If it asks to install the **Mobile Dependency Resolver**, choose **Yes**.
4. `LEVELPLAY_ADS` is added for you automatically (by `Editor/LevelPlayDefineSetup.cs`). The Console shows `[SkyDodge] LevelPlay ads found: turned ON`.
5. Open `AdsManager.cs` and paste your App Key and 3 Ad Unit IDs at the top.
6. Go to **Assets > Mobile Dependency Resolver > Android Resolver > Force Resolve**.
7. Build to your phone. Your app stays in **test mode** until you turn it off in the dashboard. To check that everything works, set `LaunchTestSuite = true` once in `AdsManager.cs`.
   - **Never click your own live ads.** Ad networks ban accounts for this.

## Part 3b – Online TOP SCORES (Google Play Games leaderboard)

Google stores the scores and shows its own leaderboard screen, so you don't need a server. Until this is set up, the **TOP SCORES** button just says "Online scores are coming soon!".

1. In **Play Console**, create your app (it can stay unpublished). Then open **Grow users > Play Games Services > Setup and management > Configuration** and create a Play Games Services project.
2. Add **Credentials** for Android. Use your package name and the SHA-1 fingerprint of the key Google Play signs with (**Test and release > App integrity**). If you also install test builds straight from Unity, add a second credential with your upload keystore's SHA-1.
3. Go to **Leaderboards > Add leaderboard**. Name it "Top Scores", use format Numeric and sort order Higher is better. Save it and copy its **ID** (it looks like `CgkI...EAIQAQ`).
4. Under **Testers**, add your own Google account. Until you publish the Play Games settings, only testers can sign in.
5. In Unity, import the official **Google Play Games plugin for Unity** (`.unitypackage` from the **play-games-plugin-for-unity** GitHub releases page). Then open **Window > Google Play Games > Setup > Android setup**, paste the resources XML that Play Console gives you (**Leaderboards > Get resources**), and click **Setup**.
6. The Console shows `[SkyDodge] Google Play Games leaderboard found: turned ON`, because `PLAY_GAMES` is added automatically.
7. Open `Leaderboard.cs` and paste your leaderboard ID at the top.
8. Run **Force Resolve** again, then build. Each Game Over sends the score. Google keeps every player's highest score and shows their Play Games name.

## Part 4 – Publish on Google Play

1. Pay the one-time fee for a **Google Play Console** developer account. New personal accounts must run a closed test with testers for 14 days before they can publish publicly. Check the current rules in Play Console.
2. In Unity, create a **keystore**: go to **Player Settings > Publishing Settings > Keystore Manager**. Back it up, because without it you can never update your app.
3. Tick **Build App Bundle (Google Play)** and build a `.aab` file.
4. In Play Console, do the following:
   - Declare that the app **contains ads**.
   - Fill in the **Data safety** form. Ad SDKs collect device identifiers (the advertising ID).
   - Add a **privacy policy** URL. This is required for apps with ads.
   - Set your target audience to **not** for children unless you configure family-safe ads.
5. Add an `app-ads.txt` file to your developer website. The LevelPlay dashboard gives you the lines to use. Without it, many advertisers won't buy your ad space.
6. Make sure LevelPlay can send payouts to your country and bank before you go live (Payment settings in the dashboard).

---

## Honest expectations
A simple game like this earns very little unless lots of people play it. Most of the income comes from rewarded ads and from players who come back day after day. Treat this first game as practice for the whole process (build, ads, publishing). Then improve it, or make your next game more fun. A good next step is to add sound, particles, a coin shop with skins, and daily rewards.

## Ideas to practise your Unity skills again
- Replace the white squares with your own sprites (a ship and rocks).
- Add power-ups (a shield, or slow motion) that you buy with coins.
- Replace the IMGUI menu (`OnGUI`) with a proper **Canvas + TextMeshPro** UI.
- Add a pause button, and replace the generated sounds in `Sfx.cs` with real `.wav` files.
