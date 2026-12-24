using System.Collections.Generic;
using UnityEngine;

// Scrapbook (added Dec 2026): every place in the book is hiding three things - two little creatures
// and a treasure. Hop up to one to say hello, and its picture goes into the critter scrapbook (on
// the start screen: FrogsUIScrapbook.cs). They tuck themselves in behind trees and rocks, a long
// way from where you start, and never in the same spot twice. The ones you haven't met yet
// twinkle now and then.
//
// Gotta stick 'em all.
public class Scrapbook : MonoBehaviour
{
    public class Find
    {
        public string id, name, about, model;
        public int place;                       // which level it lives in
        public bool treasure;
        public Color paint = Color.clear;       // recoloured (clear = as it was made)
        public float size = 1f;
        public float hop = 1f;                  // how bouncy it is (0 = it just sits there)
    }

    private static Find C(int place, string id, string name, string about, string model, float size = 1f, float hop = 1f, int paint = -1)
    {
        return new Find { place = place, id = id, name = name, about = about, model = model, size = size, hop = hop, paint = paint < 0 ? Color.clear : WorldStyle.C(paint) };
    }

    private static Find T(int place, string id, string name, string about, string model, float size = 1f, int paint = -1)
    {
        Find f = C(place, id, name, about, model, size, 0f, paint);
        f.treasure = true;
        return f;
    }

    // Always add new ones at the end of their place, and never rename an id: they're in people's saves.
    public static readonly Find[] All =
    {
        C(1, "snail", "Dash the snail", "The fastest on his lily pad", "Snail", 1f, 0.25f),
        C(1, "ladybird", "Dot the ladybird", "Counts her spots every morning", "Ladybird"),
        T(1, "acorn", "Golden acorn", "A squirrel is looking for this", "GoldAcorn"),
        C(2, "newt", "Squelch the newt", "Never wipes his feet", "Newt", 1f, 0.6f),
        C(2, "beetle", "Lord Muddington", "A beetle of great importance", "Ladybird", 1.1f, 0.6f, 0x4A5AA8),
        T(2, "button", "Lost button", "It fell off a very big coat", "Button"),
        C(3, "hedgehog", "Prickles the hedgehog", "Gives very careful hugs", "Hedgehog", 1f, 0.8f),
        C(3, "moth", "Flutter the moth", "Thinks the moon is a lamp", "Moth"),
        T(3, "star", "Fallen star", "Still warm", "FallenStar"),
        C(4, "duckling", "Puddle the duckling", "Follows anybody, anywhere", "Duckling"),
        C(4, "crab", "Sideways Sue", "Gets there in the end", "Crab"),
        T(4, "shell", "Singing shell", "Hold it to your ear, if you have one", "Shell"),
        C(5, "squirrel", "Hazel the squirrel", "Can't remember where she put them", "Squirrel"),
        C(5, "mouse", "Crumb the mouse", "Always just had lunch", "Mouse"),
        T(5, "leaf", "Golden leaf", "The very last one to fall", "GoldLeaf"),
        C(6, "penguin", "Waddle the penguin", "He's lost. He doesn't mind", "Penguin"),
        C(6, "robin", "Pip the robin", "Has opinions about worms", "Robin"),
        T(6, "bell", "Silver bell", "Ring it, and somebody smiles", "Bell"),
        C(7, "mole", "Digby the mole", "Took a wrong turn at the river", "Mole", 1f, 0.6f),
        C(7, "drake", "Splash the duckling", "Puddle's cousin. The naughty one", "Duckling", 1f, 1.2f, 0x6FB7E8),
        T(7, "letter", "Message in a bottle", "It says \"ribbit\"", "Bottle", 0.62f),
        C(8, "caterpillar", "Munch the caterpillar", "Eating for two (two hundred)", "Caterpillar", 1f, 0.5f),
        C(8, "ladybird2", "Spot the ladybird", "Dot's brother. Moved to the city", "Ladybird", 1f, 1f, 0xF2B632),
        T(8, "marble", "Lost marble", "Somebody's been looking everywhere", "Marble"),
        C(9, "pigeon", "Baguette the pigeon", "Very, very French", "Robin", 1.25f, 0.8f, 0x9AA6BE),
        C(9, "rat", "Croissant the mouse", "Lives behind the bakery", "Mouse", 1.05f, 1f, 0x8E7A86),
        T(9, "coin", "Lucky penny", "Found it! Pick it up!", "Coin"),
        C(10, "gecko", "Sizzle the gecko", "Has the hottest feet in the desert", "Newt", 1f, 0.9f, 0xF29A4A),
        C(10, "scarab", "Roly the beetle", "Rolling, rolling, rolling", "Ladybird", 1.1f, 0.7f, 0x3FA98C),
        T(10, "scarabgold", "Golden scarab", "Older than the pyramids", "GoldBeetle"),
        C(11, "parrot", "Mango the parrot", "Says everything twice. Everything twice", "Parrot", 1.1f, 1.1f),
        C(11, "chameleon", "Where's Wendell?", "You weren't supposed to find him", "Chameleon", 1.1f, 0.3f),
        T(11, "feather", "Sky feather", "From something very big", "Feather"),
        C(12, "glowmoth", "Lumen the moth", "Brings her own light", "Moth", 1.1f, 1f, 0x7CF5DA),
        C(12, "mole2", "Granny Digby", "Has lived here for ever", "Mole", 1.1f, 0.35f, 0xB9B4C8),
        T(12, "gem", "Cave jewel", "It hums if you're quiet", "Gem"),
        C(13, "seahorse", "Curly the seahorse", "Holds on to things, just in case", "Seahorse", 1f, 0.6f),
        C(13, "crab2", "Pinch the crab", "Sue's brother. Goes the other way", "Crab", 1f, 1f, 0x5A8CE0),
        T(13, "key", "Rusty old key", "What does it open?", "Key"),
        C(14, "teddy", "Barnaby Bear", "First prize, any booth", "Teddy", 1f, 0.35f),
        C(14, "ringmouse", "Ringmaster Rolo", "Runs the whole show", "Mouse", 1.15f, 1f, 0xE8B04A),
        T(14, "ticket", "Golden ticket", "Admit one frog", "Ticket"),
    };

