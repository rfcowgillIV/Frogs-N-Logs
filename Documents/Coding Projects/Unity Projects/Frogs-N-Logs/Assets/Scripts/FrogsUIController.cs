using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// FrogsUIController (added Nov 2026): the controller picture on the Controls page, and what
// happens when a controller is connected or disconnected.
//
// The picture changes with the controller that's connected: A/B/X/Y in Xbox colours, the
// PlayStation shapes, the Switch letters (whose A and B swap sides), or plain letters for any
// other controller. Next to it, what each button does, using that controller's button names.
// The title screen's "how to play" box follows along, a toast says which controller was
// found, and a round pauses by itself if the controller switches off or its battery runs out.
//
// The controller body is drawn by tools/make_controller_art.py (brand-free, the game's own
// design); the buttons are drawn here so they can change.
//
// Press any button to continue. Any button. Yes, even that one.
public partial class FrogsUI
{
    // Where things sit on the picture (x, y from the top-left, 0..1); the same numbers as in
    // tools/make_controller_art.py.
    private static readonly Dictionary<Controllers.Button, Vector2> ControllerSpots = new Dictionary<Controllers.Button, Vector2>
    {
        { Controllers.Button.North, new Vector2(0.73f, 0.30f) },
        { Controllers.Button.South, new Vector2(0.73f, 0.54f) },
        { Controllers.Button.West, new Vector2(0.655f, 0.42f) },
        { Controllers.Button.East, new Vector2(0.805f, 0.42f) },
        { Controllers.Button.Select, new Vector2(0.42f, 0.40f) },
        { Controllers.Button.Start, new Vector2(0.58f, 0.40f) },
        { Controllers.Button.L1, new Vector2(0.24f, 0.115f) },
        { Controllers.Button.R1, new Vector2(0.76f, 0.115f) },
    };

    private const float PadPictureWidth = 400f, PadPictureHeight = 248f;

    private ControllerKind shownPadKind = (ControllerKind)(-1);
    private Text padHeading, padHint, padLegend, padMenus, rumbleNote;
    private RectTransform rumbleStyleRow;
    private bool webRumbleNoticeShown;
    private readonly Dictionary<string, Text> padActionLabels = new Dictionary<string, Text>();
    private readonly Dictionary<string, Image> padActionImages = new Dictionary<string, Image>();
    private string padCapturingAction;
    private float padCaptureFrom, padCaptureUntil;

    // The action waiting for a controller button press (Settings > Controls), or null.
    public string PadCapturingAction { get { return padCapturingAction; } }
    private readonly Dictionary<Controllers.Button, Image> padButtonImages = new Dictionary<Controllers.Button, Image>();
    private readonly Dictionary<Controllers.Button, Image> padButtonShapes = new Dictionary<Controllers.Button, Image>();
    private readonly Dictionary<Controllers.Button, Text> padButtonLetters = new Dictionary<Controllers.Button, Text>();

    private readonly Image[] padParts = new Image[3];
    private readonly List<Image> padSwatchFrames = new List<Image>();
    private readonly List<string> padSwatchIds = new List<string>();
    private GameObject padCustomRows;
    private readonly List<Image>[] padCustomFrames = { new List<Image>(), new List<Image>(), new List<Image>() };

    // The kind the Controls page and title box are showing (for the play tests).
    public ControllerKind ShownControllerKind { get { return shownPadKind; } }

    // ---------------------------------------------------------------- the picture

