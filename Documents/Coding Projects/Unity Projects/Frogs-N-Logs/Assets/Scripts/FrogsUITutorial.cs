using UnityEngine;
using UnityEngine.UI;

// FrogsUITutorial (added Dec 2026): the first-time tutorial, one-time tips and the Help tab.
//
// Tutorial: the very first round teaches one move at a time, and each step waits until the
// player has actually done it:
//
//   1. Hop around            (moved a few metres)
//   2. Flick your tongue     (a tongue flick)
//   3. Jump                  (a jump)
//   4. Dodge-hop the bird    (a dodge hop)
//   ...then "You're ready!" with where to find the Shop and Help.
//
// The words match what the player is holding: keyboard keys (their own key changes included),
// their controller's button names (Cross on PlayStation, A on Xbox...), the touch buttons
// (which pulse) or the Siri Remote. A small Skip button ends it. Losing a round mid-tutorial
// carries on next round. It's shown once (saved, and carried by save codes); Help > "Play
// the tutorial again" brings it back. Anyone who played before this update has already seen
// the old tips, so they don't get it again.
//
// Tips: a few one-time hints once the tutorial's done - rolling logs (level 2, the first
// time they turn up), camera views, an affordable shop item, clock mode. Help > "Show tips"
// switches them off.
//
// Ready, set, ribbit.
public partial class FrogsUI
{
    public const string TutorialDoneKey = "FNL.tutorial";
    private const string TutorialStepKey = "FNL.tutorial.step";
    public const int TutorialSteps = 4;

    private GameObject tutorialBanner;
    private Text tutorialStepText;
    private Text tutorialText;
    private Button tutorialSkip;
    private float tutorialStepStart;
    private float tutorialDoneUntil;   // "Nice!" pause between steps / "You're ready!" at the end
    private float hopDistance;
    private int stepStartFlicks, stepStartJumps, stepStartDodges;
    private bool stepArmed;            // counters captured for the current step
    private int armedStep = -1;
    private float nextTipCheck;
    private float tipRoundStart;

    // ---- state ----
    public static bool TutorialDone { get { return PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1; } }

