using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// FrogsUI (added Nov 2026): the title screen, pause menu, settings and game-over scores.
//
// Everything here is built in code when the level loads, so the level file itself didn't
// need to change (and the automated play tests keep working the same way).
//
//   Title screen  - how to play (keyboard AND touch/mouse), difficulty, best score, Play
//   Pause menu    - Esc / P / the II button. Tabs: Sound, Graphics, Controls, Game
//   Game over     - your score, your best for this difficulty, and "New best!"
//
// Menus so good they'll make you hop-timistic.
public partial class FrogsUI : MonoBehaviour
{
    public static FrogsUI Instance { get; private set; }

    // Set by "Restart" so the next level load skips the title and starts straight away.
    private static bool startOnNextLoad;

    // ---- look ----
    private static readonly Color Ink = new Color(0.07f, 0.10f, 0.07f, 0.94f);
    private static readonly Color Card = new Color(0.11f, 0.16f, 0.10f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.65f, 0.42f, 0.22f, 1f);    // Dec 2026: carved wood (StoryArt.cs)
    private static readonly Color Recess = new Color(0.10f, 0.045f, 0.015f, 0.42f);    // a shallow tray cut into the wood
    private static readonly Color Accent = new Color(0.62f, 0.86f, 0.32f, 1f);   // lily-pad green
    private static readonly Color AccentDark = new Color(0.42f, 0.62f, 0.20f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
    private static readonly Color Soft = new Color(0.98f, 0.93f, 0.80f, 1f);
    private static readonly Color Muted = new Color(0.86f, 0.75f, 0.56f, 1f);

    private Font font;
    private RectTransform root;

    private GameObject titlePanel;
    private GameObject menuPanel;
    private GameObject hud;
    private GameObject gameOverPanel;
    private Text fpsText;
    private Text levelText;
    private Text statusText;
    private Text toastText;
    private Button zapButton;
    private Button dodgeButton, tongueButton, jumpButton;
    private Text dodgeLabel;
    private Text zapLabel;
    private float toastUntil;
    private Text titleBestText;
    private Text titleDifficultyText;
    private Text menuTitle;
    private Text gameOverText;
    private Button resumeButton;
    private Button restartButton;
    private Text quitButtonLabel;

    private readonly Dictionary<string, GameObject> tabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, Image> tabButtons = new Dictionary<string, Image>();
    private readonly List<Action> refreshers = new List<Action>();
    private string currentTab = "Shop";

    private bool paused;
    private string capturingAction; // key remapping: which action is waiting for a key
    private static KeyCode[] allKeys;

    // ---------------------------------------------------------------- setup

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureForScene(scene);
    }

