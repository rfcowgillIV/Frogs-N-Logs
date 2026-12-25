using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// FrogsUIPhoto (added Dec 2026): the buttons for photo mode (Pause > Photo, or C during a round),
// the print that slides out when you take a picture, and the photo pages in the scrapbook.
//
// The board sits on the right on a wide screen and along the bottom on a phone held upright, and
// a tap on the picture puts it away. Everything a finger can do by dragging has a button as well.
public partial class FrogsUI
{
    private GameObject photoPanel, photoBoard, photoFlash;
    private RectTransform photoGuide, photoArea;
    private readonly RectTransform[] photoShade = new RectTransform[4];
    private readonly Dictionary<string, RectTransform> photoCells = new Dictionary<string, RectTransform>();
    private Text photoPose, photoLook, photoFrameName, photoTip, photoCountLabel;
    private Image photoHereImage, photoBirdImage;
    private Text photoHereText, photoBirdText;
    private GameObject photoTake;
    private int photoFrame;
    private string photoLaidOut = "";
    private bool photoAway, photoBusy;
    private float photoTipUntil, photoFlashAt = -10f;
    private Button photoButton; // on the pause menu
    private readonly List<KeyValuePair<CanvasGroup, float>> photoHushed = new List<KeyValuePair<CanvasGroup, float>>();

    private const float PhotoBoardWide = 292f, PhotoGap = 8f;

    // ---------------------------------------------------------------- building

    private void BuildPhoto()
    {
        photoPanel = new GameObject("Photo Mode", typeof(RectTransform));
        photoPanel.transform.SetParent(root, false);
        Stretch(photoPanel);

        // The border you're lining up, over the whole screen (notches and all).
        var guide = new GameObject("Guide", typeof(RectTransform));
        guide.transform.SetParent(photoPanel.transform, false);
        guide.AddComponent<FullScreenBackdrop>();
        photoGuide = guide.GetComponent<RectTransform>();
        for (int i = 0; i < 4; i++)
        {
            GameObject shade = Panel("Shade", photoGuide, new Color(0.03f, 0.02f, 0.01f, 0.62f));
            shade.GetComponent<Image>().raycastTarget = false;
            photoShade[i] = shade.GetComponent<RectTransform>();
        }
        photoArea = new GameObject("Area", typeof(RectTransform)).GetComponent<RectTransform>();
        photoArea.SetParent(photoGuide, false);

        photoTip = HudText("Photo Tip", 21, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 34f), Soft);
        photoTip.transform.SetParent(photoPanel.transform, false);

        photoBoard = Panel("Photo Board", photoPanel.transform, Color.white);
        StoryArt.Board(photoBoard.GetComponent<Image>(), 2.1f);
        Cell("title", Label(photoBoard.transform, "PHOTO MODE", 18, Accent, FontStyle.Bold, TextAnchor.MiddleCenter).rectTransform);
        photoPose = Stepper("pose", "Pose", way => { PhotoMode.Pose = (PhotoPose)Wrap((int)PhotoMode.Pose + way, PhotoMode.PoseNames.Length); });
        photoLook = Stepper("look", "Look", way => { PhotoMode.Look = Wrap(PhotoMode.Look + way, PhotoMode.LookNames.Length); });
        photoFrameName = Stepper("frame", "Frame", way => { photoFrame = Wrap(photoFrame + way, PhotoFrames.Names.Length); });

        RectTransform who = PhotoRow("who");
        Button here = MakeButton(who, "Look here", 17, () => { PhotoMode.LookHere = !PhotoMode.LookHere; RefreshPhoto(); }, 124f, 44f);
        photoHereImage = here.GetComponent<Image>();
        photoHereText = here.GetComponentInChildren<Text>();
        Button bird = MakeButton(who, "Bird", 17, () => { PhotoMode.BirdAway = !PhotoMode.BirdAway; RefreshPhoto(); }, 124f, 44f);
        photoBirdImage = bird.GetComponent<Image>();
        photoBirdText = bird.GetComponentInChildren<Text>();

        // The same as dragging and pinching, for anyone who'd rather press.
        RectTransform walk = PhotoRow("walk", 5f);
        MakeButton(walk, "<", 22, () => PhotoMode.Current.Turn(24f, 0f), 38f, 42f).name = "Photo Left";
        PhotoWord(walk, "Turn", 34f);
        MakeButton(walk, ">", 22, () => PhotoMode.Current.Turn(-24f, 0f), 38f, 42f).name = "Photo Right";
        MakeButton(walk, "-", 24, () => PhotoMode.Current.Zoom(0.8f), 38f, 42f).name = "Photo Farther";
        PhotoWord(walk, "Zoom", 42f);
        MakeButton(walk, "+", 22, () => PhotoMode.Current.Zoom(1.25f), 38f, 42f).name = "Photo Nearer";

