using UnityEngine;

// LevelProgress (added Nov 2026): level select and stars, saved per difficulty.
//
// Every level you reach unlocks it on the title screen, so you can start a run there.
// Finishing a level earns up to 3 stars:
//   1 star   finish the level
//   2 stars  ...fast (within the par time: about 4.5 seconds per fly needed)
//   3 stars  ...and get an x5 fly combo somewhere in that level
public static class LevelProgress
{
    public const int LevelCount = WorldStyles.Count;             // both chapters
    public const int ChapterOne = WorldStyles.ChapterOneLevels;

    private static string Key(string what) { return "FNL." + what + "." + GameSettings.Difficulty; }

    // Highest level reached on this difficulty (1 = only the Pond).
    public static int Highest { get { return Mathf.Clamp(PlayerPrefs.GetInt(Key("reached"), 1), 1, LevelCount); } }

    public static bool IsUnlocked(int level) { return level <= Highest || Cheats.Enabled; }

    // The level the next run starts at (picked on the title screen).
    public static int StartLevel
    {
        get
        {
            int l = Mathf.Clamp(PlayerPrefs.GetInt(Key("start"), 1), 1, LevelCount);
            return IsUnlocked(l) ? l : 1;
        }
        set { PlayerPrefs.SetInt(Key("start"), Mathf.Clamp(value, 1, LevelCount)); PlayerPrefs.Save(); GameSettings.NotifyChanged(); }
    }

    public static int Stars(int level) { return PlayerPrefs.GetInt(Key("stars" + level), 0); }

    // Best combo in the current level (GameDirector reports combos here).
    public static int ComboThisLevel;

    public static void Reached(int level)
    {
        ComboThisLevel = 0;
        if (level > Highest)
        {
            PlayerPrefs.SetInt(Key("reached"), Mathf.Clamp(level, 1, LevelCount));
            PlayerPrefs.Save();
        }
        // Chapter 2 keeps your page: the next round starts at the place you've got to (after the
        // party, back at the river). You can still pick any other level on the title card.
        if (WorldStyles.IsChapterTwo(level)) StartLevel = level == WorldStyles.Fair ? WorldStyles.River : level;
    }

    public static float ParSeconds(int flies) { return flies * 4.5f; }

    public static int Complete(int level, float seconds, int flies)
    {
        int stars = 1;
        if (seconds <= ParSeconds(flies)) stars++;
        if (stars == 2 && ComboThisLevel >= 5) stars++;
        if (stars > Stars(level))
        {
            PlayerPrefs.SetInt(Key("stars" + level), stars);
            PlayerPrefs.Save();
        }
        AudioDirector.Play("Star", 0.6f);
        FrogEffects.Say("Level " + level + " done: " + stars + (stars == 1 ? " star" : " stars"));
        if (TotalStars() >= ChapterOne * 3) Achievements.Unlock("allstars");
        return stars;
    }

    // Stars in the first chapter ("Star frog" is about those six levels).
    public static int TotalStars()
    {
        int n = 0;
        for (int l = 1; l <= ChapterOne; l++) n += Stars(l);
        return n;
    }
}