    private void BuildControllerSection(RectTransform page)
    {
        padHeading = Label(page, "", 20, Accent, FontStyle.Bold, TextAnchor.MiddleLeft);

        RectTransform row = Row("Controller", page, 16f);
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;

        // The picture, with the rumble switch right under it. (Dec 2: "did not see rumble on or off
        // anywhere". It moved up from under the colours then, but on a small window it was still
        // just out of sight below the buttons.)
        RectTransform left = CardColumn("Controller Left", row, PadPictureWidth, 0f, 6f, new Color(0f, 0f, 0f, 0f));
        var pic = new GameObject("Controller Picture", typeof(RectTransform));
        pic.transform.SetParent(left, false);
        var le = pic.AddComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = PadPictureWidth;
        le.preferredHeight = le.minHeight = PadPictureHeight;
        ToggleRow(left, "Rumble", () => GameSettings.Rumble, on =>
        {
            GameSettings.Rumble = on;
            if (on) Controllers.Rumble(0.3f, 0.5f, 0.2f); // a little buzz to show it's on
        });
        Transform rumbleRow = left.Find("Rumble");
        rumbleRow.GetComponentInChildren<Text>().GetComponent<LayoutElement>().preferredWidth = 150f;
        // Layers: shadow, the three tintable parts (ControllerSkins.cs), then the details.
        PadLayer(pic.transform, "ControllerShadow");
        padParts[0] = PadLayer(pic.transform, "ControllerLeft");
        padParts[1] = PadLayer(pic.transform, "ControllerCentre");
        padParts[2] = PadLayer(pic.transform, "ControllerRight");
        PadLayer(pic.transform, "ControllerDetails");

        foreach (KeyValuePair<Controllers.Button, Vector2> spot in ControllerSpots)
        {
            Controllers.Button b = spot.Key;
            bool face = b == Controllers.Button.North || b == Controllers.Button.South || b == Controllers.Button.West || b == Controllers.Button.East;
            var go = new GameObject("Button " + b, typeof(RectTransform));
            go.transform.SetParent(pic.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(spot.Value.x, 1f - spot.Value.y);
            rt.sizeDelta = face ? new Vector2(30f, 30f) : new Vector2(70f, 22f);
            if (face)
            {
                var disc = go.AddComponent<Image>();
                disc.sprite = PadShape(PadGlyph.Disc);
                disc.raycastTarget = false;
                padButtonImages[b] = disc;

                var shapeGo = new GameObject("Shape", typeof(RectTransform));
                shapeGo.transform.SetParent(go.transform, false);
                var srt = (RectTransform)shapeGo.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(17f, 17f);
                var shape = shapeGo.AddComponent<Image>();
                shape.raycastTarget = false;
                padButtonShapes[b] = shape;
            }
            Text letter = Label(go.transform, "", face ? 17 : 13, face ? Color.white : Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
            var lrt = (RectTransform)letter.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            // Start / Select names sit just above their little pills.
            if (!face && b != Controllers.Button.L1 && b != Controllers.Button.R1) lrt.anchoredPosition = new Vector2(0f, 17f);
            padButtonLetters[b] = letter;
        }

        // What each button does; press one of these to change its button.
        RectTransform col = CardColumn("Controller Buttons", row, 340f, 4f, 6f, new Color(0f, 0f, 0f, 0f));
        padLegend = Label(col, "", 19, Soft, FontStyle.Normal, TextAnchor.UpperLeft);
        foreach (string action in Controllers.Actions)
        {
            string captured = action;
            RectTransform r = Row("Pad Row " + action, col, 10f);
            Text name = Label(r, PadActionName(action), 19, Soft, FontStyle.Bold, TextAnchor.MiddleLeft);
            name.GetComponent<LayoutElement>().preferredWidth = 120f;
            Button pick = MakeButton(r, "", 19, () => BeginPadCapture(captured), 200f, 40f);
            pick.gameObject.name = "Pad " + action;
            padActionLabels[action] = pick.GetComponentInChildren<Text>();
            padActionLabels[action].color = Gold;
            padActionImages[action] = pick.GetComponent<Image>();
        }
        padMenus = Label(col, "", 17, Soft, FontStyle.Normal, TextAnchor.UpperLeft);
        padHint = Label(col, "", 16, Muted, FontStyle.Italic, TextAnchor.UpperLeft);

        RectTransform bottom = Row("Controller Bottom", page, 12f);
        Label(bottom, "Press a button above, then the controller button you want for it.", 17, Muted, FontStyle.Italic, TextAnchor.MiddleLeft)
            .GetComponent<LayoutElement>().preferredWidth = 470f;
        MakeButton(bottom, "Reset buttons", 20, () => { padCapturingAction = null; Controllers.ResetButtons(); }, 190f, 42f);

        // Dec 2026: the switch itself sits right under the picture; this is the small print.
        Label(page, "RUMBLE & VIBRATION", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        // Nov 2026: what this controller can do, and (when it has fine-grained haptics, like a
        // DualSense on an Apple device) a choice between classic rumble and detailed haptics.
        rumbleNote = Label(page, "", 16, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        rumbleStyleRow = Row("Rumble Style", page, 8f);
        Text styleName = Label(rumbleStyleRow, "Rumble style", 20, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        styleName.GetComponent<LayoutElement>().preferredWidth = 200f;
        string[] styles = { "Classic", "Detailed" };
        for (int i = 0; i < styles.Length; i++)
        {
            int captured = i;
            Button b = MakeButton(rumbleStyleRow, styles[i], 20, () =>
            {
                GameSettings.RumbleStyle = captured;
                Controllers.Rumble(0.35f, 0.6f, 0.25f); // feel the difference
            }, 150f, 44f);
            b.gameObject.name = "Rumble " + styles[i];
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.RumbleStyle == captured));
        }
        refreshers.Add(ShowRumbleSupport);

        // Nov 2026: the phone vibrates too (only shown on devices that can).
        const string vibrateLabel = "Vibrate the phone (when no controller is connected)";
        ToggleRow(page, vibrateLabel, () => GameSettings.PhoneVibrate, on =>
        {
            GameSettings.PhoneVibrate = on;
            if (on) PhoneVibration.Play(0.6f, 0.15f); // a little buzz to show it's on
        });
        Transform vibrateRow = page.Find(vibrateLabel);
        if (vibrateRow != null)
        {
            vibrateRow.name = "Vibrate Row";
            refreshers.Add(() =>
            {
                bool show = PhoneVibration.Supported;
                if (vibrateRow.gameObject.activeSelf != show) vibrateRow.gameObject.SetActive(show);
            });
        }

        BuildPadColours(page);

        refreshers.Add(() => ShowController(Controllers.Kind));
    }

    // For the play tests: what the rumble note says and whether the style choice shows.
    public string ShownRumbleNote { get { return rumbleNote != null ? rumbleNote.text : null; } }
    public bool RumbleStyleShown { get { return rumbleStyleRow != null && rumbleStyleRow.gameObject.activeSelf; } }

    private void ShowRumbleSupport()
    {
        if (rumbleNote == null) return;
        Controllers.RumbleSupport support = Controllers.Support;
        switch (support)
        {
            case Controllers.RumbleSupport.Detailed:
                rumbleNote.text = "This controller has detailed haptics: pick Classic for a plain buzz, or Detailed for crisp taps.";
                break;
            case Controllers.RumbleSupport.Classic:
                rumbleNote.text = "This controller can rumble.";
                break;
            default:
                rumbleNote.text = !Controllers.Connected ? "Connect a controller to see if it can rumble."
                    : Controllers.WebBlocksRumble ? "No rumble in Safari on iPad and iPhone: Apple doesn't let web pages rumble controllers there yet (that goes for every iPad / iPhone browser). The Frogs-N-Logs apps, and browsers on a Mac or PC, can rumble."
                    : "This controller can't rumble here (some can't over Bluetooth, or on this device).";
                break;
        }
        bool showStyle = support == Controllers.RumbleSupport.Detailed;
        if (rumbleStyleRow.gameObject.activeSelf != showStyle) rumbleStyleRow.gameObject.SetActive(showStyle);
    }

    private Image PadLayer(Transform parent, string file)
    {
        var go = new GameObject(file, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        Texture2D tex = Resources.Load<Texture2D>("Controller/" + file);
        if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        else img.color = new Color(1f, 1f, 1f, 0f);
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // ---------------------------------------------------------------- colours

    // A row of colour swatches (match your own controller), and for "Custom" a palette for
    // the left side, the middle and the right side.
    private void BuildPadColours(RectTransform page)
    {
        RectTransform row = Row("Controller Colours", page, 6f);
        Label(row, "Colour", 19, Soft, FontStyle.Bold, TextAnchor.MiddleLeft).GetComponent<LayoutElement>().preferredWidth = 80f;
        foreach (ControllerSkins.Skin skin in ControllerSkins.Presets)
        {
            ControllerSkins.Skin captured = skin;
            Button b = Swatch(row, skin.id, () => ControllerSkins.Choose(LookKind(), captured.id), 46f, 34f,
                              skin.left, skin.centre, skin.right);
            padSwatchFrames.Add(b.GetComponent<Image>());
            padSwatchIds.Add(skin.id);
        }
        Button custom = MakeButton(row, "Custom", 18, () => ControllerSkins.UseCustom(LookKind()), 100f, 38f);
        custom.gameObject.name = "Swatch custom";
        padSwatchFrames.Add(custom.GetComponent<Image>());
        padSwatchIds.Add(ControllerSkins.CustomId);

        // Custom: a palette for each part.
        var rows = new GameObject("Custom Colours", typeof(RectTransform));
        rows.transform.SetParent(page, false);
        var v = rows.AddComponent<VerticalLayoutGroup>();
        v.spacing = 4f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = v.childForceExpandHeight = false;
        padCustomRows = rows;
        string[] parts = { "Left", "Middle", "Right" };
        for (int p = 0; p < 3; p++)
        {
            int part = p;
            RectTransform r = Row("Custom " + parts[p], rows.transform, 4f);
            Label(r, parts[p], 17, Soft, FontStyle.Normal, TextAnchor.MiddleLeft).GetComponent<LayoutElement>().preferredWidth = 80f;
            for (int i = 0; i < ControllerSkins.Palette.Length; i++)
            {
                Color c = ControllerSkins.Palette[i];
                Button chip = Swatch(r, "chip " + part + " " + i, () => ControllerSkins.SetCustomPart(LookKind(), part, c), 26f, 24f, c, c, c);
                padCustomFrames[p].Add(chip.GetComponent<Image>());
            }
        }
    }

    // A small button showing the left / middle / right colours.
    private Button Swatch(Transform parent, string id, System.Action onClick, float w, float h, Color left, Color centre, Color right)
    {
        Button b = MakeButton(parent, "", 12, onClick, w + 6f, h + 6f);
        b.gameObject.name = "Swatch " + id;
        var stripes = new GameObject("Colours", typeof(RectTransform));
        stripes.transform.SetParent(b.transform, false);
        var srt = (RectTransform)stripes.transform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(4f, 4f);
        srt.offsetMax = new Vector2(-4f, -4f);
        Color[] colors = { left, centre, right };
        for (int i = 0; i < 3; i++)
        {
            var part = new GameObject("Part", typeof(RectTransform));
            part.transform.SetParent(stripes.transform, false);
            var prt = (RectTransform)part.transform;
            prt.anchorMin = new Vector2(i / 3f, 0f);
            prt.anchorMax = new Vector2((i + 1) / 3f, 1f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var img = part.AddComponent<Image>();
            img.color = colors[i];
            img.raycastTarget = false;
        }
        return b;
    }

    private void ShowPadColours(ControllerKind kind)
    {
        Color[] colors = ControllerSkins.Colors(kind);
        for (int i = 0; i < 3; i++)
        {
            if (padParts[i] != null && padParts[i].sprite != null) padParts[i].color = colors[i];
        }
        string id = ControllerSkins.SkinId(kind);
        for (int i = 0; i < padSwatchFrames.Count; i++) SetSelected(padSwatchFrames[i], padSwatchIds[i] == id);
        bool custom = id == ControllerSkins.CustomId;
        if (padCustomRows != null && padCustomRows.activeSelf != custom) padCustomRows.SetActive(custom);
        if (custom)
        {
            Color[] mine = ControllerSkins.Custom(kind);
            for (int p = 0; p < 3; p++)
            {
                for (int i = 0; i < padCustomFrames[p].Count; i++)
                    SetSelected(padCustomFrames[p][i], ColorUtility.ToHtmlStringRGB(ControllerSkins.Palette[i]) == ColorUtility.ToHtmlStringRGB(mine[p]));
            }
        }
    }

    // The colours shown on the picture right now (for the play tests): left, middle, right.
    public Color[] ShownPadColours
    {
        get { return new[] { padParts[0] != null ? padParts[0].color : Color.clear, padParts[1] != null ? padParts[1].color : Color.clear, padParts[2] != null ? padParts[2].color : Color.clear }; }
    }

    private static string PadActionName(string action)
    {
        switch (action)
        {
            case KeyBindings.Tongue: return "Tongue";
            case KeyBindings.DodgeHop: return "Dodge hop";
            case KeyBindings.Jump: return "Jump";
            case KeyBindings.Laser: return "Laser";
            default: return "Pause";
        }
    }

    // ---------------------------------------------------------------- changing a button

    private void BeginPadCapture(string action)
    {
        padCapturingAction = action;
        padCaptureFrom = Time.unscaledTime + 0.15f; // the press that chose this row doesn't count
        padCaptureUntil = Time.unscaledTime + 6f;
        RefreshAll();
    }

    // While waiting: the next controller button becomes this action's button. Esc, or six
    // seconds without a press, cancels.
    private void UpdatePadCapture()
    {
        Controllers.Button pressed;
        if (Input.GetKeyDown(KeyCode.Escape) || Time.unscaledTime > padCaptureUntil || !menuPanel.activeSelf)
        {
            padCapturingAction = null;
            RefreshAll();
        }
        else if (Time.unscaledTime >= padCaptureFrom && Controllers.AnyButtonDown(out pressed))
        {
            string action = padCapturingAction;
            padCapturingAction = null;
            Controllers.Assign(action, pressed); // saves, which refreshes the menus
            Toast(PadActionName(action) + ": " + Controllers.ButtonName(pressed, LookKind()));
        }
    }

    private static ControllerKind LookKind()
    {
        ControllerKind k = Controllers.Kind;
        return k == ControllerKind.None ? ControllerKind.Generic : k;
    }

    private void ShowController(ControllerKind kind)
    {
        if (padLegend == null) return;
        bool none = kind == ControllerKind.None;
        ControllerKind look = none ? ControllerKind.Generic : kind;
        shownPadKind = kind;

        padHeading.text = none ? "CONTROLLERS" : Controllers.CurrentName.ToUpperInvariant() + " CONNECTED";
        System.Func<Controllers.Button, string> n = b => "<color=#FFD152>" + Controllers.ButtonName(b, look) + "</color>";
        padLegend.text = "<b>Hop</b>   left stick or D-pad";
        padMenus.text = "<b>Menus</b>   " + n(Controllers.Button.South) + " picks, " + n(Controllers.Button.East) + " goes back";
        foreach (KeyValuePair<string, Text> pair in padActionLabels)
        {
            bool waiting = padCapturingAction == pair.Key;
            pair.Value.text = waiting ? "Press a button..." : Controllers.ActionButtonNames(pair.Key, look);
            SetSelected(padActionImages[pair.Key], waiting);
        }
        padHint.text = none ? NoControllerHint() : "Any controller works: Xbox, PlayStation, Switch, and most others.";
        ShowPadColours(look);

        foreach (KeyValuePair<Controllers.Button, Text> pair in padButtonLetters)
        {
            Controllers.Button b = pair.Key;
            Image disc;
            bool face = padButtonImages.TryGetValue(b, out disc);
            string label = Controllers.ButtonName(b, look);
            if (!face)
            {
                pair.Value.text = label;
                continue;
            }
            PadGlyph glyph = look == ControllerKind.PlayStation ? PlayStationGlyph(b) : PadGlyph.Disc;
            Image shape = padButtonShapes[b];
            shape.enabled = glyph != PadGlyph.Disc;
            if (shape.enabled)
            {
                shape.sprite = PadShape(glyph);
                shape.color = PadButtonColor(b, look);
            }
            pair.Value.text = glyph == PadGlyph.Disc ? label : "";
            pair.Value.color = look == ControllerKind.Xbox ? PadButtonColor(b, look) : Color.white;
            disc.color = new Color(0.12f, 0.15f, 0.12f, 1f);
        }
    }

    private static string NoControllerHint()
    {
        if (KeyBindings.IsTV) return "Pair one in Settings > Remotes and Devices > Bluetooth on your Apple TV.";
        if (KeyBindings.AppleLayout || Application.platform == RuntimePlatform.Android)
            return "Pair one in your device's Bluetooth settings, then come back here.";
        if (Application.platform == RuntimePlatform.WebGLPlayer)
            return "Connect one to your computer, then press any button on it (browsers only show a controller after a press).";
        return "Plug one in or pair it in your computer's Bluetooth settings.";
    }

    // Each brand's own button colours (the letters for Xbox, the shapes for PlayStation).
    private static Color PadButtonColor(Controllers.Button b, ControllerKind kind)
    {
        if (kind == ControllerKind.Xbox)
        {
            switch (b)
            {
                case Controllers.Button.South: return new Color(0.42f, 0.80f, 0.30f);
                case Controllers.Button.East: return new Color(0.93f, 0.32f, 0.27f);
                case Controllers.Button.West: return new Color(0.27f, 0.58f, 0.95f);
                default: return new Color(1f, 0.80f, 0.20f);
            }
        }
        if (kind == ControllerKind.PlayStation)
        {
            switch (b)
            {
                case Controllers.Button.South: return new Color(0.49f, 0.68f, 0.98f);
                case Controllers.Button.East: return new Color(0.98f, 0.42f, 0.45f);
                case Controllers.Button.West: return new Color(0.95f, 0.55f, 0.85f);
                default: return new Color(0.30f, 0.85f, 0.70f);
            }
        }
        return Color.white;
    }

    // ---------------------------------------------------------------- plugging in and out

    private void OnControllerChanged(ControllerKind kind, bool connected)
    {
        if (this == null || toastText == null) return;
        if (connected)
        {
            string message = (Controllers.PretendKind != ControllerKind.None || string.IsNullOrEmpty(Controllers.LastChangedName)
                ? Controllers.Name(kind) : Controllers.LastChangedName) + " connected";
            // Dec 2026: say once why it won't buzz in Safari on iPad / iPhone.
            if (Controllers.WebBlocksRumble && !webRumbleNoticeShown)
            {
                webRumbleNoticeShown = true;
                message += "\n(no rumble in Safari on iPad / iPhone; the apps have it)";
            }
            Toast(message);
        }
        else if (GameState.Current != null && GameState.Current.IsPlaying && !menuPanel.activeSelf && !ClockMode.Active && !PhotoMode.Active)
        {
            // Lost the controller mid-round (switched off, flat battery, out of range): pause
            // so the bird doesn't get a free lunch.
            OpenMenu(true);
            Toast("Controller disconnected - paused");
        }
        else
        {
            Toast("Controller disconnected");
        }
        RefreshAll();
    }

    // ---------------------------------------------------------------- shapes

    private enum PadGlyph { Disc, Cross, Ring, Square, Triangle }

    private static PadGlyph PlayStationGlyph(Controllers.Button b)
    {
        switch (b)
        {
            case Controllers.Button.South: return PadGlyph.Cross;
            case Controllers.Button.East: return PadGlyph.Ring;
            case Controllers.Button.West: return PadGlyph.Square;
            default: return PadGlyph.Triangle;
        }
    }

    private static readonly Dictionary<PadGlyph, Sprite> padShapes = new Dictionary<PadGlyph, Sprite>();

    // Small white shapes, drawn once from distance fields so their edges are smooth.
    private static Sprite PadShape(PadGlyph glyph)
    {
        Sprite cached;
        if (padShapes.TryGetValue(glyph, out cached) && cached != null) return cached;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        const float line = 0.13f; // stroke width, as a fraction of the size
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                // -1..1 across the picture, y up.
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float d; // distance outside the shape (negative inside), in -1..1 units
                switch (glyph)
                {
                    case PadGlyph.Cross:
                        float a = Mathf.Abs(u - v) * 0.7071f, b2 = Mathf.Abs(u + v) * 0.7071f;
                        float len = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.78f;
                        d = Mathf.Max(Mathf.Min(a, b2) - line, len);
                        break;
                    case PadGlyph.Ring:
                        d = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.72f) - line;
                        break;
                    case PadGlyph.Square:
                        d = Mathf.Abs(Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.66f) - line;
                        break;
                    case PadGlyph.Triangle:
                        // Equilateral triangle pointing up, centred.
                        float k = 1.7320508f, r = 0.88f, tu = Mathf.Abs(u), tv = v + 0.16f;
                        float edge = Mathf.Max(tu * k * 0.5f + tv * 0.5f, -tv) - r * 0.5f;
                        d = Mathf.Abs(edge) - line * 0.85f;
                        break;
                    default:
                        d = Mathf.Sqrt(u * u + v * v) - 0.96f;
                        break;
                }
                float alpha = Mathf.Clamp01(0.5f - d * n * 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        padShapes[glyph] = s;
        return s;
    }
}
