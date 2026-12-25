using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// PhotoFrames (added Dec 2026): the borders for photo mode. Each one is built out of ordinary menu
// pieces, so the one you see while you line the picture up is the very same one that's printed
// (FrogsUIPhoto.cs builds it twice: once on the screen, once in the photo booth).
//
// You've been framed.
public static class PhotoFrames
{
    public static readonly string[] Names = { "None", "Polaroid", "Postcard", "Storybook", "Film", "Comic" };
    public const int None = 0, Polaroid = 1, Postcard = 2, Story = 3, Film = 4, Comic = 5;

    // How wide it is for its height. 0: as big as the screen.
    public static float Shape(int frame) { return frame == Polaroid ? 0.86f : frame == Postcard ? 1.5f : 0f; }

    // The middle of the part you can see through, 0-1 from the bottom left.
    public static Vector2 Eye(int frame) { return frame == Polaroid ? new Vector2(0.5f, 0.57f) : new Vector2(0.5f, 0.5f); }

    private static readonly Color Card = new Color(0.985f, 0.975f, 0.945f), Ink = new Color(0.22f, 0.17f, 0.24f), Cream = new Color(1f, 0.96f, 0.84f),
        Black = new Color(0.05f, 0.05f, 0.06f), Leaf = new Color(0.62f, 0.86f, 0.32f), Bark = new Color(0.16f, 0.08f, 0.03f);

    public static string Today { get { return DateTime.Now.ToString("MMM d, yyyy", CultureInfo.InvariantCulture); } }

    // Fills "area" (w by h) with the border.
    public static void Build(RectTransform area, int frame, float w, float h, Font font, string place, string day)
    {
        float u = h / 700f; // so it's the same at any size
        switch (frame)
        {
            case Polaroid:
            {
                float side = 0.055f, top = side * w / h, foot = 0.175f;
                Border(area, Card, side, top, foot);
                Color line = new Color(0f, 0f, 0f, 0.22f);
                float lx = 2f * u / w, ly = 2f * u / h;
                Box(area, line, side, 1f - side, 1f - top - ly, 1f - top);
                Box(area, line, side, side + lx, foot, 1f - top);
                Box(area, line, 1f - side - lx, 1f - side, foot, 1f - top);
                Box(area, line, side, 1f - side, foot, foot + ly);
                Words(area, font, place, 50f * u, Ink, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, 0.05f, 0.95f, 0.055f, foot - 0.01f, -1.2f);
                Words(area, font, "Frogs-N-Logs", 17f * u, new Color(Ink.r, Ink.g, Ink.b, 0.55f), FontStyle.Normal, TextAnchor.MiddleLeft, 0.06f, 0.5f, 0.012f, 0.052f);
                Words(area, font, day, 17f * u, new Color(Ink.r, Ink.g, Ink.b, 0.55f), FontStyle.Normal, TextAnchor.MiddleRight, 0.5f, 0.94f, 0.012f, 0.052f);
                break;
            }
            case Postcard:
            {
                float e = 0.026f;
                Border(area, Card, e, e * w / h, e * w / h);
                Text hello = Words(area, font, "Greetings from", 38f * u, Cream, FontStyle.BoldAndItalic, TextAnchor.LowerLeft, 0.055f, 0.8f, 0.235f, 0.34f, 3f);
                Around(hello, Bark, 2.2f * u);
                Text name = Words(area, font, place.ToUpperInvariant(), 92f * u, Leaf, FontStyle.Bold, TextAnchor.LowerLeft, 0.05f, 0.95f, 0.055f, 0.25f, 3f);
                Around(name, Bark, 4.5f * u);
                // The stamp.
                RectTransform stamp = Box(area, Card, 0.855f, 0.955f, 0.755f, 0.945f).rectTransform;
                stamp.localRotation = Quaternion.Euler(0f, 0f, -4f);
                Box(stamp, new Color(0.56f, 0.78f, 0.90f), 0.08f, 0.92f, 0.07f, 0.93f);
                Image face = Box(stamp, Color.white, 0.12f, 0.88f, 0.26f, 0.90f);
                face.sprite = StoryArt.Get("Skins/" + Shop.EquippedSkin.Replace("skin.", ""));
                if (face.sprite == null) face.sprite = StoryArt.Get("FlyIcon");
                face.preserveAspect = true;
                face.enabled = face.sprite != null;
                Words(stamp, font, "5 FLIES", 15f * u, Ink, FontStyle.Bold, TextAnchor.MiddleCenter, 0.08f, 0.92f, 0.08f, 0.25f);
                Words(area, font, "Frogs-N-Logs  ·  " + day, 16f * u, new Color(1f, 1f, 1f, 0.85f), FontStyle.Bold, TextAnchor.LowerRight, 0.5f, 0.96f, 0.05f, 0.09f);
                break;
            }
            case Story:
            {
                Border(area, Bark, 26f * u / w, 26f * u / h, 26f * u / h); // (behind the round corners)
                Image wood = Box(area, Color.white, 0f, 1f, 0f, 1f);
                wood.sprite = StoryArt.Get("WoodPanel", 72f);
                wood.type = Image.Type.Sliced;
                wood.fillCenter = false;
                wood.pixelsPerUnitMultiplier = 1.05f / u;
                wood.enabled = wood.sprite != null;
                float half = Mathf.Min(0.42f, (0.5f * place.Length * 21f + 70f) * u / w);
                Image plate = Box(area, new Color(0.65f, 0.42f, 0.22f), 0.5f - half, 0.5f + half, 0.008f, 0.098f);
                plate.sprite = StoryArt.Get("WoodButton", 26f);
                plate.type = Image.Type.Sliced;
                plate.pixelsPerUnitMultiplier = 1.35f / u;
                Text t = Words(plate.rectTransform, font, place, 34f * u, Cream, FontStyle.Bold, TextAnchor.MiddleCenter, 0.05f, 0.95f, 0.08f, 0.94f);
                Around(t, new Color(0.12f, 0.05f, 0.02f, 0.9f), 1.6f * u);
                break;
            }
            case Film:
            {
                float bar = 0.105f;
                Box(area, Black, 0f, 1f, 0f, bar);
                Box(area, Black, 0f, 1f, 1f - bar, 1f);
                int holes = Mathf.Max(6, Mathf.RoundToInt(w / (62f * u)));
                for (int i = 0; i < holes; i++)
                {
                    float x = (i + 0.5f) / holes, half = 14f * u / w;
                    foreach (float y in new[] { bar * 0.62f, 1f - bar * 0.62f })
                    {
                        Image hole = Box(area, new Color(0.93f, 0.92f, 0.88f), x - half, x + half, y - 13f * u / h, y + 13f * u / h);
                        hole.sprite = StoryArt.Get("Inset", 20f);
                        hole.type = Image.Type.Sliced;
                        hole.pixelsPerUnitMultiplier = 3.2f / u;
                    }
                }
                Color gold = new Color(1f, 0.72f, 0.22f);
                Words(area, font, "FROGS-N-LOGS 400", 15f * u, gold, FontStyle.Bold, TextAnchor.MiddleLeft, 0.03f, 0.5f, 0f, bar * 0.30f);
                Words(area, font, place.ToUpperInvariant() + "    12A", 15f * u, gold, FontStyle.Bold, TextAnchor.MiddleRight, 0.5f, 0.97f, 0f, bar * 0.30f);
                break;
            }
            case Comic:
            {
                float e = 16f * u / w, f = 16f * u / h, lx = 5f * u / w, ly = 5f * u / h;
                Frame(area, Black, e - lx, f - ly, e, f);
                Border(area, Color.white, e - lx, f - ly, f - ly);
                float wide = Mathf.Min(0.7f, (Mathf.Max(place.Length * 21f, 230f) + 60f) * u / w), tall = 104f * u / h;
                Box(area, Black, e - lx, e + wide + lx, 1f - f - tall - ly, 1f - f + ly);
                RectTransform box = Box(area, new Color(1f, 0.90f, 0.42f), e, e + wide, 1f - f - tall, 1f - f).rectTransform;
                Words(box, font, "MEANWHILE...", 24f * u, Black, FontStyle.BoldAndItalic, TextAnchor.LowerLeft, 0.07f, 0.95f, 0.52f, 0.92f);
                Words(box, font, place.ToUpperInvariant(), 33f * u, Black, FontStyle.Bold, TextAnchor.UpperLeft, 0.07f, 0.95f, 0.06f, 0.54f);
                break;
            }
        }
    }