    // ------------------------------------------------------------ what's been found

    private static string Key(string id) { return "FNL.scrap." + id; }
    public static bool Has(Find f) { return PlayerPrefs.GetInt(Key(f.id), 0) == 1; }

    public static int Count
    {
        get
        {
            int n = 0;
            foreach (Find f in All) if (Has(f)) n++;
            return n;
        }
    }

    public static int CountIn(int place)
    {
        int n = 0;
        foreach (Find f in All) if (f.place == place && Has(f)) n++;
        return n;
    }

    // In save codes: a yes or no for each, in order.
    public static string Bits
    {
        get
        {
            var s = new System.Text.StringBuilder();
            foreach (Find f in All) s.Append(Has(f) ? '1' : '0');
            return s.ToString();
        }
    }

    public static void Add(string bits)
    {
        for (int i = 0; i < bits.Length && i < All.Length; i++) if (bits[i] == '1') PlayerPrefs.SetInt(Key(All[i].id), 1);
        Check();
    }

    private static void Check()
    {
        int n = Count;
        if (n >= 14) Achievements.Unlock("scrapbook");
        if (n >= All.Length) Achievements.Unlock("critters");
    }

    // ------------------------------------------------------------ hiding them

    public static Scrapbook Instance { get; private set; }
    public class Hidden { public Find what; public Transform root, body; public float seen, nextTwinkle, phase, met = -10f; public Vector3 home; public bool known; }
    private readonly List<Hidden> here = new List<Hidden>();
    public List<Hidden> Here { get { return here; } }
    private float hideAt = -1f;
    private int hiddenIn;

    void Awake()
    {
        Instance = this;
        GameState.RoundStarted += Soon;
        LevelManager.LevelChanged += OnLevel;
    }

    void OnDestroy()
    {
        GameState.RoundStarted -= Soon;
        LevelManager.LevelChanged -= OnLevel;
        if (Instance == this) Instance = null;
    }

    private void OnLevel(int level, string name) { Soon(); }

    // (Once the page has turned and the new place is really there.)
    private void Soon()
    {
        Clear();
        if (Online.Guest) return; // (they'll turn up where the host's are: Copy)
        hideAt = Time.time + 1.6f;
    }

    private void Clear()
    {
        foreach (Hidden h in here) if (h.root != null) Destroy(h.root.gameObject);
        here.Clear();
        hiddenIn = 0;
    }

