using UnityEngine;

// WorldStyles (added Dec 2026): Chapter 2, "The Long Way Home". The spring thaw sweeps the frog
// far from his pond, and he hops his way back:
//
//    7  River Run        ride the logs; don't sit too long, and mind the waterfall
//    8  The Backyard     sprinklers, a lawnmower, and flies round the porch light
//    9  Rainy Street     puddles, bikes, umbrellas to hide under, drains that pop you out elsewhere
//   10  Desert Oasis     the sun dries you out: dash from pool to pool
//   11  Treetops         leap from leaf to leaf, glide, and don't let the flytraps get you
//   12  Glowworm Cave    every fly you eat makes you glow; bats hunt by sound
//   13  Under the Pond   swim, breathe bubbles, dodge the pike... then the Snapping Turtle
//   14  County Fair      the party: 60 seconds of flies and nothing that bites
//
// This file is the list of what each one looks like. What happens there is in World*.cs.
public class WorldStyle
{
    public string shortName, hint, music;
    public int easy, medium, hard;              // flies needed
    public float bird = 1.1f;                   // the eagle's speed
    public string ground = "Biomes/Ground_Pond";
    public Color groundTint = Color.white;
    public float tiling = 30f;
    // air and light (sun and ambient strengths are compared with the Pond's)
    public Color fog = Color.white;
    public float fogDensity;
    public Color ambient = new Color(0.56f, 0.70f, 0.96f);
    public float ambientStrength = 1f;
    public Color sun = new Color(1f, 0.92f, 0.76f);
    public float sunStrength = 1f;
    public Color tint = Color.white;
    public float saturation = 6f;
    // meadow, banks and sky
    public Color grassLow = C(0x3F6B1C), grassHigh = C(0x7CAC34), grassDry = C(0x98A644), shore = C(0xB8925C, 0.95f);
    public float grassHeight = 1f, wind = 1f, dapple = 0.6f, motes = 6f;
    public Color beam = C(0xFFE9B8, 0.08f), skyTop = C(0x3A93E0), skyLow = C(0xB9E3F8), cloud = C(0xFFFFFF, 0.95f), mote = C(0xFFF2A6, 0.7f);
    public bool stars;
    public Color shallow = new Color(0.30f, 0.86f, 0.80f, 0.50f), deep = new Color(0.02f, 0.44f, 0.60f, 0.93f);
    // the dark: the colour left when no lamp is near, and how dark it is (alpha)
    public Color gloom = new Color(1f, 1f, 1f, 0f);

    public static Color C(int hex, float a = 1f)
    {
        return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);
    }
}

public static class WorldStyles
{
    public const int River = 7, Backyard = 8, Street = 9, Desert = 10, Treetops = 11, Cave = 12, UnderPond = 13, Fair = 14;
    public const int ChapterOneLevels = 6, Count = 14;

    public static bool IsChapterTwo(int level) { return level > ChapterOneLevels; }

    private static readonly WorldStyle[] all = new WorldStyle[Count + 2];

    private static Color C(int hex, float a = 1f) { return WorldStyle.C(hex, a); }

    // The finale is fought at home, on the flooded pond.
    public const int TurtlePond = 15;

    public static WorldStyle For(int level)
    {
        if (level < River || level >= all.Length) return null;
        return all[level] ?? (all[level] = Make(level));
    }

