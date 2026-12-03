using UnityEngine;

// ControllerSkins (added Nov 2026): the colours of the controller picture on the Controls page.
//
// Pick a colour that matches your own controller, separately for each kind (so a black
// PlayStation controller and a gold Switch controller each look right), or make a custom one:
// the left side, the middle and the right side can each have their own colour, which covers
// two-tone pads and controllers with differently coloured halves.
//
// The picture is drawn in light grey layers (tools/make_controller_art.py) and tinted here.
//
// Dec 2026: a controller with its own name (one you renamed in Bluetooth settings, like
// "Cosmic Red DualSense", which Apple devices pass on to the game) keeps its own colour, and
// the first time it connects the colour is guessed from the name (red, white, midnight black,
// galactic purple, ...). Controllers with only the maker's name ("DualSense Wireless
// Controller") share one colour per kind, as before: nothing tells two of them apart.
// Later the game may read the real colour from controllers that report it (Switch
// controllers in the computer apps).
//
// Kermit says green is easy. We say every colour is.
public static class ControllerSkins
{
    public class Skin
    {
        public string id, name;
        public Color left, centre, right;
    }

    private static Color C(string hex)
    {
        Color c;
        return ColorUtility.TryParseHtmlString("#" + hex, out c) ? c : Color.white;
    }

    private static Skin S(string id, string name, string left, string centre, string right)
    {
        return new Skin { id = id, name = name, left = C(left), centre = C(centre), right = C(right) };
    }

    public const string CustomId = "custom";

    public static readonly Skin[] Presets =
    {
        S("pond", "Pond green", "4B6A4E", "3A4E3C", "4B6A4E"),
        S("white", "White and black", "F4F4F2", "2A2B2E", "F4F4F2"),
        S("black", "Black", "34363B", "1E1F22", "34363B"),
        S("red", "Red", "C8282E", "1E1F22", "C8282E"),
        S("blue", "Blue", "2F5FD0", "1E1F22", "2F5FD0"),
        S("purple", "Purple", "6B4BC8", "1E1F22", "6B4BC8"),
        S("pink", "Pink", "F2A6C8", "F4F4F2", "F2A6C8"),
        S("grey", "Grey", "8E9196", "4A4C50", "8E9196"),
        S("gold", "Gold", "D8B04A", "F4F0E4", "D8B04A"),
        S("neon", "Blue and red", "2EB4E6", "2A2B2E", "F0503C"),
    };

    // Colours for custom skins.
    public static readonly Color[] Palette =
    {
        C("F4F4F2"), C("C4C6CA"), C("8E9196"), C("34363B"), C("1E1F22"), C("C8282E"), C("F0503C"),
        C("F07A2A"), C("E8C93A"), C("D8B04A"), C("4CB050"), C("4B6A4E"), C("2BB3A8"), C("2EB4E6"),
        C("2F5FD0"), C("1F2E6B"), C("6B4BC8"), C("F2A6C8"),
    };

    private static string KindKey(ControllerKind kind)
    {
        return "pad.skin." + (kind == ControllerKind.None ? ControllerKind.Generic : kind);
    }

    // The connected controller's own name, if it has one (not just the maker's model name).
    public static string PersonalName(ControllerKind kind)
    {
        if (Controllers.PretendKind != ControllerKind.None && PretendName == null) return null;
        string name = PretendName ?? Controllers.CurrentName;
        if (string.IsNullOrEmpty(name) || name == Controllers.Name(kind)) return null;
        string n = name.ToLowerInvariant().Trim();
        foreach (string stock in StockNames)
        {
            if (n == stock) return null;
        }
        return name;
    }

    // For the play tests: pretend the connected controller has this name.
    public static string PretendName;

    // The names controllers have before anyone renames them.
    private static readonly string[] StockNames =
    {
        "dualsense wireless controller", "dualsense edge wireless controller", "wireless controller",
        "dualshock 4", "dualshock 4 wireless controller", "ps4 controller", "ps5 controller",
        "xbox wireless controller", "xbox 360 controller", "xbox one controller", "xbox controller",
        "xbox elite wireless controller", "xbox series x controller",
        "pro controller", "nintendo switch pro controller", "switch pro controller", "joy-con (l)",
        "joy-con (r)", "joy-con (l/r)", "joy-con (l+r)", "joy-con", "joy-con 2 (l)", "joy-con 2 (r)",
        "nso gamecube controller", "8bitdo pro 2", "game controller",
    };