    // One set of menus per level, living in that level (so they reset when it reloads).
    private static void EnsureForScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        bool hasGame = false;
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            if (rootObject.GetComponentInChildren<GameState>(true) != null) { hasGame = true; break; }
        }
        if (!hasGame) return; // not a game level
        if (Instance != null && Instance.gameObject.scene == scene) return;
        var go = new GameObject("Frogs UI");
        SceneManager.MoveGameObjectToScene(go, scene);
        // The round's helpers live alongside the menus, so they all reset together.
        go.AddComponent<Stylizer>();      // the cartoon look + new models (first, so the rest sees them)
        go.AddComponent<PlayArea>();      // the pond grows each level
        go.AddComponent<Biome>();         // lake, autumn and winter worlds (levels 4-6)
        go.AddComponent<Weather>();       // the odd rainstorm
        go.AddComponent<BossOwl>();       // the Great Owl finale
        go.AddComponent<FrogTongue>();    // tongue flick
        go.AddComponent<ClockPilot>();    // clock mode's autopilot
        go.AddComponent<GameDirector>();
        go.AddComponent<LevelManager>();
        go.AddComponent<HazardSpawner>();
        go.AddComponent<PowerUpSpawner>();
        go.AddComponent<Party>();         // playing together
        go.AddComponent<Scrapbook>();     // little things hidden in every place
        go.AddComponent<FrogsUI>();
    }

    void Awake()
    {
        Instance = this;
        // A fresh level never starts as a clock by accident (Start() turns it on if asked).
        ClockMode.Active = false;
        AudioListener.volume = 1f;
        GameSettings.Changed += RefreshAll;
        ResponsiveCanvas.OrientationChanged += RefreshAll;
        Shop.Changed += RefreshAll;
        GameState.RoundStarted += OnRoundStarted;
        GameState.RoundEnded += OnRoundEnded;
        FrogEffects.Announce += Toast;
        LevelManager.LevelChanged += OnLevelChanged;
        LevelManager.Finished += OnSurvivedTheNight;
        Controllers.Changed += OnControllerChanged;
    }

    void OnDestroy()
    {
        GameSettings.Changed -= RefreshAll;
        ResponsiveCanvas.OrientationChanged -= RefreshAll;
        Shop.Changed -= RefreshAll;
        GameState.RoundStarted -= OnRoundStarted;
        GameState.RoundEnded -= OnRoundEnded;
        FrogEffects.Announce -= Toast;
        LevelManager.LevelChanged -= OnLevelChanged;
        LevelManager.Finished -= OnSurvivedTheNight;
        Controllers.Changed -= OnControllerChanged;
        if (Instance == this) Instance = null;
        // Never leave the game frozen if the level unloads while paused.
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        font = FindGameFont();
        // The level's own score / "Game Over!" text covers the whole screen; make it
        // click-through so it never blocks taps meant for steering or for these menus.
        foreach (Graphic g in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            g.raycastTarget = false;
        }
        EnsureEventSystem();
        BuildCanvas();
        BuildHud();
        MiniMap.Create(root, font);
        BuildTitle();
        BuildMenu();
        BuildGameOver();
        BuildCredits();
        BuildClock();
        BuildParty();       // playing together (FrogsUIParty.cs)
        BuildScrapbook();   // the critter scrapbook (FrogsUIScrapbook.cs)
        BuildPhoto();       // photo mode and the photo pages (FrogsUIPhoto.cs)
        BuildFocus();       // remote / controller highlight (FrogsUIFocus.cs), on top of the rest
        RefreshAll();

        if (ResumeParty()) { }
        else if (startOnNextLoad)
        {
            startOnNextLoad = false;
            ShowTitle(false);
            if (GameState.Current != null) GameState.Current.RequestStart();
        }
        else if (Endless.OnNextLoad)
        {
            Endless.OnNextLoad = false;
            ShowTitle(false);
            StartEndless();
        }
        else
        {
            ShowTitle(true);
            SayWhyTheyreBack(); // (from a friend's pond: FrogsUIOnline.cs)
            // "Open as clock": a spare screen goes straight into clock mode.
            if (GameSettings.ClockAtStart && !ClockMode.ExitedThisSession) StartCoroutine(EnterClockSoon());
            // The app tests (no keyboard or remote) can ask for a round to start by itself.
            else if (System.Environment.GetEnvironmentVariable("FROGS_AUTOSTART") == "1") StartCoroutine(AutoStartSoon());
        }
    }

    private System.Collections.IEnumerator AutoStartSoon()
    {
        yield return new WaitForSecondsRealtime(4f);
        if (GameState.Current != null && !GameState.Current.HasStarted) GameState.Current.RequestStart();
    }

    private Font FindGameFont()
    {
        // Reuse the game's own rounded font (Varela Round) from the score text.
        foreach (Text t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.font != null) return t.font;
        }
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private static void EnsureEventSystem()
    {
        EventSystem existing = FindFirstObjectByType<EventSystem>();
        GameObject es = existing != null ? existing.gameObject : new GameObject("EventSystem");
        if (existing == null) es.AddComponent<EventSystem>();
        // FIX (Nov 2026, found in the live play test): use our click handler, which never
        // ignores clicks/taps (see FrogsInputModule.cs), instead of Unity's standard one.
        foreach (BaseInputModule other in es.GetComponents<BaseInputModule>())
        {
            if (!(other is FrogsInputModule)) other.enabled = false;
        }
        if (es.GetComponent<FrogsInputModule>() == null) es.AddComponent<FrogsInputModule>();
    }

    private void BuildCanvas()
    {
        var canvasGo = new GameObject("Frogs UI Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasGo.AddComponent<ResponsiveCanvas>(); // landscape or portrait scaling
        if (Camera.main != null && Camera.main.GetComponent<ScreenFitCamera>() == null)
            Camera.main.gameObject.AddComponent<ScreenFitCamera>(); // same view on any screen shape
        if (Camera.main != null && Camera.main.GetComponent<TitleScene>() == null)
            Camera.main.gameObject.AddComponent<TitleScene>(); // Dec 2026: the frog looks at you on the start screen
        // Nov 2026: keep menus and buttons clear of phone notches and rounded corners.
        var safe = new GameObject("Safe Area", typeof(RectTransform));
        safe.transform.SetParent(canvasGo.transform, false);
        root = safe.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        safe.AddComponent<SafeAreaFitter>();
    }

    // ---------------------------------------------------------------- per frame

    void Update()
    {
        // Key remapping: wait for the next key press.
        if (capturingAction != null)
        {
            CaptureKey();
            return;
        }
        // Controller button changing (FrogsUIController.cs): wait for the next button.
        if (padCapturingAction != null)
        {
            UpdatePadCapture();
            return;
        }
        // Typing a save code: letters like P mustn't pause or close the menu.
        if (TypingInField()) return;

        // Taking a photo, or looking through them (FrogsUIPhoto.cs).
        if (UpdatePhoto()) return;

        // Playing together: the line-up has its own controls (FrogsUIParty.cs).
        if (UpdateParty() && lineUp.activeSelf) return;
        UpdateOnline(); // (FrogsUIOnline.cs)

        // Shoulder buttons / triggers flip between menu tabs (before the highlight moves).
        UpdateTabSwitching();

        // Remote / controller highlight. A Back press that closed a menu isn't also a pause.
        bool backUsed = UpdateFocus();

        if (ClockShowing)
        {
            UpdateClock();
            return;
        }

        // Dec 2026: switch camera view during a round.
        if (!menuPanel.activeSelf && GameState.Current != null && GameState.Current.IsPlaying && !ClockMode.Active && !Party.Active
            && KeyBindings.CameraViewPressed())
        {
            FollowCamera.NextView();
            Toast("Camera: " + FollowCamera.ViewName(GameSettings.CameraView));
        }

        // Dec 2026: C for camera.
        if (!menuPanel.activeSelf && !PageShowing && !CreditsShowing && KeyBindings.PhotoPressed() && PhotoMode.Possible) { OpenPhotoMode(); return; }

        UpdateChapters(); // Dec 2026: the meter and the turning page (FrogsUIChapters.cs)
        if (!backUsed && KeyBindings.PausePressed() && !CreditsShowing && !PageShowing)
        {
            if (menuPanel.activeSelf) CloseMenu();
            else if (GameState.Current != null && GameState.Current.IsPlaying) OpenMenu(true);
        }

        ArrangeTitle();
        UpdateHudText();
        UpdateTutorial(); // Dec 2026: first-time tutorial + tips (FrogsUITutorial.cs)
        UpdateCredits();

        if (fpsText != null)
        {
            bool show = GameSettings.ShowFps;
            if (fpsText.gameObject.activeSelf != show) fpsText.gameObject.SetActive(show);
            if (show)
            {
                fpsText.text = Mathf.RoundToInt(GraphicsManager.Fps) + " FPS  ·  " + GraphicsManager.ActiveTier
                               + (GameSettings.Graphics == GraphicsTier.Auto ? " (auto)" : "");
            }
        }

        // Pause automatically if the browser tab/app loses focus mid-round.
        // (Handled in OnApplicationPause/Focus below.)
    }

    void OnApplicationFocus(bool hasFocus)
    {
#if UNITY_EDITOR
        return; // (the automated tests run without window focus)
#else
        if (!hasFocus && !ClockMode.Active && GameState.Current != null && GameState.Current.IsPlaying && !paused && !PageShowing && menuPanel != null)
        {
            OpenMenu(true);
        }
#endif
    }

    // ---------------------------------------------------------------- game events

    private void OnRoundStarted()
    {
        CountRoundForTips();
        ShowTitle(false);
        hud.SetActive(!ClockMode.Active);
        gameOverPanel.SetActive(false);
    }

    private void OnRoundEnded(int score, bool newBest)
    {
        if (menuPanel.activeSelf) CloseMenu();
        hud.SetActive(false);
        if (Party.Active) { ShowPartyOver(score); return; }
        Difficulty d = GameSettings.Difficulty;
        if (Endless.Running)
        {
            Endless.End(score);
            gameOverText.text = "You turned " + Endless.Pages + (Endless.Pages == 1 ? " page" : " pages") + " and ate " + score + (score == 1 ? " fly" : " flies")
                                + "\nBest on " + d + ": " + Endless.Best + (Endless.Best == 1 ? " page" : " pages")
                                + (Endless.NewBest && Endless.Pages > 0 ? "\n<color=#FFD152>New best!</color>" : "");
            gameOverPanel.SetActive(true);
            return;
        }
        string reached = LevelManager.Instance != null && LevelManager.Instance.Level > 1
            ? "Made it to Level " + LevelManager.Instance.Level + ": " + LevelManager.Instance.LevelName + "\n" : "";
        gameOverText.text = reached + "You ate " + score + (score == 1 ? " fly" : " flies")
                            + "\nBest on " + d + ": " + GameSettings.GetBestScore(d)
                            + (newBest && score > 0 ? "\n<color=#FFD152>New best!</color>" : "");
        gameOverPanel.SetActive(true);
    }

    // ---------------------------------------------------------------- title

    private void BuildTitle()
    {
        titlePanel = Panel("Title Screen", root, new Color(0f, 0f, 0f, 0.10f)); // (Dec 2026: hardly dimmed - the frog is worth seeing)
        Stretch(titlePanel);
        Backdrop(titlePanel); // the dimming covers the TV-safe margin too

        // Dec 2026: the board sits to one side, with the logo and the frog in the space beside it
        // (or above it on a phone held upright). See ArrangeTitle.
        titleArea = Panel("Card Area", titlePanel.transform, new Color(0f, 0f, 0f, 0f)).GetComponent<RectTransform>();
        titleArea.GetComponent<Image>().raycastTarget = false;
        Stretch(titleArea.gameObject);
        GameObject logo = Panel("Logo", titlePanel.transform, new Color(0f, 0f, 0f, 0f));
        titleLogo = logo.GetComponent<RectTransform>();
        Image logoImage = logo.GetComponent<Image>();
        logoImage.raycastTarget = false;
        StoryArt.Picture(logoImage, "Logo");
        logoImage.preserveAspect = true;
        // The name in plain words too: for the play tests, and in case the picture is ever missing.
        Text title = Label(logo.transform, "FROGS-N-LOGS", 48, StoryArt.Get("Logo") != null ? Color.clear : Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Destroy(title.GetComponent<LayoutElement>());
        Stretch(title.gameObject);

        RectTransform card = CardColumn("Title Card", titleArea, 770f, 40f, 14f);
        titleCard = card;
        Label(card, "Eat the flies. Don't get eaten by the bird.", 24, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);

        // How to play: both control styles, side by side.
        RectTransform how = Row("How to play", card, 16f);
        if (KeyBindings.IsTV)
        {
            // Nov 2026: Apple TV.
            ControlsBox(how, "SIRI REMOTE",
                "Hop:  swipe and hold\nTongue:  click     Dodge:  Play/Pause\nPause:  Menu or Back");
            // Follows the controller that's connected (Controllers.cs).
            Text[] pad = ControlsBox(how, "GAME CONTROLLER", Controllers.HowToPlay(ControllerKind.Generic));
            refreshers.Add(() =>
            {
                ControllerKind k = Controllers.Kind;
                pad[0].text = k == ControllerKind.None ? "GAME CONTROLLER" : Controllers.CurrentName.ToUpperInvariant();
                pad[1].text = Controllers.HowToPlay(k == ControllerKind.None ? ControllerKind.Generic : k);
            });
        }
        else
        {
            ControlsBox(how, "KEYBOARD",
                "Move:  W A S D  or  arrow keys     Jump:  Space\nTongue:  E     Dodge hop:  Shift     Camera:  V\nStart:  Space     Pause:  Esc or P");
            // With a controller connected, its buttons take the second box.
            const string touchHeading = "TOUCH & MOUSE";
            const string touchBody = "Move:  hold where you want to hop\nTONGUE, JUMP and DODGE buttons\nStart:  tap Play     Pause:  II";
            Text[] second = ControlsBox(how, touchHeading, touchBody);
            refreshers.Add(() =>
            {
                ControllerKind k = Controllers.Kind;
                bool pad = k != ControllerKind.None;
                second[0].text = pad ? Controllers.CurrentName.ToUpperInvariant() : touchHeading;
                second[1].text = pad ? Controllers.HowToPlay(k) : touchBody;
            });
        }
        // Phones held upright: stack the two boxes so everything can be bigger.
        refreshers.Add(() => SetRowVertical(how, ScreenLayout.IsPortrait));
        portraitRows.Add(how);

        // Difficulty
        Label(card, "DIFFICULTY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
        RectTransform diffRow = Row("Difficulty", card, 10f);
        foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
        {
            Difficulty captured = d;
            Button b = MakeButton(diffRow, d.ToString(), 24, () => GameSettings.Difficulty = captured, 150f, 54f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.Difficulty == captured));
        }
        // Level select: start at any level you've reached, with your best stars for each.
        Label(card, "START AT LEVEL", 18, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
        BuildChapterTabs(card); // Dec 2026 (FrogsUIChapters.cs)
        var levelsGo = new GameObject("Level Select", typeof(RectTransform));
        levelsGo.transform.SetParent(card, false);
        var grid = levelsGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(TitleCell, 66f);
        grid.spacing = new Vector2(6f, 6f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;
        grid.childAlignment = TextAnchor.MiddleCenter;
        var gridLayout = levelsGo.AddComponent<LayoutElement>();
        gridLayout.preferredWidth = 6 * TitleCell + 5 * 6f;
        refreshers.Add(() =>
        {
            // Chapter 1 has six levels, Chapter 2 has eight.
            bool second = ChapterShown == 2;
            int count = second ? WorldStyles.Count - WorldStyles.ChapterOneLevels : WorldStyles.ChapterOneLevels;
            int cols = ScreenLayout.IsPortrait ? (second ? 4 : 3) : count;
            float cell = second && !ScreenLayout.IsPortrait ? (6 * TitleCell + 5 * 6f - 7 * 6f) / 8f : TitleCell;
            grid.cellSize = new Vector2(cell, 66f);
            grid.constraintCount = cols;
            int rows = Mathf.CeilToInt(count / (float)cols);
            gridLayout.preferredWidth = cols * cell + (cols - 1) * 6f;
            gridLayout.preferredHeight = rows * 66f + (rows - 1) * 6f;
        });
        string[] shortNames = { "Pond", "Swamp", "Night", "Lake", "Autumn", "Winter" };
        for (int i = 1; i <= LevelProgress.LevelCount; i++)
        {
            int level = i;
            Button b = MakeButton(levelsGo.transform, "", 16, () =>
            {
                if (LevelProgress.IsUnlocked(level)) LevelProgress.StartLevel = level;
            }, 0f, 0f);
            Text t = b.GetComponentInChildren<Text>();
            t.rectTransform.offsetMin = new Vector2(0f, 18f);
            Image img = b.GetComponent<Image>();
            Image[] stars = StarRow(b.transform);
            refreshers.Add(() =>
            {
                bool here = InChapter(level, ChapterShown);
                if (b.gameObject.activeSelf != here) b.gameObject.SetActive(here);
                bool open = LevelProgress.IsUnlocked(level);
                b.interactable = open;
                WorldStyle place = WorldStyles.For(level);
                string called = place != null ? place.shortName : shortNames[level - 1];
                t.fontSize = place == null ? 16 : open ? 13 : 20;
                t.text = open ? level + (place != null ? " " : "  ") + called : level + (place != null ? "" : "  (locked)");
                t.color = open ? Soft : Muted;
                SetSelected(img, LevelProgress.StartLevel == level);
                int got = LevelProgress.Stars(level);
                for (int s = 0; s < 3; s++) stars[s].color = s < got ? Gold : new Color(1f, 1f, 1f, open ? 0.18f : 0.06f);
            });
        }

        Text daily = Label(card, "", 19, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
        refreshers.Add(() => daily.text = "<color=#B6DB5E><b>TODAY'S CHALLENGE</b></color>  " + DailyChallenge.Goal
            + (DailyChallenge.Done ? "   <color=#FFD152>Done!</color>" : "   <color=#DCC08E>(+" + DailyChallenge.Reward + " flies)</color>"));
        titleDifficultyText = Label(card, "", 20, Muted, FontStyle.Italic, TextAnchor.MiddleCenter);
        titleBestText = Label(card, "", 22, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        refreshers.Add(() =>
        {
            Difficulty d = GameSettings.Difficulty;
            titleDifficultyText.text = DifficultyRules.Describe(d);
            int best = GameSettings.GetBestScore(d);
            titleBestText.text = best > 0 ? "Best on " + d + ": " + best + (best == 1 ? " fly" : " flies") : "No best score yet. Go get 'em!";
        });

        RectTransform buttons = Row("Title Buttons", card, 14f);
        Button play = MakeButton(buttons, "PLAY", 34, () =>
        {
            if (GameState.Current != null) GameState.Current.RequestStart();
        }, 230f, 76f);
        play.GetComponent<Image>().color = Accent;
        play.GetComponentInChildren<Text>().color = Ink;
        playButton = play.gameObject;
        MakeButton(buttons, "Settings", 24, () => OpenMenu(false), 160f, 76f);
        MakeButton(buttons, "Credits", 24, () => ShowCredits(false), 140f, 76f);
        // Nov 2026: the frog plays by itself under a big clock (FrogsUIClock.cs).
        MakeButton(buttons, "Clock", 24, EnterClock, 130f, 76f);

        // Dec 2026: more ways to play.
        RectTransform more = Row("More Ways", card, 10f);
        Button together = MakeButton(more, "Play together", 21, OpenParty, 192f, 56f);
        together.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.30f, 1f);
        together.GetComponentInChildren<Text>().color = Ink;
        MakeButton(more, "Fair games", 20, OpenFair, 156f, 56f);
        MakeButton(more, "Endless Hop", 20, StartEndless, 168f, 56f);
        MakeButton(more, "Scrapbook", 20, () => OpenScrapbook(), 156f, 56f);
    }

    public void StartEndless()
    {
        if (GameState.Current == null || GameState.Current.HasStarted) return;
        Endless.Begin();
        GameState.Current.RequestStart();
    }

    private const float TitleCell = 109f; // one level button
    private RectTransform titleArea, titleCard, titleLogo;

    // Dec 2026: where the board and the logo go on this screen, and which part is left for the
    // frog (TitleScene.cs points the camera so he fits there).
    private void ArrangeTitle()
    {
        if (titlePanel == null || !titlePanel.activeSelf || titleCard == null) return;
        Vector2 screen = root.rect.size;
        if (screen.x < 1f || screen.y < 1f) return;
        const float shape = 562f / 900f; // the logo's height for its width
        bool portrait = ScreenLayout.IsPortrait;
        float fit = titleCard.localScale.x, cardWidth = titleCard.rect.width * fit, cardHeight = titleCard.rect.height * fit;
        if (portrait)
        {
            bool tall = screen.y > screen.x * 1.6f;                  // a phone rather than an iPad
            float width = tall ? 400f : 280f, room = tall ? 170f : 0f; // room for the frog to peek over the board
            titleArea.offsetMax = new Vector2(0f, -(width * shape + 14f + room));
            titleCard.anchorMin = titleCard.anchorMax = titleCard.pivot = new Vector2(0.5f, 0f);
            titleCard.anchoredPosition = new Vector2(0f, 14f);
            titleLogo.anchorMin = titleLogo.anchorMax = titleLogo.pivot = new Vector2(0.5f, 1f);
            titleLogo.sizeDelta = new Vector2(width, width * shape);
            titleLogo.anchoredPosition = new Vector2(0f, -10f);
            float bottom = Mathf.Clamp01((14f + cardHeight) / screen.y), top = Mathf.Clamp01(1f - (width * shape + 12f) / screen.y);
            TitleScene.Space = top - bottom > 0.06f ? new Rect(0.08f, bottom, 0.84f, top - bottom) : new Rect(0f, 0.3f, 1f, 0.4f);
        }
        else
        {
            titleArea.offsetMax = Vector2.zero;
            titleCard.anchorMin = titleCard.anchorMax = titleCard.pivot = new Vector2(1f, 0.5f);
            titleCard.anchoredPosition = new Vector2(-20f, 0f);
            float free = Mathf.Max(screen.x - cardWidth - 20f, 120f);
            float width = Mathf.Clamp(free - 36f, 150f, 520f);
            titleLogo.anchorMin = titleLogo.anchorMax = titleLogo.pivot = new Vector2(0f, 1f);
            titleLogo.sizeDelta = new Vector2(width, width * shape);
            titleLogo.anchoredPosition = new Vector2((free - width) * 0.5f + 2f, -16f);
            TitleScene.Space = new Rect(0f, 0.04f, free / screen.x, Mathf.Clamp01(1f - (width * shape + 22f) / screen.y) - 0.04f);
        }
    }

    private readonly List<RectTransform> portraitRows = new List<RectTransform>();

    // Switch a row of boxes between side by side (landscape) and stacked (portrait).
    private static void SetRowVertical(RectTransform row, bool vertical)
    {
        bool isVertical = row.GetComponent<VerticalLayoutGroup>() != null;
        if (isVertical == vertical) return;
        HorizontalOrVerticalLayoutGroup old = row.GetComponent<HorizontalOrVerticalLayoutGroup>();
        float spacing = old != null ? old.spacing : 12f;
        if (old != null) DestroyImmediate(old);
        HorizontalOrVerticalLayoutGroup g = vertical
            ? (HorizontalOrVerticalLayoutGroup)row.gameObject.AddComponent<VerticalLayoutGroup>()
            : row.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = spacing;
        g.childAlignment = TextAnchor.MiddleCenter;
        g.childControlWidth = true;
        g.childControlHeight = true;
        g.childForceExpandWidth = false;
        g.childForceExpandHeight = false;
        LayoutRebuilder.MarkLayoutForRebuild(row);
    }

    // Three little stars along the bottom of a button (level select).
    private Image[] StarRow(Transform button)
    {
        var row = new GameObject("Stars", typeof(RectTransform));
        row.transform.SetParent(button, false);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 5f);
        rt.sizeDelta = new Vector2(0f, 18f);
        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 3f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = false;
        h.childControlHeight = false;
        h.childForceExpandWidth = false;
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var s = new GameObject("Star", typeof(RectTransform));
            s.transform.SetParent(row.transform, false);
            s.GetComponent<RectTransform>().sizeDelta = new Vector2(17f, 17f);
            stars[i] = s.AddComponent<Image>();
            stars[i].sprite = StarSprite();
            stars[i].raycastTarget = false;
        }
        return stars;
    }

    private static Sprite starSprite;

    private static Sprite StarSprite()
    {
        if (starSprite != null) return starSprite;
        const int n = 48;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                // A five-pointed star: radius wobbles between inner and outer by angle.
                float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                float ang = Mathf.Atan2(fx, fy);
                float r = Mathf.Sqrt(fx * fx + fy * fy);
                float k = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 2f / 5f), 1f) - 0.5f) * 2f; // 0 at points, 1 between
                float edge = Mathf.Lerp(0.95f, 0.42f, k);
                float a = Mathf.Clamp01((edge - r) * 14f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        starSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return starSprite;
    }

    private Text[] ControlsBox(RectTransform parent, string heading, string body)
    {
        RectTransform box = CardColumn(heading, parent, 340f, 14f, 6f, Recess);
        return new[]
        {
            Label(box, heading, 18, Accent, FontStyle.Bold, TextAnchor.MiddleLeft),
            Label(box, body, 19, Soft, FontStyle.Normal, TextAnchor.UpperLeft),
        };
    }

    private void ShowTitle(bool show)
    {
        titlePanel.SetActive(show);
        // The 2017 "0 Flies" counter peeked out from behind the title card on some screens.
        foreach (ScoreCounter counter in FindObjectsByType<ScoreCounter>(FindObjectsSortMode.None))
        {
            Graphic g = counter.GetComponent<Graphic>();
            if (g != null) g.enabled = !show;
            // Dec 2026: the hanging wooden sign shows the count now (BuildFlySign).
            if (g != null && flySignText != null) g.color = new Color(g.color.r, g.color.g, g.color.b, 0f);
            if (KeyBindings.IsTV) PlaceScoreForTV(counter, g);
        }
        hud.SetActive(!show && GameState.Current != null && GameState.Current.IsPlaying);
        GameState.MenuOpen = show && menuPanel.activeSelf;
    }

    // Apple TV: the "0 Flies" counter sat half behind the mini map and outside the TV-safe
    // margin, so on TV it moves to the bottom-right corner (free there: no touch buttons).
    private static void PlaceScoreForTV(ScoreCounter counter, Graphic g)
    {
        var rt = counter.transform as RectTransform;
        if (rt == null) return;
        Canvas canvas = counter.GetComponentInParent<Canvas>();
        Vector2 size = canvas != null ? ((RectTransform)canvas.rootCanvas.transform).rect.size : new Vector2(1920f, 1080f);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-(size.x * 80f / 1920f + 16f), size.y * 60f / 1080f + 8f);
        var text = g as Text;
        if (text != null) text.alignment = TextAnchor.LowerRight;
    }

    // ---------------------------------------------------------------- HUD

    private void BuildHud()
    {
        hud = new GameObject("HUD", typeof(RectTransform));
        hud.transform.SetParent(root, false);
        Stretch(hud);

        Button pause = MakeButton(hud.GetComponent<RectTransform>(), "II", 30, () => OpenMenu(true), 72f, 72f);
        var rt = pause.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -20f);
        pause.GetComponent<Image>().color = new Color(0.65f, 0.42f, 0.22f, 0.95f);

        zapButton = MakeButton(hud.GetComponent<RectTransform>(), "ZAP", 24, () =>
        {
            if (GameDirector.Instance != null) GameDirector.Instance.FireLaser();
        }, 110f, 110f);
        var zrt = zapButton.GetComponent<RectTransform>();
        zrt.anchorMin = zrt.anchorMax = new Vector2(1f, 0f);
        zrt.pivot = new Vector2(1f, 0f);
        zrt.anchoredPosition = new Vector2(-24f, 150f);
        zapButton.GetComponent<Image>().color = new Color(0.85f, 0.22f, 0.22f, 0.92f);
        zapLabel = zapButton.GetComponentInChildren<Text>();

        // Nov 2026: dodge hop and tongue flick buttons (keyboard: Shift and E).
        dodgeButton = MakeButton(hud.GetComponent<RectTransform>(), "DODGE", 22, () =>
        {
            if (Party.Active) Party.TouchPress(KeyBindings.DodgeHop);
            else if (PlayerMovement.Instance != null) PlayerMovement.Instance.Dodge();
        }, 110f, 110f);
        var drt = dodgeButton.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = new Vector2(1f, 0f);
        drt.pivot = new Vector2(1f, 0f);
        drt.anchoredPosition = new Vector2(-24f, 24f);
        dodgeButton.GetComponent<Image>().color = new Color(0.36f, 0.62f, 0.88f, 0.92f);
        dodgeLabel = dodgeButton.GetComponentInChildren<Text>();

        tongueButton = MakeButton(hud.GetComponent<RectTransform>(), "TONGUE", 20, () =>
        {
            if (Party.Active) Party.TouchPress(KeyBindings.Tongue);
            else if (FrogTongue.Instance != null) FrogTongue.Instance.Flick();
        }, 110f, 110f);
        var trt = tongueButton.GetComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = new Vector2(1f, 0f);
        trt.pivot = new Vector2(1f, 0f);
        trt.anchoredPosition = new Vector2(-150f, 24f);
        tongueButton.GetComponent<Image>().color = new Color(0.93f, 0.48f, 0.55f, 0.92f);

        // Nov 2026: jump (keyboard: Space or J). No recharge, so no countdown on the button.
        jumpButton = MakeButton(hud.GetComponent<RectTransform>(), "JUMP", 22, () =>
        {
            if (Party.Active) Party.TouchPress(KeyBindings.Jump);
            else if (PlayerMovement.Instance != null) PlayerMovement.Instance.Jump();
        }, 110f, 110f);
        jumpButton.gameObject.name = "Jump Button";
        var jrt = jumpButton.GetComponent<RectTransform>();
        jrt.anchorMin = jrt.anchorMax = new Vector2(1f, 0f);
        jrt.pivot = new Vector2(1f, 0f);
        jrt.anchoredPosition = new Vector2(-150f, 150f);
        jumpButton.GetComponent<Image>().color = new Color(0.50f, 0.76f, 0.32f, 0.92f);

        fpsText = Label(hud.GetComponent<RectTransform>(), "", 20, Soft, FontStyle.Bold, TextAnchor.LowerLeft);
        var frt = fpsText.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0f, 0f);
        frt.pivot = new Vector2(0f, 0f);
        frt.anchoredPosition = new Vector2(20f, 16f);
        frt.sizeDelta = new Vector2(420f, 30f);
        Destroy(fpsText.GetComponent<LayoutElement>());
        fpsText.gameObject.AddComponent<Shadow>();

        // Level + fly goal (top centre) and power-up status underneath.
        // Apple TV has no touch screen: the remote and controllers have real buttons instead.
        if (KeyBindings.IsTV)
        {
            pause.gameObject.SetActive(false);
            dodgeButton.gameObject.SetActive(false);
            tongueButton.gameObject.SetActive(false);
            jumpButton.gameObject.SetActive(false);
            zapButton.gameObject.SetActive(false);
        }

        BuildFlySign();
        levelText = HudText("Level", 26, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(900f, 34f), Soft);
        statusText = HudText("Status", 22, new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(900f, 30f), Gold);
        hud.SetActive(false);

        // Big announcements ("Level 2: The Swamp", "Golden fly! +5") - outside the HUD so
        // they can show over the game-over screen too.
        toastText = HudText("Toast", 44, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1100f, 60f), Gold);
        toastText.transform.SetParent(root, false);
        toastText.gameObject.SetActive(false);
    }

    // Dec 2026: on a phone held upright the level goes on two lines, between the pause button
    // and the fly sign; the status goes under it, left of the map.
    private int hudPortrait = -1;

    // Announcements go above the middle of the screen, but never under the tutorial board.
    private float ToastHeight()
    {
        if (tutorialBanner == null || !tutorialBanner.activeSelf) return 150f;
        var board = tutorialBanner.GetComponent<RectTransform>();
        float under = root.rect.height * 0.5f + board.anchoredPosition.y - board.sizeDelta.y - 40f;
        return Mathf.Min(150f, under);
    }

    private void ArrangeHud()
    {
        int portrait = ScreenLayout.IsPortrait ? 1 : 0;
        if (portrait == hudPortrait) return;
        hudPortrait = portrait;
        PlaceHudLine(levelText.rectTransform, portrait == 1, -46f, 68f, -22f, 34f);
        PlaceHudLine(statusText.rectTransform, portrait == 1, -112f, 56f, -58f, 30f);
    }

    private static void PlaceHudLine(RectTransform rt, bool portrait, float tallY, float tallHeight, float wideY, float wideHeight)
    {
        const float left = 100f, right = 212f;
        rt.anchoredPosition = portrait ? new Vector2((left - right) * 0.5f, tallY) : new Vector2(0f, wideY);
        rt.sizeDelta = portrait ? new Vector2(-(left + right), tallHeight) : new Vector2(-200f, wideHeight);
    }

    // Dec 2026: how many flies you've eaten, on a wooden sign hanging by the map.
    private Text flySignText;

    private void BuildFlySign()
    {
        if (StoryArt.Get("WoodSign") == null || StoryArt.Get("FlyIcon") == null) return; // keep the plain counter
        GameObject sign = Panel("Fly Sign", hud.transform, Color.white);
        Image board = sign.GetComponent<Image>();
        StoryArt.Picture(board, "WoodSign");
        board.raycastTarget = false;
        var rt = sign.GetComponent<RectTransform>();
        bool tv = KeyBindings.IsTV;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, tv ? 0f : 1f);
        rt.anchoredPosition = tv ? new Vector2(-16f, 8f) : new Vector2(-11f, 0f);
        rt.sizeDelta = new Vector2(190f, 76f);

        GameObject icon = Panel("Fly", sign.transform, Color.white);
        Image fly = icon.GetComponent<Image>();
        StoryArt.Picture(fly, "FlyIcon");
        fly.raycastTarget = false;
        var irt = icon.GetComponent<RectTransform>();
        irt.anchorMin = irt.anchorMax = new Vector2(0.24f, 0.42f);
        irt.sizeDelta = new Vector2(46f, 46f);

        flySignText = Label(sign.transform, "0", 36, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        flySignText.name = "Fly Count";
        Destroy(flySignText.GetComponent<LayoutElement>());
        var trt = flySignText.rectTransform;
        trt.anchorMin = new Vector2(0.38f, 0.12f);
        trt.anchorMax = new Vector2(0.96f, 0.72f);
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        flySignText.gameObject.AddComponent<Outline>().effectColor = new Color(0.12f, 0.05f, 0.02f, 0.9f);
    }

    private Text HudText(string name, int size, Vector2 anchor, Vector2 position, Vector2 box, Color color)
    {
        Text t = Label(hud.GetComponent<RectTransform>(), "", size, color, FontStyle.Bold, TextAnchor.MiddleCenter);
        t.name = name;
        Destroy(t.GetComponent<LayoutElement>());
        var rt = t.rectTransform;
        // Nov 2026: stretch across the screen (clear of the pause button) and shrink long lines
        // to fit, so nothing runs off the edge of a narrow phone held upright.
        rt.anchorMin = new Vector2(0f, anchor.y);
        rt.anchorMax = new Vector2(1f, anchor.y);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(-200f, box.y);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = Mathf.Max(12, size / 2);
        t.resizeTextMaxSize = size;
        var outline = t.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        return t;
    }

    public void Toast(string message)
    {
        if (toastText == null || ClockMode.Active || Party.Staging) return; // (not over everyone's faces)
        if (PhotoMode.Active) return;
        toastText.text = message;
        toastText.rectTransform.anchoredPosition = new Vector2(0f, ToastHeight());
        // Long ones go on two lines, and stay out from under the map.
        float side = ScreenLayout.IsPortrait || !GameSettings.MiniMap || !hud.activeSelf ? 200f : 2f * ((GameSettings.MiniMapLarge ? 310f : 190f) + 30f);
        toastText.rectTransform.sizeDelta = new Vector2(-side, 104f);
        toastText.color = Gold;
        toastText.gameObject.SetActive(true);
        toastUntil = Time.unscaledTime + 2.2f;
    }

    private void OnLevelChanged(int level, string name)
    {
        Toast("Level " + level + ": " + name);
    }

    private void UpdateHudText()
    {
        if (toastText != null && toastText.gameObject.activeSelf)
        {
            float left = toastUntil - Time.unscaledTime;
            if (left <= 0f) toastText.gameObject.SetActive(false);
            else
            {
                Color c = toastText.color;
                c.a = Mathf.Clamp01(left / 0.5f);
                toastText.color = c;
            }
        }
        if (!hud.activeSelf || levelText == null) return;
        ArrangeHud();
        if (flySignText != null)
        {
            flySignText.text = ScoreCounter.score.ToString();
            bool shared = !Party.Versus && !Party.AtFair; // (everyone has their own count then)
            GameObject sign = flySignText.transform.parent.gameObject;
            if (sign.activeSelf != shared) sign.SetActive(shared);
        }

        LevelManager levels = LevelManager.Instance;
        if (levels != null)
        {
            int goal = levels.NextGoal;
            string next = levels.Level == WorldStyles.ChapterOneLevels ? "face the Great Owl" : levels.Level == WorldStyles.UnderPond ? "get home" : levels.IsFinalLevel ? "" : (levels.Level > WorldStyles.ChapterOneLevels ? "" : "reach ") + LevelManager.Names[levels.Level];
            string goalText, place = PartyLine() ?? (World.Active != null ? World.Active.GoalText : null);
            if (Endless.Running) next = "turn the page";
            if (place != null) goalText = "     " + place;
            else if (levels.BossActive && BossOwl.Active != null) goalText = "     Survive the Great Owl: " + Mathf.CeilToInt(BossOwl.Active.SecondsLeft) + "s";
            else if (goal > 0) goalText = "     " + ScoreCounter.score + " / " + goal + " flies to " + next;
            else goalText = "     Bonus round: how long can you last?";
            if (Online.Guest) goalText = "     " + Online.GoalLine; // (it's the host's game: Online.cs)
            else GoalLine = goalText.Trim();
            string here = World.Active is BossTurtle ? "Home at Last?" : FairGame.Active != null ? FairGame.Titles[(int)FairGame.Active.What] : Party.Versus ? levels.LevelName
                : Endless.Running ? "Page " + (Endless.Pages + 1) + " · " + levels.LevelName : "Level " + levels.Level + " · " + levels.LevelName;
            levelText.text = here + (ScreenLayout.IsPortrait ? "\n" + goalText.Trim() : goalText);
        }

        string status = "";
        if (Party.Active)
        {
            // (Everyone's own news is on their score card.)
            statusText.text = (BirdMovement.IsStunned && BossOwl.Active == null && !World.EagleAway ? "Bird is dizzy!   " : "") + (Weather.Raining ? "Rainstorm   " : "")
                + (Party.TeamUp && GameDirector.Instance != null && GameDirector.Instance.Combo >= 2 ? "Combo x" + GameDirector.Instance.Combo : "");
            if (Online.Guest) statusText.text = Online.StatusLine; else StatusLine = statusText.text;
            if (dodgeLabel != null) dodgeLabel.text = "DODGE";
            if (zapButton != null && zapButton.gameObject.activeSelf) zapButton.gameObject.SetActive(false);
            return;
        }
        if (FrogEffects.Boosted) status += "Speed boost " + Mathf.CeilToInt(FrogEffects.BoostSecondsLeft) + "s   ";
        if (FrogEffects.ShieldActive) status += "Lily-pad shield up   ";
        if (BirdMovement.IsStunned && BossOwl.Active == null) status += "Bird is dizzy!   ";
        if (HidingSpot.FrogHidden) status += (World.Active != null ? World.Active.HidingIn : "Hidden in the reeds") + " " + Mathf.CeilToInt(HidingSpot.HiddenSecondsLeft) + "s   ";
        if (PlayerMovement.Stuck) status += "Stuck in the ice!   ";
        if (FlyKind.StungUntil > Time.time) status += "Stung!   ";
        if (Weather.Raining) status += "Rainstorm   ";
        if (GameDirector.Instance != null && GameDirector.Instance.Combo >= 2) status += "Combo x" + GameDirector.Instance.Combo + "   ";
        if (Cheats.Enabled) status += "<color=#FF9EE5>Cheats on</color>   ";
        statusText.text = status.TrimEnd();

        if (dodgeLabel != null)
        {
            float wait = PlayerMovement.DodgeReadyAt - Time.time;
            dodgeLabel.text = wait > 0f ? wait.ToString("0.0") : "DODGE";
        }

        if (zapButton != null)
        {
            bool hasLaser = Shop.HasLaser && !KeyBindings.IsTV;
            if (zapButton.gameObject.activeSelf != hasLaser) zapButton.gameObject.SetActive(hasLaser);
            if (hasLaser && GameDirector.Instance != null)
            {
                float wait = GameDirector.Instance.LaserReadyAt - Time.time;
                zapLabel.text = wait > 0f ? Mathf.CeilToInt(wait) + "s" : "ZAP";
            }
        }
    }

    // ---------------------------------------------------------------- credits

    private GameObject creditsPanel;
    private RectTransform creditsScroll;
    private Text creditsHeading;
    private GameObject creditsEndButtons;
    private bool creditsRolling;
    private bool creditsFromEnding;

    public bool CreditsShowing { get { return creditsPanel != null && creditsPanel.activeSelf; } }

    private void BuildCredits()
    {
        creditsPanel = Panel("Credits", root, new Color(0.03f, 0.06f, 0.03f, 0.92f));
        Stretch(creditsPanel);
        Backdrop(creditsPanel); // the dimming covers the TV-safe margin too

        creditsHeading = Label(creditsPanel.transform, "", 40, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        Destroy(creditsHeading.GetComponent<LayoutElement>());
        var hrt = creditsHeading.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -24f);
        hrt.sizeDelta = new Vector2(0f, 60f);

        // A mask window the credits scroll through.
        var window = new GameObject("Credits Window", typeof(RectTransform));
        window.transform.SetParent(creditsPanel.transform, false);
        var wrt = window.GetComponent<RectTransform>();
        wrt.anchorMin = new Vector2(0.1f, 0.16f);
        wrt.anchorMax = new Vector2(0.9f, 0.86f);
        wrt.offsetMin = wrt.offsetMax = Vector2.zero;
        window.AddComponent<RectMask2D>();

        Text body = Label(window.transform, Credits.Text, 26, Soft, FontStyle.Normal, TextAnchor.UpperCenter);
        Destroy(body.GetComponent<LayoutElement>());
        creditsScroll = body.rectTransform;
        creditsScroll.anchorMin = new Vector2(0f, 1f);
        creditsScroll.anchorMax = new Vector2(1f, 1f);
        creditsScroll.pivot = new Vector2(0.5f, 1f);
        creditsScroll.sizeDelta = new Vector2(0f, 2400f);
        body.lineSpacing = 1.1f;

        creditsEndButtons = new GameObject("Credits Buttons", typeof(RectTransform));
        creditsEndButtons.transform.SetParent(creditsPanel.transform, false);
        var brt = creditsEndButtons.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 24f);
        var h = creditsEndButtons.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 16f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        var fit = creditsEndButtons.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // Dec 2026: the story goes on.
        Button keep = MakeButton(creditsEndButtons.transform, "On to Chapter 2", 24, () =>
        {
            CloseCredits();
            if (LevelManager.Instance != null && LevelManager.Instance.Level == WorldStyles.ChapterOneLevels) LevelManager.Instance.StartChapterTwo();
        }, 250f, 64f);
        keep.GetComponent<Image>().color = Accent;
        keep.GetComponentInChildren<Text>().color = Ink;
        MakeButton(creditsEndButtons.transform, "Back to title", 24, () =>
        {
            CloseCredits();
            if (creditsFromEnding && !Online.Guest) ReloadLevel(false);
        }, 220f, 64f);
        creditsPanel.SetActive(false);
    }

    // fromEnding: the roll after surviving the Night (pauses the game, offers Keep playing).
    public void ShowCredits(bool fromEnding)
    {
        creditsFromEnding = fromEnding;
        bool home = LevelManager.Instance != null && WorldStyles.IsChapterTwo(LevelManager.Instance.Level);
        creditsHeading.text = !fromEnding ? "Credits" : home ? "You made it home!" : "You beat the Great Owl!";
        creditsEndButtons.transform.GetChild(0).gameObject.SetActive(fromEnding && !home && !Online.Guest);
        creditsEndButtons.transform.GetChild(1).GetComponentInChildren<Text>().text = fromEnding && !Online.Guest ? "Back to title" : "Back";
        creditsScroll.anchoredPosition = new Vector2(0f, -560f);
        creditsRolling = true;
        creditsPanel.SetActive(true);
        GameState.MenuOpen = true;
        if (fromEnding)
        {
            Time.timeScale = 0f;
            paused = true;
            hud.SetActive(false);
            AudioDirector.Play("Win", 0.9f);
        }
        if (AudioDirector.Instance != null) AudioDirector.Instance.PlayMusic(AudioDirector.CreditsTrack);
    }

    public void CloseCredits()
    {
        creditsPanel.SetActive(false);
        creditsRolling = false;
        GameState.MenuOpen = titlePanel.activeSelf && menuPanel.activeSelf;
        if (creditsFromEnding)
        {
            paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            bool inRound = GameState.Current != null && GameState.Current.IsPlaying;
            hud.SetActive(inRound);
            if (inRound && AudioDirector.Instance != null) AudioDirector.Instance.PlayMusic(AudioDirector.TrackFor(LevelManager.Instance != null ? LevelManager.Instance.Level : 3));
        }
    }

    private void OnSurvivedTheNight()
    {
        if (LevelManager.Instance == null || !WorldStyles.IsChapterTwo(LevelManager.Instance.Level)) Achievements.Unlock("survived");
        ShowCredits(true);
    }

    private void UpdateCredits()
    {
        if (!creditsRolling || creditsScroll == null) return;
        Vector2 p = creditsScroll.anchoredPosition;
        p.y += 55f * Time.unscaledDeltaTime;          // gentle roll upward
        if (p.y > creditsScroll.rect.height * 0.62f) p.y = -560f; // loop
        creditsScroll.anchoredPosition = p;
        // Scroll by hand with the mouse wheel / arrow keys too.
        p.y -= Input.mouseScrollDelta.y * 40f;
        creditsScroll.anchoredPosition = p;
        if (Input.GetKeyDown(KeyCode.Escape)) CloseCredits();
    }

    // ---------------------------------------------------------------- game over

    private void BuildGameOver()
    {
        gameOverPanel = Panel("Game Over Scores", root, new Color(0f, 0f, 0f, 0.45f));
        Image board = gameOverPanel.GetComponent<Image>();
        StoryArt.Board(board); // Dec 2026: your score on a wooden board
        board.raycastTarget = false;
        var rt = gameOverPanel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(600f, 330f);
        Text heading = Label(gameOverPanel.transform, "Game Over!", 58, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Destroy(heading.GetComponent<LayoutElement>());
        heading.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        var hrt = heading.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -34f);
        hrt.sizeDelta = new Vector2(-60f, 76f);
        var lines = new GameObject("Lines", typeof(RectTransform));
        lines.transform.SetParent(gameOverPanel.transform, false);
        var lrt = lines.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(40f, 34f);
        lrt.offsetMax = new Vector2(-40f, -116f);
        gameOverText = lines.AddComponent<Text>();
        gameOverText.font = font;
        gameOverText.fontSize = 32;
        gameOverText.alignment = TextAnchor.MiddleCenter;
        gameOverText.color = Soft;
        gameOverText.supportRichText = true;
        gameOverText.horizontalOverflow = HorizontalWrapMode.Wrap;
        gameOverText.verticalOverflow = VerticalWrapMode.Overflow;
        gameOverText.resizeTextForBestFit = true;
        gameOverText.resizeTextMinSize = 18;
        gameOverText.resizeTextMaxSize = 32;
        gameOverText.raycastTarget = false;
        lines.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        gameOverPanel.SetActive(false);
    }

    // ---------------------------------------------------------------- pause / settings menu

    private void BuildMenu()
    {
        menuPanel = Panel("Pause Menu", root, new Color(0f, 0f, 0f, 0.55f));
        Stretch(menuPanel);
        Backdrop(menuPanel); // the dimming covers the TV-safe margin too
        RectTransform card = CardColumn("Menu Card", menuPanel.transform, 860f, 40f, 12f);

        menuTitle = Label(card, "Paused", 46, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);

        RectTransform tabRow = Row("Tabs", card, 8f);
        foreach (string name in TabOrder)
        {
            string captured = name;
            Button b = MakeButton(tabRow, name, 18, () => ShowTab(captured), 90f, 50f); // Dec 2026: 8 tabs (Help)
            tabButtons[name] = b.GetComponent<Image>();
        }

        // Fixed-height content area so the menu doesn't jump around between tabs.
        var content = new GameObject("Tab Content", typeof(RectTransform));
        content.transform.SetParent(card, false);
        var contentLe = content.AddComponent<LayoutElement>();
        contentLe.preferredHeight = 400f;
        contentLe.preferredWidth = 760f;

        tabs["Shop"] = BuildShopTab(content.transform);
        tabs["Sound"] = BuildSoundTab(content.transform);
        tabs["Graphics"] = BuildGraphicsTab(content.transform);
        tabs["Controls"] = BuildControlsTab(content.transform);
        tabs["Extras"] = BuildExtrasTab(content.transform);
        tabs["Cheats"] = BuildCheatsTab(content.transform);
        tabs["Game"] = BuildGameTab(content.transform);
        tabs["Help"] = BuildHelpTab(content.transform);

        RectTransform bottom = Row("Menu Buttons", card, 14f);
        resumeButton = MakeButton(bottom, "Resume", 26, CloseMenu, 200f, 64f);
        resumeButton.GetComponent<Image>().color = Accent;
        resumeButton.GetComponentInChildren<Text>().color = Ink;
        photoButton = MakeButton(bottom, "Photo", 24, OpenPhotoMode, 130f, 64f); // Dec 2026
        restartButton = MakeButton(bottom, "Restart", 24, () => ReloadLevel(true), 150f, 64f);
        Button quit = MakeButton(bottom, "Quit to title", 24, () => ReloadLevel(false), 200f, 64f);
        quitButtonLabel = quit.GetComponentInChildren<Text>();

        menuPanel.SetActive(false);
        ShowTab(currentTab);
    }

    // Nov 2026: every tab scrolls (drag, swipe or mouse wheel), so a tab with lots in it
    // still fits on small screens. Returns the scrolling content.
    private GameObject TabPage(Transform parent, string name)
    {
        var viewport = new GameObject(name + " Tab", typeof(RectTransform));
        viewport.transform.SetParent(parent, false);
        Stretch(viewport);
        viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f); // catches drags
        viewport.AddComponent<RectMask2D>();
        var scroll = viewport.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        var page = new GameObject("Content", typeof(RectTransform));
        page.transform.SetParent(viewport.transform, false);
        var prt = page.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0f, 1f);
        prt.anchorMax = new Vector2(1f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = Vector2.zero;
        page.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = prt;
        var v = page.AddComponent<VerticalLayoutGroup>();
        v.spacing = 12f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        v.padding = new RectOffset(10, 10, 6, 6);
        return page;
    }

    private GameObject BuildShopTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Shop");
        RectTransform rt = page.GetComponent<RectTransform>();
        page.GetComponent<VerticalLayoutGroup>().spacing = 8f;

        Text wallet = Label(rt, "", 24, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        refreshers.Add(() => wallet.text = "Fly wallet: " + Shop.Wallet + (Shop.Wallet == 1 ? " fly" : " flies")
                                           + "   <size=16><color=#DCC08E>(every fly you eat goes in here)</color></size>");

        var gridGo = new GameObject("Shop Items", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(370f, 54f);
        grid.spacing = new Vector2(10f, 5f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;
        int bought = 0;
        foreach (Shop.Item item in Shop.Items) if (!item.IsReward && item.group != "skin") bought++;
        gridGo.AddComponent<LayoutElement>().preferredHeight = Mathf.CeilToInt(bought / 2f) * 59f;

        foreach (Shop.Item item in Shop.Items)
        {
            if (item.IsReward || item.group == "skin") continue; // Dec 2026: rewards and frogs have their own sections below
            Shop.Item captured = item;
            var cell = new GameObject(item.name, typeof(RectTransform));
            cell.transform.SetParent(gridGo.transform, false);
            Image tray = cell.AddComponent<Image>();
            tray.color = Recess;
            StoryArt.Rounded(tray);
            var h = cell.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(10, 6, 4, 4);
            h.spacing = 8f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            ItemThumb(cell.transform, item);
            Text label = Label(cell.transform, "", 19, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
            label.GetComponent<LayoutElement>().preferredWidth = 180f;
            label.GetComponent<LayoutElement>().flexibleWidth = 1f;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; // a name and a line about it, whatever the font does (test T73 checks they fit)
            Button buy = MakeButton(cell.transform, "", 18, () =>
            {
                if (Shop.Owns(captured.id) && captured.group != "upgrade") Shop.Equip(captured.id);
                else if (!Shop.TryBuy(captured.id) && !Shop.IsMaxed(captured)) Toast("Not enough flies yet - keep eating!");
            }, 120f, 0f);
            Text buyText = buy.GetComponentInChildren<Text>();
            Image buyImage = buy.GetComponent<Image>();

            refreshers.Add(() =>
            {
                int level = Shop.LevelOf(captured.id);
                string levels = captured.costs.Length > 1 ? " <size=16>(" + level + "/" + captured.costs.Length + ")</size>" : "";
                label.text = "<b>" + captured.name + "</b>" + levels + "\n<size=15><color=#DCC08E>" + captured.description + "</color></size>";
                bool owned = Shop.Owns(captured.id);
                if (captured.group == "upgrade")
                {
                    buyText.text = Shop.IsMaxed(captured) ? (captured.costs.Length > 1 ? "Maxed" : "Owned") : "Buy " + Shop.NextCost(captured);
                }
                else
                {
                    bool buddy = captured.group == "helper";
                    buyText.text = owned ? (Shop.IsEquipped(captured.id) ? (buddy ? "With you" : "Wearing") : (buddy ? "Bring" : "Wear"))
                                         : "Buy " + Shop.NextCost(captured);
                }
                bool affordable = Shop.IsMaxed(captured) || owned || Shop.Wallet >= Shop.NextCost(captured);
                SetSelected(buyImage, Shop.IsEquipped(captured.id) || (captured.group == "upgrade" && Shop.IsMaxed(captured)));
                buyText.color = affordable ? Soft : Muted * 0.8f;
            });
        }
        BuildSkinsSection(rt); // (FrogsUISkins.cs)
        BuildRewardsSection(rt);
        return page;
    }

    // Dec 2026: rewards unlocked by achievements (Rewards.cs). Free once earned; locked ones
    // say which achievement opens them. Abilities have an On / Off switch.
    private void BuildRewardsSection(RectTransform rt)
    {
        Text title = Label(rt, "", 20, Accent, FontStyle.Bold, TextAnchor.MiddleLeft);
        title.gameObject.name = "Rewards Title";
        refreshers.Add(() =>
        {
            int earned = 0, total = 0;
            foreach (Shop.Item i in Shop.Items) { if (!i.IsReward) continue; total++; if (Shop.Owns(i.id)) earned++; }
            title.text = "REWARDS  " + earned + " / " + total + "   <size=15><color=#DCC08E>every achievement unlocks one</color></size>";
        });

        var gridGo = new GameObject("Reward Items", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(370f, 64f);
        grid.spacing = new Vector2(10f, 5f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;
        int count = 0;
        foreach (Shop.Item item in Shop.Items) if (item.IsReward) count++;
        gridGo.AddComponent<LayoutElement>().preferredHeight = Mathf.CeilToInt(count / 2f) * 69f;

        foreach (Shop.Item item in Shop.Items)
        {
            if (!item.IsReward) continue;
            Shop.Item captured = item;
            bool ability = item.group == "ability";
            var cell = new GameObject("Reward " + item.name, typeof(RectTransform));
            cell.transform.SetParent(gridGo.transform, false);
            Image tray = cell.AddComponent<Image>();
            tray.color = Recess;
            StoryArt.Rounded(tray);
            var h = cell.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(10, 6, 4, 4);
            h.spacing = 8f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            ItemThumb(cell.transform, item);
            Text label = Label(cell.transform, "", 18, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
            label.GetComponent<LayoutElement>().preferredWidth = 180f;
            label.GetComponent<LayoutElement>().flexibleWidth = 1f;
            Button button = MakeButton(cell.transform, "", 18, () =>
            {
                if (!Shop.Owns(captured.id))
                {
                    Toast("Unlock it with \"" + Rewards.AchievementName(captured.unlockedBy) + "\": " + Rewards.AchievementGoal(captured.unlockedBy));
                    return;
                }
                if (ability) Rewards.SetEnabled(captured.id, !Rewards.Enabled(captured.id));
                else Shop.Equip(captured.id);
            }, 110f, 0f);
            button.gameObject.name = "Reward Button " + captured.id;
            Text buttonText = button.GetComponentInChildren<Text>();
            Image buttonImage = button.GetComponent<Image>();

            refreshers.Add(() =>
            {
                bool owned = Shop.Owns(captured.id);
                string kind = ability ? "ability" : captured.group == "skin" ? "skin" : "hat";
                string detail = owned ? captured.description
                    : Rewards.AchievementName(captured.unlockedBy) + ": " + Rewards.AchievementGoal(captured.unlockedBy);
                if (captured.name.EndsWith(" hat")) kind = null; // (we can see that)
                label.text = "<b>" + captured.name + "</b>" + (kind == null ? "" : " <size=14><color=#DCC08E>(" + kind + ")</color></size>") + "\n<size=14><color="
                             + (owned ? "#DCC08E" : "#E8C35A") + ">" + detail + "</color></size>";
                if (!owned) buttonText.text = "Locked";
                else if (ability) buttonText.text = Rewards.Enabled(captured.id) ? "On" : "Off";
                else buttonText.text = Shop.IsEquipped(captured.id) ? "Wearing" : "Wear";
                SetSelected(buttonImage, owned && (ability ? Rewards.Enabled(captured.id) : Shop.IsEquipped(captured.id)));
                buttonText.color = owned ? Soft : Muted * 0.8f;
            });
        }
    }

    private GameObject BuildSoundTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Sound");
        RectTransform rt = page.GetComponent<RectTransform>();

        SliderRow(rt, "Master volume", () => GameSettings.MasterVolume, v => GameSettings.MasterVolume = v, null, null);
        SliderRow(rt, "Music & swamp sounds", () => GameSettings.MusicVolume, v => GameSettings.MusicVolume = v,
            () => GameSettings.MusicOn, on => GameSettings.MusicOn = on);
        SliderRow(rt, "Sound effects", () => GameSettings.EffectsVolume, v => GameSettings.EffectsVolume = v,
            () => GameSettings.EffectsOn, on => GameSettings.EffectsOn = on);
        Label(rt, "Sound effects = hops, bird calls, buzzing flies and sparkles.", 18, Muted, FontStyle.Italic, TextAnchor.MiddleCenter);
        return page;
    }

    private GameObject BuildGraphicsTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Graphics");
        RectTransform rt = page.GetComponent<RectTransform>();

        // Nov 2026: text size, high contrast and a calmer screen (FrogsUIAccess.cs).
        BuildAccessibilitySection(rt);

        Label(rt, "QUALITY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform q = Row("Quality", rt, 8f);
        foreach (GraphicsTier t in new[] { GraphicsTier.Auto, GraphicsTier.Low, GraphicsTier.Medium, GraphicsTier.High })
        {
            GraphicsTier captured = t;
            Button b = MakeButton(q, t.ToString(), 22, () => GameSettings.Graphics = captured, 150f, 48f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.Graphics == captured));
        }
        Text qualityNote = Label(rt, "", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => qualityNote.text = (GameSettings.Graphics == GraphicsTier.Auto
            ? "Auto picks the best setting for your device after a few seconds of play (now: " + GraphicsManager.ActiveTier + "). "
            : "Low is smoothest on phones and older iPads. High draws every pixel your screen has. ")
            + GraphicsManager.ResolutionNote());

        Label(rt, "FILTER", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        var gridGo = new GameObject("Filters", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(176f, 46f);
        grid.spacing = new Vector2(8f, 8f);
        grid.childAlignment = TextAnchor.UpperLeft;
        gridGo.AddComponent<LayoutElement>().preferredHeight = 100f;
        foreach (ScreenFilterMode m in Enum.GetValues(typeof(ScreenFilterMode)))
        {
            ScreenFilterMode captured = m;
            Button b = MakeButton(gridGo.GetComponent<RectTransform>(), ScreenFilter.Label(m), 20, () => GameSettings.Filter = captured, 0f, 0f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.Filter == captured));
        }

        Label(rt, "FRAME RATE", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform fr = Row("Frame rate", rt, 8f);
        foreach (FrameRateCap c in new[] { FrameRateCap.Fps30, FrameRateCap.Fps60, FrameRateCap.MatchScreen })
        {
            FrameRateCap captured = c;
            string label = c == FrameRateCap.Fps30 ? "30" : c == FrameRateCap.Fps60 ? "60" : "Match screen";
            Button b = MakeButton(fr, label, 22, () => GameSettings.FrameRate = captured, c == FrameRateCap.MatchScreen ? 220f : 110f, 48f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.FrameRate == captured));
        }
        Text frNote = Label(rt, "", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => frNote.text = GameSettings.FrameRate == FrameRateCap.Fps30
            ? "30 saves battery."
            : GameSettings.FrameRate == FrameRateCap.Fps60 ? "Smooth on every device."
            : "As smooth as your screen allows (this screen: " + GraphicsManager.ScreenRefreshRate + " Hz).");

        ToggleRow(rt, "Show frame rate (FPS)", () => GameSettings.ShowFps, on => GameSettings.ShowFps = on);
        return page;
    }

    private GameObject BuildControlsTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Controls");
        RectTransform rt = page.GetComponent<RectTransform>();
        var v = page.GetComponent<VerticalLayoutGroup>();
        v.spacing = 6f;

        // Nov 2026: game controllers - a picture of the one that's connected (FrogsUIController.cs).
        BuildControllerSection(rt);
        // Key remapping is for keyboards; Apple TV has the remote and controllers instead.
        if (KeyBindings.IsTV) return page;
        Label(rt, "KEYBOARD", 20, Accent, FontStyle.Bold, TextAnchor.MiddleLeft);

        foreach (string action in KeyBindings.Actions)
        {
            string captured = action;
            RectTransform row = Row(action, rt, 12f);
            Text name = Label(row, KeyBindings.Label(action), 22, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
            name.GetComponent<LayoutElement>().preferredWidth = 300f;
            Button keyButton = MakeButton(row, "", 22, () => BeginCapture(captured), 220f, 44f);
            Text keyLabel = keyButton.GetComponentInChildren<Text>();
            Image keyImage = keyButton.GetComponent<Image>();
            refreshers.Add(() =>
            {
                bool waiting = capturingAction == captured;
                keyLabel.text = waiting ? "Press a key..." : KeyBindings.KeyName(KeyBindings.Get(captured));
                SetSelected(keyImage, waiting);
            });
        }

        RectTransform bottom = Row("Controls Bottom", rt, 12f);
        Label(bottom, "Arrow keys always work too. Esc always pauses.", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft)
            .GetComponent<LayoutElement>().preferredWidth = 470f;
        MakeButton(bottom, "Reset keys", 20, KeyBindings.ResetAll, 170f, 42f);
        return page;
    }

    // Nov 2026: helper buddy and mini map options.
    private GameObject BuildExtrasTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Extras");
        RectTransform rt = page.GetComponent<RectTransform>();
        page.GetComponent<VerticalLayoutGroup>().spacing = 8f;

        // Dec 2026: who you play as (Heroes.cs).
        Label(rt, "PLAY AS", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform cast = Row("Play As", rt, 8f);
        foreach (Heroes.About about in Heroes.All)
        {
            Heroes.About who = about;
            Button b = MakeButton(cast, who.name, 19, () =>
            {
                if (Heroes.Unlocked(who.hero)) Heroes.Picked = who.hero;
                else Toast("Make friends with " + who.name + " in the Shop first");
            }, 142f, 48f);
            b.gameObject.name = "Play as " + who.name;
            Image img = b.GetComponent<Image>();
            var fade = b.gameObject.AddComponent<CanvasGroup>();
            refreshers.Add(() =>
            {
                SetSelected(img, Heroes.Picked == who.hero);
                fade.alpha = Heroes.Unlocked(who.hero) ? 1f : 0.45f;
            });
        }
        Text castNote = Label(rt, "", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => castNote.text = Heroes.Of(Heroes.Picked).trick + ".");

        Label(rt, "HELPER BUDDY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        ToggleRow(rt, "Bring a helper buddy (chases the bird and snakes away)", () => GameSettings.HelperOn, on => GameSettings.HelperOn = on);
        Text buddyNote = Label(rt, "", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() =>
        {
            Shop.Item buddy = Shop.Find(Shop.EquippedHelper);
            buddyNote.text = (buddy != null ? buddy.name : "Biscuit the dog") + " is with you. Get more buddies and training in the Shop.";
        });

        Label(rt, "MINI MAP", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        ToggleRow(rt, "Show the mini map (tap it to make it bigger)", () => GameSettings.MiniMap, on => GameSettings.MiniMap = on);
        Label(rt, "Show on the map:", 18, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        var gridGo = new GameObject("Map Dots", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(240f, 46f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperLeft;
        gridGo.AddComponent<LayoutElement>().preferredHeight = 100f;
        DotToggle(gridGo.transform, "Flies", () => GameSettings.MapFlies, on => GameSettings.MapFlies = on);
        DotToggle(gridGo.transform, "Power-ups", () => GameSettings.MapPowerUps, on => GameSettings.MapPowerUps = on);
        DotToggle(gridGo.transform, "Bird & snakes", () => GameSettings.MapEnemies, on => GameSettings.MapEnemies = on);
        DotToggle(gridGo.transform, "Drifting logs", () => GameSettings.MapHazards, on => GameSettings.MapHazards = on);
        DotToggle(gridGo.transform, "Helper buddy", () => GameSettings.MapHelper, on => GameSettings.MapHelper = on);
        DotToggle(gridGo.transform, "Big map", () => GameSettings.MiniMapLarge, on => GameSettings.MiniMapLarge = on);
        return page;
    }

    private void DotToggle(Transform parent, string label, Func<bool> get, Action<bool> set)
    {
        Button b = MakeButton(parent, "", 19, () => set(!get()), 0f, 0f);
        Text t = b.GetComponentInChildren<Text>();
        Image img = b.GetComponent<Image>();
        refreshers.Add(() =>
        {
            bool on = get();
            t.text = label + (on ? ": On" : ": Off");
            SetSelected(img, on);
        });
    }

    // Nov 2026: optional cheats (see Cheats.cs).
    private GameObject BuildCheatsTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Cheats");
        RectTransform rt = page.GetComponent<RectTransform>();
        page.GetComponent<VerticalLayoutGroup>().spacing = 8f;

        ToggleRow(rt, "Turn on cheats", () => Cheats.Enabled, on => Cheats.Enabled = on);
        Text note = Label(rt, "", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => note.text = Cheats.Enabled
            ? "Have fun! Best scores aren't saved while Super frog, Slow bird or Fly frenzy is on."
            : "For when you just want to unlock everything and play around.");

        var actions = new List<Button>();
        Label(rt, "UNLOCK", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform row1 = Row("Unlock", rt, 8f);
        actions.Add(MakeButton(row1, "Unlock everything", 19, () => { Cheats.UnlockEverything(); Toast("Everything in the shop is yours!"); }, 245f, 50f));
        actions.Add(MakeButton(row1, "+1000 flies", 19, () => { Cheats.AddFlies(1000); Toast("+1000 flies in your wallet"); }, 245f, 50f));
        actions.Add(MakeButton(row1, "All achievements", 19, () => { Cheats.UnlockAllAchievements(); Toast("Every achievement unlocked"); }, 245f, 50f));
        RectTransform row2 = Row("Levels", rt, 8f);
        actions.Add(MakeButton(row2, "Skip to the next level", 19, () =>
        {
            if (GameState.Current == null || !GameState.Current.IsPlaying) Toast("Start a round first, then skip ahead");
            else if (!Cheats.SkipLevel()) Toast("You're already on the last level");
            else CloseMenu();
        }, 320f, 50f));

        Label(rt, "WHILE YOU PLAY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        var gridGo = new GameObject("Cheat Toggles", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(240f, 46f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        gridGo.AddComponent<LayoutElement>().preferredHeight = 46f;
        DotToggle(gridGo.transform, "Super frog", () => Cheats.SuperFrog, on => Cheats.SuperFrog = on);
        DotToggle(gridGo.transform, "Slow bird", () => Cheats.SlowBird, on => Cheats.SlowBird = on);
        DotToggle(gridGo.transform, "Fly frenzy", () => Cheats.FlyFrenzy, on => Cheats.FlyFrenzy = on);
        foreach (Button b in gridGo.GetComponentsInChildren<Button>()) actions.Add(b);
        Label(rt, "Super frog: 60% faster, can't be caught, giant fly magnet, quick laser.", 16, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);

        refreshers.Add(() =>
        {
            foreach (Button b in actions)
            {
                b.interactable = Cheats.Enabled;
                var group = b.GetComponent<CanvasGroup>();
                if (group == null) group = b.gameObject.AddComponent<CanvasGroup>();
                group.alpha = Cheats.Enabled ? 1f : 0.35f;
            }
        });
        return page;
    }

    private GameObject BuildGameTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Game");
        RectTransform rt = page.GetComponent<RectTransform>();

        // Dec 2026: cloud save (FrogsUICloud.cs), first so that people find it.
        BuildCloudSection(rt);

        Label(rt, "DIFFICULTY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform diff = Row("Difficulty", rt, 8f);
        foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
        {
            Difficulty captured = d;
            Button b = MakeButton(diff, d.ToString(), 22, () => GameSettings.Difficulty = captured, 170f, 48f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.Difficulty == captured));
        }
        Text diffNote = Label(rt, "", 18, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => diffNote.text = DifficultyRules.Describe(GameSettings.Difficulty)
            + (GameState.Current != null && GameState.Current.IsPlaying ? ". The bird changes speed right away; fly numbers update as you eat." : "."));

        // Dec 2026: camera views (FollowCamera.cs).
        Label(rt, "CAMERA", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform views = Row("Camera View", rt, 8f);
        foreach (CameraView view in new[] { CameraView.Classic, CameraView.ThirdPerson, CameraView.FirstPerson })
        {
            CameraView captured = view;
            Button b = MakeButton(views, FollowCamera.ViewName(view), 22, () => GameSettings.CameraView = captured, 200f, 48f);
            b.gameObject.name = "Camera " + view;
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.CameraView == captured));
        }
        ToggleRow(rt, "Camera follows the frog (off: free look)", () => GameSettings.CameraFollow, on => GameSettings.CameraFollow = on);
        Text cameraNote = Label(rt, "", 18, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        refreshers.Add(() => cameraNote.text = GameSettings.CameraView == CameraView.Classic
            ? "High above the pond. Press the right stick in (or V) during a round to switch view."
            : (KeyBindings.IsTV ? "Turn the camera with a controller's right stick; press it in to switch view."
                : "Turn the camera with the right stick, or hold the right mouse button and move the mouse. Press the right stick in (or V) to switch view.")
              + (GameSettings.CameraView == CameraView.FirstPerson && GameSettings.CameraFollow ? " Left / right turns your head; up / down hops." : ""));

        Label(rt, "BEST SCORES", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        Text bests = Label(rt, "", 24, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
        refreshers.Add(() => bests.text =
            "Easy: " + GameSettings.GetBestScore(Difficulty.Easy)
            + "      Medium: " + GameSettings.GetBestScore(Difficulty.Medium)
            + "      Hard: " + GameSettings.GetBestScore(Difficulty.Hard));

        // Nov 2026: save codes, to carry progress to another device (FrogsUISave.cs).
        BuildSaveTransferSection(rt);

        Text achTitle = Label(rt, "", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform achRow = Row("Achievements", rt, 20f);
        achRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
        Text achLeft = Label(achRow, "", 17, Soft, FontStyle.Normal, TextAnchor.UpperLeft);
        Text achRight = Label(achRow, "", 17, Soft, FontStyle.Normal, TextAnchor.UpperLeft);
        achLeft.GetComponent<LayoutElement>().preferredWidth = 360f;
        achRight.GetComponent<LayoutElement>().preferredWidth = 360f;
        refreshers.Add(() =>
        {
            achTitle.text = "ACHIEVEMENTS  " + Achievements.Count + " / " + Achievements.All.Length;
            string left = "", right = "";
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                string[] a = Achievements.All[i];
                bool has = Achievements.Has(a[0]);
                Shop.Item reward = Rewards.ForAchievement(a[0]);
                string line = (has ? "<color=#FFD152>+ " + a[1] + "</color>" : "<color=#DCC08E>- " + a[1] + "</color>")
                              + "  <size=14><color=#DCC08E>" + a[2]
                              + (reward != null ? "  (reward: " + reward.name + ")" : "") + "</color></size>\n";
                if (i % 2 == 0) left += line; else right += line;
            }
            achLeft.text = left.TrimEnd();
            achRight.text = right.TrimEnd();
        });
        return page;
    }

    private static readonly string[] TabOrder = { "Shop", "Sound", "Graphics", "Controls", "Extras", "Cheats", "Game", "Help" };

    // Dec 2026: a controller's shoulder buttons and triggers (LB / RB, LT / RT, L1 / R1,
    // L2 / R2) step through the menu tabs, wrapping round at the ends.
    private void UpdateTabSwitching()
    {
        if (menuPanel == null || !menuPanel.activeSelf || CreditsShowing) return;
        int step = Controllers.TabStep();
        if (step != 0) StepTab(step);
    }

    public void StepTab(int step)
    {
        var visible = new List<string>();
        foreach (string name in TabOrder)
        {
            Image img;
            if (tabButtons.TryGetValue(name, out img) && img != null && img.gameObject.activeInHierarchy) visible.Add(name);
        }
        if (visible.Count == 0) return;
        int i = visible.IndexOf(currentTab);
        i = i < 0 ? 0 : (i + step % visible.Count + visible.Count) % visible.Count;
        ShowTab(visible[i]);
        AudioDirector.Play("Click", 0.6f);
        if (focusOn) SetFocus(tabButtons[visible[i]].gameObject);
    }

    // For the play tests.
    public string CurrentTab { get { return currentTab; } }

    private void ShowTab(string name)
    {
        currentTab = name;
        foreach (KeyValuePair<string, GameObject> pair in tabs)
        {
            ScrollRect scroll = pair.Value.GetComponentInParent<ScrollRect>(true);
            GameObject page = scroll != null ? scroll.gameObject : pair.Value;
            page.SetActive(pair.Key == name);
            if (scroll != null && pair.Key == name) scroll.verticalNormalizedPosition = 1f;
        }
        foreach (KeyValuePair<string, Image> pair in tabButtons)
        {
            SetSelected(pair.Value, pair.Key == name);
        }
    }

    public void OpenMenu(bool pauseGame)
    {
        bool inRound = GameState.Current != null && GameState.Current.IsPlaying;
        paused = pauseGame && inRound;
        // (At a friend's pond the game goes on without you.)
        if (paused && !Online.Guest)
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        menuTitle.text = !paused ? "Settings" : Online.Guest ? "Having a rest" : "Paused" + CodeReminder;
        quitButtonLabel.text = Online.Guest ? "Leave" : "Quit to title";
        resumeButton.GetComponentInChildren<Text>().text = paused ? "Resume" : "Back";
        restartButton.gameObject.SetActive(paused && !Online.Guest);
        photoButton.gameObject.SetActive(paused && PhotoMode.Possible);
        quitButtonLabel.transform.parent.gameObject.SetActive(paused);
        menuPanel.SetActive(true);
        ShowTitleCard(false);
        hud.SetActive(false);
        GameState.MenuOpen = true;
        RefreshAll();
    }

    // Dec 2026: the title's board would peek out from behind the settings board.
    private void ShowTitleCard(bool show)
    {
        foreach (RectTransform part in new[] { titleCard, titleLogo })
        {
            if (part == null) continue;
            CanvasGroup group = part.GetComponent<CanvasGroup>();
            if (group == null) group = part.gameObject.AddComponent<CanvasGroup>();
            group.alpha = show ? 1f : 0f;
        }
    }

    public void CloseMenu()
    {
        capturingAction = null;
        menuPanel.SetActive(false);
        ShowTitleCard(true);
        GameState.MenuOpen = false;
        if (paused)
        {
            paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
        bool inRound = GameState.Current != null && GameState.Current.IsPlaying;
        hud.SetActive(inRound);
    }

    private void ReloadLevel(bool startImmediately)
    {
        // Restarting or leaving in the middle of a party or an endless run.
        if (Party.Active && !Party.Resuming)
        {
            if (startImmediately) { Party.PlayAgain(); startImmediately = false; }
            else Party.Instance.Close();
        }
        if (Endless.Running)
        {
            Endless.Stop();
            if (startImmediately) { Endless.OnNextLoad = true; startImmediately = false; }
        }
        startOnNextLoad = startImmediately;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else SceneManager.LoadScene(scene.name);
    }

    // ---------------------------------------------------------------- key remapping

    private void BeginCapture(string action)
    {
        capturingAction = action;
        RefreshAll();
    }

    private void CaptureKey()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            capturingAction = null; // cancel
            RefreshAll();
            return;
        }
        if (allKeys == null) allKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        foreach (KeyCode key in allKeys)
        {
            if (key >= KeyCode.JoystickButton0) break; // keyboard only
            if (!Input.GetKeyDown(key) || KeyBindings.IsReserved(key)) continue;
            string action = capturingAction;
            capturingAction = null;
            KeyBindings.Set(action, key); // saves + refreshes the menu
            return;
        }
    }

    // ---------------------------------------------------------------- refresh

    private void RefreshAll()
    {
        if (this == null) return;
        foreach (Action refresh in refreshers)
        {
            refresh();
        }
    }

    private static void SetSelected(Image image, bool selected)
    {
        if (image == null) return;
        image.color = selected ? AccentDark : ButtonColor;
        var outline = image.GetComponent<Outline>();
        if (outline != null) outline.enabled = selected;
    }

    // ---------------------------------------------------------------- tiny UI kit

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Move a menu's dimmed background onto its own layer that covers the whole screen (the
    // menu's buttons stay inside the safe area). FullScreenBackdrop.cs.
    private static void Backdrop(GameObject panel)
    {
        Image img = panel.GetComponent<Image>();
        if (img == null) return;
        var go = new GameObject("Backdrop", typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        go.transform.SetAsFirstSibling();
        Image back = go.AddComponent<Image>();
        back.color = img.color;
        back.raycastTarget = false;
        go.AddComponent<FullScreenBackdrop>();
        img.color = new Color(0f, 0f, 0f, 0f); // still catches taps, just no longer drawn
    }

    private GameObject Panel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    // A centred card that grows to fit its contents, stacked top to bottom.
    private RectTransform CardColumn(string name, Transform parent, float width, float padding, float spacing, Color? color = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color ?? Card;
        if (color == null) StoryArt.Board(img);
        else if (color.Value.a > 0f) StoryArt.Rounded(img);
        var v = go.AddComponent<VerticalLayoutGroup>();
        int p = Mathf.RoundToInt(padding);
        v.padding = new RectOffset(p, p, p, p);
        v.spacing = spacing;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        bool topLevel = parent.GetComponent<LayoutGroup>() == null;
        if (topLevel)
        {
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            go.AddComponent<FitToParent>(); // always fits the screen, either way up
        }
        return go.GetComponent<RectTransform>();
    }

    private RectTransform Row(string name, Transform parent, float spacing)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return go.GetComponent<RectTransform>();
    }

    private Text Label(Transform parent, string text, int size, Color color, FontStyle style, TextAnchor anchor)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        go.AddComponent<LayoutElement>();
        return t;
    }

    private Button MakeButton(Transform parent, string text, int size, Action onClick, float width, float height)
    {
        var go = new GameObject("Button " + text, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = ButtonColor;
        StoryArt.Button(img);
        var outline = go.AddComponent<Outline>();
        outline.effectColor = Accent;
        outline.effectDistance = new Vector2(2f, -2f);
        outline.enabled = false;
        var b = go.AddComponent<Button>();
        var colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1.2f;
        b.colors = colors;
        b.targetGraphic = img;
        b.onClick.AddListener(() =>
        {
            using (Online.Hush()) AudioDirector.Play("Click", 0.6f);
            onClick();
        });
        if (width > 0f || height > 0f)
        {
            var le = go.AddComponent<LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            if (height > 0f) le.preferredHeight = height;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
        }

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        Stretch(labelGo);
        var t = labelGo.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = Soft;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return b;
    }

    private void SliderRow(RectTransform parent, string label, Func<float> get, Action<float> set, Func<bool> getOn, Action<bool> setOn)
    {
        RectTransform row = Row(label, parent, 14f);
        Text name = Label(row, label, 22, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        name.GetComponent<LayoutElement>().preferredWidth = 260f;

        // Slider: track, fill and a round-ish handle.
        var sliderGo = new GameObject("Slider", typeof(RectTransform));
        sliderGo.transform.SetParent(row, false);
        var sle = sliderGo.AddComponent<LayoutElement>();
        sle.preferredWidth = 300f;
        sle.preferredHeight = 40f;

        var track = Panel("Track", sliderGo.transform, new Color(0.08f, 0.03f, 0.01f, 0.6f));
        StoryArt.Rounded(track.GetComponent<Image>());
        var trt = track.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.38f);
        trt.anchorMax = new Vector2(1f, 0.62f);
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        var fart = fillArea.GetComponent<RectTransform>();
        fart.anchorMin = new Vector2(0f, 0.38f);
        fart.anchorMax = new Vector2(1f, 0.62f);
        fart.offsetMin = new Vector2(0f, 0f);
        fart.offsetMax = new Vector2(-14f, 0f);
        var fill = Panel("Fill", fillArea.transform, Accent);
        StoryArt.Rounded(fill.GetComponent<Image>());
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        fillRt.sizeDelta = new Vector2(14f, 0f);

        var handleArea = new GameObject("Handle Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        var hart = handleArea.GetComponent<RectTransform>();
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(14f, 0f);
        hart.offsetMax = new Vector2(-14f, 0f);
        var handle = Panel("Handle", handleArea.transform, Soft);
        StoryArt.Button(handle.GetComponent<Image>());
        var hrt = handle.GetComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(28f, 0f);

        var slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = hrt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(get());
        slider.onValueChanged.AddListener(v => set(v));

        Text percent = Label(row, "", 20, Muted, FontStyle.Bold, TextAnchor.MiddleRight);
        percent.GetComponent<LayoutElement>().preferredWidth = 64f;
        refreshers.Add(() =>
        {
            slider.SetValueWithoutNotify(get());
            percent.text = Mathf.RoundToInt(get() * 100f) + "%";
        });

        if (getOn != null)
        {
            Button toggle = MakeButton(row, "", 20, () => setOn(!getOn()), 96f, 40f);
            Text toggleText = toggle.GetComponentInChildren<Text>();
            Image toggleImage = toggle.GetComponent<Image>();
            refreshers.Add(() =>
            {
                bool on = getOn();
                toggleText.text = on ? "On" : "Off";
                SetSelected(toggleImage, on);
                slider.interactable = on;
            });
        }
        else
        {
            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(row, false);
            spacer.AddComponent<LayoutElement>().preferredWidth = 96f;
        }
    }

    private void ToggleRow(RectTransform parent, string label, Func<bool> get, Action<bool> set)
    {
        RectTransform row = Row(label, parent, 14f);
        Text name = Label(row, label, 22, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        name.GetComponent<LayoutElement>().preferredWidth = 560f;
        Button toggle = MakeButton(row, "", 20, () => set(!get()), 120f, 44f);
        Text t = toggle.GetComponentInChildren<Text>();
        Image img = toggle.GetComponent<Image>();
        refreshers.Add(() =>
        {
            bool on = get();
            t.text = on ? "On" : "Off";
            SetSelected(img, on);
        });
    }
}
