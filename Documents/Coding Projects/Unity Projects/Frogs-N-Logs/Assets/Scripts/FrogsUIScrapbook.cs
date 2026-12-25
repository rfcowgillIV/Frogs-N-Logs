using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// FrogsUIScrapbook (added Dec 2026): the critter scrapbook. One page for each place, with a picture
// of it and three spaces: a sticker goes in when you've found who (or what) lives there
// (Scrapbook.cs). Open like a book on a wide screen, one page at a time on a phone.
public partial class FrogsUI
{
    private GameObject scrapbook;
    private class ScrapPage { public GameObject root; public Text title, count; public Image picture; public readonly Image[] stickers = new Image[3], frames = new Image[3]; public readonly Text[] names = new Text[3], abouts = new Text[3]; }
    private readonly ScrapPage[] scrapPages = new ScrapPage[2];
    private Text scrapTotal, scrapPhotos;
    private int scrapAt;                    // the place on the left-hand page, minus one
    private RectTransform scrapBoard;

    private void BuildScrapbook()
    {
        scrapbook = Panel("Scrapbook", root, new Color(0.05f, 0.03f, 0.01f, 0.72f));
        Stretch(scrapbook);
        Backdrop(scrapbook);
        GameObject cover = Panel("Cover", scrapbook.transform, new Color(0.45f, 0.27f, 0.14f));
        StoryArt.Board(cover.GetComponent<Image>());
        scrapBoard = cover.GetComponent<RectTransform>();
        scrapBoard.anchorMin = scrapBoard.anchorMax = new Vector2(0.5f, 0.5f);
        scrapBoard.anchoredPosition = new Vector2(0f, 26f);
        for (int i = 0; i < 2; i++) scrapPages[i] = BuildScrapPage(cover.transform, i);

        RectTransform row = Row("Scrapbook Buttons", scrapbook.transform, 14f);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
        row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0f, 16f);
        var fit = row.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        MakeButton(row, "<", 30, () => TurnScrap(-1), 90f, 58f);
        scrapTotal = Label(row, "", 22, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        scrapTotal.GetComponent<LayoutElement>().preferredWidth = 220f;
        MakeButton(row, ">", 30, () => TurnScrap(1), 90f, 58f);
        scrapPhotos = MakeButton(row, "Photos", 20, OpenAlbum, 130f, 58f).GetComponentInChildren<Text>(); // from photo mode (FrogsUIPhoto.cs)
        Button close = MakeButton(row, "Close", 22, CloseScrapbook, 130f, 58f);
        close.GetComponent<Image>().color = Accent;
        close.GetComponentInChildren<Text>().color = Ink;
        scrapbook.SetActive(false);
        BuildSticker();
        refreshers.Add(() => { if (scrapbook.activeSelf) FillScrapbook(); });
    }

    private ScrapPage BuildScrapPage(Transform cover, int side)
    {
        var p = new ScrapPage { root = Panel("Page " + side, cover, Paper) };
        StoryArt.Rounded(p.root.GetComponent<Image>());
        p.root.GetComponent<Image>().color = Paper;
        p.title = CardText(p.root.transform, 34, new Color(0.24f, 0.45f, 0.13f), FontStyle.Bold, 0.06f, 0.94f, 0.885f, 0.985f);
        p.picture = Panel("Picture", p.root.transform, Color.white).GetComponent<Image>();
        p.picture.raycastTarget = false;
        p.picture.preserveAspect = true;
        Slot(p.picture.rectTransform, 0.10f, 0.90f, 0.535f, 0.885f);
        p.count = CardText(p.root.transform, 18, new Color(0.45f, 0.28f, 0.12f), FontStyle.Italic, 0.06f, 0.94f, 0.485f, 0.535f);
        for (int i = 0; i < 3; i++)
        {
            float l = 0.035f + i * 0.3167f, r = l + 0.297f;
            p.frames[i] = Panel("Frame " + i, p.root.transform, new Color(0.80f, 0.69f, 0.50f, 0.45f)).GetComponent<Image>();
            StoryArt.Rounded(p.frames[i]);
            p.frames[i].raycastTarget = false;
            Slot(p.frames[i].rectTransform, l, r, 0.03f, 0.48f);
            p.stickers[i] = Panel("Sticker " + i, p.root.transform, Color.white).GetComponent<Image>();
            p.stickers[i].raycastTarget = false;
            p.stickers[i].preserveAspect = true;
            Slot(p.stickers[i].rectTransform, l + 0.012f, r - 0.012f, 0.215f, 0.475f);
            p.names[i] = CardText(p.root.transform, 17, PaperInk, FontStyle.Bold, l + 0.008f, r - 0.008f, 0.135f, 0.215f);
            p.abouts[i] = CardText(p.root.transform, 15, new Color(0.36f, 0.24f, 0.13f), FontStyle.Italic, l + 0.008f, r - 0.008f, 0.035f, 0.135f);
        }
        return p;
    }