    // ---- pieces ----

    private static Image Box(RectTransform parent, Color colour, float left, float right, float bottom, float top)
    {
        var go = new GameObject("Piece", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(left, bottom);
        rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    private static void Border(RectTransform area, Color colour, float side, float top, float foot)
    {
        Box(area, colour, 0f, side, 0f, 1f);
        Box(area, colour, 1f - side, 1f, 0f, 1f);
        Box(area, colour, side, 1f - side, 1f - top, 1f);
        Box(area, colour, side, 1f - side, 0f, foot);
    }

    // A thin line just inside: from (x0, y0) to (x1, y1) in from the edges.
    private static void Frame(RectTransform area, Color colour, float x0, float y0, float x1, float y1)
    {
        Box(area, colour, x0, x1, y0, 1f - y0);
        Box(area, colour, 1f - x1, 1f - x0, y0, 1f - y0);
        Box(area, colour, x0, 1f - x0, y0, y1);
        Box(area, colour, x0, 1f - x0, 1f - y1, 1f - y0);
    }

    private static Text Words(RectTransform parent, Font font, string words, float size, Color colour, FontStyle style, TextAnchor anchor,
                              float left, float right, float bottom, float top, float turn = 0f)
    {
        var go = new GameObject("Words", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(left, bottom);
        rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0f, 0f, turn);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = words;
        t.fontStyle = style;
        t.color = colour;
        t.alignment = anchor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.fontSize = Mathf.Max(4, Mathf.RoundToInt(size));
        t.resizeTextForBestFit = true; // (a long name shrinks rather than losing its end)
        t.resizeTextMinSize = 4;
        t.resizeTextMaxSize = t.fontSize;
        return t;
    }

    private static void Around(Text t, Color colour, float width)
    {
        // Two outlines, one inside the other: thick enough to read over anything.
        foreach (float k in new[] { 0.6f, 1f })
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = colour;
            o.effectDistance = new Vector2(width * k, -width * k);
        }
    }
}
