using System.Collections.Generic;
using UnityEngine;

// FairGames (added Dec 2026): the booths at the County Fair. Play them on your own for medals, or
// with friends and robots (Party.cs) for bragging rights:
//
//   Tongue Targets   wooden flies pop up all over the green. Lick them before they drop. Gold ones
//                    are worth three. The stripy ones are bees, and bees are a bad idea
//   Roll With It     everybody on one big rolling log. Hop against the roll, jump the branches as
//                    they come round, and be the last one dry
//   Moon Bounce      a very springy lily pad. Press jump just as you land to go higher each time
//
// Medals pay flies into the shop, and the best ones win prizes (Rewards.cs).
//
// Step right up! Everyone's a winner! (Not everyone is a winner.)
public abstract class FairGame : WorldFair
{
    public enum Kind { Targets, LogRoll, MoonBounce }
    public enum Medal { None, Bronze, Silver, Gold }

    public new static FairGame Active { get { return World.Active as FairGame; } }

    public static FairGame Set(GameObject root, Kind kind)
    {
        switch (kind)
        {
            case Kind.LogRoll: return root.AddComponent<LogRollGame>();
            case Kind.MoonBounce: return root.AddComponent<MoonBounceGame>();
            default: return root.AddComponent<TargetsGame>();
        }
    }

    public static readonly string[] Titles = { "Tongue Targets", "Roll With It", "Moon Bounce" };
    public static readonly string[] Rules =
    {
        "Wooden flies pop up all over the green. Lick them before they drop!\nGold is worth 3. Bees are a bad idea.",
        "One big log, and it won't keep still. Hop against the roll,\njump the branches, and be the last one dry!",
        "The springiest lily pad in the county.\nPress JUMP just as you land to bounce higher and higher!",
    };
    // What it takes for a bronze, silver and gold medal.
    private static readonly float[][] Marks = { new[] { 12f, 20f, 30f }, new[] { 15f, 30f, 50f }, new[] { 6f, 10f, 15f } };

    public abstract Kind What { get; }
    public static Medal MedalFor(Kind kind, float score)
    {
        float[] m = Marks[(int)kind];
        return score >= m[2] ? Medal.Gold : score >= m[1] ? Medal.Silver : score >= m[0] ? Medal.Bronze : Medal.None;
    }
    public static string Say(Kind kind, float score)
    {
        return kind == Kind.Targets ? Mathf.RoundToInt(score) + (Mathf.RoundToInt(score) == 1 ? " point" : " points") : kind == Kind.LogRoll ? score.ToString("0.0") + " s" : score.ToString("0.0") + " m";
    }
    public static string MarksText(Kind kind)
    {
        float[] m = Marks[(int)kind];
        string unit = kind == Kind.Targets ? "" : kind == Kind.LogRoll ? " s" : " m";
        return "Bronze " + m[0] + unit + "   ·   Silver " + m[1] + unit + "   ·   Gold " + m[2] + unit;
    }
    public static void Merge(Kind kind, float score) { if (score > Best(kind)) PlayerPrefs.SetFloat("FNL.fair." + (int)kind, score); }
    public static float Best(Kind kind) { return PlayerPrefs.GetFloat("FNL.fair." + (int)kind, 0f); }

    // ------------------------------------------------------------ how a game goes

    protected override bool Rides { get { return false; } }
    protected override Vector3 StartSpot { get { return new Vector3(0f, 0f, -3f); } }
    public override int Flies(int usual) { return 0; }

    public readonly float[] Score = new float[FrogState.Most];
    protected virtual float Length { get { return 40f; } }
    public bool Going { get; private set; }
    public bool Over { get; private set; }
    protected float Clock { get; private set; }     // since GO!
    private float startsAt = -1f, overAt;
    private int counted = 4;
    public Medal Won { get; private set; }
    public bool NewBest { get; private set; }

    public override string GoalText
    {
        get
        {
            if (Over) return "All done!";
            if (!Going) return "Get ready...";
            return ClockText;
        }
    }
    protected virtual string ClockText { get { return Mathf.CeilToInt(Mathf.Max(0f, Length - Clock)) + "s left"; } }

    protected sealed override void Build()
    {
        base.Build();
        SetUp();
        startsAt = Time.time + 3.4f;
    }

    protected abstract void SetUp();
    protected virtual void Play(float dt) { }
    protected virtual void PlayFrog(FrogState f, float dt) { }

    protected override void Tick(float dt)
    {
        base.Tick(dt);
        if (!Going && !Over)
        {
            int left = Mathf.CeilToInt(startsAt - Time.time);
            if (left < counted && left > 0 && left <= 3)
            {
                counted = left;
                FrogEffects.Say(left + "...");
                AudioDirector.Play("Click", 0.9f);
            }
            if (Time.time >= startsAt)
            {
                Going = true;
                Clock = 0f;
                FrogEffects.Say("GO!");
                AudioDirector.Play("LevelUp", 0.8f);
            }
        }
        if (Going)
        {
            Clock += dt;
            if (Clock >= Length) Finish();
        }
        Play(dt);
        if (Over && Time.time > overAt + 1.6f && GameState.Current != null) GameState.Current.FinishRound();
    }

    protected override void TickFrog(float dt)
    {
        base.TickFrog(dt);
        PlayFrog(Frogs.Now, dt);
    }