    private static string Key(ControllerKind kind)
    {
        string personal = PersonalName(kind);
        if (personal == null) return KindKey(kind);
        return "pad.skin.name." + personal.ToLowerInvariant().Trim().Replace(' ', '_');
    }

    public static string SkinId(ControllerKind kind)
    {
        string key = Key(kind);
        string id = GameSettings.GetText(key, "");
        if (id != "") return id;
        // First time this named controller connects: guess its colour from its name (or start
        // from this kind's colour), and remember it.
        string personal = PersonalName(kind);
        if (personal == null) return "pond";
        id = GuessFromName(personal) ?? GameSettings.GetText(KindKey(kind), "pond");
        GameSettings.SetText(key, id);
        return id;
    }

    // Colour words (and a few special editions) in a controller's name -> a preset.
    private static readonly string[][] NameWords =
    {
        new[] { "neon", "neon" },
        new[] { "cosmic red", "red" }, new[] { "volcanic red", "red" }, new[] { "red", "red" },
        new[] { "midnight black", "black" }, new[] { "black", "black" }, new[] { "final fantasy", "black" },
        new[] { "galactic purple", "purple" }, new[] { "purple", "purple" },
        new[] { "starlight blue", "blue" }, new[] { "cobalt blue", "blue" }, new[] { "blue", "blue" },
        new[] { "god of war", "blue" }, new[] { "ragnarok", "blue" }, new[] { "ragnarök", "blue" },
        new[] { "nova pink", "pink" }, new[] { "pink", "pink" },
        new[] { "grey", "grey" }, new[] { "gray", "grey" }, new[] { "silver", "grey" }, new[] { "camo", "grey" },
        new[] { "last of us", "grey" },
        new[] { "gold", "gold" }, new[] { "zelda", "gold" },
        new[] { "green", "pond" },
        new[] { "white", "white" },
    };

    public static string GuessFromName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string n = " " + System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(), "[^a-zà-ÿ0-9]+", " ").Trim() + " ";
        foreach (string[] w in NameWords)
        {
            if (n.Contains(" " + w[0] + " ")) return w[1];
        }
        return null;
    }

    public static void Choose(ControllerKind kind, string id) { GameSettings.SetText(Key(kind), id); }

    // Left side, middle, right side.
    public static Color[] Colors(ControllerKind kind)
    {
        string id = SkinId(kind);
        if (id == CustomId) return Custom(kind);
        foreach (Skin s in Presets)
        {
            if (s.id == id) return new[] { s.left, s.centre, s.right };
        }
        return new[] { Presets[0].left, Presets[0].centre, Presets[0].right };
    }

    public static Color[] Custom(ControllerKind kind)
    {
        string saved = GameSettings.GetText(Key(kind) + ".custom", "");
        Color[] colors = { Presets[0].left, Presets[0].centre, Presets[0].right };
        string[] parts = saved.Split(',');
        for (int i = 0; i < 3 && i < parts.Length; i++)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString("#" + parts[i], out c)) colors[i] = c;
        }
        return colors;
    }

    // Switch to the custom skin; the first time, it starts from the colours showing now.
    public static void UseCustom(ControllerKind kind)
    {
        if (GameSettings.GetText(Key(kind) + ".custom", "") == "")
        {
            Color[] now = Colors(kind);
            GameSettings.SetText(Key(kind) + ".custom", ColorUtility.ToHtmlStringRGB(now[0]) + ","
                + ColorUtility.ToHtmlStringRGB(now[1]) + "," + ColorUtility.ToHtmlStringRGB(now[2]));
        }
        Choose(kind, CustomId);
    }

    // Set one part (0 left, 1 middle, 2 right) of this controller kind's custom skin, and use it.
    public static void SetCustomPart(ControllerKind kind, int part, Color color)
    {
        Color[] colors = Custom(kind);
        colors[Mathf.Clamp(part, 0, 2)] = color;
        GameSettings.SetText(Key(kind) + ".custom", ColorUtility.ToHtmlStringRGB(colors[0]) + ","
            + ColorUtility.ToHtmlStringRGB(colors[1]) + "," + ColorUtility.ToHtmlStringRGB(colors[2]));
        Choose(kind, CustomId);
    }
}