    public void OpenScrapbook(int place = 0)
    {
        if (place > 0) scrapAt = place - 1;
        titlePanel.SetActive(false);
        scrapbook.SetActive(true);
        GameState.MenuOpen = true;
        AudioDirector.Play("PageTurn", 0.8f);
        FillScrapbook();
    }

    public void CloseScrapbook()
    {
        scrapbook.SetActive(false);
        ShowTitle(true);
        RefreshAll();
    }

    private static int ScrapStep { get { return ScreenLayout.IsPortrait ? 1 : 2; } }

    private void TurnScrap(int way)
    {
        int step = ScrapStep, n = WorldStyles.Count;
        scrapAt = (scrapAt - scrapAt % step + way * step + n) % n;
        AudioDirector.Play("PageTurn", 0.8f);
        FillScrapbook();
    }

    private void FillScrapbook()
    {
        bool one = ScreenLayout.IsPortrait;
        Vector2 have = root.rect.size - new Vector2(40f, 120f);
        float w = one ? Mathf.Min(have.x, 660f) : Mathf.Min(have.x, 1180f), h = one ? Mathf.Min(have.y, w * 1.45f) : Mathf.Min(have.y, w * 0.56f);
        if (!one) w = h / 0.56f;
        scrapBoard.sizeDelta = new Vector2(w, h);
        int first = one ? scrapAt : scrapAt - scrapAt % 2;
        for (int i = 0; i < 2; i++)
        {
            ScrapPage p = scrapPages[i];
            p.root.SetActive(i == 0 || !one);
            if (i == 1 && one) continue;
            Slot(p.root.GetComponent<RectTransform>(), one ? 0.045f : i == 0 ? 0.026f : 0.503f, one ? 0.955f : i == 0 ? 0.497f : 0.974f, 0.045f, 0.955f);
            int place = first + i + 1;
            bool been = LevelProgress.IsUnlocked(place) || Scrapbook.CountIn(place) > 0;
            p.title.text = been ? LevelManager.Names[place - 1] : "Somewhere new...";
            Sprite picture = StoryArt.Get("Page" + place);
            p.picture.enabled = picture != null;
            p.picture.sprite = picture;
            p.picture.color = been ? Color.white : new Color(0.55f, 0.48f, 0.40f, 0.30f);
            int k = 0, got = Scrapbook.CountIn(place);
            p.count.text = got == 3 ? "All found!" : got + " of 3 found";
            foreach (Scrapbook.Find f in Scrapbook.All)
            {
                if (f.place != place || k > 2) continue;
                bool has = Scrapbook.Has(f);
                Sprite s = StoryArt.Get("Stickers/" + f.id);
                p.stickers[k].enabled = s != null;
                p.stickers[k].sprite = s;
                // (Not met yet? Just its shadow.)
                p.stickers[k].color = has ? Color.white : new Color(0.30f, 0.20f, 0.12f, 0.30f);
                p.frames[k].color = has ? new Color(1f, 0.97f, 0.88f, 1f) : new Color(0.80f, 0.69f, 0.50f, 0.45f);
                p.names[k].text = has ? f.name : "?";
                p.abouts[k].text = has ? f.about : f.treasure ? "Something shiny" : "Somebody's hiding";
                k++;
            }
        }
        scrapTotal.text = Scrapbook.Count + " / " + Scrapbook.All.Length + " found";
        int photos = PhotoAlbum.Count;
        scrapPhotos.text = photos > 0 ? "Photos (" + photos + ")" : "Photos";
    }