    protected void Finish()
    {
        if (Over) return;
        Going = false;
        Over = true;
        overAt = Time.time;
        // The best a person did (robots don't get medals).
        float best = 0f;
        for (int i = 0; i < Party.Seats.Count && i < FrogState.Most; i++) if (!Party.Seats[i].Robot) best = Mathf.Max(best, Score[i]);
        Won = MedalFor(What, best);
        NewBest = best > Best(What);
        if (NewBest) PlayerPrefs.SetFloat("FNL.fair." + (int)What, best);
        PlayerPrefs.Save();
        if (Won != Medal.None) Shop.Grant(Prize(Won));
        if (Won >= Medal.Silver) Achievements.Unlock(What == Kind.Targets ? "targets" : What == Kind.LogRoll ? "logroll" : "bounce");
        FrogEffects.Say("Time's up!");
        AudioDirector.Play("Win", 0.8f);
        for (int i = 0; i < Frogs.All.Count; i++) StoryPuffs.Confetti(Frogs.All[i].Position + Vector3.up * 1.2f, 16);
    }

    // Playing online on somebody else's pond, the game's over: our own medal, for our own frog (Online.cs).
    public void FollowEnd(int seat)
    {
        Going = false;
        Over = true;
        float mine = Score[seat];
        Won = MedalFor(What, mine);
        NewBest = mine > Best(What);
        if (NewBest) PlayerPrefs.SetFloat("FNL.fair." + (int)What, mine);
        PlayerPrefs.Save();
        if (Won != Medal.None) Shop.Grant(Prize(Won));
        if (Won >= Medal.Silver) Achievements.Unlock(What == Kind.Targets ? "targets" : What == Kind.LogRoll ? "logroll" : "bounce");
    }

    public static int Prize(Medal m) { return m == Medal.Gold ? 40 : m == Medal.Silver ? 20 : m == Medal.Bronze ? 10 : 0; }

    // ------------------------------------------------------------ what players can do

    // Bend a player's steering to the rules (nobody moves before GO!).
    public virtual Vector2 Bend(FrogState f, Vector2 v) { return Going ? v : Vector2.zero; }
    public virtual bool Allows(FrogState f, string action) { return Going; }
    // The robots' turn.
    public abstract void Robot(FrogState f, PartyPad pad);
    // Its own camera? (Otherwise everyone's kept in view as usual.)
    public virtual bool PoseCamera(Camera cam) { return false; }
    // Something here to lick?
    public virtual FairTarget Aim(FrogState f) { return null; }
    public virtual void Hit(FairTarget t, FrogState f) { }
    public virtual string ScoreText(int i) { return Say(What, Score[i]); }

    protected static float Skill(float easy, float medium, float hard)
    {
        return GameSettings.Difficulty == Difficulty.Easy ? easy : GameSettings.Difficulty == Difficulty.Hard ? hard : medium;
    }

    protected static GameObject Block(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Color color, float shine = 0.2f)
    {
        GameObject b = GameObject.CreatePrimitive(shape);
        Destroy(b.GetComponent<Collider>());
        b.transform.SetParent(parent, false);
        b.transform.localPosition = at;
        b.transform.localScale = size;
        b.GetComponent<Renderer>().sharedMaterial = StoryModel.Inked(color, shine);
        return b;
    }

    // A bunting-draped booth sign at the back.
    protected void Sign()
    {
        var root = new GameObject("Booth").transform;
        root.SetParent(transform, false);
        root.position = new Vector3(0f, Storybook.HeightAt(0f, 11.5f), 11.5f);
        Color wood = new Color(0.62f, 0.42f, 0.24f);
        foreach (float x in new[] { -4.6f, 4.6f }) Block(root, PrimitiveType.Cylinder, new Vector3(x, 2f, 0f), new Vector3(0.28f, 2f, 0.28f), wood);
        Color[] flags = { new Color(1f, 0.42f, 0.40f), new Color(1f, 0.84f, 0.32f), new Color(0.42f, 0.80f, 1f), new Color(0.58f, 0.92f, 0.46f) };
        for (int i = 0; i < 11; i++)
        {
            float t = (i + 0.5f) / 11f, x = Mathf.Lerp(-4.6f, 4.6f, t), y = 3.9f - 1.0f * 4f * t * (1f - t);
            GameObject flag = Block(root, PrimitiveType.Cube, new Vector3(x, y - 0.28f, 0f), new Vector3(0.44f, 0.44f, 0.05f), flags[i % 4]);
            flag.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }
}

// ================================================================ Tongue Targets

public class FairTarget
{
    public Transform root, board;
    public int worth;                   // 1, 3 (gold) or -2 (a bee)
    public float upAt = -10f, downAt = -10f, wobble;
    public bool up;
    public Vector3 Spot { get { return board.position; } }
}

public class TargetsGame : FairGame
{
    public override Kind What { get { return Kind.Targets; } }
    public override float Grass(float x, float z) { return Mathf.Abs(x) < 10f && z > -7f && z < 8f ? 0.12f : 0.9f; }
    private readonly List<FairTarget> targets = new List<FairTarget>();
    private float nextUp;
    private readonly float[] rest = new float[FrogState.Most];

    // Still, and close enough to see every target.
    public override bool PoseCamera(Camera cam) { return LogRollGame.Steady(cam, new Vector3(0f, 0f, -1.1f), 0.4f, 10.4f); }

