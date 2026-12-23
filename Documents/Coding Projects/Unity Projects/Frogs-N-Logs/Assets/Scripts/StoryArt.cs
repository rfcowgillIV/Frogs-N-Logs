using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// StoryArt (added Dec 2026): the carved wood and vines the Storybook menus are made of.
// The pictures were drawn for this game (Tools/storybook/ui.py). Panels and buttons stretch
// without stretching their corners; buttons are pale wood, so each one can be stained any
// colour (brown, mossy green when chosen, lily green for PLAY).
public static class StoryArt
{
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static Sprite Get(string name, float border = 0f)
    {
        Sprite s;
        if (sprites.TryGetValue(name, out s) && s != null) return s;
        var tex = Resources.Load<Texture2D>("Storybook/" + name);
        if (tex == null) return null; // (the plain flat colours still work)
        s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
        s.name = name;
        sprites[name] = s;
        return s;
    }

    private static bool Dress(Image image, string name, float border, float scale)
    {
        Sprite s = Get(name, border);
        if (image == null || s == null) return false;
        image.sprite = s;
        image.type = border > 0f ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = scale;
        return true;
    }

    // A big framed board. (Its colour becomes white: the wood has its own.)
    public static void Board(Image image, float scale = 1.35f)
    {
        if (Dress(image, "WoodPanel", 72f, scale)) image.color = Color.white;
    }

    public static void Button(Image image) { Dress(image, "WoodButton", 26f, 1.35f); }
    public static void Rounded(Image image) { Dress(image, "Inset", 20f, 1.4f); }
    public static void Picture(Image image, string name) { if (Dress(image, name, 0f, 1f)) image.color = Color.white; }
}
