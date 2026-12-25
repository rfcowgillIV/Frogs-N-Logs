using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// FrogsUIParty (added Dec 2026): the menus for playing together (Party.cs).
//   - the line-up: who's playing, and what do they look like?
//   - what shall we play: team up, versus or the fair games, and where
//   - during a round: a score card for everyone, name tags, and little words that float up
//   - how everyone did
public partial class FrogsUI
{
    // The cards' spacing across the screen (Party.PoseCamera stands the frogs over them).
    public const float CardPitch = 0.238f;

    private GameObject lineUp, pickPanel, partyOver, chips, tagLayer;
    private GameObject pickGo, againButton;
    private bool partySolo;                 // just you at the fair: no line-up needed
    private static bool pickOnNextLoad;

    private class PlayerCard
    {
        public GameObject root, empty, full;
        public Text who, look, hat, device, ready;
        public Image band, readyImage;
        public Button join, robot;
        public readonly List<GameObject> arrows = new List<GameObject>();
    }
    private readonly PlayerCard[] cards = new PlayerCard[FrogState.Most];
    private Text lineUpHint;
    private Button lineUpNext;
    private float everyoneReadyAt = -1f;
    private int joinedFrame;

    public bool PartyMenuShowing { get { return (lineUp != null && lineUp.activeSelf) || (pickPanel != null && pickPanel.activeSelf) || (partyOver != null && partyOver.activeSelf); } }

    // ------------------------------------------------------------ opening and closing

    private void BuildParty()
    {
        BuildLineUp();
        BuildPick();
        BuildPartyOver();
        BuildChips();
        BuildOnline(); // (FrogsUIOnline.cs)
    }

    // "Play together" on the title screen.
    public void OpenParty()
    {
        if (Party.Instance == null || GameState.Current == null || GameState.Current.HasStarted) return;
        if (Online.Available) ShowTogether(); else OpenPartyHere();
    }

    public void OpenPartyHere()
    {
        if (Party.Instance == null || GameState.Current == null || GameState.Current.HasStarted) return;
        togetherPanel.SetActive(false);
        partySolo = false;
        Party.Instance.Open();
        ShowLineUp();
    }

    // "Fair games": straight to the booths, on your own (friends can still join from there).
    public void OpenFair()
    {
        if (Party.Instance == null || GameState.Current == null || GameState.Current.HasStarted) return;
        partySolo = true;
        Party.Instance.Open();
        Party.Mode = PartyMode.Fair;
        PartySeat me = Party.Join(new PartyPad(PartyPad.Kind.Solo));
        me.Outfit = OutfitLikeMe();
        me.Hat = Shop.EquippedHat;
        me.Ready = true;
        Party.Instance.DressAll();
        ShowPick();
    }

    // The party outfit closest to what you're wearing already.
    private static int OutfitLikeMe()
    {
        Hero h = Heroes.Picked;
        for (int i = 0; i < Party.Outfits.Length; i++) if (h != Hero.Frog && Party.Outfits[i].hero == h) return i;
        Shop.Item skin = Shop.Find(Shop.EquippedSkin);
        if (skin != null && skin.coat != null) for (int i = 0; i < Party.Outfits.Length; i++) if (Party.Outfits[i].coat == skin.coat) return i;
        if (skin == null || skin.tint == Color.white) return 0;
        int best = 0;
        float near = 99f;
        for (int i = 0; i < Party.Outfits.Length; i++)
        {
            if (Party.Outfits[i].hero != Hero.Frog || Party.Outfits[i].coat != null || i == 0) continue;
            Color a = Party.Outfits[i].tint, b = skin.tint;
            float d = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            if (d < near) { near = d; best = i; }
        }
        return best;
    }

    private void ShowLineUp()
    {
        titlePanel.SetActive(false);
        pickPanel.SetActive(false);
        lineUp.SetActive(true);
        if (toastText != null) toastText.gameObject.SetActive(false);
        everyoneReadyAt = -1f;
        joinedFrame = Time.frameCount;
        GameState.MenuOpen = true;
        foreach (PartySeat s in Party.Seats) if (!s.Robot) s.Ready = false;
        RefreshLineUp();
    }

    private void ShowPick()
    {
        titlePanel.SetActive(false);
        lineUp.SetActive(false);
        pickPanel.SetActive(true);
        GameState.MenuOpen = true;
        focusMemory.Remove(pickPanel.transform);
        RefreshAll();
    }

    private void ClosePartyMenus()
    {
        lineUp.SetActive(false);
        pickPanel.SetActive(false);
        if (Party.Instance != null) Party.Instance.Close();
        ShowTitle(true);
        RefreshAll();
    }

    // Called when the level has loaded: carry on with the same players?
    private bool ResumeParty()
    {
        if (!Party.Resuming || Party.Instance == null) return false;
        ShowTitle(false);
        if (Online.Guest)
        {
            // Ready for whatever the host has in mind.
            Party.Instance.Resume(false);
            FollowLineUp(true);
            Online.Loaded();
            return true;
        }
        bool wait = !pickOnNextLoad && Online.Hosting && Online.Friends.Count > 0;
        Party.Instance.Resume(!pickOnNextLoad && !wait);
        if (wait) StartCoroutine(GoWhenEveryoneLoaded());
        if (pickOnNextLoad) ShowPick();
        pickOnNextLoad = false;
        return true;
    }

    // ------------------------------------------------------------ the line-up

