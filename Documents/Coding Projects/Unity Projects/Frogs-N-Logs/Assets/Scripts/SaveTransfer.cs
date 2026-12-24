using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// SaveTransfer (added Nov 2026): move your progress between devices with a save code.
//
// Settings > Game > "Copy save code" turns your progress into a short code like
// FROG-1A2B3-C4D5E-...; "Enter save code" on any other version of the game (web, Mac,
// Windows, iPhone, iPad, Android, Apple TV) brings it over. Nothing is sent anywhere: the
// code is the whole save.
//
// What travels: fly wallet and lifetime counters, best scores, levels reached and stars on
// every difficulty, shop items and what's equipped, achievements, the critter scrapbook, the
// best Endless Hop and fair game scores, and whether the tutorial was seen. Device settings (volume, graphics, keys) stay with each device.
//
// Loading a code combines it with what's already there and keeps the best of both (more
// flies, more stars, every item and achievement from either), so a code can never make you
// lose progress.
//
// The format is versioned (the first byte), and cloud save (CloudSave.cs, Dec 2026) keeps your
// progress in the very same codes. Shop items and achievements are stored in list order: only ever add new ones at
// the END of Shop.Items and Achievements.All.
//
// Pack your frog. Ribbit and go.
public static class SaveTransfer
{
    public const string CodePrefix = "FROG-";
    // 2 (Dec 2026) adds Endless Hop, the fair games and the scrapbook at the end; 3, Chapter 2's stars.
    private const byte Version = 3;
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; // Crockford base 32: no I, L, O or U

    private static readonly string[] DifficultyNames = { "Easy", "Medium", "Hard" };
    private static readonly string[] Counters = { "wallet", "lifetimeFlies", "stuns", "tongueCatches", "buddyChases", "tutorial" };

    private static int Get(string key, int fallback = 0) { return PlayerPrefs.GetInt("FNL." + key, fallback); }

    // ---------------------------------------------------------------- making a code

    public static string MakeCode()
    {
        var bytes = new List<byte> { Version };
        foreach (string c in Counters) WriteNumber(bytes, Get(c));
        for (int d = 0; d < 3; d++) WriteNumber(bytes, Get("best." + d));
        for (int d = 0; d < 3; d++)
        {
            string diff = DifficultyNames[d];
            bytes.Add((byte)Mathf.Clamp(Get("reached." + diff, 1), 1, LevelProgress.LevelCount));
            int stars = 0;
            for (int level = 1; level <= LevelProgress.ChapterOne; level++)
                stars |= Mathf.Clamp(Get("stars" + level + "." + diff), 0, 3) << ((level - 1) * 2);
            bytes.Add((byte)(stars & 0xFF));
            bytes.Add((byte)(stars >> 8));
        }

        WriteNumber(bytes, Shop.Items.Length);
        // One bit each: got it or not. Then the few that go up in levels.
        WriteBits(bytes, Shop.Items.Length, i => Get("shop." + Shop.Items[i].id) > 0);
        var levelled = new List<int>();
        for (int i = 0; i < Shop.Items.Length; i++) if (Get("shop." + Shop.Items[i].id) > 1) levelled.Add(i);
        WriteNumber(bytes, levelled.Count);
        foreach (int i in levelled)
        {
            WriteNumber(bytes, i);
            WriteNumber(bytes, Get("shop." + Shop.Items[i].id));
        }
        bytes.Add(ItemIndex(Shop.EquippedSkin));
        bytes.Add(ItemIndex(Shop.EquippedHat));
        bytes.Add(ItemIndex(Shop.EquippedHelper));

        WriteNumber(bytes, Achievements.All.Length);
        WriteBits(bytes, Achievements.All.Length, i => Achievements.Has(Achievements.All[i][0]));

        WriteNumber(bytes, Endless.Best);
        WriteNumber(bytes, Endless.BestFlies);
        WriteNumber(bytes, FairGame.Titles.Length);
        for (int i = 0; i < FairGame.Titles.Length; i++) WriteNumber(bytes, Mathf.RoundToInt(FairGame.Best((FairGame.Kind)i) * 10f));
        string found = Scrapbook.Bits;
        WriteNumber(bytes, found.Length);
        WriteBits(bytes, found.Length, i => found[i] == '1');
        WriteNumber(bytes, LevelProgress.LevelCount - LevelProgress.ChapterOne);
        for (int level = LevelProgress.ChapterOne + 1; level <= LevelProgress.LevelCount; level++)
        {
            int all = 0; // two bits for each difficulty
            for (int d = 0; d < 3; d++) all |= Mathf.Clamp(Get("stars" + level + "." + DifficultyNames[d]), 0, 3) << (d * 2);
            bytes.Add((byte)all);
        }

        ushort check = Checksum(bytes);
        bytes.Add((byte)(check & 0xFF));
        bytes.Add((byte)(check >> 8));
        return CodePrefix + Group(ToBase32(bytes.ToArray()));
    }

