using System.Collections.Generic;
using UnityEngine;

// Party (added Dec 2026): couch multiplayer. Two to four frogs in the same pond, on the same
// screen, each with their own controls (PartyInput.cs):
//
//   Team up       one big fly jar for everybody, and the whole adventure to hop through. If you're
//                 caught you end up in a bubble; a friend can pop it (hop into it, or lick it).
//                 When everyone's in a bubble, it's over
//   Versus        two minutes, most flies wins. Lick a rival to yoink one of theirs. Getting
//                 caught costs you three. In the last fifteen seconds, every fly counts double
//   Fair games    three booths at the County Fair (FairGames.cs)
//
// Empty places can be filled with robot frogs, so you can play any of it on your own too.
//
// Everything a single frog knows about himself is in FrogState.cs; this looks after the group: who's
// playing, what they look like, the camera that keeps everyone in view, bubbles, and who won.
//
// Many frogs make light work of flies.
public enum PartyMode { TeamUp, Versus, Fair }

public class PartySeat
{
    public PartyPad Pad;
    public int Outfit;
    public string Hat = "hat.none";
    public bool Ready;
    public bool Robot { get { return Pad.Type == PartyPad.Kind.Robot; } }
}

[DefaultExecutionOrder(-60)] // robots decide before anybody moves
public class Party : MonoBehaviour
{
    public static Party Instance { get; private set; }

    // ------------------------------------------------------------ what's on

    public static bool Active { get; private set; }
    public static bool Staging { get; private set; }        // lining up on the "who's playing?" screen
    public static PartyMode Mode = PartyMode.TeamUp;
    public static int Place = 1;                            // the level to play (or start) in
    public static FairGame.Kind Game = FairGame.Kind.Targets;
    public static readonly List<PartySeat> Seats = new List<PartySeat>();

    public static bool TeamUp { get { return Active && Mode == PartyMode.TeamUp; } }
    public static bool Versus { get { return Active && Mode == PartyMode.Versus; } }
    public static bool AtFair { get { return Active && Mode == PartyMode.Fair; } }
    private static bool Playing { get { return Active && GameState.Current != null && GameState.Current.IsPlaying; } }

    public const float VersusSeconds = 120f, LastStretch = 15f;
    public static float TimeLeft { get; private set; }
    public static bool LastSeconds { get { return Versus && Playing && TimeLeft <= LastStretch; } }

    public static bool Has(PartyPad.Kind kind)
    {
        foreach (PartySeat s in Seats) if (s.Pad.Type == kind) return true;
        return false;
    }

    // ------------------------------------------------------------ what you can look like

    public class Outfit
    {
        public string name;
        public Hero hero;
        public Color tint = Color.white;    // the frog's skin
        public string coat;                 // ...or a patterned one (Shop.cs)
        public Color colour;                // his name tag, ring and score
    }

    public static readonly Outfit[] Outfits =
    {
        new Outfit { name = "Green frog", colour = new Color(0.55f, 0.90f, 0.28f) },
        new Outfit { name = "Blue frog", tint = new Color(0.35f, 0.62f, 1.3f), colour = new Color(0.36f, 0.70f, 1f) },
        new Outfit { name = "Pink frog", tint = new Color(1.35f, 0.6f, 0.9f), colour = new Color(1f, 0.52f, 0.80f) },
        new Outfit { name = "Sunny frog", tint = new Color(1.4f, 1.15f, 0.28f), colour = new Color(1f, 0.86f, 0.24f) },
        new Outfit { name = "Purple frog", tint = new Color(0.85f, 0.55f, 1.4f), colour = new Color(0.76f, 0.54f, 1f) },
        new Outfit { name = "Orange frog", tint = new Color(1.45f, 0.68f, 0.28f), colour = new Color(1f, 0.58f, 0.24f) },
        new Outfit { name = "Biscuit", hero = Hero.Biscuit, colour = new Color(0.98f, 0.78f, 0.48f) },
        new Outfit { name = "Marmalade", hero = Hero.Marmalade, colour = new Color(1f, 0.66f, 0.38f) },
        new Outfit { name = "Shadow", hero = Hero.Shadow, colour = new Color(0.70f, 0.76f, 0.92f) },
        new Outfit { name = "2017 frog", hero = Hero.Frog2017, colour = new Color(0.60f, 0.76f, 0.44f) },
        // Dec 2026: the patterned coats. (At a party everybody can try everything.)
        new Outfit { name = "Bumblebee", coat = "Bumblebee", colour = new Color(1f, 0.80f, 0.16f) },
        new Outfit { name = "Moo frog", coat = "Moo", colour = new Color(0.96f, 0.93f, 0.90f) },
        new Outfit { name = "Strawberry", coat = "Strawberry", colour = new Color(1f, 0.38f, 0.42f) },
        new Outfit { name = "Watermelon", coat = "Watermelon", colour = new Color(0.42f, 0.86f, 0.50f) },
        new Outfit { name = "Koi frog", coat = "Koi", colour = new Color(1f, 0.70f, 0.52f) },
        new Outfit { name = "Tree frog", coat = "TreeFrog", colour = new Color(0.36f, 0.94f, 0.36f) },
        new Outfit { name = "Gingerbread", coat = "Gingerbread", colour = new Color(0.88f, 0.60f, 0.34f) },
        new Outfit { name = "Candy cane", coat = "CandyCane", colour = new Color(1f, 0.56f, 0.56f) },
        new Outfit { name = "Patchwork", coat = "Patchwork", colour = new Color(0.62f, 0.86f, 0.90f) },
        new Outfit { name = "Galaxy frog", coat = "Galaxy", colour = new Color(0.62f, 0.52f, 1f) },
    };