    private void BuildLineUp()
    {
        lineUp = Panel("Line-up", root, new Color(0f, 0f, 0f, 0f));
        Stretch(lineUp);
        lineUp.GetComponent<Image>().raycastTarget = false;
        Text title = Label(lineUp.transform, "WHO'S PLAYING?", 50, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Pin(title, 0.5f, 1f, new Vector2(0f, -52f), new Vector2(-240f, 64f));
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.10f, 0.06f, 0.02f, 0.9f);
        lineUpHint = Label(lineUp.transform, "", 22, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        Pin(lineUpHint, 0.5f, 1f, new Vector2(0f, -104f), new Vector2(-80f, 60f));
        lineUpHint.gameObject.AddComponent<Outline>().effectColor = new Color(0.10f, 0.06f, 0.02f, 0.9f);
        refreshers.Add(() =>
        {
            // (Clear of the Back and Next buttons on a phone held upright.)
            title.rectTransform.anchoredPosition = new Vector2(0f, ScreenLayout.IsPortrait ? -128f : -52f);
            lineUpHint.rectTransform.anchoredPosition = new Vector2(0f, ScreenLayout.IsPortrait ? -196f : -106f);
        });

        Button back = MakeButton(lineUp.transform, "Back", 24, ClosePartyMenus, 130f, 60f);
        Corner(back, new Vector2(0f, 1f), new Vector2(20f, -20f));
        lineUpNext = MakeButton(lineUp.transform, "Next", 28, () => { if (People() > 0) ShowPick(); }, 170f, 68f);
        Corner(lineUpNext, new Vector2(1f, 1f), new Vector2(-20f, -20f));
        lineUpNext.GetComponent<Image>().color = Accent;
        lineUpNext.GetComponentInChildren<Text>().color = Ink;

        for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);
        lineUp.SetActive(false);
    }

