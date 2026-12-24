using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// FrogsUIChapters (added Dec 2026): the parts of the menus that Chapter 2 needs.
//   - the page that turns when you arrive somewhere new (World.cs swaps the world behind it)
//   - the meter for air, water and glow
//   - a wash of colour (over the waterfall, out of a storm drain)
//   - the Chapter 1 / Chapter 2 tabs over the level buttons
public partial class FrogsUI
{
    public bool IsPaused { get { return paused; } }
    public bool PageShowing { get; private set; }

    private static readonly Color Paper = new Color(0.97f, 0.92f, 0.80f);
    private static readonly Color PaperInk = new Color(0.27f, 0.17f, 0.09f);

    private RectTransform page;
    private Text pageTop, pageTitle, pageHint, pageGo;
    private Image pagePicture;

    private void BuildPage()
    {
        GameObject go = Panel("Turning Page", root.parent, Paper);
        page = go.GetComponent<RectTransform>();
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        // The curl's shadow, just ahead of the page, and a darker spine.
        for (int i = 0; i < 6; i++)
        {
            GameObject strip = Panel("Page shadow", page, new Color(0.10f, 0.06f, 0.03f, 0.10f));
            strip.GetComponent<Image>().raycastTarget = false;
            var srt = strip.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(1f, 0.5f);
            srt.sizeDelta = new Vector2(10f + i * 12f, 0f);
            srt.anchoredPosition = Vector2.zero;
        }
        GameObject spine = Panel("Page spine", page, new Color(0.72f, 0.58f, 0.38f, 0.55f));
        spine.GetComponent<Image>().raycastTarget = false;
        var prt = spine.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0f, 0f);
        prt.anchorMax = new Vector2(0f, 1f);
        prt.pivot = new Vector2(0f, 0.5f);
        prt.sizeDelta = new Vector2(14f, 0f);