    public static Outfit OutfitOf(int player) { return Outfits[player < Seats.Count ? Seats[player].Outfit : 0]; }
    public static Color ColourOf(int player) { return OutfitOf(player).colour; }
    public static string NameOf(FrogState f)
    {
        return OutfitOf(f.Index).name;
    }

    private static bool Worn(int outfit, PartySeat except)
    {
        foreach (PartySeat s in Seats) if (s != except && s.Outfit == outfit) return true;
        return false;
    }

    // The next outfit nobody else is wearing.
    public static void NextOutfit(PartySeat seat, int step)
    {
        int n = Outfits.Length;
        for (int i = 0, o = seat.Outfit; i < n; i++)
        {
            o = (o + step + n) % n;
            if (Worn(o, seat)) continue;
            seat.Outfit = o;
            break;
        }
        if (Instance != null) Instance.DressAll();
    }

    public static void NextHat(PartySeat seat, int step)
    {
        seat.Hat = HatAfter(seat.Hat, step);
        if (Instance != null) Instance.DressAll();
    }

    public static string HatAfter(string hat, int step)
    {
        var hats = new List<string>();
        foreach (Shop.Item item in Shop.Items) if (item.group == "hat" && Shop.Owns(item.id)) hats.Add(item.id);
        int at = Mathf.Max(0, hats.IndexOf(hat));
        return hats[(at + step + hats.Count) % hats.Count];
    }

    // ------------------------------------------------------------ coming and going

    private Vector3 home, facing = Vector3.forward;
    private static bool again;      // the level is reloading for another go

    void Awake()
    {
        Instance = this;
        Staging = false;
        GameState.RoundStarted += OnRoundStarted;
        LevelManager.LevelChanged += OnLevelChanged;
    }

    void OnDestroy()
    {
        GameState.RoundStarted -= OnRoundStarted;
        LevelManager.LevelChanged -= OnLevelChanged;
        if (Instance == this) Instance = null;
        Staging = false;
        if (!again) Active = false;
    }

    // Everyone line up!
    public void Open()
    {
        if (Active) return;
        Active = true;
        Staging = true;
        Seats.Clear();
        FindHome();
        HelperBuddy.Refresh();
        LineUp();
    }

    // Never mind.
    public void Close()
    {
        Online.Leave(); // (friends far away get told)
        Active = false;
        Staging = false;
        again = false;
        Seats.Clear();
        SendFriendsHome();
        if (GameState.Current != null && !GameState.Current.HasStarted) Put(Frogs.One, home, facing);
        ClearRings();
        Shop.NotifyChanged(); // (back to his own clothes, and his buddy comes back)
    }

    // The same players, one more time (FrogsUI reloads the level and calls Resume).
    public static void PlayAgain() { again = true; }
    public static bool Resuming { get { return again; } }

    public void Resume(bool straightIn)
    {
        again = false;
        Active = true;
        FindHome();
        HelperBuddy.Refresh();
        Staging = !straightIn;
        Gather();
        if (straightIn) Go();
    }

    // Playing online on somebody else's pond: this is who's playing (Online.cs).
    public void Follow(List<PartySeat> seats)
    {
        bool looks = seats.Count != Seats.Count;
        for (int i = 0; i < seats.Count && !looks; i++) looks = seats[i].Outfit != Seats[i].Outfit || seats[i].Hat != Seats[i].Hat;
        int before = Frogs.All.Count, had = Seats.Count;
        Seats.Clear();
        Seats.AddRange(seats);
        if (!looks) return;
        if (Mathf.Max(1, Seats.Count) != before)
        {
            Gather();
            // In they hop.
            for (int i = had; i < Frogs.All.Count; i++) AudioDirector.PlayRandom(0.6f, "Ribbit1", "Ribbit2", "Ribbit3");
        }
        else DressAll();
    }

    public static void FollowClock(int seconds) { TimeLeft = seconds; }

    // Is he being brought back in a bubble, after getting left behind?
    public static bool Ferried(FrogState f)
    {
        if (Online.Guest) return f.CopyFerried;
        return Instance != null && Instance.bubbles[f.Index] != null && Instance.bubbles[f.Index].ferry;
    }

    private void FindHome()
    {
        GameObject frog = Frogs.One.Object;
        if (frog == null) return;
        home = frog.transform.position;
        facing = frog.transform.forward;
        facing.y = 0f;
        facing = facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward;
    }

