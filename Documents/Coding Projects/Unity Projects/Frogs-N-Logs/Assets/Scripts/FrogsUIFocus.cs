using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// FrogsUIFocus (added Nov 2026, for Apple TV): every menu works with the Siri Remote or a
// game controller, as well as touch and the mouse.
//
// A gold frame shows which button is highlighted. Swipe on the remote (or push a stick /
// the D-pad) to move it to the next button in that direction, click (or press A) to press
// it, and press Menu / Back (or B) to close the menu. On a slider, left and right change the
// value. Lists that scroll follow the highlight.
//
// On Apple TV this is always on. Everywhere else it switches on when a controller moves
// around a menu, and hides again as soon as the mouse moves or the screen is tapped.
// Controllers are read through the Input System (Controllers.cs), so the buttons are the same
// on every platform: the bottom button presses, the right button goes back.
//
// It's a hop, skip and a jump between buttons.
public partial class FrogsUI
{
    private RectTransform focusRing;
    private Image focusRingImage;
    private bool focusOn;
    private GameObject focused;
    private Transform focusScope;
    private Vector2 focusLastScreenPos;
    private readonly Dictionary<Transform, GameObject> focusMemory = new Dictionary<Transform, GameObject>();
    private Vector2 navHeld;
    private float navRepeatAt;
    private Vector3 lastMousePosition;
    private GameObject playButton;

    public const float NavFirstRepeat = 0.4f;
    public const float NavRepeat = 0.16f;

    // The highlighted button (for the play tests).
    public GameObject Focused { get { return focusOn && focusScope != null && IsFocusable(focused) ? focused : null; } }

    // ---------------------------------------------------------------- building

    private void BuildFocus()
    {
        var go = new GameObject("Focus Ring", typeof(RectTransform));
        go.transform.SetParent(root, false);
        focusRing = go.GetComponent<RectTransform>();
        focusRing.anchorMin = focusRing.anchorMax = new Vector2(0.5f, 0.5f);
        focusRing.pivot = new Vector2(0.5f, 0.5f);
        focusRingImage = go.AddComponent<Image>();
        focusRingImage.sprite = RingSprite();
        focusRingImage.type = Image.Type.Sliced;
        focusRingImage.color = Gold;
        focusRingImage.raycastTarget = false;
        go.SetActive(false);

        lastMousePosition = Input.mousePosition;
        if (KeyBindings.AppleLayout)
        {
            // Apple's Menu button is "joystick button 0", which Unity's standard menus also treat
            // as "press the selected button". The highlight here does the pressing instead.
            EventSystem es = EventSystem.current;
            if (es != null) es.sendNavigationEvents = false;
        }
#if UNITY_TVOS && !UNITY_EDITOR
        // The remote's touch surface steers (as a joystick), it isn't a mouse.
        Input.simulateMouseWithTouches = false;
        UnityEngine.tvOS.Remote.touchesEnabled = false;
        UnityEngine.tvOS.Remote.reportAbsoluteDpadValues = false;
#endif
    }

    // A rounded frame that stretches to any button size (9-sliced).
    private static Sprite ringSprite;

