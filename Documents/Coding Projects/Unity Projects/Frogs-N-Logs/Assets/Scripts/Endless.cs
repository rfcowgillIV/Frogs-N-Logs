using System.Collections.Generic;
using UnityEngine;

// Endless Hop (added Dec 2026): one long run through every place in the book, in a different order
// each time. Eat a few flies, the page turns, and you're somewhere else. The jar gets bigger, the
// eagle gets quicker, and there's no end: just how many pages you can turn before you're caught.
//
// Are we there yet? No.
public static class Endless
{
    public static bool Running { get; private set; }
    public static bool OnNextLoad;          // "Again!" on the score board
    public static int Pages { get; private set; }
    public static bool NewBest { get; private set; }
    private static readonly List<int> order = new List<int>();
    private static int at;

    private static string Key { get { return "FNL.endless." + GameSettings.Difficulty; } }
    public static int Best { get { return PlayerPrefs.GetInt(Key, 0); } }
    // From a save code (SaveTransfer.cs): keeps whichever's better.
    public static void Merge(int pages, int flies)
    {
        if (pages < Best || (pages == Best && flies <= BestFlies)) return;
        PlayerPrefs.SetInt(Key, pages);
        PlayerPrefs.SetInt(Key + ".flies", flies);
    }

    public static int BestFlies { get { return PlayerPrefs.GetInt(Key + ".flies", 0); } }

    // Every place but the fair (nothing there bites, so nothing would ever end). The first page is
    // always one of the gentle ones.
    public static void Begin()
    {
        Running = true;
        Pages = 0;
        NewBest = false;
        at = 0;
        order.Clear();
        Shuffle(-1);
        for (int i = 0; i < order.Count; i++)
            if (order[i] <= 2 || order[i] == 4) { int first = order[i]; order.RemoveAt(i); order.Insert(0, first); break; }
    }

    private static void Shuffle(int last)
    {
        var bag = new List<int>();
        for (int l = 1; l <= WorldStyles.Count; l++) if (l != WorldStyles.Fair) bag.Add(l);
        while (bag.Count > 0)
        {
            int k = Random.Range(0, bag.Count);
            if (bag[k] == last && bag.Count > 1) continue; // (not the same place twice running)
            last = bag[k];
            order.Add(last);
            bag.RemoveAt(k);
        }
    }

    public static int First { get { return order.Count > 0 ? order[0] : 1; } }

    // Fewer flies than usual on each page, but a couple more every time.
    public static int Goal { get { int d = GameSettings.Difficulty == Difficulty.Easy ? 5 : GameSettings.Difficulty == Difficulty.Hard ? 8 : 6; return d + Mathf.Min(14, Pages); } }
    public static float BirdFactor { get { return Running ? 1f + Mathf.Min(0.45f, Pages * 0.035f) : 1f; } }

    // The jar's full: turn the page.
    public static void Onward()
    {
        Pages++;
        at++;
        if (at >= order.Count) Shuffle(order[order.Count - 1]);
        if (Pages >= 8) Achievements.Unlock("endless");
        FrogEffects.Say(Pages == 1 ? "1 page turned!" : Pages + " pages turned!");
        AudioDirector.Play("Star", 0.6f);
        if (LevelManager.Instance != null) LevelManager.Instance.GoToLevel(order[at]);
    }

    // Caught. How far was that?
    public static void End(int flies)
    {
        if (!Running) return;
        Running = false;
        if (Cheats.AffectsScore) return;
        NewBest = Pages > Best || (Pages == Best && flies > BestFlies);
        if (!NewBest) return;
        PlayerPrefs.SetInt(Key, Pages);
        PlayerPrefs.SetInt(Key + ".flies", flies);
        PlayerPrefs.Save();
    }

    public static void Stop() { Running = false; }
}