    // (The play tests of the older things don't want surprises.)
    public static bool Hiding = true;

    private static bool Wanted { get { return Hiding && GameState.Current != null && GameState.Current.IsPlaying && !ClockMode.Active && !Party.Versus && !Party.AtFair && !World.Arriving; } }

    void Update()
    {
        if (!Wanted) { if (here.Count > 0 && !World.Arriving && (GameState.Current == null || !GameState.Current.IsPlaying)) return; if (World.Arriving && here.Count > 0) Clear(); return; }
        if (hideAt > 0f && Time.time > hideAt)
        {
            hideAt = -1f;
            HideAll(LevelManager.Instance != null ? LevelManager.Instance.Level : 1);
        }
        foreach (Hidden h in here) Mind(h);
    }

    public void HideAll(int level)
    {
        Clear();
        hiddenIn = level;
        if (World.Active is BossTurtle) return;
        foreach (Find f in All)
        {
            if (f.place != level) continue;
            Hidden h = Hide(f);
            if (h == null) continue;
            here.Add(h);
            Online.Enter(Cast.Critter, h.root.gameObject);
        }
    }

    // How much to brighten each one before giving it another colour (they start out darker or lighter).
    private static readonly Dictionary<string, float> Gains = new Dictionary<string, float>
    {
        { "Ladybird", 2.9f }, { "Newt", 1.6f }, { "Moth", 1.25f }, { "Duckling", 1.2f },
        { "Crab", 1.5f }, { "Mouse", 1.35f }, { "Robin", 2.0f }, { "Mole", 2.3f },
    };

    private const float Big = 1.5f; // (so you can spot them from up where the camera is)

    public static GameObject Make(Find f, Transform parent)
    {
        float gain;
        if (!Gains.TryGetValue(f.model, out gain)) gain = 2.6f;
        GameObject body = StoryModel.Build(f.model, parent, f.treasure ? 0.8f : 0.2f, gain);
        if (body == null) return null;
        if (f.paint.a > 0f) WorldBits.Paint(body, f.paint, 0.9f);
        body.transform.localScale = Vector3.one * f.size * Big;
        return body;
    }

    // Playing online on somebody else's pond: one of theirs is here (OnlineMirror.cs).
    public static int NumberOf(GameObject go)
    {
        if (Instance != null) foreach (Hidden h in Instance.here) if (h.root != null && h.root.gameObject == go) return System.Array.IndexOf(All, h.what);
        return 255;
    }

    public static GameObject Copy(int number, Vector3 at)
    {
        if (Instance == null || number >= All.Length) return null;
        Hidden h = Instance.Hide(All[number], at);
        if (h == null) return null;
        Instance.here.Add(h);
        return h.root.gameObject;
    }

    // ...and somebody's just met it. (It goes in everybody's scrapbook.)
    public void Follow(int number, FrogState by)
    {
        if (number >= All.Length || by == null) return;
        Hidden h = here.Find(x => x.what == All[number]);
        if (h == null || h.root == null) return;
        h.met = Time.time;
        Meet(h, by);
    }