    private static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int n = 48, border = 7, radius = 14;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                // Distance from the edge of a rounded rectangle.
                float cx = Mathf.Clamp(x + 0.5f, radius, n - radius), cy = Mathf.Clamp(y + 0.5f, radius, n - radius);
                float d = radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // >0 inside
                float outer = Mathf.Clamp01(d + 0.5f);
                float inner = Mathf.Clamp01(border - d + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(outer * inner * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                                   new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
        return ringSprite;
    }

    // ---------------------------------------------------------------- every frame

    // Returns true if a controller Back press closed something (so it isn't also a pause).
    private bool UpdateFocus()
    {
        Transform scope = FocusScope();
        if (scope != focusScope)
        {
            if (focusScope != null && focused != null) focusMemory[focusScope] = focused;
            focusScope = scope;
            focused = null;
        }

        // Turning the highlight on and off (always on with the Apple TV remote).
        Vector2 nav = KeyBindings.NavigationHeld();
        bool navigating = Mathf.Abs(nav.x) > 0.6f || Mathf.Abs(nav.y) > 0.6f;
        if (KeyBindings.IsTV) focusOn = true;
        else
        {
            bool mouseMoved = (Input.mousePosition - lastMousePosition).sqrMagnitude > 4f;
            if (mouseMoved || Input.touchCount > 0 || Input.GetMouseButtonDown(0)) focusOn = false;
            else if (navigating && scope != null) focusOn = true;
        }
        lastMousePosition = Input.mousePosition;
        KeyBindings.MenuFocusActive = focusOn && scope != null;
        // Unity's own menu navigation also reads controllers the old way, with each platform's own
        // button numbers, so it stands aside while a controller is connected (the highlight here
        // does the job, with the right buttons).
        if (!KeyBindings.AppleLayout && EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = !focusOn && !Controllers.Connected && !PhotoMode.Active; // (the arrow keys walk the camera then)

#if UNITY_TVOS && !UNITY_EDITOR
        // Apple's rule: Menu on the main screen goes back to the Apple TV home screen; anywhere
        // else in the game it means "back" / pause.
        UnityEngine.tvOS.Remote.allowExitToHome = titlePanel.activeSelf && !menuPanel.activeSelf && !CreditsShowing && !ClockShowing;
#endif

        bool consumed = false;
        if (KeyBindings.BackPressed()) consumed = FocusBack();

        if (!focusOn || scope == null)
        {
            if (focusRing.gameObject.activeSelf) focusRing.gameObject.SetActive(false);
            navHeld = Vector2.zero;
            return consumed;
        }

        if (!IsFocusable(focused)) PickFocus();

        // Swipes / stick / D-pad: one step, then repeat while held.
        Vector2 dir = Vector2.zero;
        if (navigating)
        {
            dir = Mathf.Abs(nav.x) >= Mathf.Abs(nav.y) ? new Vector2(Mathf.Sign(nav.x), 0f) : new Vector2(0f, Mathf.Sign(nav.y));
        }
        if (dir == Vector2.zero) navHeld = Vector2.zero;
        else if (dir != navHeld)
        {
            navHeld = dir;
            navRepeatAt = Time.unscaledTime + NavFirstRepeat;
            FocusMove(dir);
        }
        else if (Time.unscaledTime >= navRepeatAt)
        {
            navRepeatAt = Time.unscaledTime + NavRepeat;
            FocusMove(dir);
        }

        if (!consumed && KeyBindings.SubmitPressed()) FocusSubmit();

        DrawFocusRing();
        return consumed;
    }

    // Which menu the highlight lives in right now (the one on top), or null for none.
    private Transform FocusScope()
    {
        if (ClockShowing) return clockOptions.activeSelf ? clockOptions.transform : null;
        if (CreditsShowing) return creditsPanel.transform;
        if (photoPrint != null && photoPrint.activeSelf) return photoPrint.transform;
        if (album != null && album.activeSelf) return album.transform;
        if (PhotoMode.Active) return photoAway || photoBusy ? null : photoBoard.transform;
        if (scrapbook != null && scrapbook.activeSelf) return scrapbook.transform;
        if (partyOver != null && partyOver.activeSelf) return partyOver.transform;
        if (pickPanel != null && pickPanel.activeSelf) return pickPanel.transform;
        foreach (GameObject p in new[] { gonePanel, joinPanel, togetherPanel }) if (p != null && p.activeSelf) return p.transform;
        if (menuPanel != null && menuPanel.activeSelf) return menuPanel.transform;
        if (titlePanel != null && titlePanel.activeSelf) return titlePanel.transform;
        return null;
    }

    private bool IsFocusable(GameObject go)
    {
        if (go == null || !go.activeInHierarchy || focusScope == null || !go.transform.IsChildOf(focusScope)) return false;
        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.isActiveAndEnabled && s.IsInteractable();
    }

    private List<Selectable> FocusCandidates()
    {
        var list = new List<Selectable>();
        if (focusScope == null) return list;
        foreach (Selectable s in focusScope.GetComponentsInChildren<Selectable>(false))
        {
            if (IsFocusable(s.gameObject)) list.Add(s);
        }
        return list;
    }

    private void PickFocus()
    {
        GameObject pick = null;
        GameObject remembered;
        if (focusScope != null && focusMemory.TryGetValue(focusScope, out remembered) && IsFocusable(remembered)) pick = remembered;
        if (pick == null && focused != null)
        {
            // The highlighted button vanished (e.g. a new tab): take the nearest one.
            float best = float.MaxValue;
            foreach (Selectable s in FocusCandidates())
            {
                float d = (ScreenRect(s.transform).center - focusLastScreenPos).sqrMagnitude;
                if (d < best) { best = d; pick = s.gameObject; }
            }
        }
        if (pick == null) pick = DefaultFocus();
        SetFocus(pick);
    }

    private GameObject DefaultFocus()
    {
        if (focusScope == titlePanel.transform && IsFocusable(playButton)) return playButton;
        if (focusScope == photoBoard.transform && IsFocusable(photoTake)) return photoTake;
        if (focusScope == photoPrint.transform && IsFocusable(printBack)) return printBack;
        if (focusScope == pickPanel.transform && IsFocusable(pickGo)) return pickGo;
        if (focusScope == partyOver.transform && IsFocusable(againButton)) return againButton;
        if (focusScope == togetherPanel.transform && IsFocusable(togetherFirst)) return togetherFirst;
        if (focusScope == joinPanel.transform && IsFocusable(joinFirst)) return joinFirst;
        if (focusScope == menuPanel.transform && IsFocusable(resumeButton.gameObject)) return resumeButton.gameObject;
        if (focusScope == creditsPanel.transform)
        {
            foreach (Transform child in creditsEndButtons.transform)
            {
                if (IsFocusable(child.gameObject)) return child.gameObject;
            }
        }
        List<Selectable> all = FocusCandidates();
        return all.Count > 0 ? all[0].gameObject : null;
    }

    private void SetFocus(GameObject go)
    {
        focused = go;
        if (go == null) return;
        focusLastScreenPos = ScreenRect(go.transform).center;
        ScrollIntoView(go.transform);
        if (ClockShowing) clockOptionsUntil = Time.unscaledTime + 8f;
    }

    // ---------------------------------------------------------------- moving, pressing, back

    // Move the highlight one step (dir = left/right/up/down). Returns true if it moved (or a
    // slider changed).
    public bool FocusMove(Vector2 dir)
    {
        if (focusScope == null) focusScope = FocusScope();
        if (!IsFocusable(focused)) PickFocus();
        if (focused == null) return false;
        if (ClockShowing) clockOptionsUntil = Time.unscaledTime + 8f;

        Slider slider = focused.GetComponent<Slider>();
        if (slider != null && dir.y == 0f)
        {
            float before = slider.value;
            slider.value = Mathf.Clamp(slider.value + dir.x * 0.1f * (slider.maxValue - slider.minValue), slider.minValue, slider.maxValue);
            return !Mathf.Approximately(before, slider.value);
        }

        Rect from = ScreenRect(focused.transform);
        ScrollRect fromList = focused.GetComponentInParent<ScrollRect>();
        GameObject best = null;
        float bestScore = float.MaxValue;
        foreach (Selectable s in FocusCandidates())
        {
            if (s.gameObject == focused) continue;
            // Buttons scrolled out of sight in a list are only reached by moving through that
            // list, not by jumping in from outside it.
            ScrollRect list = s.GetComponentInParent<ScrollRect>();
            if (list != null && list != fromList && !VisibleIn(list, s.transform)) continue;
            Rect r = ScreenRect(s.transform);
            Vector2 delta = r.center - from.center;
            float along = Vector2.Dot(delta, dir);
            if (along <= 1f) continue;
            bool lined = dir.x != 0f
                ? r.yMin < from.yMax && r.yMax > from.yMin
                : r.xMin < from.xMax && r.xMax > from.xMin;
            float across = dir.x != 0f ? Mathf.Abs(delta.y) : Mathf.Abs(delta.x);
            float score = along + (lined ? across * 0.3f : across * 2.5f + 40f);
            if (score < bestScore) { bestScore = score; best = s.gameObject; }
        }
        if (best == null) return false;
        SetFocus(best);
        AudioDirector.Play("Click", 0.25f);
        return true;
    }

    // Press the highlighted button.
    public void FocusSubmit()
    {
        if (focusScope == null) focusScope = FocusScope();
        if (!IsFocusable(focused)) PickFocus();
        if (focused == null) return;
        GameObject target = focused;
        if (ClockShowing) clockOptionsUntil = Time.unscaledTime + 8f;
        ExecuteEvents.Execute(target, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    // Menu / Back / B: close the top menu. Returns true if something closed.
    public bool FocusBack()
    {
        if (ClockShowing) return false;           // the clock handles its own (FrogsUIClock.cs)
        if (CreditsShowing)
        {
            CloseCredits();
            return true;
        }
        if (photoPrint != null && photoPrint.activeSelf)
        {
            ClosePrint();
            return true;
        }
        if (album != null && album.activeSelf)
        {
            CloseAlbum();
            return true;
        }
        if (PhotoMode.Active)
        {
            ClosePhotoMode();
            return true;
        }
        if (scrapbook != null && scrapbook.activeSelf)
        {
            CloseScrapbook();
            return true;
        }
        if (pickPanel != null && pickPanel.activeSelf)
        {
            if (partySolo) ClosePartyMenus(); else ShowLineUp();
            return true;
        }
        if (togetherPanel != null && (togetherPanel.activeSelf || joinPanel.activeSelf || gonePanel.activeSelf))
        {
            CloseOnlineMenus();
            return true;
        }
        if (menuPanel != null && menuPanel.activeSelf)
        {
            CloseMenu();
            return true;
        }
        return false; // the title screen: on Apple TV, Menu goes back to the home screen
    }

    // ---------------------------------------------------------------- drawing

    private void DrawFocusRing()
    {
        if (focused == null)
        {
            focusRing.gameObject.SetActive(false);
            return;
        }
        if (!focusRing.gameObject.activeSelf) focusRing.gameObject.SetActive(true);
        if (focusRing.GetSiblingIndex() != root.childCount - 1) focusRing.SetAsLastSibling();
        Vector3[] corners = new Vector3[4];
        ((RectTransform)focused.transform).GetWorldCorners(corners);
        Vector3 a = root.InverseTransformPoint(corners[0]);
        Vector3 b = root.InverseTransformPoint(corners[2]);
        const float pad = 7f;
        Vector2 size = new Vector2(Mathf.Abs(b.x - a.x) + pad * 2f, Mathf.Abs(b.y - a.y) + pad * 2f);
        Vector2 centre = (Vector2)(a + b) * 0.5f;
        Vector2 rootPivotOffset = Vector2.Scale(root.rect.size, root.pivot - new Vector2(0.5f, 0.5f));
        focusRing.anchoredPosition = centre + rootPivotOffset;
        focusRing.sizeDelta = size;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
        focusRingImage.color = new Color(Gold.r, Gold.g, Gold.b, pulse);
        focusLastScreenPos = ScreenRect(focused.transform).center;
    }

    private static Rect ScreenRect(Transform t)
    {
        var rt = t as RectTransform;
        if (rt == null) return new Rect(t.position, Vector2.zero);
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
    }

    private static bool VisibleIn(ScrollRect list, Transform item)
    {
        if (list.viewport == null) return true;
        Rect view = ScreenRect(list.viewport);
        Rect r = ScreenRect(item);
        float overlap = Mathf.Min(view.yMax, r.yMax) - Mathf.Max(view.yMin, r.yMin);
        return overlap >= r.height * 0.5f;
    }

    // Scroll a list so the highlighted button is in view.
    private static void ScrollIntoView(Transform item)
    {
        ScrollRect scroll = item.GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        Canvas.ForceUpdateCanvases();
        Rect view = ScreenRect(scroll.viewport);
        Rect r = ScreenRect(item);
        float margin = 12f * scroll.viewport.lossyScale.y;
        float move = 0f;
        if (r.yMax + margin > view.yMax) move = r.yMax + margin - view.yMax;        // above: scroll up
        else if (r.yMin - margin < view.yMin) move = r.yMin - margin - view.yMin;   // below: scroll down
        if (move == 0f) return;
        float scale = scroll.content.lossyScale.y;
        if (scale <= 0f) return;
        Vector2 p = scroll.content.anchoredPosition;
        p.y -= move / scale;
        float maxY = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
        p.y = Mathf.Clamp(p.y, 0f, maxY);
        scroll.content.anchoredPosition = p;
        scroll.velocity = Vector2.zero;
    }
}