    public static PartySeat Join(PartyPad pad)
    {
        if (Seats.Count >= FrogState.Most) return null;
        var seat = new PartySeat { Pad = pad, Ready = pad.Type == PartyPad.Kind.Robot };
        int o = 0;
        while (Worn(o, seat)) o++;
        seat.Outfit = o;
        Seats.Add(seat);
        if (Instance != null)
        {
            Instance.Gather();
            FrogState f = Frogs.All[Seats.Count - 1];
            f.JumpStart = Time.time; // in he hops
            AudioDirector.PlayRandom(0.6f, "Ribbit1", "Ribbit2", "Ribbit3");
            pad.Rumble(0.2f, 0.5f, 0.15f);
        }
        return seat;
    }

    public static void Leave(PartySeat seat)
    {
        if (!Seats.Remove(seat)) return;
        if (Instance != null) Instance.Gather();
    }

    // One body for each seat.
    private void Gather()
    {
        SendFriendsHome();
        for (int i = 1; i < Seats.Count; i++) Frogs.All.Add(MakeFriend(i));
        // They hop past each other instead of getting jammed in doorways.
        for (int i = 0; i < Frogs.All.Count; i++)
            for (int j = i + 1; j < Frogs.All.Count; j++)
                foreach (Collider a in Frogs.All[i].Object.GetComponentsInChildren<Collider>())
                    foreach (Collider b in Frogs.All[j].Object.GetComponentsInChildren<Collider>())
                        if (!a.isTrigger && !b.isTrigger) Physics.IgnoreCollision(a, b, true);
        DressAll();
        if (Staging) LineUp();
    }

    private void SendFriendsHome()
    {
        for (int i = Frogs.All.Count - 1; i > 0; i--)
        {
            FrogState f = Frogs.All[i];
            if (f.Object != null) { f.Object.SetActive(false); Destroy(f.Object); }
        }
        Frogs.JustOne();
    }

