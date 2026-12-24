using System.Collections.Generic;
using UnityEngine;

// Heroes (added Dec 2026): who you play as. The frog is still the star, but his friends can have a
// go too (Settings > Extras > Play as, or pick one on the "Play together" screen). Everyone hops,
// jumps and flicks their tongue the same way; what's different is what happens on a dodge hop:
//
//   Frog         a quick leap out of trouble
//   Biscuit      barks as he leaps: anything hunting nearby is dizzy for a moment
//   Marmalade    pounces: twice as far, catching every fly on the way
//   Shadow       slips away: nothing can see him for two seconds. He's quick on his feet, too
//   2017 frog    the very first frog, just as he was
//
// Every dog has his day. So does every cat, wolf and frog.
public enum Hero { Frog, Biscuit, Marmalade, Shadow, Frog2017 }

public static class Heroes
{
    public class About
    {
        public Hero hero;
        public string name, trick, helper;   // helper: the buddy you need to own first (null = none)
        public string model;                 // Resources/Storybook
        public string voice;
        public float speed = 1f, reach = 1f, rest = 1f, jump = 1f, length = 1.8f;
        public Color colour;
    }

    public static readonly About[] All =
    {
        new About { hero = Hero.Frog, name = "Frog", trick = "Dodge hop: a quick leap out of trouble", voice = null, colour = new Color(0.55f, 0.85f, 0.30f) },
        new About { hero = Hero.Biscuit, name = "Biscuit", trick = "Dodge hop: WOOF! Hunters nearby go dizzy", model = "Biscuit", voice = "Bark", rest = 1.5f, length = 2.45f, colour = new Color(0.96f, 0.72f, 0.36f) },
        new About { hero = Hero.Marmalade, name = "Marmalade", trick = "Dodge hop: a long pounce that catches flies", model = "Cat", voice = "Meow", reach = 1.75f, rest = 1.2f, jump = 1.12f, length = 2.25f, helper = "helper.cat", colour = new Color(1f, 0.58f, 0.22f) },
        new About { hero = Hero.Shadow, name = "Shadow", trick = "Dodge hop: out of sight for 2 seconds", model = "Wolf", voice = "Awoo", speed = 1.08f, rest = 1.4f, length = 2.75f, helper = "helper.wolf", colour = new Color(0.55f, 0.60f, 0.74f) },
        new About { hero = Hero.Frog2017, name = "2017 frog", trick = "The very first one, just as he was", voice = null, colour = new Color(0.36f, 0.62f, 0.25f) },
    };

    public static About Of(Hero hero) { return All[(int)hero]; }

    // About the frog whose turn it is.
    public static float SpeedScale { get { return Of(Frogs.Now.Hero).speed; } }
    public static float DodgeReach { get { return Of(Frogs.Now.Hero).reach; } }
    public static float DodgeRest { get { return Of(Frogs.Now.Hero).rest; } }
    public static float JumpScale { get { return Of(Frogs.Now.Hero).jump; } }

    // ---- playing on your own: who you've picked ----
    public static Hero Picked
    {
        get
        {
            int h = Mathf.Clamp(PlayerPrefs.GetInt("FNL.hero", 0), 0, All.Length - 1);
            return Unlocked((Hero)h) ? (Hero)h : Hero.Frog;
        }
        set
        {
            if (!Unlocked(value)) return;
            PlayerPrefs.SetInt("FNL.hero", (int)value);
            Shop.NotifyChanged();
        }
    }

    // Marmalade and Shadow come along once they're your buddies (the shop).
    public static bool Unlocked(Hero hero)
    {
        string helper = Of(hero).helper;
        return helper == null || Shop.Owns(helper);
    }

    // ---- their tricks ----
    public const float BarkReach = 6f, SneakSeconds = 2f, PounceReach = 1.5f;
    public static int Tricks { get; private set; } // for the play tests

    private static readonly float[] sneakUntil = new float[FrogState.Most];

    public static void Dodged(FrogState f)
    {
        About who = Of(f.Hero);
        if (who.voice == null) return;
        AudioDirector.Play(who.voice, 0.7f);
        if (f.Hero == Hero.Biscuit)
        {
            Tricks++;
            Vector3 at = f.Position;
            BirdMovement bird = SceneRefs.Bird;
            if (bird != null && !World.EagleAway && Near(bird.transform.position, at, BarkReach)) { BirdMovement.Stun(2f); Stars(bird.transform.position); }
            foreach (SnakeHazard s in Object.FindObjectsByType<SnakeHazard>(FindObjectsSortMode.None))
                if (Near(s.transform.position, at, BarkReach)) { s.Stun(2f); Stars(s.transform.position); }
            if (GroundHunter.Active != null && Near(GroundHunter.Active.transform.position, at, BarkReach)) { GroundHunter.Active.Stun(2f); Stars(GroundHunter.Active.transform.position); }
            StoryPuffs.Ring(at + Vector3.up * 0.15f, BarkReach, new Color(1f, 0.93f, 0.7f, 0.8f));
        }
        else if (f.Hero == Hero.Marmalade) Tricks++; // (the flies are caught on the way: Tick)
        else if (f.Hero == Hero.Shadow)
        {
            Tricks++;
            sneakUntil[f.Index] = Time.time + SneakSeconds;
            StoryPuffs.Dust(f.Position, 9, 1.1f);
        }
    }

    // Once a frame for each of them (GameDirector.cs).
    public static void Tick(FrogState f)
    {
        if (f.Hero == Hero.Shadow && Time.time < sneakUntil[f.Index]) { f.LastInside = Time.time; f.Spot = null; }
        if (f.Hero != Hero.Marmalade || !PlayerMovement.Dodging || f.Bubbled) return;
        Vector3 at = f.Position;
        catching.Clear();
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || !fly.activeInHierarchy || !Near(fly.transform.position, at, PounceReach)) continue;
            FlyKind kind = fly.GetComponent<FlyKind>();
            if (kind != null && kind.Kind == FlyKind.Type.Bee) continue;
            FlyPickUp p = fly.GetComponentInChildren<FlyPickUp>();
            if (p != null) catching.Add(p);
        }
        foreach (FlyPickUp p in catching) p.Eat();
    }

    // Shadow is see-through while he's slipping away.
    public static bool Sneaking(FrogState f) { return f.Hero == Hero.Shadow && Time.time < sneakUntil[f.Index]; }

    private static readonly List<FlyPickUp> catching = new List<FlyPickUp>();

    private static bool Near(Vector3 a, Vector3 b, float d)
    {
        a.y = b.y;
        return (a - b).sqrMagnitude < d * d;
    }

    private static void Stars(Vector3 at) { StoryPuffs.Dust(at + Vector3.up * 0.8f, 6, 0.6f); }
}
