using UnityEngine;

// Rewards (added Dec 2026): every achievement now unlocks something - a skin, a hat or a
// frog ability - so there's always a reason to play one more round.
//
//   First bite      Lime frog (skin)          Night owl      Glow frog (skin)
//   Swamp thing     Swamp frog (skin)         Daily hopper   Sunset frog (skin)
//   Lily hopper     Lily frog (skin)          Snow frog      Ice frog (skin)
//   Dizzy bird      Beanie (hat)              Shopper        Flower crown (hat)
//   Golden touch    Halo (hat)                Owl dodger     Star crown (hat)
//   Fly fiend       Lucky flies               Survivor       Quick dodge
//   Combo king      Combo keeper              Star frog      Super jump
//   Long tongue     Long tongue (ability)     Best buddy     Sticky tongue
//
//   Log rider       River frog (skin)         Night light    Miner's lamp (hat)
//   Turtle tamer    Turtle shell (hat)        (Chapter 2)
//
// Rewards live in the shop (Pause > Shop > Rewards) and cost nothing once unlocked. Skins and
// hats are worn like the bought ones; each ability has its own On / Off switch, so you can
// play the classic way whenever you like. Earned rewards come along with a save code, and
// anyone who already has an achievement gets its reward straight away.
//
// Trophies on Game Center, Google Play Games and Steam: see PlatformAchievements.cs.
// Earn it, wear it, hop it.
public static class Rewards
{
    // Ability ids (Shop items in the "ability" group).
    public const string LongTongue = "ability.longtongue";
    public const string QuickDodge = "ability.quickdodge";
    public const string LuckyFlies = "ability.lucky";
    public const string SuperJump = "ability.superjump";
    public const string ComboKeeper = "ability.combokeeper";
    public const string StickyTongue = "ability.sticky";

    // The reward for an achievement (null if none).
    public static Shop.Item ForAchievement(string achievementId)
    {
        foreach (Shop.Item item in Shop.Items)
        {
            if (item.unlockedBy == achievementId) return item;
        }
        return null;
    }

    // Display name of the achievement that unlocks an item.
    public static string AchievementName(string achievementId)
    {
        foreach (string[] a in Achievements.All) if (a[0] == achievementId) return a[1];
        return achievementId;
    }

    public static string AchievementGoal(string achievementId)
    {
        foreach (string[] a in Achievements.All) if (a[0] == achievementId) return a[2];
        return "";
    }

    // ---- ability switches (on by default once earned) ----
    public static bool Enabled(string id) { return PlayerPrefs.GetInt("FNL.ability." + id, 1) == 1; }

    public static void SetEnabled(string id, bool on)
    {
        PlayerPrefs.SetInt("FNL.ability." + id, on ? 1 : 0);
        Shop.NotifyChanged();
    }

    // Earned, switched on, and not in clock mode (the clock plays the classic game).
    public static bool Active(string id)
    {
        return Shop.Owns(id) && Enabled(id) && !ClockMode.Active;
    }

    // ---- what the abilities do ----
    public static float TongueRange { get { return Active(LongTongue) ? 7.5f : 5f; } }
    public static float DodgeCooldown { get { return Active(QuickDodge) ? 1.6f : 2.5f; } }
    public static float GoldenFlyShare { get { return Active(LuckyFlies) ? 0.65f : 0.45f; } }
    public static float JumpHeight { get { return Active(SuperJump) ? 1.9f : 1.3f; } }
    public static float JumpSeconds { get { return Active(SuperJump) ? 0.7f : 0.55f; } }
    public static float ComboWindow { get { return Active(ComboKeeper) ? 4f : 2.5f; } }
    public static bool StickyTongueOn { get { return Active(StickyTongue); } }
}