    private static WorldStyle Make(int level)
    {
        switch (level)
        {
            case River: return new WorldStyle
            {
                shortName = "River", music = "FluffingaDuck", easy = 12, medium = 18, hard = 24, bird = 0.95f,
                hint = "The snow is melting! Hop from log to log.\nThey roll if you sit too long, and there's a waterfall ahead.",
                groundTint = new Color(1.0f, 1.04f, 0.84f), fog = C(0xCFE6F2), fogDensity = 0.003f, sun = C(0xFFF0CC), sunStrength = 1.02f,
                tint = new Color(0.98f, 1.01f, 1.03f), grassHeight = 0.9f, wind = 1.2f, dapple = 0.45f,
                shallow = new Color(0.42f, 0.84f, 0.92f, 0.62f), deep = new Color(0.05f, 0.44f, 0.72f, 0.95f), shore = C(0xA79A86, 0.95f),
            };
            case Backyard: return new WorldStyle
            {
                shortName = "Backyard", music = "EasyLemon", easy = 13, medium = 19, hard = 25, bird = 1.05f,
                hint = "Somebody's garden at dusk! Hide in the tall grass before it's mown.\nFlies gather whenever the porch light comes on.",
                ground = "Worlds/Ground_Lawn", groundTint = Color.white, tiling = 26f, fog = C(0xE6C4A6), fogDensity = 0.0015f, sun = C(0xFFDCB4), sunStrength = 1.05f, ambient = C(0xA8AEDC),
                tint = new Color(1.02f, 0.98f, 0.97f), grassLow = C(0x2F6A24), grassHigh = C(0x7FC043), grassDry = C(0x9CCB4E), wind = 0.7f, dapple = 0.25f, motes = 9f, mote = C(0xE8FF7A, 0.9f), saturation = 16f,
                skyTop = C(0x4B5FA8), skyLow = C(0xFFC9A0), cloud = C(0xFFD9C8, 0.8f), beam = C(0xFFC48A, 0.08f),
                shallow = new Color(0.45f, 0.86f, 0.98f, 0.6f), deep = new Color(0.10f, 0.55f, 0.86f, 0.9f), shore = C(0x7A6A48, 0.2f),
                gloom = new Color(0.62f, 0.62f, 0.80f, 0.75f),
            };
            case Street: return new WorldStyle
            {
                shortName = "Street", music = "Investigations", easy = 13, medium = 20, hard = 26, bird = 1.1f,
                hint = "Rain! Puddles make you quick, umbrellas hide you,\nand the drains pop you out somewhere else. Listen for bicycle bells!",
                ground = "Worlds/Ground_Asphalt", tiling = 34f, fog = C(0x8FA0B4), fogDensity = 0.006f, ambient = C(0x8FA6C8), ambientStrength = 0.95f, sun = C(0xC8D6EE), sunStrength = 0.75f,
                tint = new Color(0.94f, 0.98f, 1.05f), grassLow = C(0x34602A), grassHigh = C(0x6FA24A), dapple = 0f, motes = 0f, beam = C(0xC8D6EE, 0f),
                skyTop = C(0x66788E), skyLow = C(0xB4C0CC), cloud = C(0x8E9AAA, 1f), mote = C(0xFFFFFF, 0.4f),
                shallow = new Color(0.52f, 0.66f, 0.80f, 0.55f), deep = new Color(0.20f, 0.34f, 0.52f, 0.82f), shore = C(0x3A3E48, 0.5f),
                gloom = new Color(0.80f, 0.86f, 1.0f, 0.8f),
            };
            case Desert: return new WorldStyle
            {
                shortName = "Desert", music = "SneakySnitch", easy = 13, medium = 20, hard = 26, bird = 1.1f,
                hint = "It's hot! You dry out in the sun, so dash from pool to pool.\nPalms and cactuses give a little shade.",
                ground = "Worlds/Ground_Sand", tiling = 22f, fog = C(0xF2D9A8), fogDensity = 0.004f, ambient = C(0xBFC6DA), sun = C(0xFFEBC0), sunStrength = 1.08f,
                tint = new Color(1.03f, 1f, 0.95f), grassLow = C(0x5F7A2C), grassHigh = C(0xA6BE50), grassDry = C(0xD0B45C), shore = C(0xC98F52, 0.9f), grassHeight = 1.1f, wind = 0.8f, dapple = 0f, motes = 5f, mote = C(0xFFE3A8, 0.6f),
                skyTop = C(0x3E9FE6), skyLow = C(0xFBE6BE), cloud = C(0xFFFFFF, 0.35f), beam = C(0xFFE0A0, 0.05f),
                shallow = new Color(0.36f, 0.92f, 0.86f, 0.6f), deep = new Color(0.02f, 0.55f, 0.66f, 0.95f),
            };
            case Treetops: return new WorldStyle
            {
                shortName = "Treetops", music = "Carefree", easy = 12, medium = 18, hard = 24, bird = 1.0f,
                hint = "It's a long way down! Leap from leaf to leaf.\nPress jump again in the air to glide. Flytraps snap!",
                fog = C(0x6FA88C), fogDensity = 0.022f, ambient = C(0x9FD0B8), sun = C(0xFFF3C4), sunStrength = 1.05f,
                tint = new Color(0.98f, 1.03f, 0.95f), dapple = 0.5f, motes = 12f, mote = C(0xF4FFB0, 0.8f),
                skyTop = C(0x4FA8D8), skyLow = C(0xCDEBC8), cloud = C(0xFFFFFF, 0.9f), beam = C(0xF0FFC0, 0.14f),
            };
            case Cave: return new WorldStyle
            {
                shortName = "Cave", music = "SneakySnitch", easy = 12, medium = 18, hard = 24, bird = 0f,
                hint = "So dark! Every fly you eat makes you glow brighter.\nBats hunt by sound: jump, then get out of there.",
                ground = "Worlds/Ground_Rock", groundTint = Color.white, tiling = 24f, fog = C(0x0A0E1C), fogDensity = 0.012f, ambient = C(0xB0B8D8), sun = C(0xDCE4FF), sunStrength = 0.9f,
                saturation = 10f, dapple = 0f, motes = 8f, mote = C(0x8CFFE0, 0.9f), beam = C(0xA9C4FF, 0f),
                skyTop = C(0x04060E), skyLow = C(0x0A1020), cloud = C(0x101830, 0f), shore = C(0x4A5670, 0.8f),
                shallow = new Color(0.30f, 1f, 0.90f, 0.7f), deep = new Color(0.04f, 0.50f, 0.66f, 0.95f),
                gloom = new Color(0.050f, 0.060f, 0.110f, 1f),
            };
            case UnderPond: return new WorldStyle
            {
                shortName = "Under", music = "FrostWaltz", easy = 13, medium = 20, hard = 26, bird = 0f,
                hint = "Almost home: right under your own pond! Jump to swim up.\nWatch your air, catch bubbles, and keep clear of the pike.",
                ground = "Worlds/Ground_Sand", groundTint = new Color(0.62f, 0.84f, 0.86f), tiling = 22f, fog = C(0x1F7F9C), fogDensity = 0.020f, ambient = C(0x7CC4DC), sun = C(0xC8F4F0), sunStrength = 0.95f,
                tint = new Color(0.82f, 1.0f, 1.06f), grassLow = C(0x0F4E46), grassHigh = C(0x3FA374), grassDry = C(0x8CBF5A), grassHeight = 1.25f, wind = 3.2f, dapple = 1f, motes = 12f, mote = C(0xD8FFFF, 0.5f),
                skyTop = C(0x1C86A8), skyLow = C(0x0E5474), cloud = C(0xFFFFFF, 0f), beam = C(0xBFF4FF, 0.20f), shore = C(0xB8925C, 0f),
            };
            case Fair: return new WorldStyle
            {
                shortName = "Fair", music = "FluffingaDuck", easy = 0, medium = 0, hard = 0, bird = 0f,
                hint = "You did it! The whole pond has thrown a party.\n60 seconds, flies everywhere, and nothing here bites.",
                ground = "Worlds/Ground_Lawn", tiling = 26f, fog = C(0x2A2A5C), fogDensity = 0.004f, ambient = C(0x9CA4E0), sun = C(0xB8C4FF), sunStrength = 0.75f,
                saturation = 14f, grassLow = C(0x2A5230), grassHigh = C(0x5E9A58), grassHeight = 0.7f, dapple = 0f, motes = 10f, mote = C(0xFFE08A, 0.9f), beam = C(0xFFFFFF, 0f),
                skyTop = C(0x10163E), skyLow = C(0x6A4A8C), cloud = C(0x54508C, 0.5f), stars = true,
                gloom = new Color(0.56f, 0.56f, 0.86f, 0.9f), shore = C(0x5A4A3C, 0.35f),
            };
            default: return new WorldStyle // the Snapping Turtle, on the pond at sunrise
            {
                shortName = "Home", music = "VolatileReaction", bird = 0f,
                hint = "The pond! At last! Everything is quiet...\nthat big mossy island looks like a nice place for a rest.",
                ground = "Biomes/Ground_Lake", groundTint = new Color(0.90f, 1.08f, 0.78f), grassLow = C(0x3F7A2A), grassHigh = C(0x9CCB4C), grassDry = C(0xCFCB62), tiling = 36f, fog = C(0xFFD9BE), fogDensity = 0.002f, sun = C(0xFFE2B8), sunStrength = 1.12f, saturation = 14f, ambient = C(0xA0A8E0),
                tint = new Color(1.03f, 0.99f, 0.96f), skyTop = C(0x6C8FD8), skyLow = C(0xFFD0A8), cloud = C(0xFFE4D8, 0.9f), beam = C(0xFFD9A0, 0.12f), dapple = 0.4f,
                shallow = new Color(0.34f, 0.88f, 0.96f, 0.6f), deep = new Color(0.02f, 0.46f, 0.80f, 0.95f),
            };
        }
    }
}