        Button take = MakeButton(photoBoard.transform, "Take photo", 25, () => TakePhoto(), 250f, 62f);
        take.GetComponent<Image>().color = Accent;
        take.GetComponentInChildren<Text>().color = Ink;
        photoTake = take.gameObject;
        Cell("take", take.GetComponent<RectTransform>());

        RectTransform last = PhotoRow("last");
        Button mine = MakeButton(last, "My photos", 17, () => OpenAlbum(), 138f, 44f);
        photoCountLabel = mine.GetComponentInChildren<Text>();
        MakeButton(last, "Done", 18, ClosePhotoMode, 110f, 44f).name = "Photo Done";

        photoFlash = Panel("Photo Flash", photoPanel.transform, Color.white);
        photoFlash.GetComponent<Image>().raycastTarget = false;
        photoFlash.AddComponent<FullScreenBackdrop>();
        photoFlash.SetActive(false);
        photoPanel.SetActive(false);

        BuildPrint();
        BuildAlbum();
    }

    private void Cell(string name, RectTransform rt)
    {
        rt.SetParent(photoBoard.transform, false);
        LayoutElement le = rt.GetComponent<LayoutElement>();
        if (le != null) Destroy(le);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        photoCells[name] = rt;
    }

    private RectTransform PhotoRow(string name, float spacing = PhotoGap)
    {
        RectTransform r = Row("Photo " + name, photoBoard.transform, spacing);
        Cell(name, r);
        return r;
    }

    private void PhotoWord(RectTransform row, string word, float width)
    {
        Text t = Label(row, word, 15, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
        t.GetComponent<LayoutElement>().preferredWidth = width;
    }

    // "<  Wave  >" with what it's for above.
    private Text Stepper(string name, string title, Action<int> step)
    {
        GameObject tray = Panel("Photo " + title, photoBoard.transform, Recess);
        StoryArt.Rounded(tray.GetComponent<Image>());
        tray.GetComponent<Image>().color = Recess;
        Cell(name, tray.GetComponent<RectTransform>());
        Action<int> go = way => { step(way); RefreshPhoto(); };
        Button back = MakeButton(tray.transform, "<", 22, () => go(-1), 44f, 46f), on = MakeButton(tray.transform, ">", 22, () => go(1), 44f, 46f);
        back.name = "Photo " + title + " Back";
        on.name = "Photo " + title + " Next";
        foreach (Button b in new[] { back, on })
        {
            bool left = b == back;
            Destroy(b.GetComponent<LayoutElement>());
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rt.anchoredPosition = new Vector2(left ? 7f : -7f, 0f);
            rt.sizeDelta = new Vector2(44f, 46f);
        }
        Text small = CardText(tray.transform, 14, Muted, FontStyle.Bold, 0.2f, 0.8f, 0.62f, 0.95f);
        small.text = title.ToUpperInvariant();
        Text value = CardText(tray.transform, 21, Soft, FontStyle.Bold, 0.2f, 0.8f, 0.08f, 0.66f);
        return value;
    }

    private static int Wrap(int i, int n) { return ((i % n) + n) % n; }

    // ---------------------------------------------------------------- opening and closing

    // From the pause menu, or straight from a round.
    public void OpenPhotoMode()
    {
        if (PhotoMode.Active || !PhotoMode.Possible) return;
        if (!paused) OpenMenu(true);
        if (PhotoMode.Open() == null) return;
        menuPanel.SetActive(false);
        GameState.MenuOpen = true;
        toastText.gameObject.SetActive(false);
        foreach (Transform child in root)
        {
            if (child == photoPanel.transform || child == photoPrint.transform || child == album.transform || child == focusRing) continue;
            CanvasGroup g = child.GetComponent<CanvasGroup>();
            if (g == null) g = child.gameObject.AddComponent<CanvasGroup>();
            photoHushed.Add(new KeyValuePair<CanvasGroup, float>(g, g.alpha));
            g.alpha = 0f;
        }
        photoAway = false;
        photoLaidOut = "";
        photoTipUntil = Time.unscaledTime + 9f;
        photoPanel.SetActive(true);
        RefreshPhoto();
    }

    public void ClosePhotoMode()
    {
        if (!PhotoMode.Active || photoBusy) return;
        PhotoMode.Current.Close();
        photoPanel.SetActive(false);
        foreach (KeyValuePair<CanvasGroup, float> h in photoHushed) if (h.Key != null) h.Key.alpha = h.Value;
        photoHushed.Clear();
        menuPanel.SetActive(true);
        RefreshAll();
    }

    // ---------------------------------------------------------------- every frame

    // Returns true while photo mode has the screen (nothing else in the menus gets a turn).
    private bool UpdatePhoto()
    {
        if (!PhotoMode.Active)
        {
            // Looking through the photo pages from the scrapbook.
            if (!photoPrint.activeSelf && !album.activeSelf) return false;
            UpdateFocus();
            if (!UpdatePrint()) UpdateAlbum();
            return true;
        }
        UpdateFocus();
        if (!PhotoMode.Active) return true; // (the back button)
        float flash = 1f - (Time.unscaledTime - photoFlashAt) / 0.35f;
        if (photoFlash.activeSelf != flash > 0f) photoFlash.SetActive(flash > 0f);
        if (flash > 0f) photoFlash.GetComponent<Image>().color = new Color(1f, 1f, 1f, flash * flash);
        // The board and the border step aside for the print and the photo pages.
        bool looking = photoPrint.activeSelf || album.activeSelf;
        if (photoBoard.activeSelf == (looking || photoAway)) photoBoard.SetActive(!looking && !photoAway);
        if (photoGuide.gameObject.activeSelf == looking) photoGuide.gameObject.SetActive(!looking);
        if (looking) photoTip.gameObject.SetActive(false);
        if (UpdatePrint() || UpdateAlbum()) return true;

        ArrangePhoto();
        bool tapped = PhotoMode.Current.ReadInput();
        if (photoBusy) return true;
        if (tapped || (photoAway && KeyBindings.SubmitPressed())) PutBoardAway(!photoAway);
        photoTip.gameObject.SetActive(Time.unscaledTime < photoTipUntil);

        if (Input.GetKeyDown(KeyCode.Escape)) { ClosePhotoMode(); return true; }
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Controllers.Down(Controllers.Button.West)) { TakePhoto(); return true; }
        int way = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1, shoulder = Controllers.ShoulderStep();
        if (Input.GetKeyDown(KeyCode.P) || shoulder != 0) { PhotoMode.Pose = (PhotoPose)Wrap((int)PhotoMode.Pose + (shoulder != 0 ? shoulder : way), PhotoMode.PoseNames.Length); RefreshPhoto(); }
        if (Input.GetKeyDown(KeyCode.L)) { PhotoMode.Look = Wrap(PhotoMode.Look + way, PhotoMode.LookNames.Length); RefreshPhoto(); }
        if (Input.GetKeyDown(KeyCode.F)) { photoFrame = Wrap(photoFrame + way, PhotoFrames.Names.Length); RefreshPhoto(); }
        if (Input.GetKeyDown(KeyCode.H)) { PhotoMode.LookHere = !PhotoMode.LookHere; RefreshPhoto(); }
        if (Input.GetKeyDown(KeyCode.B)) { PhotoMode.BirdAway = !PhotoMode.BirdAway; RefreshPhoto(); }
        return true;
    }

    private void PutBoardAway(bool away)
    {
        photoAway = away;
        photoLaidOut = "";
        if (away)
        {
            photoTip.text = CurrentInput == InputKind.Controller ? "Press " + Controllers.ButtonName(Controllers.Button.South, Controllers.Kind) + " to bring the buttons back"
                : CurrentInput == InputKind.Touch ? "Tap to bring the buttons back" : "Click to bring the buttons back";
            photoTipUntil = Time.unscaledTime + 2.5f;
        }
        else photoTipUntil = 0f;
    }

    private string PhotoHowTo()
    {
        switch (CurrentInput)
        {
            case InputKind.Controller:
                return "Right stick to look around   ·   triggers to zoom   ·   " + Controllers.ButtonName(Controllers.Button.West, Controllers.Kind) + " to take it";
            case InputKind.Touch: return "Drag to look around   ·   pinch to zoom   ·   tap to hide the buttons";
            case InputKind.Remote: return "Everything's on the board";
            default: return "Drag to look around   ·   wheel to zoom   ·   Space to take it";
        }
    }

    private void RefreshPhoto()
    {
        if (photoPanel == null || !PhotoMode.Active) return;
        photoPose.text = PhotoMode.PoseNames[(int)PhotoMode.Pose];
        photoLook.text = PhotoMode.LookNames[PhotoMode.Look];
        photoFrameName.text = PhotoFrames.Names[photoFrame];
        SetSelected(photoHereImage, PhotoMode.LookHere);
        photoHereText.text = PhotoMode.LookHere ? "Looking here" : "Look here!";
        SetSelected(photoBirdImage, !PhotoMode.BirdAway);
        photoBirdText.text = PhotoMode.BirdAway ? "Bird: away" : "Bird: in";
        int kept = PhotoAlbum.Count;
        photoCountLabel.text = kept > 0 ? "My photos (" + kept + ")" : "My photos";
        if (!photoAway) photoTip.text = PhotoHowTo();
        photoLaidOut = "";
    }

    // ---------------------------------------------------------------- where it all goes

    private void ArrangePhoto()
    {
        bool tall = ScreenLayout.IsPortrait;
        string now = tall + "|" + root.rect.size + "|" + photoGuide.rect.size + "|" + photoFrame + "|" + photoAway;
        if (now == photoLaidOut) return;
        photoLaidOut = now;

        const float pad = 18f, step = 60f, small = 44f, take = 62f;
        var board = photoBoard.GetComponent<RectTransform>();
        float size;
        if (!tall)
        {
            float y = -pad - 3f, w = PhotoBoardWide - pad * 2f;
            Put("title", pad, ref y, w, 22f);
            Put("pose", pad, ref y, w, step);
            Put("look", pad, ref y, w, step);
            Put("frame", pad, ref y, w, step);
            Put("who", pad, ref y, w, small);
            Put("walk", pad, ref y, w, small);
            Put("take", pad, ref y, w, take);
            Put("last", pad, ref y, w, small);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(1f, 0.5f);
            board.anchoredPosition = new Vector2(-10f, 0f);
            board.sizeDelta = new Vector2(PhotoBoardWide, size = -y - PhotoGap + pad);
            board.localScale = Vector3.one * Mathf.Min(1f, (root.rect.height - 12f) / size);
        }
        else
        {
            float wide = Mathf.Min(root.rect.width - 16f, 700f), half = (wide - pad * 2f - 14f) * 0.5f, y = -pad, z = -pad;
            photoCells["title"].sizeDelta = Vector2.zero;
            Put("pose", pad, ref y, half, step);
            Put("look", pad, ref y, half, step);
            Put("frame", pad, ref y, half, step);
            Put("who", pad + half + 14f, ref z, half, small);
            Put("walk", pad + half + 14f, ref z, half, small);
            Put("take", pad + half + 14f, ref z, half, take);
            Put("last", pad + half + 14f, ref z, half, small);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0f);
            board.anchoredPosition = new Vector2(0f, 8f);
            board.sizeDelta = new Vector2(wide, size = -Mathf.Min(y, z) - PhotoGap + pad);
            board.localScale = Vector3.one;
        }
        photoCells["title"].gameObject.SetActive(!tall);

        // The border goes in the space that's left (or over everything, if it's a big one).
        Rect screen = photoGuide.rect;
        Rect free = screen;
        float shape = PhotoFrames.Shape(photoFrame);
        if (shape > 0f)
        {
            var c = new Vector3[4];
            board.GetWorldCorners(c);
            Vector2 low = photoGuide.InverseTransformPoint(c[0]), high = photoGuide.InverseTransformPoint(c[2]);
            if (photoAway) { }
            else if (tall) free = Rect.MinMaxRect(screen.xMin, high.y, screen.xMax, screen.yMax);
            else free = Rect.MinMaxRect(screen.xMin, screen.yMin, low.x, screen.yMax);
            const float gap = 16f;
            float h = Mathf.Min(free.height - gap * 2f, (free.width - gap * 2f) / shape), w = h * shape;
            free = new Rect(free.center.x - w * 0.5f, free.center.y - h * 0.5f, w, h);
        }
        photoArea.anchorMin = photoArea.anchorMax = photoArea.pivot = new Vector2(0.5f, 0.5f);
        photoArea.sizeDelta = free.size;
        photoArea.anchoredPosition = free.center - screen.center;
        foreach (Transform old in photoArea) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
        PhotoFrames.Build(photoArea, photoFrame, free.width, free.height, font, PhotoPlace, PhotoFrames.Today);

        Shade(0, screen.xMin, free.xMin, screen.yMin, screen.yMax);
        Shade(1, free.xMax, screen.xMax, screen.yMin, screen.yMax);
        Shade(2, free.xMin, free.xMax, screen.yMin, free.yMin);
        Shade(3, free.xMin, free.xMax, free.yMax, screen.yMax);

        photoWindow = new Rect((free.xMin - screen.xMin) / screen.width, (free.yMin - screen.yMin) / screen.height, free.width / screen.width, free.height / screen.height);
        PhotoMode.Current.Room = photoWindow.size;
        Vector2 eye = PhotoFrames.Eye(photoFrame);
        PhotoMode.Current.Centre = new Vector2(photoWindow.x + photoWindow.width * eye.x, photoWindow.y + photoWindow.height * eye.y);
        // The tip stays clear of the board.
        photoTip.rectTransform.sizeDelta = new Vector2(tall ? -40f : -(PhotoBoardWide + 60f), 34f);
        photoTip.rectTransform.anchoredPosition = new Vector2(tall ? 0f : -(PhotoBoardWide + 10f) * 0.5f, -26f);
    }

    private Rect photoWindow = new Rect(0f, 0f, 1f, 1f);

    private void Put(string cell, float x, ref float y, float w, float h)
    {
        RectTransform rt = photoCells[cell];
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        y -= h + PhotoGap;
    }

    private void Shade(int i, float left, float right, float bottom, float top)
    {
        RectTransform rt = photoShade[i];
        rt.gameObject.SetActive(right - left > 0.5f && top - bottom > 0.5f);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(right - left, top - bottom);
        rt.anchoredPosition = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f) - photoGuide.rect.center;
    }

    private static string PhotoPlace
    {
        get
        {
            if (FairGame.Active != null) return FairGame.Titles[(int)FairGame.Active.What];
            return LevelManager.Instance != null ? LevelManager.Instance.LevelName : "The Pond";
        }
    }

    // ---------------------------------------------------------------- click!

    public void TakePhoto()
    {
        if (!PhotoMode.Active || photoBusy || photoPrint.activeSelf) return;
        photoBusy = true;
        StartCoroutine(Develop());
    }

    private IEnumerator Develop()
    {
        AudioDirector.Play("Shutter", 0.9f);
        photoFlashAt = Time.unscaledTime;
        ArrangePhoto();
        RenderTexture film = PhotoMode.Current.Take();
        Texture2D picture = null;
        if (photoFrame == PhotoFrames.None) picture = PhotoMode.Read(film, photoWindow);
        else
        {
            // The photo booth: a little room of its own, with the picture and the same border over it.
            var booth = new GameObject("Photo Booth");
            booth.transform.position = new Vector3(0f, -900f, 0f);
            var lens = booth.AddComponent<Camera>();
            lens.enabled = false;
            lens.orthographic = true;
            lens.cullingMask = 1 << 5;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.black;
            UniversalAdditionalCameraData data = lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            PhotoMode.Booth = lens;
            int w = Mathf.RoundToInt(photoWindow.width * film.width), h = Mathf.RoundToInt(photoWindow.height * film.height);
            Vector2 units = photoArea.sizeDelta;
            var paper = new RenderTexture(w, h, 24);
            lens.targetTexture = paper;

            var sheet = new GameObject("Sheet", typeof(RectTransform));
            sheet.transform.SetParent(booth.transform, false);
            var canvas = sheet.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = lens;
            canvas.planeDistance = 10f;
            canvas.scaleFactor = w / units.x;
            var shot = new GameObject("Shot", typeof(RectTransform));
            shot.transform.SetParent(sheet.transform, false);
            Stretch(shot);
            var raw = shot.AddComponent<RawImage>();
            raw.texture = film;
            raw.uvRect = photoWindow;
            var area = new GameObject("Border", typeof(RectTransform));
            area.transform.SetParent(sheet.transform, false);
            Stretch(area);
            PhotoFrames.Build(area.GetComponent<RectTransform>(), photoFrame, units.x, units.y, font, PhotoPlace, PhotoFrames.Today);
            foreach (Transform t in sheet.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            yield return null; // (give the words a moment to be drawn)
            Canvas.ForceUpdateCanvases();
            RenderTexture print = PhotoMode.Draw(lens, w, h, 1);
            picture = PhotoMode.Read(print, new Rect(0f, 0f, 1f, 1f));
            print.Release();
            Destroy(print);
            lens.targetTexture = null;
            paper.Release();
            Destroy(paper);
            Destroy(booth);
            PhotoMode.Booth = null;
        }
        film.Release();
        Destroy(film);
        yield return null;

        byte[] jpg = picture.EncodeToJPG(91);
        string kept = PhotoAlbum.Keep(jpg, DateTime.Now);
        photoBusy = false;
        ShowPrint(picture, jpg, kept, kept != null ? "It's in your scrapbook" : PhotoAlbum.Full ? "Your photo pages are full (" + PhotoAlbum.Room + "). Take one out to make room." : "It won't fit in the scrapbook, but you can still save it", true);
        RefreshPhoto();
    }

    // ---------------------------------------------------------------- the print

    private GameObject photoPrint, photoCard, printSave, printBack;
    private RawImage printPicture;
    private Text printNote, printThrowLabel;
    private Texture2D printTexture;
    private byte[] printBytes;
    private string printPath;
    private bool printSure;
    private float printFrom;

    private void BuildPrint()
    {
        photoPrint = Panel("Photo Print", root, new Color(0.05f, 0.03f, 0.01f, 0.78f));
        Stretch(photoPrint);
        Backdrop(photoPrint);
        photoCard = Panel("Card", photoPrint.transform, new Color(0.99f, 0.98f, 0.95f));
        var rt = photoCard.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        var picture = new GameObject("Picture", typeof(RectTransform));
        picture.transform.SetParent(photoCard.transform, false);
        printPicture = picture.AddComponent<RawImage>();
        printPicture.raycastTarget = false;
        Stretch(picture);

        printNote = Label(photoPrint.transform, "", 22, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        Destroy(printNote.GetComponent<LayoutElement>());
        var nrt = printNote.rectTransform;
        nrt.anchorMin = new Vector2(0f, 0f);
        nrt.anchorMax = new Vector2(1f, 0f);
        nrt.pivot = new Vector2(0.5f, 0f);
        nrt.anchoredPosition = new Vector2(0f, 88f);
        nrt.sizeDelta = new Vector2(-40f, 36f);
        printNote.resizeTextForBestFit = true;
        printNote.resizeTextMinSize = 12;
        printNote.resizeTextMaxSize = 22;

        RectTransform row = Row("Print Buttons", photoPrint.transform, 14f);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0f, 18f);
        var fit = row.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Button back = MakeButton(row, "Take another", 22, ClosePrint, 190f, 60f);
        back.GetComponent<Image>().color = Accent;
        back.GetComponentInChildren<Text>().color = Ink;
        printBack = back.gameObject;
        printSave = MakeButton(row, "Save", 22, SavePrint, 190f, 60f).gameObject;
        printThrowLabel = MakeButton(row, "Throw away", 20, ThrowPrintAway, 170f, 60f).GetComponentInChildren<Text>();
        photoPrint.SetActive(false);
    }

    private void ShowPrint(Texture2D picture, byte[] jpg, string path, string note, bool fresh)
    {
        if (printTexture != null) Destroy(printTexture);
        printTexture = picture;
        printBytes = jpg;
        printPath = path;
        printSure = false;
        printPicture.texture = picture;
        printNote.text = note;
        printBack.GetComponentInChildren<Text>().text = fresh ? "Take another" : "Back";
        printSave.SetActive(PhotoAlbum.CanSave);
        printSave.GetComponentInChildren<Text>().text = PhotoAlbum.Shares ? "Share or save" : "Save a copy";
        printThrowLabel.text = "Throw away";
        printThrowLabel.transform.parent.gameObject.SetActive(path != null);
        photoPrint.SetActive(true);
        photoPrint.transform.SetAsLastSibling();
        printFrom = Time.unscaledTime;
        focusMemory.Remove(photoPrint.transform);
        UpdatePrint();
    }

    private bool UpdatePrint()
    {
        if (!photoPrint.activeSelf) return false;
        if (printTexture != null)
        {
            const float rim = 10f;
            Vector2 have = root.rect.size - new Vector2(70f, 170f);
            float shape = printTexture.width / (float)Mathf.Max(printTexture.height, 1);
            float h = Mathf.Min(have.y - rim * 2f, (have.x - rim * 2f) / shape);
            var rt = photoCard.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(h * shape, h) + Vector2.one * rim * 2f;
            printPicture.rectTransform.offsetMin = Vector2.one * rim;
            printPicture.rectTransform.offsetMax = Vector2.one * -rim;
            // It slides up out of the camera.
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01((Time.unscaledTime - printFrom) / 0.4f), 3f);
            rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-root.rect.height, 58f, k));
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-7f, -1.2f, k));
        }
        if (Input.GetKeyDown(KeyCode.Escape) || (Time.unscaledTime - printFrom > 0.3f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))) ClosePrint();
        return true;
    }

    private void ClosePrint()
    {
        photoPrint.SetActive(false);
        if (printTexture != null) Destroy(printTexture);
        printTexture = null;
        printBytes = null;
        if (album.activeSelf) FillAlbum();
        else RefreshPhoto();
    }

    private void SavePrint()
    {
        string name = printPath != null ? System.IO.Path.GetFileName(printPath) : "Frogs-N-Logs photo.jpg";
        string said = PhotoAlbum.Save(printBytes, name);
        if (said.Length > 0) printNote.text = said;
    }

    // Two presses, so a slip of the thumb doesn't lose a good one.
    private void ThrowPrintAway()
    {
        if (!printSure)
        {
            printSure = true;
            printThrowLabel.text = "Really?";
            printNote.text = "Press it again to throw this photo away";
            return;
        }
        PhotoAlbum.ThrowAway(printPath);
        AudioDirector.Play("Crunch", 0.4f);
        ClosePrint();
    }

    // ---------------------------------------------------------------- the photo pages

    private GameObject album;
    private RectTransform albumCover, albumPage;
    private Text albumTotal, albumEmpty;
    private readonly List<AlbumSpot> albumSpots = new List<AlbumSpot>();
    private int albumAt;
    private class AlbumSpot { public Button button; public RawImage picture; public Text day; public string path; public Texture2D texture; public RectTransform rect; }

    private void BuildAlbum()
    {
        album = Panel("Photo Album", root, new Color(0.05f, 0.03f, 0.01f, 0.72f));
        Stretch(album);
        Backdrop(album);
        GameObject cover = Panel("Cover", album.transform, Color.white);
        StoryArt.Board(cover.GetComponent<Image>());
        albumCover = cover.GetComponent<RectTransform>();
        albumCover.anchorMin = albumCover.anchorMax = new Vector2(0.5f, 0.5f);
        albumCover.anchoredPosition = new Vector2(0f, 30f);
        GameObject page = Panel("Page", cover.transform, Paper);
        StoryArt.Rounded(page.GetComponent<Image>());
        page.GetComponent<Image>().color = Paper;
        albumPage = page.GetComponent<RectTransform>();
        Slot(albumPage, 0.028f, 0.972f, 0.045f, 0.955f);
        Text title = CardText(page.transform, 32, new Color(0.24f, 0.45f, 0.13f), FontStyle.Bold, 0.05f, 0.95f, 0.895f, 0.985f);
        title.text = "My photos";
        albumEmpty = CardText(page.transform, 24, new Color(0.45f, 0.28f, 0.12f), FontStyle.Italic, 0.1f, 0.9f, 0.3f, 0.7f);
        albumEmpty.text = "Nothing here yet.\nPause during a round and press Photo to take the first one.";
        for (int i = 0; i < 6; i++)
        {
            var s = new AlbumSpot();
            Button b = MakeButton(page.transform, "", 14, () => OpenPhoto(s), 100f, 100f);
            b.name = "Photo Spot " + (i + 1);
            Image card = b.GetComponent<Image>();
            card.sprite = null;
            card.color = new Color(0.99f, 0.98f, 0.95f);
            card.type = Image.Type.Simple;
            Destroy(b.GetComponent<LayoutElement>());
            s.button = b;
            s.rect = b.GetComponent<RectTransform>();
            s.rect.localRotation = Quaternion.Euler(0f, 0f, new[] { -1.6f, 1.1f, -0.7f, 1.4f, -1.0f, 0.8f }[i]);
            var go = new GameObject("Picture", typeof(RectTransform));
            go.transform.SetParent(b.transform, false);
            s.picture = go.AddComponent<RawImage>();
            s.picture.raycastTarget = false;
            Slot(s.picture.rectTransform, 0.035f, 0.965f, 0.15f, 0.96f);
            s.day = CardText(b.transform, 15, new Color(0.36f, 0.26f, 0.22f), FontStyle.Italic, 0.05f, 0.95f, 0.01f, 0.14f);
            albumSpots.Add(s);
        }

        RectTransform row = Row("Album Buttons", album.transform, 14f);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0f, 16f);
        var fit = row.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        MakeButton(row, "<", 30, () => TurnAlbum(-1), 90f, 58f).name = "Album Back";
        albumTotal = Label(row, "", 22, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        albumTotal.GetComponent<LayoutElement>().preferredWidth = 250f;
        MakeButton(row, ">", 30, () => TurnAlbum(1), 90f, 58f).name = "Album Next";
        Button close = MakeButton(row, "Close", 22, CloseAlbum, 130f, 58f);
        close.GetComponent<Image>().color = Accent;
        close.GetComponentInChildren<Text>().color = Ink;
        close.name = "Album Close";
        album.SetActive(false);
        refreshers.Add(() => { if (album.activeSelf) FillAlbum(); });
    }

    // From photo mode, or from the back of the scrapbook.
    public void OpenAlbum()
    {
        albumAt = 0;
        album.SetActive(true);
        album.transform.SetAsLastSibling();
        AudioDirector.Play("PageTurn", 0.8f);
        FillAlbum();
    }

    public void CloseAlbum()
    {
        album.SetActive(false);
        foreach (AlbumSpot s in albumSpots) Forget(s);
        if (PhotoMode.Active) RefreshPhoto();
        else if (scrapbook.activeSelf) FillScrapbook();
    }

    private bool UpdateAlbum()
    {
        if (!album.activeSelf) return false;
        if (Input.GetKeyDown(KeyCode.Escape)) CloseAlbum();
        return true;
    }

    private void TurnAlbum(int way)
    {
        int pages = Mathf.Max(1, Mathf.CeilToInt(PhotoAlbum.Count / 6f));
        albumAt = Wrap(albumAt + way, pages);
        AudioDirector.Play("PageTurn", 0.8f);
        FillAlbum();
    }

    private static void Forget(AlbumSpot s)
    {
        s.picture.texture = null;
        if (s.texture != null) Destroy(s.texture);
        s.texture = null;
        s.path = null;
    }

    private void FillAlbum()
    {
        bool one = ScreenLayout.IsPortrait;
        Vector2 have = root.rect.size - new Vector2(40f, 120f);
        float w = one ? Mathf.Min(have.x, 660f) : Mathf.Min(have.x, 1180f), h = one ? Mathf.Min(have.y, w * 1.45f) : Mathf.Min(have.y, w * 0.56f);
        if (!one) w = h / 0.56f;
        albumCover.sizeDelta = new Vector2(w, h);
        int across = one ? 2 : 3, down = one ? 3 : 2;

        List<string> all = PhotoAlbum.All();
        int pages = Mathf.Max(1, Mathf.CeilToInt(all.Count / 6f));
        albumAt = Mathf.Clamp(albumAt, 0, pages - 1);
        albumEmpty.gameObject.SetActive(all.Count == 0);
        for (int i = 0; i < 6; i++)
        {
            AlbumSpot s = albumSpots[i];
            float cw = 0.94f / across, ch = 0.87f / down, x = 0.03f + (i % across) * cw, y = 0.89f - (i / across + 1) * ch;
            Slot(s.rect, x + 0.012f, x + cw - 0.012f, y + 0.018f, y + ch - 0.012f);
            int n = albumAt * 6 + i;
            bool there = n < all.Count;
            s.button.gameObject.SetActive(there);
            if (!there) { Forget(s); continue; }
            if (s.path != all[n])
            {
                Forget(s);
                s.path = all[n];
                s.texture = PhotoAlbum.Load(s.path);
                s.picture.texture = s.texture;
            }
            s.day.text = PhotoAlbum.DayOf(s.path);
            // Fill the space: trim a picture that's a different shape.
            if (s.texture != null)
            {
                float space = (cw - 0.024f) * 0.93f * w * 0.944f / Mathf.Max((ch - 0.030f) * 0.81f * h * 0.91f, 1f), shape = s.texture.width / (float)s.texture.height;
                s.picture.uvRect = shape > space ? new Rect(0.5f - 0.5f * space / shape, 0f, space / shape, 1f) : new Rect(0f, 0.5f - 0.5f * shape / space, 1f, shape / space);
            }
        }
        albumTotal.text = all.Count == 0 ? "No photos yet" : all.Count + " / " + PhotoAlbum.Room + (pages > 1 ? "   page " + (albumAt + 1) + " of " + pages : " photos");
    }

    private void OpenPhoto(AlbumSpot s)
    {
        if (s.path == null) return;
        Texture2D big = PhotoAlbum.Load(s.path);
        if (big == null) return;
        ShowPrint(big, PhotoAlbum.Bytes(s.path), s.path, PhotoAlbum.DayOf(s.path), false);
    }
}