    private static FrogState MakeFriend(int index)
    {
        GameObject first = Frogs.One.Object;
        var state = new FrogState(index);
        PlayerMovement.Joining = state;
        GameObject go;
        try
        {
            go = Instantiate(first, first.transform.position, first.transform.rotation, first.transform.parent);
            go.name = "Frog " + (index + 1);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == "Frog Hat") DestroyImmediate(t.gameObject);
            CharacterVisual like = first.GetComponent<CharacterVisual>();
            if (like != null) CharacterVisual.Copy(go, like);
            go.AddComponent<FrogTongue>();
        }
        finally { PlayerMovement.Joining = null; }
        go.GetComponent<PlayerMovement>().enabled = first.GetComponent<PlayerMovement>().enabled;
        AudioManager.Register(go);
        return state;
    }

    public void DressAll()
    {
        if (GameDirector.Instance == null) return;
        for (int i = 0; i < Seats.Count && i < Frogs.All.Count; i++)
        {
            Outfit o = Outfits[Seats[i].Outfit];
            GameDirector.Instance.Dress(Frogs.All[i], o.hero, o.tint, false, Seats[i].Hat, o.coat);
            SpecialCoat.On(Frogs.All[i], o.coat == "Galaxy" ? "skin.galaxy" : null);
        }
        ClearRings();
    }

    public IEnumerable<LineRenderer> Rings { get { return rings; } } // (not in photos: PhotoMode.cs)

    private void ClearRings()
    {
        foreach (LineRenderer r in rings) if (r != null) Destroy(r.gameObject);
        rings.Clear();
    }

    // ------------------------------------------------------------ the line-up

    private const float StageGap = 2.25f;

    private Vector3 StageSpot(int i)
    {
        Vector3 side = Vector3.Cross(Vector3.up, facing);
        Vector3 p = home + side * (1.5f - i) * StageGap;
        p.y = PowerUpSpawner.GroundHeight(p) + (home.y - PowerUpSpawner.GroundHeight(home));
        return p;
    }

    private void LineUp()
    {
        for (int i = 0; i < Frogs.All.Count; i++) Put(Frogs.All[i], StageSpot(i), facing);
    }

    private static void Put(FrogState f, Vector3 at, Vector3 way)
    {
        if (f.Object == null) return;
        var body = f.Object.GetComponent<Rigidbody>();
        f.Object.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way, Vector3.up));
        if (body != null) { body.position = at; body.rotation = f.Object.transform.rotation; if (!body.isKinematic) body.linearVelocity = Vector3.zero; }
    }

    // Look along the line from low in the grass, with the cards underneath (TitleScene.cs asks).
    public void PoseCamera(Camera cam)
    {
        float fov = Mathf.Clamp(ScreenFitCamera.Fov * 0.62f, 34f, 56f);
        cam.fieldOfView = fov;
        float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), aspect = ScreenLayout.Aspect;
        // (0.9: they're looking at us, so their faces are that much closer than their middles)
        float distance = 0.9f + Mathf.Clamp(StageGap / (2f * tan * aspect * FrogsUI.CardPitch), 4f, 30f);
        Vector3 subject = home + Vector3.up * 0.45f;
        Vector3 at = subject + facing * distance + Vector3.up * (0.10f * distance);
        at.y = Mathf.Max(at.y, PowerUpSpawner.GroundHeight(at) + 0.35f);
        cam.transform.position = at;
        // The frogs sit a little above the cards.
        float aim = ScreenLayout.IsPortrait ? 0.52f : 0.56f;
        float pitch = Mathf.Atan((aim * 2f - 1f) * tan) * Mathf.Rad2Deg;
        Vector3 look = Quaternion.LookRotation(subject - at, Vector3.up).eulerAngles;
        cam.transform.rotation = Quaternion.Euler(look.x + pitch, look.y, 0f);
    }

    // ------------------------------------------------------------ off we go

    public void Go()
    {
        Staging = false;
        TimeLeft = VersusSeconds;
        overAt = -1f;
        warned = 0;
        for (int i = 0; i < Frogs.All.Count; i++)
        {
            FrogState f = Frogs.All[i];
            f.Reset();
            Vector3 p = home + Beside(i, Frogs.All.Count);
            p.y = PowerUpSpawner.GroundHeight(p) + (home.y - PowerUpSpawner.GroundHeight(home));
            Put(f, p, facing);
        }
        foreach (PartySeat s in Seats) s.Pad.LetGo();
        if (GameState.Current != null) GameState.Current.RequestStart();
    }

    private void OnRoundStarted()
    {
        if (!Active) return;
        foreach (FrogState f in Frogs.All) if (f.Body != null) f.Body.enabled = true;
        nextHunters = 0f;
    }

    private void OnLevelChanged(int level, string name)
    {
        if (!Active || Online.Guest) return;
        // A new place is a fresh start: everybody out of their bubbles.
        foreach (FrogState f in Frogs.All) if (f.Bubbled) Pop(f);
    }

    // Where everyone stands at the start of a place, so they aren't all in a heap.
    public static Vector3 Beside(int i, int n)
    {
        if (n <= 1) return Vector3.zero;
        if (n == 2) return new Vector3(i == 0 ? -0.75f : 0.75f, 0f, 0f);
        return new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0f, i < 2 ? 0.55f : -0.65f);
    }

    // Washed away, with friends about? Come back next to one of them.
    public static Vector3 BackWithFriends(Vector3 otherwise)
    {
        if (!Frogs.Several) return otherwise;
        foreach (FrogState f in Frogs.All)
            if (f != Frogs.Now && f.Alive && f.LastSafe != Vector3.zero) return f.LastSafe + new Vector3(0.5f, 0f, 0.4f);
        return otherwise;
    }

    // ---- more frogs, more flies ----
    public static int TeamGoal(int goal) { return TeamUp ? Mathf.RoundToInt(goal * (1f + 0.55f * (Frogs.All.Count - 1))) : goal; }
    public static float FlyFactor { get { return !Active ? 1f : (1f + 0.3f * (Frogs.All.Count - 1)) * (LastSeconds ? 1.4f : 1f); } }

    // ------------------------------------------------------------ controls

    public static Vector3 MoveFor(FrogState f)
    {
        if (f.Index >= Seats.Count || f.Bubbled || !Playing || GameState.MenuOpen) return Vector3.zero;
        Vector2 v = Seats[f.Index].Pad.Move(f);
        if (FairGame.Active != null) v = FairGame.Active.Bend(f, v);
        return new Vector3(v.x, 0f, v.y);
    }

    public static bool Pressed(FrogState f, string action)
    {
        if (f.Index >= Seats.Count || !Playing || GameState.MenuOpen || Time.timeScale == 0f) return false;
        bool down = Seats[f.Index].Pad.Down(action);
        return down && !f.Bubbled && (FairGame.Active == null || FairGame.Active.Allows(f, action));
    }

    // The on-screen buttons belong to whoever is playing by touch.
    public static void TouchPress(string action)
    {
        foreach (PartySeat s in Seats) if (s.Pad.Type == PartyPad.Kind.Touch || s.Pad.Type == PartyPad.Kind.Solo) s.Pad.Press(action);
    }

    // ------------------------------------------------------------ caught!

    private class Bubble { public Transform ball; public float since, until; public bool ferry; public Vector3 drift; }
    private readonly Bubble[] bubbles = new Bubble[FrogState.Most];
    private static Material film, shine;
    private float overAt = -1f;
    private readonly float[] safeUntil = new float[FrogState.Most], lostFor = new float[FrogState.Most];

    public static void CaughtOne(FrogState f)
    {
        if (Instance == null || f.Bubbled || !Playing) return;
        f.Caught++;
        BirdMovement.Rest(WorldBits.Hard(8f, 6f, 4f));
        AudioDirector.Play("Croak", 0.7f);
        if (GameDirector.Instance != null) GameDirector.Instance.Shake(0.3f);
        Seats[f.Index].Pad.Rumble(0.9f, 0.6f, 0.4f);
        if (Versus)
        {
            int lost = Mathf.Min(3, f.Flies);
            using (Frogs.TurnOf(f)) Frogs.Lose(lost, 0);
            FrogEffects.Say(NameOf(f) + " got caught!" + (lost > 0 ? " -" + lost : ""));
            Instance.BubbleUp(f, 3f, false);
            return;
        }
        Instance.BubbleUp(f, float.MaxValue, false);
        int up = 0;
        foreach (FrogState o in Frogs.All) if (!o.Bubbled) up++;
        if (up > 0) FrogEffects.Say(NameOf(f) + " is in a bubble! Pop it!");
    }

    private void BubbleUp(FrogState f, float seconds, bool ferry)
    {
        f.Bubbled = true;
        f.StuckUntil = 0f;
        f.DodgeUntil = 0f;
        f.JumpStart = f.GlideStart = -10f;
        f.Afloat = false;
        f.Falling = false;
        f.Tilt = 0f;
        f.Hidden = false;
        f.Meter = -1f;
        Seats[f.Index].Pad.LetGo();
        bubbles[f.Index] = new Bubble { ball = MakeBall(), since = Time.time, until = seconds >= 9999f ? float.MaxValue : Time.time + seconds, ferry = ferry };
        AudioDirector.Play("Bubbles", 0.8f);
    }

    private static Transform MakeBall()
    {
        if (film == null) film = PowerUpSpawner.Glow(new Color(0.72f, 0.94f, 1f, 0.32f), 1.6f);
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Bubble";
        Destroy(ball.GetComponent<Collider>());
        var r = ball.GetComponent<Renderer>();
        r.sharedMaterial = film;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Shine(ball.transform);
        return ball.transform;
    }

    private static void PlaceBall(FrogState f, Bubble b, float rise)
    {
        if (b.ball == null) return;
        b.ball.position = f.Position + Vector3.up * (0.38f + f.Perch);
        float wob = Mathf.Sin(Time.time * 5f + f.Index) * 0.05f;
        b.ball.localScale = new Vector3(3.5f + wob, 3.5f - wob, 3.5f + wob) * Mathf.Lerp(0.3f, 1f, rise);
        if (Camera.main != null) b.ball.rotation = Camera.main.transform.rotation;
    }

    // A bright edge and a glint, turned to face us.
    private static void Shine(Transform ball)
    {
        Arc(ball, 0f, 360f, 0.5f, 0.055f);
        Arc(ball, 105f, 165f, 0.41f, 0.085f);
        Arc(ball, 290f, 318f, 0.41f, 0.05f);
    }

    private static void Arc(Transform ball, float from, float to, float r, float width)
    {
        var go = new GameObject("Shine");
        go.transform.SetParent(ball, false);
        var line = go.AddComponent<LineRenderer>();
        int n = Mathf.Max(6, Mathf.RoundToInt((to - from) / 9f));
        line.useWorldSpace = false;
        line.positionCount = n + 1;
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
            line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.12f));
        }
        line.numCapVertices = 3;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (shine == null) shine = PowerUpSpawner.Glow(new Color(0.94f, 1f, 1f, 0.95f), 0.6f);
        line.sharedMaterial = shine;
    }

    // Out you come.
    public void Pop(FrogState f)
    {
        Bubble b = bubbles[f.Index];
        if (b != null && b.ball != null) Destroy(b.ball.gameObject);
        bubbles[f.Index] = null;
        if (!f.Bubbled) return;
        f.Bubbled = false;
        f.Nudge = Vector3.zero;
        f.Perch = 0f;
        f.InvulnerableUntil = Mathf.Max(f.InvulnerableUntil, Time.time + 2.2f);
        f.OffSince = -1f;
        lostFor[f.Index] = 0f;
        AudioDirector.Play("ShieldPop", 0.8f);
        StoryPuffs.Ring(f.Position + Vector3.up * 0.3f, 2.2f, new Color(0.8f, 0.96f, 1f, 0.9f));
    }

    public static void Rescue(FrogState f, FrogState by)
    {
        if (Instance == null || !f.Bubbled) return;
        bool ferry = Instance.bubbles[f.Index] != null && Instance.bubbles[f.Index].ferry;
        Instance.Pop(f);
        if (ferry) return;
        by.Rescues++;
        FrogEffects.Say(NameOf(by) + " rescued " + NameOf(f) + "!");
        AudioDirector.Play("PowerUp", 0.6f);
        Seats[f.Index].Pad.Rumble(0.1f, 0.5f, 0.15f);
        if (!Seats[by.Index].Robot || !Seats[f.Index].Robot) Achievements.Unlock("friend");
    }

    // The nearest friend waiting in a bubble (for robots).
    public static FrogState NeedsHelp(FrogState me)
    {
        FrogState best = null;
        float near = 30f;
        foreach (FrogState f in Frogs.All)
        {
            if (f == me || !f.Bubbled) continue;
            float d = Flat(f.Position - me.Position).magnitude;
            if (d < near) { near = d; best = f; }
        }
        return best;
    }

    private void Float(FrogState f, Bubble b)
    {
        float dt = Time.deltaTime;
        Vector3 at = f.Position;
        // Towards the friends, slowly - you can steer it a little.
        FrogState friend = Frogs.Nearest(at);
        Vector3 to = friend != null ? Flat(friend.Position - at) : Vector3.zero;
        if (b.ferry) to = Flat(Heart - at);
        Vector2 stick = Seats[f.Index].Pad.Move(f);
        Vector3 want = to.sqrMagnitude > 1f ? to.normalized * (b.ferry ? 11f : 1.15f) : Vector3.zero;
        if (!b.ferry) want += new Vector3(stick.x, 0f, stick.y) * 1.6f;
        b.drift = Vector3.MoveTowards(b.drift, want, (b.ferry ? 30f : 5f) * dt);
        f.Nudge = b.drift;
        float rise = Mathf.SmoothStep(0f, 1f, (Time.time - b.since) / 0.5f);
        f.Perch = rise * (1.05f + 0.16f * Mathf.Sin(Time.time * 2.2f + f.Index));
        f.Tilt = 0f;
        f.InvulnerableUntil = Time.time + 0.5f;
        PlaceBall(f, b, rise);
        if (Time.time - b.since < 0.6f) return;
        if (b.ferry && to.magnitude < 3.5f) { Pop(f); return; }
        if (Time.time > b.until) { Pop(f); return; }
        if (!TeamUp && !b.ferry) return;
        foreach (FrogState o in Frogs.All)
            if (o != f && o.Alive && Flat(o.Position - at).magnitude < 1.7f) { Rescue(f, o); return; }
    }

    // ------------------------------------------------------------ licking each other

    public static int Yoinks { get; private set; }

    // Is there a friend to let out, or a rival to pinch a fly from, closer than the nearest fly?
    public static FrogState TongueTarget(FrogState me, float nearestFly)
    {
        FrogState best = null;
        float reach = TeamUp ? FrogTongue.Range + 0.5f : Mathf.Min(3.6f, nearestFly);
        foreach (FrogState f in Frogs.All)
        {
            if (f == me) continue;
            Vector3 d = Flat(f.Position - me.Position);
            if (d.magnitude > reach) continue;
            if (TeamUp) { if (!f.Bubbled) continue; }
            else if (Versus)
            {
                if (f.Bubbled || f.Flies <= 0 || Time.time < Instance.safeUntil[f.Index]) continue;
                if (Vector3.Angle(me.Object.transform.forward, d) > 75f) continue;
            }
            else continue;
            reach = d.magnitude;
            best = f;
        }
        return best;
    }

    public static void Licked(FrogState by, FrogState f)
    {
        if (TeamUp) { Rescue(f, by); return; }
        if (!Versus || f.Bubbled || f.Flies <= 0 || Instance == null) return;
        int n = Mathf.Min(f.Flies, f.Flies - by.Flies >= 8 ? 2 : 1); // (a bit more if they're running away with it)
        f.Flies -= n;
        by.Flies += n;
        by.Yoinks++;
        Yoinks++;
        f.StungUntil = Time.time + 0.7f;
        Instance.safeUntil[f.Index] = Time.time + 3f;
        FrogEffects.Say("Yoink! " + NameOf(by) + " took " + (n == 1 ? "a fly" : n + " flies") + " from " + NameOf(f));
        AudioDirector.Play("Slurp", 0.8f);
        AudioDirector.PlayNextNote();
        Seats[f.Index].Pad.Rumble(0.4f, 0.4f, 0.15f);
    }

    // ------------------------------------------------------------ every frame

    public static readonly List<GameObject> Hunters = new List<GameObject>();
    private float nextHunters;
    private int warned;
    // The middle of the frogs who are up: where the camera looks, and where strays are brought.
    public static Vector3 Heart { get; private set; }

    void Update()
    {
        if (!Active || Staging) return;
        if (Online.Guest) { Watch(); return; }
        if (GameState.Current != null && GameState.Current.IsOver) { Celebrate(); return; }
        if (!Playing) return;
        FindHeart();
        if (Time.time > nextHunters)
        {
            nextHunters = Time.time + 0.3f;
            Hunters.Clear();
            Hunters.AddRange(GameObject.FindGameObjectsWithTag("Enemy"));
            Hunters.RemoveAll(h => h.GetComponentInParent<BirdMovement>() != null);
        }
        for (int i = 0; i < Seats.Count && i < Frogs.All.Count; i++)
            if (Seats[i].Robot && Seats[i].Pad.Robot != null && Time.deltaTime > 0f && !World.Arriving)
            {
                if (FairGame.Active != null) FairGame.Active.Robot(Frogs.All[i], Seats[i].Pad);
                else Seats[i].Pad.Robot.Think(Frogs.All[i], Seats[i].Pad);
            }
        foreach (FrogState f in Frogs.All)
        {
            Bubble b = bubbles[f.Index];
            if (b != null) { Float(f, b); continue; }
            if (FairGame.Active == null) KeepInView(f); else f.Nudge = Vector3.zero;
            if (!(FairGame.Active is MoonBounceGame)) Elbows(f);
        }

        if (TeamUp)
        {
            bool anyone = false;
            foreach (FrogState f in Frogs.All) if (!f.Bubbled) anyone = true;
            if (anyone) overAt = -1f;
            else if (overAt < 0f) { overAt = Time.time + 1.3f; FrogEffects.Say("Everybody's been caught!"); }
            else if (Time.time > overAt && GameState.Current != null) GameState.Current.FinishRound();
        }
        else if (Versus && !World.Arriving) CountDown();
    }

    // Playing online on somebody else's pond: everything's decided over there. Here we only blow the
    // bubbles, and look at whoever there is to look at.
    private void Watch()
    {
        foreach (FrogState f in Frogs.All)
        {
            Bubble b = bubbles[f.Index];
            if (f.Bubbled && b == null) b = bubbles[f.Index] = new Bubble { ball = MakeBall(), since = Time.time };
            else if (!f.Bubbled && b != null)
            {
                if (b.ball != null) Destroy(b.ball.gameObject);
                b = bubbles[f.Index] = null;
            }
            if (b == null) continue;
            b.ferry = f.CopyFerried;
            PlaceBall(f, b, Mathf.SmoothStep(0f, 1f, (Time.time - b.since) / 0.5f));
        }
        if (GameState.Current != null && GameState.Current.IsOver)
        {
            if (!(FairGame.Active is MoonBounceGame)) LookAtWinner(Ranking()[0]);
        }
        else if (Playing) FindHeart();
    }

    // Three cheers for the winner (or for everyone, if you were a team).
    private float nextCheer;

    private void Celebrate()
    {
        foreach (FrogState f in Frogs.All) if (f.Bubbled) Pop(f);
        if (FairGame.Active is MoonBounceGame) return;
        List<FrogState> best = Ranking();
        FrogState star = best[0];
        LookAtWinner(star);
        if (Time.time < nextCheer) return;
        nextCheer = Time.time + 0.72f;
        foreach (FrogState f in Frogs.All) if (TeamUp || f == star) f.JumpStart = Time.time;
        StoryPuffs.Confetti(star.Position + Vector3.up * 1.3f, 14);
    }

    private static void LookAtWinner(FrogState star)
    {
        Heart = Vector3.Lerp(Heart, star.Position + Vector3.right * (ScreenLayout.IsPortrait ? 0f : 2.4f) + Vector3.back * (ScreenLayout.IsPortrait ? 2.2f : 0f), 1f - Mathf.Exp(-3f * Time.deltaTime));
    }

    private void CountDown()
    {
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= LastStretch && warned == 0)
        {
            warned = 1;
            FrogEffects.Say("Last 15 seconds! Every fly counts double!");
            AudioDirector.Play("LevelUp", 0.8f);
        }
        if (TimeLeft <= 5f && Mathf.CeilToInt(TimeLeft) != warned && TimeLeft > 0f)
        {
            warned = Mathf.CeilToInt(TimeLeft);
            AudioDirector.Play("Click", 0.9f);
        }
        if (TimeLeft > 0f) return;
        TimeLeft = 0f;
        if (GameState.Current != null) GameState.Current.FinishRound();
    }

    private static void FindHeart()
    {
        Vector3 low = Vector3.one * 9999f, high = -low;
        int n = 0;
        foreach (FrogState f in Frogs.All)
        {
            if (f.Object == null) continue;
            Bubble b = Instance.bubbles[f.Index];
            if (b != null && b.ferry) continue;
            if (Instance.lostFor[f.Index] > 1f) continue;
            low = Vector3.Min(low, f.Position);
            high = Vector3.Max(high, f.Position);
            n++;
        }
        Heart = n > 0 ? (low + high) * 0.5f : Frogs.One.Position;
    }

    // ------------------------------------------------------------ one screen for everybody

    public const float MostZoom = 1.75f;
    // (Everybody's kept together for the host's screen. A friend's might be a different shape, so
    // theirs can go back further.)
    private static float FarthestZoom { get { return Online.Guest ? 2.8f : MostZoom; } }
    public static float Zoom { get; private set; } = 1f;

    // How far back the camera needs to be to fit everyone in (FollowCamera.cs).
    public static float ZoomFor(Camera cam, Quaternion look, Vector3 offset)
    {
        if (GameState.Current != null && GameState.Current.IsOver) return Zoom = Mathf.Lerp(Zoom, 0.62f, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
        Quaternion un = Quaternion.Inverse(look);
        Vector3 middle = un * -offset;
        float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = tan * ScreenLayout.Aspect;
        float zoom = 1f;
        foreach (FrogState f in Frogs.All)
        {
            if (f.Object == null) continue;
            Bubble b = Instance != null ? Instance.bubbles[f.Index] : null;
            if (b != null && b.ferry) continue;
            Vector3 d = un * (f.Position - Heart);
            for (; zoom < FarthestZoom; zoom += 0.03f)
            {
                Vector3 p = middle * zoom + d;
                if (p.z > 0.5f && Mathf.Abs(p.x) < p.z * wide * 0.80f && p.y < p.z * tan * 0.70f && p.y > -p.z * tan * 0.56f) break; // (the scores sit along the bottom)
            }
        }
        Zoom = Mathf.Lerp(Zoom, zoom, 1f - Mathf.Exp(-3f * Time.deltaTime));
        return Zoom;
    }

    public static void ResetZoom() { Zoom = 1f; }

    // At the edge of the screen there's a soft push back in. Properly lost? A bubble brings you back.
    private void KeepInView(FrogState f)
    {
        Camera cam = Camera.main;
        if (cam == null || !Frogs.Several || World.Arriving) { f.Nudge = Vector3.zero; return; }
        Vector3 v = cam.WorldToViewportPoint(f.Position + Vector3.up * 0.4f);
        float left = 0.045f - v.x, right = v.x - 0.955f, down = 0.15f - v.y, up = v.y - 0.93f;
        float out_ = Mathf.Max(Mathf.Max(left, right), Mathf.Max(down, up));
        if (out_ <= 0f || Zoom < MostZoom - 0.12f) { f.Nudge = Vector3.zero; lostFor[f.Index] = 0f; return; }
        Vector3 back = Vector3.zero;
        if (left > 0f) back.x += 1f;
        if (right > 0f) back.x -= 1f;
        if (down > 0f) back.z += 1f;
        if (up > 0f) back.z -= 1f;
        f.Nudge = back.normalized * Mathf.Lerp(3f, 8f, Mathf.Clamp01(out_ * 12f));
        lostFor[f.Index] += Time.deltaTime;
        if (out_ > 0.10f && lostFor[f.Index] > 1.6f || lostFor[f.Index] > 3.5f) BubbleUp(f, 5f, true);
    }

    // Two frogs in one spot budge up a little. (They don't bump into each other: Gather.)
    private const float Room = 1.15f;

    private static void Elbows(FrogState f)
    {
        using (Frogs.TurnOf(f)) if (PlayerMovement.Dodging || PlayerMovement.Airborne || f.Falling) return;
        foreach (FrogState o in Frogs.All)
        {
            if (o == f || o.Bubbled || o.Object == null) continue;
            if (!Seats[f.Index].Robot && Seats[o.Index].Robot) continue; // (robots have manners: they're the ones to budge)
            Vector3 d = Flat(f.Position - o.Position);
            float m = d.magnitude;
            if (m >= Room) continue;
            Vector3 way = m > 0.05f ? d / m : (f.Index < o.Index ? Vector3.left : Vector3.right);
            if (f.Standing != null) way = new Vector3(way.x, 0f, FairGame.Active is LogRollGame ? 0f : way.z * 0.4f); // (along the log, not off it)
            f.Nudge += way * (Room - m) * (f.Standing != null ? 1.4f : 3.2f);
        }
    }

    // ------------------------------------------------------------ rings and name tags

    private readonly List<LineRenderer> rings = new List<LineRenderer>();

    void LateUpdate()
    {
        bool show = Active && (Playing || Staging) && Seats.Count > 0;
        for (int i = 0; i < FrogState.Most; i++)
        {
            bool here = show && i < Seats.Count && i < Frogs.All.Count && Frogs.All[i].Object != null && !Frogs.All[i].Bubbled && !(World.Active != null && World.Active.Swims);
            if (here && rings.Count <= i) rings.Add(MakeRing(ColourOf(i)));
            if (rings.Count <= i || rings[i] == null) continue;
            if (rings[i].enabled != here) rings[i].enabled = here;
            if (!here) continue;
            FrogState f = Frogs.All[i];
            Vector3 p = f.Position;
            float stand = Online.Guest && f.CopyRiding ? PowerUpSpawner.GroundHeight(p) + f.Perch : f.Standing != null ? f.Standing.Height : Mathf.Max(PowerUpSpawner.GroundHeight(p), Biome.WaterLevel);
            rings[i].transform.position = new Vector3(p.x, stand + 0.07f, p.z);
        }
    }

    private LineRenderer MakeRing(Color colour)
    {
        var go = new GameObject("Player ring");
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<LineRenderer>();
        r.loop = true;
        r.useWorldSpace = false;
        r.positionCount = 36;
        for (int i = 0; i < 36; i++)
        {
            float a = i / 36f * Mathf.PI * 2f;
            r.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.82f, 0f, Mathf.Sin(a) * 0.82f));
        }
        r.widthMultiplier = 0.10f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.sharedMaterial = PowerUpSpawner.Glow(new Color(colour.r, colour.g, colour.b, 0.95f), 0.4f);
        return r;
    }

    // ------------------------------------------------------------ who won?

    // Best first.
    public static List<FrogState> Ranking()
    {
        var list = new List<FrogState>(Frogs.All);
        list.Sort((a, b) => !Mathf.Approximately(Points(a), Points(b)) ? Points(b).CompareTo(Points(a)) : a.Index.CompareTo(b.Index));
        return list;
    }

    private static float Points(FrogState f) { return FairGame.Active != null ? FairGame.Active.Score[f.Index] : f.Flies; }
    public static bool Draw { get { List<FrogState> r = Ranking(); return r.Count > 1 && Mathf.Approximately(Points(r[0]), Points(r[1])); } }

    private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
}