    protected override void SetUp()
    {
        Sign();
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 5; c++)
            {
                float x = (c - 2) * 3.4f + (r % 2 == 0 ? 0f : 1.2f), z = r * 3.5f - 2.5f;
                targets.Add(Make(x, z, targets.Count));
            }
        foreach (float x in new[] { -10.5f, 10.5f })
            for (int i = 0; i < 5; i++) Prop("FlowerPot", x, -5f + i * 3f, Range(0f, 360f), 1f, 0.5f);
    }

    private FairTarget Make(float x, float z, int i)
    {
        var t = new FairTarget { root = new GameObject("Target").transform };
        t.root.SetParent(transform, false);
        t.root.position = new Vector3(x, Storybook.HeightAt(x, z), z);
        // The hole it pops out of.
        Block(t.root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.02f, 0.9f), new Color(0.30f, 0.20f, 0.12f), 0f);
        t.board = new GameObject("Board").transform;
        t.board.SetParent(t.root, false);
        Block(t.board, PrimitiveType.Cylinder, new Vector3(0f, -0.75f, 0.10f), new Vector3(0.14f, 0.75f, 0.14f), new Color(0.72f, 0.52f, 0.30f));
        var face = new GameObject("Face").transform;
        face.SetParent(t.board, false);
        face.localRotation = Quaternion.Euler(-48f, 0f, 0f); // tipped back, towards the camera
        t.board.localPosition = Vector3.down * 2f;
        return t;
    }

    // Paint it for this turn: a target, a golden one, or a bee.
    public override void Hear(int what, Wire w)
    {
        if (what != 1) { base.Hear(what, w); return; }
        int i = w.U8(), worth = w.U8() - 10;
        if (i < targets.Count) Paint(targets[i], worth);
    }

    private void Paint(FairTarget t, int worth)
    {
        Online.Odd(1, w => w.U8(targets.IndexOf(t)).U8(worth + 10)); // (friends' targets match)
        t.worth = worth;
        Transform face = t.board.Find("Face");
        for (int i = face.childCount - 1; i >= 0; i--) Destroy(face.GetChild(i).gameObject);
        Color rim = worth == 3 ? new Color(1f, 0.76f, 0.20f) : worth < 0 ? new Color(0.16f, 0.14f, 0.12f) : new Color(0.92f, 0.28f, 0.26f);
        Color mid = worth == 3 ? new Color(1f, 0.93f, 0.62f) : worth < 0 ? new Color(1f, 0.80f, 0.16f) : Color.white;
        float size = worth == 3 ? 0.95f : 1.25f;
        for (int i = 0; i < 3; i++)
        {
            float s = size * (1f - i * 0.28f);
            Block(face, PrimitiveType.Cylinder, new Vector3(0f, i * 0.025f, 0f), new Vector3(s, 0.05f, s), i % 2 == 0 ? rim : mid, 0.3f);
        }
        GameObject fly = StoryModel.Build("Fly", face, 0.5f, 9f);
        if (fly != null)
        {
            fly.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            fly.transform.localScale = Vector3.one * (worth == 3 ? 0.72f : 0.85f);
            if (worth != 1) WorldBits.Paint(fly, worth == 3 ? new Color(1f, 0.74f, 0.12f) : new Color(1f, 0.62f, 0.06f));
        }
    }

    protected override void Play(float dt)
    {
        int wanted = Going ? 2 + Frogs.All.Count + Mathf.FloorToInt(Clock / 14f) : 0, up = 0;
        foreach (FairTarget t in targets)
        {
            if (t.up && (Time.time > t.downAt || !Going)) { t.up = false; t.downAt = Time.time; }
            if (t.up) up++;
            float k = t.up ? Mathf.Clamp01((Time.time - t.upAt) / 0.16f) : 1f - Mathf.Clamp01((Time.time - t.downAt) / 0.14f);
            t.wobble = Mathf.MoveTowards(t.wobble, 0f, dt * 2f);
            t.board.localPosition = Vector3.up * Mathf.LerpUnclamped(-2f, 0.95f, t.up ? k * (1f + 0.18f * Mathf.Sin(k * Mathf.PI)) : k);
            t.board.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 9f + t.root.position.x) * 4f + t.wobble * 40f);
            if (t.board.gameObject.activeSelf != k > 0f) t.board.gameObject.SetActive(k > 0f);
        }
        if (up >= wanted || Time.time < nextUp) return;
        nextUp = Time.time + Random.Range(0.12f, 0.35f);
        FairTarget pick = targets[Random.Range(0, targets.Count)];
        if (pick.up || Time.time - pick.downAt < 0.6f) return;
        float roll = Random.value;
        int worth = roll < 0.13f ? 3 : roll < 0.33f ? -2 : 1;
        Paint(pick, worth);
        pick.up = true;
        pick.upAt = Time.time;
        pick.downAt = Time.time + Mathf.Lerp(2.7f, 1.6f, Clock / Length) * (worth == 3 ? 0.75f : 1f);
        AudioDirector.Play("Popcorn", 0.35f);
    }

    public override FairTarget Aim(FrogState f)
    {
        FairTarget best = null;
        float near = 99f;
        foreach (FairTarget t in targets)
        {
            if (!t.up || Time.time - t.upAt < 0.08f) continue;
            Vector3 d = Flat(t.root.position - f.Position);
            float m = d.magnitude, angle = Vector3.Angle(f.Object.transform.forward, d);
            if (m > FrogTongue.Range + 0.4f || (angle > 42f && m > 1.5f)) continue;
            float score = m + angle * 0.05f;
            if (score < near) { near = score; best = t; }
        }
        return best;
    }

    public override void Hit(FairTarget t, FrogState f)
    {
        if (!t.up || !Going) return;
        t.up = false;
        t.downAt = Time.time;
        t.wobble = 1f;
        Score[f.Index] = Mathf.Max(0f, Score[f.Index] + t.worth);
        FrogsUI.Pop(f, t.worth > 0 ? "+" + t.worth : t.worth.ToString(), t.worth == 3 ? new Color(1f, 0.85f, 0.3f) : t.worth > 0 ? Color.white : new Color(1f, 0.5f, 0.35f));
        if (t.worth > 0)
        {
            AudioDirector.Play("FlyEat", 0.5f);
            AudioDirector.PlayNextNote();
            if (t.worth == 3) StoryPuffs.Confetti(t.Spot, 14, 0.7f);
        }
        else
        {
            AudioDirector.Play("Ouch", 0.8f);
            f.StungUntil = Time.time + 1f;
        }
    }

    public override bool Allows(FrogState f, string action) { return Going; }

    public override void Robot(FrogState f, PartyPad pad)
    {
        pad.Steering = Vector2.zero;
        if (!Going) return;
        FairTarget best = null;
        float near = 99f;
        foreach (FairTarget t in targets)
        {
            if (!t.up || t.worth < 0) continue;
            float d = Flat(t.root.position - f.Position).magnitude - (t.worth == 3 ? 2.5f : 0f);
            // (No sense in everybody going for the same one.)
            foreach (FrogState o in Frogs.All) if (o != f && Flat(t.root.position - o.Position).magnitude < d - 0.5f) { d += 5f; break; }
            if (d < near) { near = d; best = t; }
        }
        if (best == null) return;
        Vector3 to = Flat(best.root.position - f.Position);
        bool facing = Vector3.Angle(f.Object.transform.forward, to) < 22f;
        if (to.magnitude > 3.4f || !facing) pad.Steering = new Vector2(to.x, to.z).normalized * 0.9f;
        if (to.magnitude < 4.4f && facing && Time.time > rest[f.Index])
        {
            rest[f.Index] = Time.time + Skill(1.5f, 1.05f, 0.75f) * Random.Range(0.8f, 1.35f);
            pad.Press(KeyBindings.Tongue);
        }
    }

    protected override Vector3 StartFor(int i, int n) { return new Vector3((i - (n - 1) * 0.5f) * 2.4f, 0f, -4.4f); }
}