    // ---------------------------------------------------------------- loading a code

    // Combines the code's progress with this device's. Returns false (and changes nothing)
    // if the code has a typo or isn't a Frogs-N-Logs save code.
    public static bool TryLoad(string code, out string message) { return Merge(code, true, out message); }

    // wear: also put on the skin, hat and buddy from the code. (Cloud save only does that the
    // first time, or your outfit would keep changing to whatever your other device has on.)
    public static bool Merge(string code, bool wear, out string message)
    {
        byte[] bytes;
        if (!TryDecode(code, out bytes))
        {
            message = "That code doesn't look right. Check it for typos.";
            return false;
        }

        try
        {
            int at = 0;
            byte version = bytes[at++];
            if (version < 1 || version > Version)
            {
                message = "That code is from a newer version of the game. Update this one first.";
                return false;
            }
            var counters = new int[Counters.Length];
            for (int i = 0; i < Counters.Length; i++) counters[i] = ReadNumber(bytes, ref at);
            var best = new int[3];
            for (int d = 0; d < 3; d++) best[d] = ReadNumber(bytes, ref at);
            var reached = new int[3];
            var stars = new int[3];
            for (int d = 0; d < 3; d++)
            {
                reached[d] = bytes[at++];
                stars[d] = bytes[at] | (bytes[at + 1] << 8);
                at += 2;
            }
            int items = ReadNumber(bytes, ref at);
            if (items > 1000) throw new FormatException("too many items");
            var levels = new int[items];
            if (version == 1) for (int i = 0; i < items; i++) levels[i] = bytes[at++];
            else
            {
                for (int i = 0; i < items; i++) levels[i] = (bytes[at + i / 8] >> (i % 8)) & 1;
                at += (items + 7) / 8;
                for (int left = ReadNumber(bytes, ref at); left > 0; left--)
                {
                    int item = ReadNumber(bytes, ref at), level = ReadNumber(bytes, ref at);
                    if (item < items) levels[item] = level;
                }
            }
            int skin = bytes[at++], hat = bytes[at++], helper = bytes[at++];
            int achCount = ReadNumber(bytes, ref at);
            var achBytes = new byte[(achCount + 7) / 8];
            for (int i = 0; i < achBytes.Length; i++) achBytes[i] = bytes[at++];
            int pages = 0, pageFlies = 0;
            var fair = new int[0];
            var later = new int[0]; // Chapter 2's stars
            var found = new StringBuilder();
            if (version >= 2)
            {
                pages = ReadNumber(bytes, ref at);
                pageFlies = ReadNumber(bytes, ref at);
                fair = new int[Mathf.Min(ReadNumber(bytes, ref at), 64)];
                for (int i = 0; i < fair.Length; i++) fair[i] = ReadNumber(bytes, ref at);
                int finds = ReadNumber(bytes, ref at);
                for (int i = 0; i < finds; i += 8)
                {
                    byte b = bytes[at++];
                    for (int j = 0; j < 8 && i + j < finds; j++) found.Append((b & (1 << j)) != 0 ? '1' : '0');
                }
            }
            if (version >= 3)
            {
                later = new int[Mathf.Min(ReadNumber(bytes, ref at), 64)];
                for (int i = 0; i < later.Length; i++) later[i] = bytes[at++];
            }
            if (at != bytes.Length) throw new FormatException("leftover bytes");

            // Everything read fine: now combine, keeping the best of both.
            for (int i = 0; i < Counters.Length; i++) Max(Counters[i], counters[i]);
            for (int d = 0; d < 3; d++)
            {
                Max("best." + d, best[d]);
                string diff = DifficultyNames[d];
                if (Mathf.Clamp(reached[d], 1, LevelProgress.LevelCount) > Get("reached." + diff, 1))
                    PlayerPrefs.SetInt("FNL.reached." + diff, Mathf.Clamp(reached[d], 1, LevelProgress.LevelCount));
                for (int level = 1; level <= LevelProgress.ChapterOne; level++)
                    Max("stars" + level + "." + diff, (stars[d] >> ((level - 1) * 2)) & 3);
                for (int i = 0; i < later.Length && LevelProgress.ChapterOne + 1 + i <= LevelProgress.LevelCount; i++)
                    Max("stars" + (LevelProgress.ChapterOne + 1 + i) + "." + diff, (later[i] >> (d * 2)) & 3);
            }
            for (int i = 0; i < items && i < Shop.Items.Length; i++)
                Max("shop." + Shop.Items[i].id, Mathf.Min(levels[i], Shop.Items[i].costs.Length));
            for (int i = 0; i < achCount && i < Achievements.All.Length; i++)
                if ((achBytes[i / 8] & (1 << (i % 8))) != 0) PlayerPrefs.SetInt("FNL.ach." + Achievements.All[i][0], 1);
            Endless.Merge(pages, pageFlies);
            for (int i = 0; i < fair.Length && i < FairGame.Titles.Length; i++) FairGame.Merge((FairGame.Kind)i, fair[i] / 10f);
            Scrapbook.Add(found.ToString());
            PlayerPrefs.Save();

            if (wear)
                foreach (int index in new[] { skin, hat, helper })
                    if (index < Shop.Items.Length) Shop.Equip(Shop.Items[index].id); // also refreshes the shop
            GameSettings.NotifyChanged();
            message = "Progress loaded! You keep the best of both devices.";
            return true;
        }
        catch (Exception)
        {
            message = "That code doesn't look right. Check it for typos.";
            return false;
        }
    }