        pagePicture = Panel("Page picture", page, Color.white).GetComponent<Image>();
        pagePicture.raycastTarget = false;
        pagePicture.preserveAspect = true;
        PlaceOnPage(pagePicture.rectTransform, 0.44f, 0.90f);
        pageTop = PageLine(24, new Color(0.55f, 0.36f, 0.18f), FontStyle.Bold, 0.36f, 0.43f);
        pageTitle = PageLine(64, new Color(0.24f, 0.45f, 0.13f), FontStyle.Bold, 0.24f, 0.37f);
        pageHint = PageLine(26, PaperInk, FontStyle.Normal, 0.10f, 0.235f);
        pageGo = PageLine(20, new Color(0.55f, 0.36f, 0.18f), FontStyle.Italic, 0.03f, 0.09f);
        go.SetActive(false);
    }

    private static void PlaceOnPage(RectTransform rt, float from, float to)
    {
        rt.anchorMin = new Vector2(0.07f, from);
        rt.anchorMax = new Vector2(0.93f, to);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private Text PageLine(int size, Color color, FontStyle style, float from, float to)
    {
        Text t = Label(page, "", size, color, style, TextAnchor.MiddleCenter);
        Destroy(t.GetComponent<LayoutElement>());
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = size;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        PlaceOnPage(t.rectTransform, from, to);
        return t;
    }

    // Slide the page in (show) or on past (hide). Runs on real time: the game is stopped behind it.
    public IEnumerator TurnPage(bool show, int level)
    {
        if (page == null) BuildPage();
        WorldStyle w = WorldStyles.For(level);
        if (show)
        {
            PageShowing = true;
            hud.SetActive(false);
            bool home = level == WorldStyles.TurtlePond;
            pageTop.text = "CHAPTER 2  ·  THE LONG WAY HOME" + (home || level == WorldStyles.Fair ? "" : "  ·  " + (level - WorldStyles.ChapterOneLevels) + " OF 7");
            pageTitle.text = home ? "Home at Last?" : LevelManager.Names[level - 1];
            pageHint.text = w == null ? "" : ScreenLayout.IsPortrait ? w.hint.Replace("\n", " ") : w.hint;
            pageGo.text = "";
            Sprite picture = StoryArt.Get("Page" + level);
            pagePicture.enabled = picture != null;
            pagePicture.sprite = picture;
            page.gameObject.SetActive(true);
            page.SetAsLastSibling();
            AudioDirector.Play("PageTurn", 0.9f);
            AudioDirector.Play("Turn", 0.45f);
        }
        float wide = ((RectTransform)root.parent).rect.width + 90f, seconds = World.Quick ? 0.05f : 0.42f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            page.anchoredPosition = new Vector2(show ? (1f - k) * wide : -k * wide, 0f);
            yield return null;
        }
        page.anchoredPosition = new Vector2(show ? 0f : -wide, 0f);
        if (show) { pageGo.text = TouchScreen.Present ? "Tap to hop in" : "Press any key to hop in"; yield break; }
        page.gameObject.SetActive(false);
        PageShowing = false;
        if (!menuPanel.activeSelf && GameState.Current != null && GameState.Current.IsPlaying) hud.SetActive(!ClockMode.Active);
    }

    public bool PageDismissed()
    {
        return Input.anyKeyDown || Input.touchCount > 0 || KeyBindings.StartPressed() || KeyBindings.JumpPressed();
    }

    // ------------------------------------------------------------ a wash of colour

    private Image wash;

    public void WashOver(Color color)
    {
        if (wash == null)
        {
            wash = Panel("Wash", root.parent, color).GetComponent<Image>();
            wash.raycastTarget = false;
            Stretch(wash.gameObject);
        }
        wash.transform.SetAsLastSibling();
        wash.color = new Color(color.r, color.g, color.b, 0.95f);
        wash.gameObject.SetActive(true);
    }

    // ------------------------------------------------------------ the meter

    private GameObject meter;
    private RectTransform meterFill;
    private Image meterImage;
    private Text meterLabel;

    private void BuildMeter()
    {
        meter = Panel("Meter", hud.transform, new Color(0.16f, 0.09f, 0.04f, 0.88f));
        Image back = meter.GetComponent<Image>();
        back.raycastTarget = false;
        StoryArt.Rounded(back);
        var rt = meter.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(20f, 52f);
        rt.sizeDelta = new Vector2(270f, 46f);
        GameObject fill = Panel("Fill", meter.transform, Color.white);
        meterImage = fill.GetComponent<Image>();
        meterImage.raycastTarget = false;
        StoryArt.Rounded(meterImage);
        meterFill = fill.GetComponent<RectTransform>();
        meterFill.anchorMin = new Vector2(0f, 0f);
        meterFill.anchorMax = new Vector2(1f, 1f);
        meterFill.offsetMin = new Vector2(6f, 6f);
        meterFill.offsetMax = new Vector2(-6f, -6f);
        meterLabel = Label(meter.transform, "", 20, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        Destroy(meterLabel.GetComponent<LayoutElement>());
        Stretch(meterLabel.gameObject);
        var outline = meterLabel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        meter.SetActive(false);
    }

    private void UpdateChapters()
    {
        if (wash != null && wash.gameObject.activeSelf)
        {
            Color c = wash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 1.5f);
            wash.color = c;
            if (c.a <= 0f) wash.gameObject.SetActive(false);
        }
        bool show = World.Active != null && World.Meter >= 0f;
        if (show && meter == null) BuildMeter();
        if (meter == null) return;
        if (meter.activeSelf != show) meter.SetActive(show);
        if (!show) return;
        float m = Mathf.Clamp01(World.Meter);
        meterFill.anchorMax = new Vector2(Mathf.Lerp(0.09f, 1f, m), 1f);
        // Flashes when it's nearly gone.
        Color color = World.MeterColor;
        if (m < 0.28f && !GameSettings.ReduceMotion) color = Color.Lerp(color, new Color(1f, 0.3f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.time * 9f));
        else if (m < 0.28f) color = new Color(1f, 0.4f, 0.25f);
        meterImage.color = color;
        meterLabel.text = World.MeterName;
    }

    // ------------------------------------------------------------ Chapter 1 / Chapter 2

    private int chapterShown;
    private int ChapterShown
    {
        get
        {
            if (chapterShown == 0) chapterShown = WorldStyles.IsChapterTwo(LevelProgress.StartLevel) ? 2 : 1;
            return chapterShown;
        }
    }

    private void BuildChapterTabs(Transform card)
    {
        RectTransform row = Row("Chapters", card, 10f);
        for (int i = 1; i <= 2; i++)
        {
            int chapter = i;
            Button b = MakeButton(row, i == 1 ? "Chapter 1: The Pond" : "Chapter 2: The Long Way Home", 17, () =>
            {
                chapterShown = chapter;
                RefreshAll();
            }, i == 1 ? 230f : 310f, 34f);
            b.gameObject.name = "Chapter " + i;
            Image img = b.GetComponent<Image>();
            Text called = b.GetComponentInChildren<Text>();
            refreshers.Add(() =>
            {
                SetSelected(img, ChapterShown == chapter);
                if (chapter == 2) called.text = LevelProgress.IsUnlocked(WorldStyles.River) ? "Chapter 2: The Long Way Home" : "Chapter 2 (beat the Great Owl)";
            });
        }
    }

    private static bool InChapter(int level, int chapter) { return WorldStyles.IsChapterTwo(level) == (chapter == 2); }
}