// ================================================================ Roll With It

public class LogRollGame : FairGame
{
    public override Kind What { get { return Kind.LogRoll; } }
    protected override float Length { get { return 90f; } }
    protected override string ClockText { get { return "Stay on! " + Clock.ToString("0.0") + "s"; } }

    private static readonly Vector3 Middle = new Vector3(0f, 0f, 1f);
    private const float Radius = 1.05f, HalfLong = 5.3f;

    private static float Edge(float x, float z)
    {
        float dx = x / 9.5f, dz = (z - Middle.z) / 5.6f;
        return Mathf.Sqrt(dx * dx + dz * dz) + (Mathf.PerlinNoise(x * 0.4f + 9f, z * 0.4f + 3f) - 0.5f) * 0.16f;
    }

    public override float Ground(float x, float z) { return Mathf.Lerp(-0.45f, 0.10f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1.02f, Edge(x, z)))); }
    public override float Grass(float x, float z) { return Edge(x, z) < 1.12f ? 0f : 0.8f; }

    private class Roller : Platform
    {
        public float speed;
        public override Vector3 VelocityAt(Vector3 p) { return new Vector3(0f, 0f, speed); }
    }

    private Roller log;
    private Transform barrel;
    private float roll, wantSpeed, nextTurn;
    private class Branch { public float x, angle, was, before; public bool over; public Transform stub; }
    private readonly Branch[] branches = { new Branch { x = -3.6f, angle = 110f }, new Branch { x = 0.1f, angle = 180f }, new Branch { x = 3.7f, angle = 250f } };
    private readonly bool[] dry = new bool[FrogState.Most];
    private readonly float[] knocked = new float[FrogState.Most], wobble = new float[FrogState.Most], seen = new float[FrogState.Most], botJump = new float[FrogState.Most];
    public float RollSpeed { get { return log != null ? log.speed : 0f; } }
    public bool Dry(int i) { return dry[i]; }

    protected override void SetUp()
    {
        Sign();
        var go = new GameObject("The big log");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(Middle.x, Biome.WaterLevel - 0.28f, Middle.z);
        log = go.AddComponent<Roller>();
        log.Round = false;
        log.Half = new Vector2(HalfLong, 0.78f);
        log.Top = Radius * 0.96f;
        barrel = new GameObject("Barrel").transform;
        barrel.SetParent(go.transform, false);
        GameObject m = StoryModel.Build("RiverLog", barrel, 0.05f);
        if (m != null) m.transform.localScale = new Vector3(2.1f, 1.95f, 1.95f);
        else Block(barrel, PrimitiveType.Cylinder, Vector3.zero, new Vector3(Radius * 2f, HalfLong, Radius * 2f), new Color(0.5f, 0.34f, 0.2f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        foreach (Branch b in branches)
        {
            // A stub of a branch, with a leaf left on it.
            var stub = b.stub = new GameObject("Branch").transform;
            stub.SetParent(barrel, false);
            stub.localPosition = new Vector3(b.x, 0f, 0f);
            stub.localRotation = Quaternion.Euler(b.angle, 0f, 0f);
            Block(stub, PrimitiveType.Cylinder, new Vector3(0f, Radius + 0.22f, 0f), new Vector3(0.34f, 0.36f, 0.34f), new Color(0.50f, 0.33f, 0.20f));
            GameObject knob = Block(stub, PrimitiveType.Sphere, new Vector3(0f, Radius + 0.62f, 0f), Vector3.one * 0.46f, new Color(0.95f, 0.42f, 0.30f), 0.4f);
            knob.name = "Knob";
        }
        for (int i = 0; i < FrogState.Most; i++) dry[i] = true;
        for (int i = 0; i < 16; i++)
        {
            float a = i * 6.283f / 16f, x = Mathf.Cos(a) * 11f, z = Middle.z + Mathf.Sin(a) * 6.9f;
            Plant(i % 2 == 0 ? "Grass_Common_Tall" : "Bush_Common_Flowers", x, z, 0.7f);
        }
        nextTurn = 0f;
    }

    protected override Vector3 StartFor(int i, int n) { return new Vector3((i - (n - 1) * 0.5f) * 2.4f + 1.2f * (n == 1 ? 1.4f : 0f), 0f, Middle.z); }

    protected override void Play(float dt)
    {
        if (Going && Clock > nextTurn)
        {
            // Faster and faster, and it changes its mind.
            float hard = Mathf.Clamp01(Clock / 45f), size = (0.55f + 0.45f * Mathf.Clamp01(Clock / 6f) + 3.3f * Mathf.Min(1.3f, Clock / 45f)) * Random.Range(0.75f, 1.05f);
            wantSpeed = (Mathf.Abs(wantSpeed) < 0.1f ? (Random.value < 0.5f ? 1f : -1f) : Random.value < 0.72f ? -Mathf.Sign(wantSpeed) : Mathf.Sign(wantSpeed)) * size;
            nextTurn = Clock + Mathf.Lerp(4.2f, 2f, hard) * Random.Range(0.8f, 1.2f);
            AudioDirector.Play("Creak", 0.5f);
        }
        if (!Going) wantSpeed = 0f;
        log.speed = Mathf.MoveTowards(log.speed, wantSpeed, dt * Mathf.Lerp(3f, 6f, Clock / 60f));
        roll += log.speed / Radius * Mathf.Rad2Deg * dt;
        barrel.localRotation = Quaternion.Euler(roll, 0f, 0f);
        foreach (Branch b in branches)
        {
            // Every time one goes under it comes up somewhere else: near somebody's feet.
            float now = FromTop(b), a = Mathf.Abs(now);
            if (Going && a > 150f && b.was <= 150f) Regrow(b);
            // Right over the top, or it went over since the last picture?
            b.over = a < 13f || (Mathf.Abs(b.before) < 100f && a < 100f && Mathf.Sign(b.before) != Mathf.Sign(now));
            b.was = a;
            b.before = now;
        }
        log.transform.position = new Vector3(Middle.x, Biome.WaterLevel - 0.28f + Mathf.Sin(Time.time * 1.6f) * 0.04f, Middle.z);
        if (Mathf.Abs(log.speed) > 0.8f && Random.value < dt * 6f) StoryPuffs.Land(new Vector3(Random.Range(-HalfLong, HalfLong), 0f, Middle.z + Mathf.Sign(log.speed) * 1.2f), 0.4f, 0.3f);
        if (!Going) return;
        int on = 0, people = 0;
        for (int i = 0; i < Frogs.All.Count && i < Party.Seats.Count; i++) // (no seats: somebody's just quit)
        {
            if (!dry[i]) continue;
            on++;
            if (!Party.Seats[i].Robot) people++;
            Score[i] = Clock;
        }
        if (on == 0 || (Frogs.All.Count > 1 && on == 1) || (people == 0 && AnyPeople)) Finish();
    }

    private void Regrow(Branch b)
    {
        int n = 0;
        for (int i = 0; i < Frogs.All.Count; i++) if (dry[i]) n++;
        if (n == 0) return;
        int pick = Random.Range(0, n);
        for (int i = 0; i < Frogs.All.Count; i++)
            if (dry[i] && pick-- == 0) b.x = Mathf.Clamp(Frogs.All[i].Position.x + Random.Range(-1.3f, 1.3f), -HalfLong + 0.6f, HalfLong - 0.6f);
        // (not two on top of each other)
        foreach (Branch o in branches) if (o != b && Mathf.Abs(o.x - b.x) < 0.9f && Mathf.Abs(Mathf.DeltaAngle(o.angle, b.angle)) < 40f) b.x = Mathf.Clamp(b.x + 1.4f, -HalfLong + 0.6f, HalfLong - 0.6f);
        b.stub.localPosition = new Vector3(b.x, 0f, 0f);
    }

    private static bool AnyPeople { get { foreach (PartySeat s in Party.Seats) if (!s.Robot) return true; return false; } }

    // How far round from the top a branch is (0 = right under your feet), in degrees.
    private float FromTop(Branch b) { return Mathf.DeltaAngle(0f, roll + b.angle); }

    protected override void PlayFrog(FrogState f, float dt)
    {
        int i = f.Index;
        if (!Going || !dry[i]) return;
        if (!FrogUp)
        {
            foreach (Branch b in branches)
            {
                if (Mathf.Abs(f.Position.x - b.x) > 0.62f || !b.over || Clock < 3f || Time.time < knocked[i] || Mathf.Abs(log.speed) < 0.3f) continue;
                knocked[i] = Time.time + 0.8f;
                Shove(new Vector3(0f, 0f, Mathf.Sign(log.speed) * 5.5f), 0.32f);
                AudioDirector.Play("Ouch", 0.7f);
                FrogsUI.Pop(f, "Bonk!", new Color(1f, 0.6f, 0.4f));
            }
            if (f.Standing == null && Mathf.Abs(f.Position.z - Middle.z) > 0.7f || Mathf.Abs(f.Position.x) > HalfLong + 0.5f) Splash(f);
        }
    }

    private void Splash(FrogState f)
    {
        dry[f.Index] = false;
        Score[f.Index] = Clock;
        AudioDirector.Play("Splash", 1f);
        StoryPuffs.Land(f.Position, 1.5f, 0.8f);
        FrogsUI.Pop(f, "Splash! " + Clock.ToString("0.0") + "s", new Color(0.7f, 0.92f, 1f));
        Party.Seats[f.Index].Pad.Rumble(0.6f, 0.4f, 0.3f);
        // Watch the rest from the bank.
        PlaceFrog(new Vector3((f.Index - 1.5f) * 1.6f, 0f, Middle.z - 7.6f));
        f.Object.transform.rotation = Quaternion.identity;
    }

    public override Vector2 Bend(FrogState f, Vector2 v) { return Going && dry[f.Index] ? v : Vector2.zero; }
    public override bool Allows(FrogState f, string action) { return Going && dry[f.Index] && action == KeyBindings.Jump; }

    public override void Robot(FrogState f, PartyPad pad)
    {
        int i = f.Index;
        pad.Steering = Vector2.zero;
        if (!Going || !dry[i]) return;
        // Lean against the roll, a little late and a little wrong - and worse as it speeds up.
        wobble[i] = Mathf.Lerp(wobble[i], Random.Range(-1f, 1f) * Skill(0.9f, 0.75f, 0.6f) * (0.4f + Clock / 24f), 1f - Mathf.Exp(-3f * Time.deltaTime));
        seen[i] = Mathf.Lerp(seen[i], log.speed, 1f - Mathf.Exp(-Time.deltaTime / Skill(0.42f, 0.32f, 0.22f)));
        float z = (Middle.z - f.Position.z) * 1.7f - seen[i] / 4.5f + wobble[i];
        float x = 0f;
        foreach (Branch b in branches)
        {
            float d = f.Position.x - b.x, a = FromTop(b);
            float soon = Mathf.Abs(log.speed) > 0.3f ? -a / (log.speed / Radius * Mathf.Rad2Deg) : 9f; // seconds until it's on top
            if (Mathf.Abs(d) < 0.9f && soon > 0f && soon < Skill(0.35f, 0.42f, 0.5f)) x += Mathf.Sign(d) * Skill(0.2f, 0.25f, 0.3f);
            if (Mathf.Abs(d) < 0.75f && soon > 0f && soon < Mathf.Max(0.22f, Time.deltaTime * 1.6f) && Time.time > botJump[i])
            {
                botJump[i] = Time.time + 0.7f;
                if (Random.value < Mathf.Lerp(1f, Skill(0.62f, 0.72f, 0.84f), Clock / 12f)) pad.Press(KeyBindings.Jump);
            }
        }
        if (Mathf.Abs(f.Position.x) > HalfLong - 0.8f) x = -Mathf.Sign(f.Position.x);
        pad.Steering = Vector2.ClampMagnitude(new Vector2(x, z), 1f);
    }

    public override string ScoreText(int i) { return dry[i] && !Over ? Clock.ToString("0.0") + " s" : Say(What, Score[i]); }

    // A steady view of the whole log.
    public override bool PoseCamera(Camera cam) { return Steady(cam, Middle + Vector3.back * 1.2f, 1f, HalfLong + 2.6f); }

    // The usual angle, but still, and far enough back to see this much either side.
    public static bool Steady(Camera cam, Vector3 at, float height, float halfWide)
    {
        FollowCamera follow = FollowCamera.Instance;
        if (follow == null) return false;
        float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * ScreenLayout.Aspect;
        cam.transform.rotation = follow.ClassicRotation;
        float d = Mathf.Max(halfWide / tan, 9f);
        at.y = Storybook.HeightAt(at.x, at.z) + height;
        cam.transform.position = at - follow.ClassicRotation * Vector3.forward * d;
        return true;
    }
}

// ================================================================ Moon Bounce

public class MoonBounceGame : FairGame
{
    public override Kind What { get { return Kind.MoonBounce; } }
    protected override float Length { get { return 36f; } }
    private const float Gravity = 19f, Least = 1.1f;

    private const float Row = 2f; // where the pads are (z)
    public override float Ground(float x, float z)
    {
        float dx = x / 8.6f, dz = (z - Row) / 2.6f, e = Mathf.Sqrt(dx * dx + dz * dz);
        return Mathf.Lerp(-0.35f, 0.10f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1.05f, e)));
    }
    public override float Grass(float x, float z) { return Mathf.Abs(z - Row) < 3.2f && Mathf.Abs(x) < 9.5f ? 0f : 0.7f; }

    private class Hopper { public Transform pad; public float apex = Least, landed, squash, best; public bool pressed, late; public int streak; public float botAim; }
    private readonly Hopper[] hoppers = new Hopper[FrogState.Most];
    private float seen = 4f;
    private Transform moon;

    protected override Vector3 StartFor(int i, int n) { return new Vector3((i - (n - 1) * 0.5f) * 3.1f, 0f, Row); }

    protected override void SetUp()
    {
        int n = Frogs.All.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = StartFor(i, n);
            var root = new GameObject("Springy pad").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(p.x, Biome.WaterLevel + 0.03f, p.z);
            GameObject pad = StoryModel.Build("LilyPad", root, 0.2f);
            if (pad != null) { pad.transform.localScale = Vector3.one * 1.7f; pad.transform.localRotation = Quaternion.Euler(0f, 150f, 0f); }
            for (int k = 0; k < 3; k++) // the spring
                Block(root, PrimitiveType.Cylinder, new Vector3(0f, -0.10f - k * 0.13f, 0f), new Vector3(0.9f - k * 0.12f, 0.03f, 0.9f - k * 0.12f), new Color(0.8f, 0.84f, 0.92f), 0.8f);
            hoppers[i] = new Hopper { pad = root };
        }
        // A measuring pole up into the sky.
        float side = (n - 1) * 0.5f * 3.1f + 2.4f;
        var pole = new GameObject("How high?").transform;
        pole.SetParent(transform, false);
        pole.position = new Vector3(-side, Biome.WaterLevel, Row + 0.6f);
        for (int m = 0; m < 24; m++)
            Block(pole, PrimitiveType.Cylinder, new Vector3(0f, m + 0.5f, 0f), new Vector3(0.26f, 0.5f, 0.26f), m % 2 == 0 ? new Color(0.95f, 0.32f, 0.30f) : new Color(1f, 0.97f, 0.90f), 0.3f);
        foreach (float mark in new[] { 6f, 10f, 15f })
        {
            Color c = mark < 7f ? new Color(0.80f, 0.50f, 0.28f) : mark < 11f ? new Color(0.84f, 0.88f, 0.94f) : new Color(1f, 0.80f, 0.24f);
            Block(pole, PrimitiveType.Sphere, new Vector3(0f, mark, 0f), Vector3.one * 0.8f, c, 0.9f);
        }
        // Clouds to pop through, stars, and at the top, the moon.
        Material puff = PowerUpSpawner.Glow(new Color(1f, 1f, 1f, 0.5f), 0.4f), star = PowerUpSpawner.Glow(new Color(1f, 0.93f, 0.55f, 1f), 1.4f);
        for (int i = 0; i < 9; i++)
        {
            var at = new Vector3(Range(-9f, 9f), Biome.WaterLevel + 6.5f + i * 0.55f, Row + Range(2.5f, 5f));
            for (int k = 0; k < 4; k++) WorldBits.Ball(transform, at + new Vector3(k * 0.75f - 1.1f, Mathf.Sin(k * 2f) * 0.2f, 0f), 1.0f + 0.45f * Mathf.Sin(k * 1.3f + 1f), puff);
        }
        for (int i = 0; i < 26; i++) WorldBits.Ball(transform, new Vector3(Range(-14f, 14f), Biome.WaterLevel + Range(12f, 24f), Row + Range(3f, 7f)), Range(0.12f, 0.3f), star);
        moon = WorldBits.Ball(transform, new Vector3(side * 0.4f, Biome.WaterLevel + 20f, Row + 5f), 5f, PowerUpSpawner.Glow(new Color(1f, 0.97f, 0.82f, 1f), 0.9f)).transform;
    }

    // On a friend's screen: how far back the camera is.
    public override void Describe(Wire w) { w.Half(seen); }
    public override void Follow(Wire w) { theirs = w.Half(); }
    private float theirs;

    private static float Flight(float apex) { return 2f * Mathf.Sqrt(2f * apex / Gravity); }

    protected override void PlayFrog(FrogState f, float dt)
    {
        Hopper h = hoppers[f.Index];
        if (h == null) return;
        f.Afloat = true; // (legs out!)
        f.Push = Vector3.zero;
        f.InvulnerableUntil = 0f;
        float t = Time.time - h.landed, whole = Flight(h.apex);
        if (!Going && !Over) { f.Perch = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.25f; h.landed = Time.time; return; }
        if (t >= whole)
        {
            // Down, and up again.
            if (Over) { f.Perch = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.25f; return; }
            if (!h.pressed) { h.apex = Mathf.Max(Least, h.apex * 0.8f); h.streak = 0; }
            h.late = !h.pressed;                // (a hair late still counts, once)
            h.pressed = false;
            h.landed += whole;
            if (Time.time - h.landed > 0.2f) h.landed = Time.time;
            h.squash = 1f;
            h.botAim = Random.value * Skill(0.20f, 0.178f, 0.155f);
            AudioDirector.Play("Bounce", Mathf.Lerp(0.25f, 0.6f, h.apex / 12f));
            t = Time.time - h.landed;
            whole = Flight(h.apex);
        }
        float v = Mathf.Sqrt(2f * h.apex * Gravity), y = Mathf.Max(0f, v * t - 0.5f * Gravity * t * t);
        f.Perch = y + 0.10f;
        f.Tilt = h.streak >= 3 ? Mathf.SmoothStep(0f, 360f, Mathf.Clamp01(t / whole)) : 0f; // showing off
        if (y > 19f && h.best <= 19f && Going)
        {
            FrogsUI.Pop(f, "To the moon!", new Color(1f, 0.95f, 0.7f));
            AudioDirector.Play("Star", 0.8f);
            StoryPuffs.Confetti(f.Position + Vector3.up * y, 26);
        }
        if (y > h.best) { h.best = y; if (Going) Score[f.Index] = Mathf.Max(Score[f.Index], y); }
        h.squash = Mathf.MoveTowards(h.squash, 0f, dt * 3f);
        h.pad.localScale = new Vector3(1f + h.squash * 0.18f, 1f - h.squash * 0.5f, 1f + h.squash * 0.18f);
    }

    // The jump button: how close to landing was it?
    public override bool TakesJump()
    {
        FrogState f = Frogs.Now;
        Hopper h = hoppers[f.Index];
        if (h == null || !Going) return true;
        float since = Time.time - h.landed, until = Flight(h.apex) - since;
        bool justLanded = since < 0.12f;
        float off = justLanded ? since : until;
        if (h.pressed && !justLanded || off > 0.55f) return true;    // (already had a go, or miles away)
        if (justLanded && !h.late) return true;
        if (off <= 0.095f) Boost(f, h, 1.26f, justLanded, "Perfect!", new Color(1f, 0.88f, 0.35f));
        else if (off <= 0.20f) Boost(f, h, 1.10f, justLanded, "Good!", new Color(0.75f, 1f, 0.6f));
        else
        {
            h.pressed = true;
            h.streak = 0;
            h.apex = Mathf.Max(Least, h.apex * 0.74f);
            // (keep him where he is on the way down)
            FrogsUI.Pop(f, "Too soon!", new Color(1f, 0.62f, 0.5f));
            Resume(f, h);
        }
        return true;
    }

    private void Boost(FrogState f, Hopper h, float by, bool late, string word, Color colour)
    {
        float y = f.Perch - 0.10f;
        h.apex = Mathf.Min(32f, h.apex * by / (late ? 0.8f : 1f));
        h.late = false;
        h.streak = by > 1.2f ? h.streak + 1 : 0;
        FrogsUI.Pop(f, h.streak >= 3 ? word + " x" + h.streak : word, colour);
        AudioDirector.PlayNextNote();
        if (by > 1.2f) StoryPuffs.Confetti(f.Position + Vector3.up * 0.4f, 7, 0.6f);
        Party.Seats[f.Index].Pad.Rumble(0.1f, 0.5f, 0.1f);
        if (late) return;
        h.pressed = true;
        Resume(f, h, y);
    }

    // The next bounce is higher (or lower), but this one lands when it was going to.
    private void Resume(FrogState f, Hopper h, float y = -1f)
    {
        if (y < 0f) y = f.Perch - 0.10f;
        float v = Mathf.Sqrt(2f * h.apex * Gravity);
        // time into a flight this high at which he's at height y, on the way down
        float t = (v + Mathf.Sqrt(Mathf.Max(0f, v * v - 2f * Gravity * Mathf.Min(y, h.apex)))) / Gravity;
        h.landed = Time.time - t;
    }

    public override Vector2 Bend(FrogState f, Vector2 v) { return Vector2.zero; }
    public override bool Allows(FrogState f, string action) { return Going && action == KeyBindings.Jump; }

    public override void Robot(FrogState f, PartyPad pad)
    {
        Hopper h = hoppers[f.Index];
        if (!Going || h == null || h.pressed) return;
        float until = Flight(h.apex) - (Time.time - h.landed);
        if (until < Mathf.Max(0.02f, 0.05f + h.botAim)) pad.Press(KeyBindings.Jump);
    }

    // Low down, looking across, and backing away as they go up.
    public override bool PoseCamera(Camera cam)
    {
        float top = 3.6f;
        foreach (FrogState f in Frogs.All) if (hoppers[f.Index] != null) top = Mathf.Max(top, Mathf.Max(f.Perch, hoppers[f.Index].apex * 0.85f) + 2.2f);
        if (Online.Guest) top = Mathf.Max(top, theirs);
        seen = Mathf.Lerp(seen, top, 1f - Mathf.Exp(-2.2f * Time.unscaledDeltaTime));
        const float fov = 46f;
        cam.fieldOfView = fov;
        float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), wide = (Frogs.All.Count - 1) * 0.5f * 3.1f + 3.6f;
        float shown = ScreenLayout.IsPortrait ? 0.62f : 0.70f; // (the scores sit along the bottom)
        float d = Mathf.Max(seen / (2f * tan * shown), wide / (tan * ScreenLayout.Aspect));
        float low = Biome.WaterLevel - (1f - shown) * d * tan * 1.35f;
        cam.transform.position = new Vector3(0f, Mathf.Max(low + d * tan, Biome.WaterLevel + 0.8f), Row - d);
        cam.transform.rotation = Quaternion.identity;
        if (FollowCamera.Instance != null) FollowCamera.Instance.ShowSky(true);
        return true;
    }
}