    private Hidden Hide(Find f, Vector3? there = null)
    {
        var root = new GameObject("Critter: " + f.name);
        root.transform.SetParent(transform, false);
        GameObject body = Make(f, root.transform);
        if (body == null) { Destroy(root); return null; }
        Vector3 at = there ?? Tuck();
        root.transform.position = at;
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(120f, 240f), 0f); // (more or less facing you)
        return new Hidden { what = f, root = root.transform, body = body.transform, home = at, phase = Random.Range(0f, 6f), nextTwinkle = Time.time + Random.Range(1f, 4f), known = Has(f) };
    }

    // Somewhere a long way off, close to something big, and not where another one is.
    private Vector3 Tuck()
    {
        Vector3 best = Vector3.zero;
        float bestScore = -999f;
        World place = World.Active;
        for (int i = 0; i < 36; i++)
        {
            Vector3 p = place != null ? place.GoodieSpot() : PlayArea.RandomPoint(4f);
            float ground = PowerUpSpawner.GroundHeight(p), top = ground;
            Platform on = Platform.Under(p);
            bool leafy = place != null && place.CanGlide;
            if (leafy && on == null) continue;
            if (on != null) top = on.Height;
            p.y = top;
            float score = Random.value * 2f;
            if (!leafy && (place == null || !place.Swims) && ground < Biome.WaterLevel - 0.03f) score -= 8f;       // dry feet, please
            Vector3 away = p - Frogs.Middle;
            away.y = 0f;
            score += Mathf.Min(away.magnitude, 26f) * 0.22f;
            foreach (Hidden h in here) if ((h.home - p).magnitude < 9f) score -= 6f;
            if (!leafy)
            {
                // Beside a tree or a rock, but not inside it.
                if (Physics.CheckSphere(p + Vector3.up * 0.9f, 0.55f, ~0, QueryTriggerInteraction.Ignore)) continue;
                foreach (Collider c in Physics.OverlapSphere(p + Vector3.up * 0.9f, 1.9f, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider) && c.GetComponentInParent<PlayerMovement>() == null && c.attachedRigidbody == null) { score += 3f; break; }
            }
            if (score <= bestScore) continue;
            if (place == null && !PlayArea.CanReach(p)) score -= 12f;
            // Tucked away, but not completely out of sight behind something big.
            if (FollowCamera.Instance != null && Physics.Raycast(p + Vector3.up * 0.8f, FollowCamera.Instance.ClassicRotation * Vector3.back, 14f, ~0, QueryTriggerInteraction.Ignore)) score -= 5f;
            if (score > bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    private void Mind(Hidden h)
    {
        float t = Time.time;
        FrogState near = Frogs.Nearest(h.home);
        if (h.root == null || near == null) return;
        Vector3 to = near.Position - h.home;
        to.y = 0f;
        float d = to.magnitude;
        if (h.what.treasure)
        {
            // Turns slowly, shining.
            h.body.localRotation = Quaternion.Euler(0f, t * 50f, 0f);
            h.body.localPosition = Vector3.up * (0.12f + 0.06f * Mathf.Sin(t * 2f + h.phase));
        }
        else
        {
            // Bobs about, looks round when somebody's coming, and jumps for joy when you've met.
            float joy = Mathf.Clamp01(1f - (t - h.met) / 2.2f), beat = Mathf.Sin(t * (joy > 0f ? 13f : 3.2f) + h.phase);
            float up = Mathf.Max(0f, beat) * (joy > 0f ? 0.34f : 0.06f * h.what.hop), squash = Mathf.Max(0f, -beat) * (joy > 0f ? 0.16f : 0.05f);
            h.body.localPosition = Vector3.up * up;
            h.body.localScale = new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f) * h.what.size * Big;
            if (d < 7f && d > 0.2f) h.root.rotation = Quaternion.Slerp(h.root.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        }
        if (!h.known && t > h.nextTwinkle)
        {
            h.nextTwinkle = t + Random.Range(1.6f, 3.2f);
            StoryPuffs.Twinkle(h.root.position + Vector3.up * 0.9f, 6);
        }
        if (d > 1.5f || t - h.met < 4f || Online.Guest) return;
        h.met = t;
        Online.Met(System.Array.IndexOf(All, h.what), near);
        using (Online.Hush()) Meet(h, near); // (friends have their own scrapbooks: Follow)
    }

    private void Meet(Hidden h, FrogState by)
    {
        StoryPuffs.Hearts(h.root.position + Vector3.up * 0.9f, 7);
        if (h.known)
        {
            FrogsUI.Pop(by, h.what.treasure ? "Shiny!" : "Hello again!", new Color(1f, 0.85f, 0.9f));
            AudioDirector.Play("Pearl", 0.35f);
            return;
        }
        h.known = true;
        PlayerPrefs.SetInt(Key(h.what.id), 1);
        PlayerPrefs.Save();
        if (!Online.Guest) using (Frogs.TurnOf(by)) Frogs.Eat(3); // (they brought you some flies)
        AudioDirector.Play("Star", 0.7f);
        AudioDirector.Play("Pearl", 0.6f);
        StoryPuffs.Confetti(h.root.position + Vector3.up * 0.6f, 18, 0.7f);
        if (FrogsUI.Instance != null) FrogsUI.Instance.ShowSticker(h.what);
        Check();
    }

    public static Find ById(string id) { foreach (Find f in All) if (f.id == id) return f; return null; }
}