    private static void Max(string key, int value)
    {
        if (value > Get(key)) PlayerPrefs.SetInt("FNL." + key, value);
    }

    private static byte ItemIndex(string id)
    {
        for (int i = 0; i < Shop.Items.Length && i < 255; i++) if (Shop.Items[i].id == id) return (byte)i;
        return 255;
    }

    // ---------------------------------------------------------------- encoding

    private static void WriteNumber(List<byte> bytes, int value)
    {
        uint v = (uint)Mathf.Max(0, value);
        do
        {
            byte b = (byte)(v & 0x7F);
            v >>= 7;
            if (v != 0) b |= 0x80;
            bytes.Add(b);
        } while (v != 0);
    }

    private static void WriteBits(List<byte> bytes, int count, Func<int, bool> yes)
    {
        for (int i = 0; i < count; i += 8)
        {
            byte b = 0;
            for (int j = 0; j < 8 && i + j < count; j++) if (yes(i + j)) b |= (byte)(1 << j);
            bytes.Add(b);
        }
    }

    private static int ReadNumber(byte[] bytes, ref int at)
    {
        int value = 0, shift = 0;
        while (true)
        {
            byte b = bytes[at++];
            value |= (b & 0x7F) << shift;
            if ((b & 0x80) == 0) return value;
            shift += 7;
            if (shift > 28) throw new FormatException("number too long");
        }
    }

    private static ushort Checksum(IList<byte> bytes)
    {
        int a = 1, b = 0;
        foreach (byte x in bytes)
        {
            a = (a + x) % 251;
            b = (b + a) % 251;
        }
        return (ushort)((b << 8) | a);
    }

    private static string ToBase32(byte[] data)
    {
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (byte b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
            buffer &= (1 << bits) - 1;
        }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    private static string Group(string s)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < s.Length; i += 5)
        {
            if (i > 0) sb.Append('-');
            sb.Append(s, i, Mathf.Min(5, s.Length - i));
        }
        return sb.ToString();
    }

    private static bool TryDecode(string code, out byte[] bytes)
    {
        bytes = null;
        if (string.IsNullOrEmpty(code)) return false;
        string s = code.Trim().ToUpperInvariant();
        if (s.StartsWith(CodePrefix)) s = s.Substring(CodePrefix.Length);
        var data = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (char raw in s)
        {
            if (raw == '-' || char.IsWhiteSpace(raw)) continue;
            char c = raw == 'O' ? '0' : (raw == 'I' || raw == 'L') ? '1' : raw; // easy-to-mix-up letters
            int v = Alphabet.IndexOf(c);
            if (v < 0) return false;
            buffer = (buffer << 5) | v;
            bits += 5;
            if (bits >= 8)
            {
                data.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
            buffer &= (1 << bits) - 1;
        }
        if (data.Count < 4) return false;
        int n = data.Count - 2;
        ushort check = Checksum(data.GetRange(0, n));
        if (data[n] != (check & 0xFF) || data[n + 1] != (check >> 8)) return false;
        bytes = data.GetRange(0, n).ToArray();
        return true;
    }
}