    private static void Pin(Text t, float x, float y, Vector2 at, Vector2 size)
    {
        Destroy(t.GetComponent<LayoutElement>());
        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(0f, y);
        rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = at;
        rt.sizeDelta = size;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = t.fontSize;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private static void Corner(Button b, Vector2 corner, Vector2 at)
    {
        var rt = b.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.anchoredPosition = at;
    }

    // Something placed inside a card, by fractions of its height.
    private static void Slot(RectTransform rt, float left, float right, float bottom, float top)
    {
        rt.anchorMin = new Vector2(left, bottom);
        rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        LayoutElement le = rt.GetComponent<LayoutElement>();
        if (le != null) Destroy(le);
    }

    private Text CardText(Transform parent, int size, Color color, FontStyle style, float left, float right, float bottom, float top)
    {
        Text t = Label(parent, "", size, color, style, TextAnchor.MiddleCenter);
        Slot(t.rectTransform, left, right, bottom, top);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = size;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    private PlayerCard BuildCard(int i)
    {
        var c = new PlayerCard { root = Panel("Player card " + (i + 1), lineUp.transform, Card) };
        var rt = c.root.GetComponent<RectTransform>();
        float x = 0.5f + (i - 1.5f) * CardPitch, half = CardPitch * 0.475f;
        rt.anchorMin = new Vector2(x - half, 0.025f);
        rt.anchorMax = new Vector2(x + half, 0.40f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        StoryArt.Board(c.root.GetComponent<Image>(), 2.1f);

        c.full = new GameObject("Full", typeof(RectTransform));
        c.full.transform.SetParent(c.root.transform, false);
        Stretch(c.full);
        c.band = Panel("Band", c.full.transform, Color.white).GetComponent<Image>();
        StoryArt.Rounded(c.band);
        c.band.raycastTarget = false;
        Slot(c.band.rectTransform, 0.10f, 0.90f, 0.77f, 0.92f);
        c.who = CardText(c.full.transform, 26, Ink, FontStyle.Bold, 0.12f, 0.88f, 0.77f, 0.92f);
        c.look = CardText(c.full.transform, 23, Soft, FontStyle.Bold, 0.22f, 0.78f, 0.57f, 0.74f);
        Arrow(c.full.transform, "<", 0.07f, 0.23f, 0.57f, 0.74f, () => ChangeOutfit(i, -1), c);
        Arrow(c.full.transform, ">", 0.77f, 0.93f, 0.57f, 0.74f, () => ChangeOutfit(i, 1), c);
        c.hat = CardText(c.full.transform, 19, Muted, FontStyle.Normal, 0.22f, 0.78f, 0.40f, 0.55f);
        Arrow(c.full.transform, "<", 0.07f, 0.23f, 0.40f, 0.55f, () => ChangeHat(i, -1), c);
        Arrow(c.full.transform, ">", 0.77f, 0.93f, 0.40f, 0.55f, () => ChangeHat(i, 1), c);
        c.device = CardText(c.full.transform, 17, Muted, FontStyle.Italic, 0.08f, 0.92f, 0.27f, 0.39f);
        Button ready = MakeButton(c.full.transform, "", 22, () => PressReady(i), 0f, 0f);
        Slot(ready.GetComponent<RectTransform>(), 0.12f, 0.88f, 0.08f, 0.26f);
        c.ready = ready.GetComponentInChildren<Text>();
        Fit(c.ready, 22);
        c.readyImage = ready.GetComponent<Image>();

        c.empty = new GameObject("Empty", typeof(RectTransform));
        c.empty.transform.SetParent(c.root.transform, false);
        Stretch(c.empty);
        Text hop = CardText(c.empty.transform, 23, Soft, FontStyle.Bold, 0.08f, 0.92f, 0.62f, 0.92f);
        refreshers.Add(() => hop.text = i == 0 ? "Who's first?" : "Room for one more!");
        c.join = MakeButton(c.empty.transform, "", 20, () => JoinByHand(), 0f, 0f);
        Slot(c.join.GetComponent<RectTransform>(), 0.10f, 0.90f, 0.36f, 0.58f);
        Text joinText = c.join.GetComponentInChildren<Text>();
        Fit(joinText, 20);
        refreshers.Add(() => joinText.text = TouchScreen.Present ? "Tap to join" : "Join with mouse");
        c.robot = MakeButton(c.empty.transform, "Add a robot", 20, AddRobot, 0f, 0f);
        Slot(c.robot.GetComponent<RectTransform>(), 0.10f, 0.90f, 0.10f, 0.32f);
        Fit(c.robot.GetComponentInChildren<Text>(), 20);
        return c;
    }

    private static void Fit(Text t, int size)
    {
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 9;
        t.resizeTextMaxSize = size;
        t.rectTransform.offsetMin = new Vector2(8f, 2f);
        t.rectTransform.offsetMax = new Vector2(-8f, -2f);
    }

    private void Arrow(Transform parent, string mark, float left, float right, float bottom, float top, System.Action press, PlayerCard card)
    {
        Button b = MakeButton(parent, mark, 24, press, 0f, 0f);
        Slot(b.GetComponent<RectTransform>(), left, right, bottom, top);
        card.arrows.Add(b.gameObject);
    }

    private static PartySeat SeatAt(int i) { return i < Party.Seats.Count ? Party.Seats[i] : null; }

    private static int People()
    {
        int n = 0;
        foreach (PartySeat s in Party.Seats) if (!s.Robot) n++;
        return n;
    }

    private void JoinByHand()
    {
        if (Party.Has(PartyPad.Kind.Touch)) { Toast("One player at a time on the " + (TouchScreen.Present ? "screen" : "mouse")); return; }
        Party.Join(new PartyPad(PartyPad.Kind.Touch));
        RefreshLineUp();
    }

    private void AddRobot()
    {
        if (Party.Join(new PartyPad(PartyPad.Kind.Robot)) != null) RefreshLineUp();
    }

    private static readonly List<int> padIds = new List<int>();

    private bool Seated(PartyPad.Kind kind, int id)
    {
        foreach (PartySeat s in Party.Seats) if (s.Pad.Type == kind && s.Pad.Id == id) return true;
        return false;
    }

    private void UpdateLineUp()
    {
        if (Online.Guest) { UpdateFriendLineUp(); return; }
        bool changed = false;
        // Somebody new?
        if (Time.frameCount > joinedFrame + 1)
        {
            Controllers.PadIds(padIds);
            foreach (int id in padIds)
            {
                if (Seated(PartyPad.Kind.Controller, id)) continue;
                if (Controllers.PadDown(id, Controllers.Button.South) || Controllers.PadDown(id, Controllers.Button.Start))
                    changed |= Party.Join(new PartyPad(PartyPad.Kind.Controller, id)) != null;
                else if (Controllers.PadDown(id, Controllers.Button.East) && Party.Seats.Count == 0) { ClosePartyMenus(); return; }
            }
            if (!Party.Has(PartyPad.Kind.LeftKeys) && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyBindings.Get(KeyBindings.Tongue))))
                changed |= Party.Join(new PartyPad(PartyPad.Kind.LeftKeys)) != null;
            else if (!Party.Has(PartyPad.Kind.RightKeys) && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                changed |= Party.Join(new PartyPad(PartyPad.Kind.RightKeys)) != null;
        }
        if (changed) { joinedFrame = Time.frameCount; RefreshLineUp(); return; } // (the press that joined isn't also "ready")

        foreach (PartySeat s in Party.Seats.ToArray())
        {
            if (s.Robot || s.Pad.Type == PartyPad.Kind.Touch || s.Pad.Type == PartyPad.Kind.Online) continue;
            if (s.Pad.Type == PartyPad.Kind.Controller && !Controllers.PadThere(s.Pad.Id)) { Party.Leave(s); changed = true; continue; }
            if (!s.Ready)
            {
                Vector2 step = s.Pad.Step();
                if (step.x != 0f) { Party.NextOutfit(s, (int)step.x); changed = true; }
                else if (step.y != 0f) { Party.NextHat(s, step.y > 0f ? 1 : -1); changed = true; }
            }
            if (s.Pad.Yes && !s.Ready) { s.Ready = true; AudioDirector.PlayRandom(0.6f, "Ribbit1", "Ribbit2", "Ribbit3"); changed = true; }
            else if (s.Pad.No) { if (s.Ready) s.Ready = false; else Party.Leave(s); changed = true; }
            if (s.Pad.Type == PartyPad.Kind.Controller)
            {
                if (Controllers.PadDown(s.Pad.Id, Controllers.Button.North)) { AddRobot(); changed = true; }
                else if (Controllers.PadDown(s.Pad.Id, Controllers.Button.West))
                {
                    PartySeat robot = Party.Seats.FindLast(r => r.Robot);
                    if (robot != null) { Party.Leave(robot); changed = true; }
                }
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { ClosePartyMenus(); return; }
        if (changed) RefreshLineUp();

        bool all = People() > 0;
        foreach (PartySeat s in Party.Seats) all &= s.Ready;
        if (!all) everyoneReadyAt = -1f;
        else if (everyoneReadyAt < 0f) everyoneReadyAt = Time.unscaledTime;
        else if (Time.unscaledTime - everyoneReadyAt > 0.7f) ShowPick();
    }

    private static string JoinHint
    {
        get
        {
            return KeyBindings.IsTV ? "Press the bottom button on a controller to join"
                : "Join with a controller's bottom button, the " + KeyBindings.KeyName(KeyBindings.Get(KeyBindings.Tongue)) + " key, or Enter";
        }
    }

    private void RefreshLineUp()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            PlayerCard c = cards[i];
            PartySeat s = SeatAt(i);
            c.full.SetActive(s != null);
            c.empty.SetActive(s == null);
            // (Only the next empty card has the buttons, so it's clear where you'll go.)
            c.join.gameObject.SetActive(i == Party.Seats.Count && !Online.Guest && !Party.Has(PartyPad.Kind.Touch)); // (one mouse, one player)
            c.robot.gameObject.SetActive(i == Party.Seats.Count && i > 0 && !Online.Guest);
            CanvasGroup g = c.root.GetComponent<CanvasGroup>();
            if (g == null) g = c.root.AddComponent<CanvasGroup>();
            g.alpha = i <= Party.Seats.Count ? 1f : 0.55f;
            if (s == null) continue;
            Party.Outfit o = Party.Outfits[s.Outfit];
            c.band.color = o.colour;
            c.who.text = Who(i, false);
            foreach (GameObject arrow in c.arrows) arrow.SetActive(Ours(i));
            c.look.text = o.name;
            Shop.Item hat = Shop.Find(s.Hat);
            c.hat.text = hat != null ? hat.name : "No hat";
            c.device.text = s.Robot ? "bzzt. ribbit." : Online.Guest ? (i == Online.MySeat ? "That's you!" : i == 0 ? "The host" : "Playing too") : s.Pad.Name;
            c.ready.transform.parent.GetComponent<Button>().interactable = Ours(i);
            c.ready.text = s.Robot ? (Online.Guest ? "Beep." : "Send home") : s.Ready ? "Ready!" : !Ours(i) ? "Dressing up..." : Online.Guest ? "I'm ready" : s.Pad.Type == PartyPad.Kind.Touch ? "I'm ready" : s.Pad.Type == PartyPad.Kind.Controller
                ? Controllers.ButtonName(Controllers.Button.South, Controllers.PadKind(s.Pad.Id)) + " when ready" : s.Pad.ButtonFor(KeyBindings.Tongue) + " when ready";
            SetSelected(c.readyImage, s.Ready && !s.Robot);
        }
        lineUpHint.text = Online.Guest ? FriendHint() : Online.Friends.Count > 0 && Party.Seats.Count == 0 ? "Your friend's here! Now you hop in.\n" + JoinHint : Party.Seats.Count >= FrogState.Most ? "That's a full pond! Everybody ready?"
            : KeyBindings.IsTV ? JoinHint
            : JoinHint + (Party.Seats.Count > 0 ? "\nLeft / right: change your look     Up / down: hats" : "");
        lineUpNext.gameObject.SetActive(People() > 0 && !Online.Guest);
        RefreshCodeBoard();
    }

    // ------------------------------------------------------------ what shall we play?

    private void BuildPick()
    {
        pickPanel = Panel("What shall we play", root, new Color(0f, 0f, 0f, 0.42f));
        Stretch(pickPanel);
        Backdrop(pickPanel);
        RectTransform card = CardColumn("Pick Card", pickPanel.transform, 880f, 38f, 12f);
        Text title = Label(card, "What shall we play?", 44, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Text who = Label(card, "", 20, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
        refreshers.Add(() =>
        {
            if (!Party.Active) return;
            title.text = partySolo ? "Fair games" : "What shall we play?";
            var names = new List<string>();
            for (int i = 0; i < Party.Seats.Count; i++)
                names.Add("<color=#" + ColorUtility.ToHtmlStringRGB(Party.ColourOf(i)) + "><b>" + (Party.Seats[i].Robot ? "Robot" : partySolo ? "You" : "P" + (i + 1)) + "</b></color> " + Party.OutfitOf(i).name);
            who.text = string.Join("     ", names.ToArray());
        });

        // Which buttons are whose.
        Text keys = Label(card, "", 17, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        refreshers.Add(() =>
        {
            if (!Party.Active) return;
            var lines = new List<string>();
            for (int i = 0; i < Party.Seats.Count; i++)
            {
                PartyPad pad = Party.Seats[i].Pad;
                if (pad.Type != PartyPad.Kind.LeftKeys && pad.Type != PartyPad.Kind.RightKeys && pad.Type != PartyPad.Kind.Controller) continue;
                lines.Add("<color=#" + ColorUtility.ToHtmlStringRGB(Party.ColourOf(i)) + ">P" + (i + 1) + "</color>  " + pad.ButtonFor(KeyBindings.Tongue) + " tongue,  " + pad.ButtonFor(KeyBindings.Jump) + " jump,  " + pad.ButtonFor(KeyBindings.DodgeHop) + " dodge");
            }
            string gap = ScreenLayout.IsPortrait ? "\n" : "        ", text = "";
            for (int i = 0; i < lines.Count; i++) text += (i == 0 ? "" : !ScreenLayout.IsPortrait && i % 2 == 0 ? "\n" : gap) + lines[i];
            keys.text = text;
            keys.gameObject.SetActive(text != "");
        });

        RectTransform modes = Row("Modes", card, 12f);
        portraitRows.Add(modes);
        refreshers.Add(() => { SetRowVertical(modes, ScreenLayout.IsPortrait); modes.gameObject.SetActive(!partySolo); });
        string[] what = { "Team up", "Versus", "Fair games" };
        for (int i = 0; i < 3; i++)
        {
            PartyMode mode = (PartyMode)i;
            Button b = MakeButton(modes, what[i], 28, () => { Party.Mode = mode; RefreshAll(); }, 252f, 62f);
            b.gameObject.name = "Mode " + mode;
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, Party.Mode == mode));
        }
        Text about = Label(card, "", 20, Muted, FontStyle.Italic, TextAnchor.MiddleCenter);
        refreshers.Add(() => about.text = Party.Mode == PartyMode.TeamUp ? "One big fly jar, and the whole adventure. If a friend's in a bubble, pop it!"
            : Party.Mode == PartyMode.Versus ? "Two minutes, most flies wins. Lick a rival to yoink a fly!"
            : FairGame.Rules[(int)Party.Game].Replace("\n", " "));

        // Where: a button for every place.
        Text where = Label(card, "", 18, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
        refreshers.Add(() => { where.text = Party.Mode == PartyMode.TeamUp ? "START AT" : "WHERE?"; where.gameObject.SetActive(Party.Mode != PartyMode.Fair); });
        var gridGo = new GameObject("Places", typeof(RectTransform));
        gridGo.transform.SetParent(card, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.spacing = new Vector2(6f, 6f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.childAlignment = TextAnchor.MiddleCenter;
        var gridLayout = gridGo.AddComponent<LayoutElement>();
        refreshers.Add(() =>
        {
            gridGo.SetActive(Party.Mode != PartyMode.Fair);
            int cols = ScreenLayout.IsPortrait ? 4 : 7, rows = Mathf.CeilToInt((WorldStyles.Count - 1) / (float)cols);
            grid.constraintCount = cols;
            grid.cellSize = new Vector2(ScreenLayout.IsPortrait ? 178f : 108f, 48f);
            gridLayout.preferredHeight = rows * 48f + (rows - 1) * 6f;
        });
        string[] shortNames = { "Pond", "Swamp", "Night", "Lake", "Autumn", "Winter" };
        for (int i = 1; i <= WorldStyles.Count; i++)
        {
            if (i == WorldStyles.Fair) continue;
            int level = i;
            string called = level <= shortNames.Length ? shortNames[level - 1] : WorldStyles.For(level).shortName;
            Button b = MakeButton(gridGo.transform, called, 17, () => { Party.Place = level; RefreshAll(); }, 0f, 0f);
            b.gameObject.name = "Place " + level;
            Image img = b.GetComponent<Image>();
            Text t = b.GetComponentInChildren<Text>();
            refreshers.Add(() =>
            {
                // (Every pond is open for a versus; the long way home opens up as you get there.)
                bool open = LevelProgress.IsUnlocked(level) || (Party.Mode == PartyMode.Versus && level <= WorldStyles.ChapterOneLevels);
                b.interactable = open;
                if (!open && Party.Place == level) Party.Place = 1;
                t.color = open ? Soft : Muted * 0.75f;
                SetSelected(img, open && Party.Place == level);
            });
        }

        // The booths.
        RectTransform booths = Row("Booths", card, 12f);
        portraitRows.Add(booths);
        refreshers.Add(() => { SetRowVertical(booths, ScreenLayout.IsPortrait); booths.gameObject.SetActive(Party.Mode == PartyMode.Fair); });
        for (int i = 0; i < 3; i++)
        {
            FairGame.Kind game = (FairGame.Kind)i;
            Button b = MakeButton(booths, "", 23, () => { Party.Game = game; RefreshAll(); }, 252f, 92f);
            b.gameObject.name = "Booth " + game;
            Image img = b.GetComponent<Image>();
            Text t = b.GetComponentInChildren<Text>();
            t.supportRichText = true;
            refreshers.Add(() =>
            {
                float best = FairGame.Best(game);
                FairGame.Medal m = FairGame.MedalFor(game, best);
                t.text = FairGame.Titles[(int)game] + "\n<size=16><color=#" + (m == FairGame.Medal.None ? "DCC08E>" : MedalHex(m) + ">" + m + ":  ")
                         + (best > 0f ? FairGame.Say(game, best) : "not played yet") + "</color></size>";
                SetSelected(img, Party.Game == game);
            });
        }
        Text marks = Label(card, "", 17, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        refreshers.Add(() => { marks.text = FairGame.MarksText(Party.Game); marks.gameObject.SetActive(Party.Mode == PartyMode.Fair); });

        RectTransform diff = Row("Party difficulty", card, 8f);
        foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
        {
            Difficulty captured = d;
            Button b = MakeButton(diff, d.ToString(), 19, () => GameSettings.Difficulty = captured, 124f, 42f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.Difficulty == captured));
        }

        RectTransform bottom = Row("Pick Buttons", card, 14f);
        Button go = MakeButton(bottom, "GO!", 34, StartParty, 220f, 74f);
        go.GetComponent<Image>().color = Accent;
        go.GetComponentInChildren<Text>().color = Ink;
        pickGo = go.gameObject;
        Button players = MakeButton(bottom, "", 22, () => { if (partySolo) FriendsToo(); else ShowLineUp(); }, 200f, 74f);
        Text playersText = players.GetComponentInChildren<Text>();
        refreshers.Add(() => playersText.text = partySolo ? "Add friends" : "Change players");
        MakeButton(bottom, "Back to title", 22, ClosePartyMenus, 180f, 74f);
        pickPanel.SetActive(false);
    }

    private static string MedalHex(FairGame.Medal m) { return m == FairGame.Medal.Gold ? "FFD152" : m == FairGame.Medal.Silver ? "DDE6F0" : m == FairGame.Medal.Bronze ? "E0A070" : "DCC08E"; }

    // From a game on your own to a party.
    private void FriendsToo()
    {
        partySolo = false;
        foreach (PartySeat s in Party.Seats.ToArray()) Party.Leave(s);
        ShowLineUp();
    }

    public void StartParty()
    {
        if (Party.Instance == null || Party.Seats.Count == 0) return;
        pickPanel.SetActive(false);
        lineUp.SetActive(false);
        GameState.MenuOpen = false;
        Party.Instance.Go();
    }

    // ------------------------------------------------------------ while you play

    private class Chip { public GameObject root; public Text who, count, note; public Image band, meter; public RectTransform fill; }
    private readonly Chip[] chip = new Chip[FrogState.Most];
    private readonly Text[] tags = new Text[FrogState.Most];

    private class Floaty { public Text text; public FrogState frog; public float born; public Vector3 from; }
    private readonly List<Floaty> floaties = new List<Floaty>();

    private void BuildChips()
    {
        tagLayer = new GameObject("Name tags", typeof(RectTransform));
        tagLayer.transform.SetParent(root, false);
        tagLayer.transform.SetSiblingIndex(0);
        Stretch(tagLayer);
        for (int i = 0; i < tags.Length; i++)
        {
            Text t = Label(tagLayer.transform, "", 21, Color.white, FontStyle.Bold, TextAnchor.LowerCenter);
            Destroy(t.GetComponent<LayoutElement>());
            t.name = "Tag " + (i + 1);
            t.rectTransform.sizeDelta = new Vector2(160f, 28f);
            t.rectTransform.pivot = new Vector2(0.5f, 0f);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.03f, 0.01f, 0.95f);
            o.effectDistance = new Vector2(1.6f, -1.6f);
            tags[i] = t;
            t.gameObject.SetActive(false);
        }

        chips = new GameObject("Score cards", typeof(RectTransform));
        chips.transform.SetParent(hud.transform, false);
        Stretch(chips);
        for (int i = 0; i < chip.Length; i++)
        {
            var c = chip[i] = new Chip { root = Panel("Score card " + (i + 1), chips.transform, new Color(0.17f, 0.10f, 0.05f, 0.86f)) };
            Image back = c.root.GetComponent<Image>();
            back.raycastTarget = false;
            StoryArt.Rounded(back);
            c.band = Panel("Band", c.root.transform, Color.white).GetComponent<Image>();
            c.band.raycastTarget = false;
            StoryArt.Rounded(c.band);
            Slot(c.band.rectTransform, 0.02f, 0.10f, 0.08f, 0.92f);
            c.who = CardText(c.root.transform, 17, Soft, FontStyle.Bold, 0.13f, 0.97f, 0.60f, 0.96f);
            c.who.alignment = TextAnchor.MiddleLeft;
            c.count = CardText(c.root.transform, 32, Color.white, FontStyle.Bold, 0.13f, 0.97f, 0.06f, 0.64f);
            c.count.alignment = TextAnchor.MiddleLeft;
            c.note = CardText(c.root.transform, 17, Gold, FontStyle.Bold, 0.42f, 0.97f, 0.10f, 0.60f);
            c.note.alignment = TextAnchor.MiddleRight;
            GameObject track = Panel("Meter", c.root.transform, new Color(0f, 0f, 0f, 0.4f));
            c.meter = track.GetComponent<Image>();
            c.meter.raycastTarget = false;
            Slot(track.GetComponent<RectTransform>(), 0.13f, 0.96f, 0.05f, 0.14f);
            GameObject fill = Panel("Fill", track.transform, Color.white);
            fill.GetComponent<Image>().raycastTarget = false;
            c.fill = fill.GetComponent<RectTransform>();
            c.fill.anchorMin = Vector2.zero;
            c.fill.anchorMax = Vector2.one;
            c.fill.offsetMin = c.fill.offsetMax = Vector2.zero;
        }
        chips.SetActive(false);
    }

    private int chipsShaped = -1;

    private void ShapeChips(int n)
    {
        bool thumbs = dodgeButton != null && dodgeButton.gameObject.activeSelf;
        int shape = n * 4 + (ScreenLayout.IsPortrait ? 1 : 0) + (thumbs ? 2 : 0);
        if (shape == chipsShaped) return;
        chipsShaped = shape;
        bool tall = ScreenLayout.IsPortrait;
        float w = tall ? 166f : 190f, h = tall ? 62f : 66f, gap = 10f, x = 0f, y = 14f;
        if (thumbs)
        {
            // Clear of the TONGUE and DODGE buttons: over to the left, or above them.
            float half = root.rect.width * 0.5f, right = n * (w + gap) * 0.5f, edge = half - 330f;
            if (right - (half - 20f - right) <= edge) x = Mathf.Min(0f, edge - right);
            else y = 300f;
        }
        for (int i = 0; i < chip.Length; i++)
        {
            var rt = chip[i].root.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + (i - (n - 1) * 0.5f) * (w + gap), y);
            chip[i].root.SetActive(i < n);
        }
    }

    // Returns true while the line-up is showing (it has its own controls).
    private bool UpdateParty()
    {
        if (lineUp != null && lineUp.activeSelf) { UpdateLineUp(); UpdateTags(); return true; }
        UpdateTags();
        UpdateFloaties();
        bool show = Party.Active && hud.activeSelf;
        if (chips.activeSelf != show) { chips.SetActive(show); chipsShaped = -1; }
        ShowTouchButtons(!Party.Active || Party.Has(PartyPad.Kind.Touch) || (Party.Has(PartyPad.Kind.Solo) && TouchScreen.Present));
        if (!show) return PartyMenuShowing;
        ShapeChips(Frogs.All.Count);
        FairGame fair = FairGame.Active;
        int most = 0;
        foreach (FrogState f in Frogs.All) most = Mathf.Max(most, f.Flies);
        for (int i = 0; i < Frogs.All.Count && i < chip.Length; i++)
        {
            Chip c = chip[i];
            FrogState f = Frogs.All[i];
            Color colour = Party.ColourOf(i);
            c.band.color = colour;
            c.who.text = Who(i, true) + "  " + Party.OutfitOf(i).name;
            c.who.color = Color.Lerp(colour, Color.white, 0.35f);
            c.count.text = fair == null ? f.Flies.ToString() : Online.Guest ? Online.Card(i) : fair.ScoreText(i);
            c.note.text = f.Bubbled ? (Party.TeamUp ? "Pop me!" : "...") : Party.Versus && f.Flies == most && most > 0 && !Party.Draw ? "1st" : f.Boosted ? "Zoom!" : f.ShieldActive ? "Shield" : "";
            bool metered = f.Meter >= 0f && !f.Bubbled;
            if (c.meter.gameObject.activeSelf != metered) c.meter.gameObject.SetActive(metered);
            if (metered)
            {
                c.fill.anchorMax = new Vector2(Mathf.Clamp01(f.Meter), 1f);
                c.fill.GetComponent<Image>().color = f.Meter < 0.28f ? new Color(1f, 0.4f, 0.25f) : World.MeterColor;
            }
        }
        return PartyMenuShowing;
    }

    private void ShowTouchButtons(bool show)
    {
        if (KeyBindings.IsTV || dodgeButton == null || dodgeButton.gameObject.activeSelf == show) return;
        dodgeButton.gameObject.SetActive(show);
        tongueButton.gameObject.SetActive(show);
        jumpButton.gameObject.SetActive(show);
    }

    private bool OnScreen(Vector3 world, out Vector2 at)
    {
        at = Vector2.zero;
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(world);
        if (v.z < 0f) return false;
        Rect r = root.rect;
        // (the safe area may be smaller than the screen)
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, new Vector2(v.x * Screen.width, v.y * Screen.height), null, out local)) return false;
        at = local - r.center;
        return true;
    }

    private void UpdateTags()
    {
        bool show = Party.Active && Party.Seats.Count > 0 && !PageShowing && !menuPanel.activeSelf && !pickPanel.activeSelf && GameState.Current != null && GameState.Current.HasStarted;
        for (int i = 0; i < tags.Length; i++)
        {
            Vector2 at;
            FrogState f = i < Frogs.All.Count ? Frogs.All[i] : null;
            bool here = show && !partySolo && i < Party.Seats.Count && f != null && f.Object != null;
            float lift = 0f;
            if (here) using (Frogs.TurnOf(f)) lift = f.Perch + PlayerMovement.JumpLift;
            at = Vector2.zero;
            here = here && OnScreen(f.Position + Vector3.up * ((f.Bubbled ? 1.75f : 1.45f) + lift), out at);
            if (tags[i].gameObject.activeSelf != here) tags[i].gameObject.SetActive(here);
            if (!here) continue;
            tags[i].text = Who(i, true);
            tags[i].color = Party.ColourOf(i);
            tags[i].rectTransform.anchorMin = tags[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tags[i].rectTransform.anchoredPosition = at;
        }
    }

    // A little word that floats up over a frog.
    public static void Pop(FrogState f, string text, Color color)
    {
        FrogsUI ui = Instance;
        if (ui == null || ui.tagLayer == null || f == null) return;
        Floaty spare = ui.floaties.Find(x => !x.text.gameObject.activeSelf);
        if (spare == null)
        {
            Text t = ui.Label(ui.tagLayer.transform, "", 30, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Destroy(t.GetComponent<LayoutElement>());
            t.rectTransform.sizeDelta = new Vector2(300f, 40f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.03f, 0.01f, 0.9f);
            spare = new Floaty { text = t };
            ui.floaties.Add(spare);
        }
        spare.text.text = text;
        spare.text.color = color;
        spare.frog = f;
        spare.born = Time.time;
        spare.from = f.Position + Vector3.up * (1.5f + f.Perch);
        spare.text.gameObject.SetActive(true);
    }

    private void UpdateFloaties()
    {
        foreach (Floaty f in floaties)
        {
            if (!f.text.gameObject.activeSelf) continue;
            float t = (Time.time - f.born) / 1.0f;
            Vector2 at;
            if (t >= 1f || !OnScreen(f.from + Vector3.up * t * 1.4f, out at)) { f.text.gameObject.SetActive(false); continue; }
            f.text.rectTransform.anchoredPosition = at + new Vector2(0f, 18f);
            Color c = f.text.color;
            c.a = Mathf.Clamp01((1f - t) * 2.5f);
            f.text.color = c;
            f.text.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(1f - t * 6f));
        }
    }

    // What the line along the top says in a party (null = the usual).
    private static string PartyLine()
    {
        if (!Party.Versus) return null;
        int s = Mathf.CeilToInt(Party.TimeLeft);
        string clock = s / 60 + ":" + (s % 60).ToString("00");
        return Party.LastSeconds ? "<color=#FFD152>" + clock + "   DOUBLE FLIES!</color>" : clock + "   Most flies wins!";
    }

    // ------------------------------------------------------------ how everyone did

    private Text overTitle, overBody, overLeave;
    private Button overElse;
    private Text[] overRows;

    private void BuildPartyOver()
    {
        partyOver = Panel("Party Over", root, new Color(0f, 0f, 0f, 0f));
        partyOver.GetComponent<Image>().raycastTarget = false;
        Stretch(partyOver);
        RectTransform area = Panel("Over Area", partyOver.transform, new Color(0f, 0f, 0f, 0f)).GetComponent<RectTransform>();
        area.GetComponent<Image>().raycastTarget = false;
        Stretch(area.gameObject);
        RectTransform card = CardColumn("Over Card", area, 640f, 40f, 12f);
        refreshers.Add(() =>
        {
            // The winner's on the left, so the board's on the right (or underneath, on a phone).
            bool tall = ScreenLayout.IsPortrait;
            card.anchorMin = card.anchorMax = card.pivot = tall ? new Vector2(0.5f, 0f) : new Vector2(1f, 0.5f);
            card.anchoredPosition = tall ? new Vector2(0f, 20f) : new Vector2(-24f, 0f);
        });
        overTitle = Label(card, "", 44, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        overBody = Label(card, "", 22, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
        overRows = new Text[FrogState.Most];
        for (int i = 0; i < overRows.Length; i++)
        {
            RectTransform tray = CardColumn("Row " + (i + 1), card, 560f, 8f, 0f, Recess);
            overRows[i] = Label(tray, "", 25, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
        RectTransform row = Row("Over Buttons", card, 10f);
        Button again = MakeButton(row, "Again!", 28, GoAgain, 180f, 68f);
        again.GetComponent<Image>().color = Accent;
        again.GetComponentInChildren<Text>().color = Ink;
        againButton = again.gameObject;
        overElse = MakeButton(row, "Something else", 21, () => { pickOnNextLoad = true; Party.PlayAgain(); ReloadLevel(false); }, 190f, 68f);
        overLeave = MakeButton(row, "Title", 21, () => { Party.Instance.Close(); ReloadLevel(false); }, 120f, 68f).GetComponentInChildren<Text>();
        partyOver.SetActive(false);
    }

    public void GoAgain() { Party.PlayAgain(); ReloadLevel(false); }

    private void ShowPartyOver(int score)
    {
        FairGame fair = FairGame.Active;
        List<FrogState> best = Party.Ranking();
        string winner = "<color=#" + ColorUtility.ToHtmlStringRGB(Party.ColourOf(best[0].Index)) + ">" + Party.NameOf(best[0]) + "</color>";
        if (fair != null)
        {
            overTitle.text = Frogs.All.Count == 1 ? FairGame.Titles[(int)fair.What] : Party.Draw ? "It's a draw!" : winner + " wins!";
            string medal = fair.Won == FairGame.Medal.None ? "" : "<color=#" + MedalHex(fair.Won) + "><b>" + fair.Won + " medal!</b></color>  +" + FairGame.Prize(fair.Won) + " flies";
            overBody.text = (Frogs.All.Count == 1 ? "" : FairGame.Titles[(int)fair.What] + "     ") + medal + (medal != "" ? "     " : "") + (fair.NewBest ? "<color=#FFD152>New best!</color>" : "Best: " + FairGame.Say(fair.What, FairGame.Best(fair.What)))
                + "\n<size=17><color=#DCC08E>" + FairGame.MarksText(fair.What) + "</color></size>";
        }
        else if (Party.Versus)
        {
            overTitle.text = Party.Draw ? "It's a draw!" : winner + " wins!";
            overBody.text = LevelManager.Instance != null ? LevelManager.Instance.LevelName : "";
        }
        else
        {
            overTitle.text = "What a team!";
            // "Again!" carries on from the place they'd got to.
            if (LevelManager.Instance != null) Party.Place = Mathf.Min(LevelManager.Instance.Level, WorldStyles.UnderPond);
            overBody.text = (LevelManager.Instance != null ? "You made it to Level " + LevelManager.Instance.Level + ": " + LevelManager.Instance.LevelName : "") + "\nand ate " + score + (score == 1 ? " fly" : " flies") + " between you";
        }
        int friend = -1, most = 0;
        foreach (FrogState f in Frogs.All) if (f.Rescues > most) { most = f.Rescues; friend = f.Index; }
        for (int i = 0; i < overRows.Length; i++)
        {
            bool here = i < best.Count;
            overRows[i].transform.parent.gameObject.SetActive(here);
            if (!here) continue;
            FrogState f = best[i];
            string extra = fair != null ? "" : Party.Versus ? (f.Yoinks > 0 ? "   <size=17><color=#DCC08E>" + f.Yoinks + (f.Yoinks == 1 ? " yoink" : " yoinks") + "</color></size>" : "")
                : f.Rescues > 0 ? "   <size=17><color=#DCC08E>" + f.Rescues + (f.Rescues == 1 ? " rescue" : " rescues") + (f.Index == friend ? ", best friend" : "") + "</color></size>" : "";
            overRows[i].text = (Party.TeamUp || best.Count == 1 ? "" : (i + 1) + ".  ") + "<color=#" + ColorUtility.ToHtmlStringRGB(Party.ColourOf(f.Index)) + ">" + (partySolo ? "You" : Party.NameOf(f) + (Online.Guest && f.Index == Online.MySeat ? " (you)" : "")) + "</color>     "
                + (fair != null ? FairGame.Say(fair.What, fair.Score[f.Index]) : f.Flies + (f.Flies == 1 ? " fly" : " flies")) + extra;
        }
        // At a friend's pond, what's next is up to them.
        againButton.SetActive(!Online.Guest);
        overElse.gameObject.SetActive(!Online.Guest);
        overLeave.text = Online.Guest ? "Leave" : "Title";
        if (Online.Guest) overBody.text += (overBody.text == "" ? "" : "\n") + "<size=17><color=#DCC08E>Player 1 picks what's next. Hang on!</color></size>";
        partyOver.SetActive(true);
        GameState.MenuOpen = true;
        focusMemory.Remove(partyOver.transform);
        AudioDirector.Play("Win", 0.8f);
        RefreshAll();
    }
}