    public static int TutorialStep
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(TutorialStepKey, 0), 0, TutorialSteps); }
        private set { PlayerPrefs.SetInt(TutorialStepKey, value); PlayerPrefs.Save(); }
    }

    // Dec 2026: the bird stays away until the last step, the one about dodging it, so nobody gets
    // eaten for stopping to read. (Not for ever, though: it does get hungry.)
    public const float BirdPatience = 45f;
    public static bool BirdWaits
    {
        get
        {
            FrogsUI ui = Instance;
            return ui != null && ui.tutorialBanner != null && ui.tutorialBanner.activeSelf && TutorialStep < TutorialSteps - 1
                   && Time.time - ui.tipRoundStart < BirdPatience;
        }
    }

    public static bool TipsOn
    {
        get { return PlayerPrefs.GetInt("FNL.tips", 1) == 1; }
        set { PlayerPrefs.SetInt("FNL.tips", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public void SkipTutorial()
    {
        PlayerPrefs.SetInt(TutorialDoneKey, 1);
        TutorialStep = 0;
        if (tutorialBanner != null) tutorialBanner.SetActive(false);
        PulseTouchButton(null);
    }

    // Help > "Play the tutorial again": starts now if a round is on, otherwise next round.
    public void RestartTutorial()
    {
        PlayerPrefs.SetInt(TutorialDoneKey, 0);
        TutorialStep = 0;
        armedStep = -1;
        tutorialDoneUntil = 0f;
        PlayerPrefs.Save();
    }

    // For the play tests: the banner's text right now ("" when hidden).
    public string TutorialText
    {
        get { return tutorialBanner != null && tutorialBanner.activeSelf ? tutorialText.text : ""; }
    }

    // ---- every frame (from Update) ----
    private void UpdateTutorial()
    {
        bool playing = GameState.Current != null && GameState.Current.IsPlaying && !ClockMode.Active && !Party.Active
                       && (menuPanel == null || !menuPanel.activeSelf) && !CreditsShowing;
        if (!playing || TutorialDone)
        {
            if (tutorialBanner != null && tutorialBanner.activeSelf) tutorialBanner.SetActive(false);
            PulseTouchButton(null);
            if (playing) UpdateTips();
            return;
        }
        if (tutorialBanner == null) BuildTutorialBanner();
        if (!tutorialBanner.activeSelf) tutorialBanner.SetActive(true);
        // Fits beside the mini map, or under it on a phone held upright.
        bool upright = ScreenLayout.IsPortrait;
        float map = GameSettings.MiniMap ? (GameSettings.MiniMapLarge ? 310f : 190f) : 0f;
        var size = new Vector2(Mathf.Min(690f, root.rect.width - (upright ? 40f : 2f * (map + 22f))), 130f);
        var place = new Vector2(0f, !upright ? -96f : map > 0f ? -(76f + map + 36f) : -150f);
        var bannerRect = tutorialBanner.GetComponent<RectTransform>();
        if ((bannerRect.sizeDelta - size).sqrMagnitude > 0.25f) bannerRect.sizeDelta = size;
        if ((bannerRect.anchoredPosition - place).sqrMagnitude > 0.25f) bannerRect.anchoredPosition = place;

        int step = TutorialStep;
        if (armedStep != step) ArmStep(step);

        // Between steps: show "Nice!" for a moment.
        if (Time.unscaledTime < tutorialDoneUntil) return;
        if (step >= TutorialSteps)
        {
            // The "You're ready!" card has been up long enough.
            PlayerPrefs.SetInt(TutorialDoneKey, 1);
            TutorialStep = 0;
            PlayerPrefs.Save();
            tutorialBanner.SetActive(false);
            PulseTouchButton(null);
            return;
        }

        tutorialStepText.text = "TUTORIAL  " + (step + 1) + " / " + TutorialSteps;
        tutorialText.text = StepText(step);
        tutorialText.color = Soft;
        if (tutorialSkip.gameObject.activeSelf == KeyBindings.IsTV) tutorialSkip.gameObject.SetActive(!KeyBindings.IsTV);
        PulseTouchButton(step == 1 ? tongueButton : step == 2 ? jumpButton : step == 3 ? dodgeButton : null);

        if (StepComplete(step))
        {
            AudioDirector.Play("Click", 0.7f);
            int next = step + 1;
            TutorialStep = next;
            armedStep = next;
            ArmStep(next);
            tutorialText.color = Gold;
            if (next >= TutorialSteps)
            {
                tutorialStepText.text = "TUTORIAL DONE";
                tutorialSkip.gameObject.SetActive(false); // (nothing left to skip)
                tutorialText.text = "You're ready! Eat flies to grow the pond and reach new levels.\n" + PauseHint() + " for the Shop, settings and Help.";
                tutorialDoneUntil = Time.unscaledTime + 5f;
                PlayRibbitIfAny();
            }
            else
            {
                tutorialText.text = "Nice!";
                tutorialDoneUntil = Time.unscaledTime + 0.9f;
            }
            PulseTouchButton(null);
        }
    }

    private void ArmStep(int step)
    {
        armedStep = step;
        tutorialStepStart = Time.time;
        hopDistance = 0f;
        stepStartFlicks = FrogTongue.Flicks;
        stepStartJumps = PlayerMovement.JumpCount;
        stepStartDodges = PlayerMovement.DodgeCount;
    }

    private bool StepComplete(int step)
    {
        switch (step)
        {
            case 0:
                if (PlayerMovement.Instance != null) hopDistance += PlayerMovement.Instance.CurrentSpeed * Time.deltaTime;
                return hopDistance > 3f;
            case 1:
                return FrogTongue.Flicks > stepStartFlicks;
            case 2:
                return PlayerMovement.JumpCount > stepStartJumps;
            case 3:
                return PlayerMovement.DodgeCount > stepStartDodges;
            default:
                return true;
        }
    }

    private static void PlayRibbitIfAny()
    {
        AudioDirector.Play("Bounce", 0.4f);
    }

    // ---- words for whatever the player is holding ----
    private enum InputKind { Keyboard, Controller, Touch, Remote }

    private static InputKind CurrentInput
    {
        get
        {
            if (Controllers.Connected) return InputKind.Controller;
            if (KeyBindings.IsTV) return InputKind.Remote;
            if (TouchScreen.Present) return InputKind.Touch;
            return InputKind.Keyboard;
        }
    }

    private static string Key(string action)
    {
        return KeyBindings.KeyName(KeyBindings.Get(action));
    }

    private static string Pad(string action)
    {
        return Controllers.ActionButtonNames(action, Controllers.Kind, 1);
    }

    private static string StepText(int step)
    {
        InputKind input = CurrentInput;
        switch (step)
        {
            case 0:
                switch (input)
                {
                    case InputKind.Controller: return "Push the left stick to hop around";
                    case InputKind.Touch: return "Hold your finger where you want to hop";
                    case InputKind.Remote: return "Swipe and hold on the remote to hop around";
                    default: return "Hop around with " + Key(KeyBindings.Up) + " " + Key(KeyBindings.Left) + " " + Key(KeyBindings.Down) + " " + Key(KeyBindings.Right) + " or the arrow keys";
                }
            case 1:
                string tongue = input == InputKind.Controller ? "Press " + Pad(KeyBindings.Tongue)
                    : input == InputKind.Touch ? "Tap TONGUE"
                    : input == InputKind.Remote ? "Click the remote"
                    : "Press " + Key(KeyBindings.Tongue);
                return tongue + " to flick your tongue and catch a fly";
            case 2:
                string jump = input == InputKind.Controller ? "Press " + Pad(KeyBindings.Jump)
                    : input == InputKind.Touch ? "Tap JUMP"
                    : input == InputKind.Remote ? "Press a controller's jump button (or skip this one)"
                    : "Press Space";
                return jump + " to jump - it clears logs, snakes and thin ice";
            default:
                string dodge = input == InputKind.Controller ? "press " + Pad(KeyBindings.DodgeHop)
                    : input == InputKind.Touch ? "tap DODGE"
                    : input == InputKind.Remote ? "press Play/Pause"
                    : "press " + Key(KeyBindings.DodgeHop);
                return "Watch out for the bird! To dodge-hop out of its way, " + dodge;
        }
    }

    private static string PauseHint()
    {
        switch (CurrentInput)
        {
            case InputKind.Controller: return "Press " + Pad(KeyBindings.Pause);
            case InputKind.Touch: return "Tap II";
            case InputKind.Remote: return "Press Menu";
            default: return "Press Esc";
        }
    }

    // ---- the banner ----
    private void BuildTutorialBanner()
    {
        tutorialBanner = new GameObject("Tutorial Banner", typeof(RectTransform));
        tutorialBanner.transform.SetParent(root, false);
        var rt = tutorialBanner.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -96f);
        rt.sizeDelta = new Vector2(690f, 130f);
        var bg = tutorialBanner.AddComponent<Image>();
        bg.color = new Color(Card.r, Card.g, Card.b, 0.9f);
        StoryArt.Board(bg, 2.6f);
        bg.raycastTarget = false;

        tutorialStepText = Label(tutorialBanner.transform, "", 16, Accent, FontStyle.Bold, TextAnchor.UpperLeft);
        Place(tutorialStepText.rectTransform, new Vector2(28f, -17f), new Vector2(-160f, 22f));
        tutorialText = Label(tutorialBanner.transform, "", 24, Soft, FontStyle.Bold, TextAnchor.MiddleLeft);
        Place(tutorialText.rectTransform, new Vector2(28f, -39f), new Vector2(-160f, 70f));
        tutorialText.horizontalOverflow = HorizontalWrapMode.Wrap;
        tutorialText.verticalOverflow = VerticalWrapMode.Truncate; // (so long messages shrink to fit the board)
        tutorialText.resizeTextForBestFit = true;
        tutorialText.resizeTextMinSize = 14;
        tutorialText.resizeTextMaxSize = 24;
        foreach (Text t in new[] { tutorialStepText, tutorialText }) t.raycastTarget = false;

        tutorialSkip = MakeButton(tutorialBanner.transform, "Skip", 18, SkipTutorial, 110f, 44f);
        tutorialSkip.gameObject.name = "Tutorial Skip";
        LayoutElement skipLayout = tutorialSkip.GetComponent<LayoutElement>();
        if (skipLayout != null) Destroy(skipLayout);
        var srt = tutorialSkip.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(1f, 0.5f);
        srt.pivot = new Vector2(1f, 0.5f);
        srt.anchoredPosition = new Vector2(-24f, 0f);
        srt.sizeDelta = new Vector2(110f, 44f);
        tutorialSkip.gameObject.SetActive(!KeyBindings.IsTV); // remote players just do the steps (or Help > Skip)
        tutorialBanner.SetActive(false);
    }

    private static void Place(RectTransform rt, Vector2 topLeft, Vector2 size)
    {
        LayoutElement le = rt.GetComponent<LayoutElement>();
        if (le != null) Destroy(le);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeft;
        rt.sizeDelta = new Vector2(size.x - topLeft.x, size.y);
    }

    private Button pulsing;

    // Touch screens: the button for this step gently pulses.
    private void PulseTouchButton(Button button)
    {
        if (CurrentInput != InputKind.Touch) button = null;
        if (pulsing != null && pulsing != button) pulsing.transform.localScale = Vector3.one;
        pulsing = button;
        if (button != null) button.transform.localScale = Vector3.one * (1f + 0.08f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)));
    }

    // ---- one-time tips ----
    private static bool TipSeen(string id) { return PlayerPrefs.GetInt("FNL.tip." + id, 0) == 1; }

    private static void MarkTip(string id)
    {
        PlayerPrefs.SetInt("FNL.tip." + id, 1);
        PlayerPrefs.Save();
    }

    private void ShowTip(string id, string message)
    {
        MarkTip(id);
        Toast("Tip: " + message);
        toastUntil = Time.unscaledTime + 4.5f; // tips stay up a little longer than announcements
    }

    private void UpdateTips()
    {
        if (!TipsOn || Time.unscaledTime < nextTipCheck || Time.unscaledTime < toastUntil) return;
        nextTipCheck = Time.unscaledTime + 1f;
        float roundTime = Time.time - tipRoundStart;

        if (!TipSeen("logs") && Object.FindAnyObjectByType<DriftingLog>() != null)
        {
            ShowTip("logs", "Jump to hop over the rolling logs!");
            return;
        }
        if (roundTime < 4f) return; // let each round get going first
        int wallet = Shop.Wallet;
        if (!TipSeen("shop") && wallet >= CheapestShopItem())
        {
            ShowTip("shop", "You can afford something in the Shop! " + PauseHint() + " > Shop");
            return;
        }
        int rounds = PlayerPrefs.GetInt("FNL.tip.rounds", 0);
        if (!TipSeen("camera") && rounds >= 2 && roundTime > 8f)
        {
            InputKind input = CurrentInput;
            ShowTip("camera", "Try a new camera view: "
                + (input == InputKind.Controller ? "press the right stick in" : input == InputKind.Keyboard ? "press V" : "Settings > Game > Camera"));
            return;
        }
        if (!TipSeen("photo") && rounds >= 3 && roundTime > 10f && PhotoMode.Possible)
        {
            ShowTip("photo", "Looking good! " + PauseHint() + " > Photo to take a picture");
            return;
        }
        if (!TipSeen("clock") && rounds >= 5 && roundTime > 8f && !KeyBindings.IsTV)
        {
            ShowTip("clock", "Extras > Clock mode turns the pond into a living clock");
        }
    }

    // Counted at the start of each round (for the later tips).
    private void CountRoundForTips()
    {
        tipRoundStart = Time.time;
        PlayerPrefs.SetInt("FNL.tip.rounds", PlayerPrefs.GetInt("FNL.tip.rounds", 0) + 1);
    }

    private static int CheapestShopItem()
    {
        int cheapest = int.MaxValue;
        foreach (Shop.Item item in Shop.Items)
        {
            if (item.IsReward || Shop.IsMaxed(item)) continue;
            cheapest = Mathf.Min(cheapest, Shop.NextCost(item));
        }
        return cheapest;
    }

    // ---- the Help tab ----
    private GameObject BuildHelpTab(Transform parent)
    {
        GameObject page = TabPage(parent, "Help");
        RectTransform rt = page.GetComponent<RectTransform>();

        Label(rt, "HOW TO PLAY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label(rt, "Eat flies to score and grow the pond - each level needs more flies. Don't let the bird catch you! "
                  + "Flies also fill your wallet for the Shop, and every achievement unlocks a reward.", 19, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);

        Text controlsTitle = Label(rt, "", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        Text controls = Label(rt, "", 19, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        controls.gameObject.name = "Help Controls";
        refreshers.Add(() =>
        {
            InputKind input = CurrentInput;
            controlsTitle.text = "CONTROLS  <size=15>(" + (input == InputKind.Controller ? Controllers.Name(Controllers.Kind)
                : input == InputKind.Touch ? "touch screen" : input == InputKind.Remote ? "Siri Remote" : "keyboard") + ")</size>";
            controls.text = HelpControls(input);
        });

        Label(rt, "WATCH OUT FOR", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label(rt, "The bird swoops at you - dodge-hop away.  Snakes, foxes and thin ice - jump over them.  "
                  + "Rolling logs (from The Swamp) - jump.  The pike's ring in Lily Pad Lake - get out of it.  "
                  + "Bees aren't food!", 19, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        Label(rt, "POWER-UPS", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label(rt, "Golden fly: +5.  Speed boost: hop faster.  Shield: the bird bounces off.  Eat flies quickly for combos.",
              19, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);

        RectTransform row = Row("Help Buttons", rt, 10f);
        Button again = MakeButton(row, "Play the tutorial again", 20, () =>
        {
            RestartTutorial();
            Toast(GameState.Current != null && GameState.Current.IsPlaying ? "Tutorial: back in the game!" : "The tutorial starts next round");
        }, 300f, 52f);
        again.gameObject.name = "Help Tutorial Again";
        Button skip = MakeButton(row, "Skip the tutorial", 20, () => { SkipTutorial(); Toast("Tutorial skipped"); }, 240f, 52f);
        skip.gameObject.name = "Help Tutorial Skip";
        refreshers.Add(() => skip.gameObject.SetActive(!TutorialDone));
        ToggleRow(rt, "Show tips (one-time hints about new things)", () => TipsOn, on => TipsOn = on);
        return page;
    }

    private static string HelpControls(InputKind input)
    {
        switch (input)
        {
            case InputKind.Controller:
                return Controllers.HowToPlay(Controllers.Kind).Replace("     ", "\n");
            case InputKind.Touch:
                return "Hop: hold your finger where you want to go\nTONGUE: catch a fly\nJUMP: over hazards\nDODGE: quick leap away (recharges)\nII: pause";
            case InputKind.Remote:
                return "Hop: swipe and hold on the touch surface\nClick: flick your tongue\nPlay/Pause: dodge-hop\nMenu: pause";
            default:
                return "Hop: " + Key(KeyBindings.Up) + " " + Key(KeyBindings.Left) + " " + Key(KeyBindings.Down) + " " + Key(KeyBindings.Right) + " or the arrow keys\n"
                       + "Tongue: " + Key(KeyBindings.Tongue) + "     Jump: Space or " + Key(KeyBindings.Jump)
                       + "     Dodge: " + Key(KeyBindings.DodgeHop) + "\n"
                       + "Laser (shop): " + Key(KeyBindings.Laser) + "     Pause: Esc or " + Key(KeyBindings.Pause) + "     Camera view: V     Photo: C\n"
                       + "(change keys in Controls)";
        }
    }
}
