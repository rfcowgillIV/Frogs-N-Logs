using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// FrogsUIAccess (added Nov 2026): accessibility options, in Settings > Graphics.
//
//   Text size       Normal, Large or Largest, for the menus, the score and the messages.
//                   Buttons shrink their own label back down if it wouldn't fit, and the
//                   title screen grows a little less so it still fits on the screen.
//   High contrast   Solid menu backgrounds with brighter text, and bright rings in the pond:
//                   gold around every fly, red under the bird, snakes and other dangers
//                   (HighContrastMarkers.cs).
//   Calmer screen   No camera shake and no lightning flashes.
//
// (The colour-blind friendly filter is under Graphics > Filter.)
//
// Big text, bold colours, calm waters: everyone's welcome at the pond.
public partial class FrogsUI
{
    private struct TextLook
    {
        public int size, min, max;
        public bool bestFit;
        public HorizontalWrapMode wrap;
        public VerticalWrapMode vwrap;
        public Color color;
    }

    private readonly Dictionary<Text, TextLook> textLooks = new Dictionary<Text, TextLook>();
    private readonly Dictionary<Image, Color> backdropLooks = new Dictionary<Image, Color>();
    private float appliedTextScale = 1f;
    private bool appliedContrast;

    private static readonly Color ContrastSoft = Color.white;
    private static readonly Color ContrastMuted = new Color(0.86f, 0.90f, 0.84f, 1f);

    private void BuildAccessibilitySection(RectTransform rt)
    {
        Label(rt, "ACCESSIBILITY", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform sizes = Row("Text Size", rt, 8f);
        Text name = Label(sizes, "Text size", 22, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
        name.GetComponent<LayoutElement>().preferredWidth = 200f;
        string[] names = { "Normal", "Large", "Largest" };
        for (int i = 0; i < names.Length; i++)
        {
            int captured = i;
            Button b = MakeButton(sizes, names[i], 22, () => GameSettings.TextSize = captured, 150f, 48f);
            Image img = b.GetComponent<Image>();
            refreshers.Add(() => SetSelected(img, GameSettings.TextSize == captured));
        }
        ToggleRow(rt, "High contrast (bright rings mark flies and dangers)", () => GameSettings.HighContrast, on => GameSettings.HighContrast = on);
        ToggleRow(rt, "Calmer screen (no shaking or lightning flashes)", () => GameSettings.ReduceMotion, on => GameSettings.ReduceMotion = on);
        refreshers.Add(ApplyAccessibility);
    }

    // Text size and contrast for everything on screen. Runs whenever a setting changes.
    private void ApplyAccessibility()
    {
        if (root == null) return;
        float scale = GameSettings.TextScale;
        bool contrast = GameSettings.HighContrast;
        if (Mathf.Approximately(scale, appliedTextScale) && contrast == appliedContrast) return;
        appliedTextScale = scale;
        appliedContrast = contrast;

        var texts = new List<Text>(root.GetComponentsInChildren<Text>(true));
        // The level's own fly counter lives outside the menus.
        foreach (ScoreCounter counter in FindObjectsByType<ScoreCounter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Text t = counter.GetComponent<Text>();
            if (t != null) texts.Add(t);
        }

        foreach (Text t in texts)
        {
            if (t == null) continue;
            TextLook look;
            if (!textLooks.TryGetValue(t, out look))
            {
                look = new TextLook
                {
                    size = t.fontSize, min = t.resizeTextMinSize, max = t.resizeTextMaxSize,
                    bestFit = t.resizeTextForBestFit, wrap = t.horizontalOverflow, vwrap = t.verticalOverflow, color = t.color,
                };
                textLooks[t] = look;
            }

            // The title card has to fit on one screen, so it grows less.
            float s = titlePanel != null && t.transform.IsChildOf(titlePanel.transform) ? Mathf.Min(scale, 1.1f) : scale;
            bool onButton = t.GetComponentInParent<Button>() != null;
            if (s <= 1.001f)
            {
                ShrinkToFit fit = t.GetComponent<ShrinkToFit>();
                if (fit != null) fit.enabled = false;
                t.fontSize = look.size;
                t.resizeTextForBestFit = look.bestFit;
                t.resizeTextMinSize = look.min;
                t.resizeTextMaxSize = look.max;
                t.horizontalOverflow = look.wrap;
                t.verticalOverflow = look.vwrap;
            }
            else if (look.bestFit)
            {
                t.resizeTextMaxSize = Mathf.RoundToInt(look.max * s);
                t.fontSize = Mathf.RoundToInt(look.size * s);
            }
            else if (onButton)
            {
                // Grow, but never spill out of the button (ShrinkToFit steps it down to fit).
                t.resizeTextForBestFit = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.fontSize = Mathf.RoundToInt(look.size * s);
                ShrinkToFit fit = t.GetComponent<ShrinkToFit>();
                if (fit == null) fit = t.gameObject.AddComponent<ShrinkToFit>();
                fit.enabled = true;
                fit.wanted = t.fontSize;
                fit.smallest = Mathf.Max(10, Mathf.RoundToInt(look.size * 0.6f));
            }
            else
            {
                t.fontSize = Mathf.RoundToInt(look.size * s);
            }

            // Brighter grey-green text with high contrast (other colours stay as they are).
            if (look.color == Soft) t.color = contrast ? ContrastSoft : Soft;
            else if (look.color == Muted) t.color = contrast ? ContrastMuted : Muted;
        }

        // Menu dimming: nearly solid with high contrast, so the pond behind doesn't distract.
        foreach (FullScreenBackdrop backdrop in root.GetComponentsInChildren<FullScreenBackdrop>(true))
        {
            Image img = backdrop.GetComponent<Image>();
            if (img == null) continue;
            Color original;
            if (!backdropLooks.TryGetValue(img, out original)) backdropLooks[img] = original = img.color;
            img.color = contrast ? new Color(original.r * 0.5f, original.g * 0.5f, original.b * 0.5f, Mathf.Max(original.a, 0.9f)) : original;
        }

        HighContrastMarkers.Ensure();
    }
}