    // ------------------------------------------------------------ a new sticker, while you play

    private GameObject sticker;
    private Image stickerPicture;
    private Text stickerName, stickerAbout;
    private float stickerFrom = -10f;

    private void BuildSticker()
    {
        sticker = Panel("New sticker", root, Paper);
        StoryArt.Rounded(sticker.GetComponent<Image>());
        sticker.GetComponent<Image>().color = Paper;
        sticker.GetComponent<Image>().raycastTarget = false;
        var rt = sticker.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(230f, 250f);
        stickerPicture = Panel("Picture", sticker.transform, Color.white).GetComponent<Image>();
        stickerPicture.raycastTarget = false;
        stickerPicture.preserveAspect = true;
        Slot(stickerPicture.rectTransform, 0.08f, 0.92f, 0.36f, 0.97f);
        stickerName = CardText(sticker.transform, 21, new Color(0.24f, 0.45f, 0.13f), FontStyle.Bold, 0.04f, 0.96f, 0.19f, 0.36f);
        stickerAbout = CardText(sticker.transform, 15, new Color(0.45f, 0.32f, 0.20f), FontStyle.Italic, 0.04f, 0.96f, 0.03f, 0.19f);
        sticker.SetActive(false);
    }

    public void ShowSticker(Scrapbook.Find f)
    {
        stickerPicture.sprite = StoryArt.Get("Stickers/" + f.id);
        stickerPicture.enabled = stickerPicture.sprite != null;
        stickerName.text = f.name;
        stickerAbout.text = "For the scrapbook!  " + Scrapbook.Count + " / " + Scrapbook.All.Length;
        stickerFrom = Time.unscaledTime;
        sticker.SetActive(true);
    }

    private void UpdateSticker()
    {
        if (sticker == null || !sticker.activeSelf) return;
        float t = Time.unscaledTime - stickerFrom, k = Mathf.SmoothStep(0f, 1f, t / 0.35f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 3.4f) / 0.4f));
        var rt = sticker.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(Mathf.Lerp(-260f, 22f, k), 20f);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-14f, 3f, k));
        if (t > 3.9f) sticker.SetActive(false);
    }

    // ------------------------------------------------------------ the words on a turning page

    private static readonly string[] PondHints =
    {
        "Home, sweet home.\nEat the flies. Don't get eaten by the bird.",
        "Green fog, rolling logs, and something with scales.\nJump over whatever's rolling at you!",
        "Fireflies are worth two.\nThe bird hunts faster in the dark.",
        "The lake's up! Lily pads are dry.\nIf there's a ring on the water, get out of it.",
        "Flies hide in the leaf piles, and the toadstools are bouncy.\nMind the fox!",
        "Slippery! Keep moving on the thin ice,\nor you'll go straight through.",
    };

    private void PageWords(int level, bool home, WorldStyle w)
    {
        string name = home ? "Home at Last?" : LevelManager.Names[level - 1];
        string hint = w != null ? w.hint : level <= PondHints.Length ? PondHints[level - 1] : "";
        string top = "CHAPTER 2  ·  THE LONG WAY HOME" + (home || level == WorldStyles.Fair ? "" : "  ·  " + (level - WorldStyles.ChapterOneLevels) + " OF 7");
        if (Endless.Running) top = "ENDLESS HOP  ·  PAGE " + (Endless.Pages + 1);
        else if (Party.Versus) { top = "VERSUS"; hint = "Two minutes. Most flies wins!\nLick a rival to yoink one of theirs."; }
        else if (Party.AtFair)
        {
            top = "FAIR GAMES";
            name = FairGame.Titles[(int)Party.Game];
            hint = FairGame.Rules[(int)Party.Game];
        }
        pageTop.text = top;
        pageTitle.text = name;
        pageHint.text = ScreenLayout.IsPortrait ? hint.Replace("\n", " ") : hint;
    }
}
