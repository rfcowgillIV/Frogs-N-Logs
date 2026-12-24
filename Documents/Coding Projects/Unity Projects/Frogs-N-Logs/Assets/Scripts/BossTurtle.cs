using System.Collections.Generic;
using UnityEngine;

// BossTurtle (added Dec 2026): the end of Chapter 2. Home at last! The pond is quiet at sunrise,
// and there's a big mossy island in the middle that wasn't there before...
//
// It's a snapping turtle. It lunges at the frog (a red ring shows where), and nothing you have
// can hurt it - but it will bite anything. Stand by a floating log, hop out of the ring, and it
// gets a mouthful of wood instead. Three logs, and it has had quite enough.
//
// (If you'd rather just keep dodging, it gives up after a couple of minutes.)
public class BossTurtle : World
{
    public static BossTurtle Current { get { return Active as BossTurtle; } }
    public const int LogsNeeded = 3;
    public const float LongEnough = 130f;

    protected override Vector2 Size { get { return new Vector2(24f, 20f); } }
    protected override Vector3 StartSpot { get { return new Vector3(0f, 0f, -16.5f); } }
    protected override bool EagleHunts { get { return false; } }
    public override float WaterRise { get { return 0.10f; } }

    private static float Shore(float x, float z)
    {
        float wob = (Mathf.PerlinNoise(x * 0.2f + 60f, z * 0.2f + 60f) - 0.5f) * 3f;
        return Mathf.Sqrt(x * x * 0.62f + z * z) + wob - 14.5f; // negative in the water
    }

    public override float Ground(float x, float z)
    {
        float s = Shore(x, z);
        return Mathf.Lerp(-0.30f, 0.22f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, 0.8f, s))) + 0.5f * Mathf.Clamp01((s - 4f) / 10f);
    }

    public override float Grass(float x, float z) { return Shore(x, z) > 0.6f ? 1f : 0f; }

    // ---- the turtle ----
    private enum Mood { Asleep, Waking, Hunting, Lunging, Chewing, Leaving }
    private Mood mood;
    private float since;
    private Transform turtle, rig, head, jaw, tail;
    private readonly Transform[] legs = new Transform[4];
    private Vector3 at, facing = Vector3.back;
    private float headOut, mouth, lungeTo, startedAt;
    private StrikeZone bite;
    private BossLog target, chewing;
    private readonly List<BossLog> logs = new List<BossLog>();
    private ParticleSystem stars;
    public int LogsEaten { get; private set; }
    public bool Awake_ { get { return mood != Mood.Asleep; } }
    public bool Leaving { get { return mood == Mood.Leaving; } }
    private const float Scale = 2.35f;

    public override string GoalText
    {
        get
        {
            switch (mood)
            {
                case Mood.Asleep: return "Have a rest on the island!";
                case Mood.Waking: return "That's no island...";
                case Mood.Leaving: return "You did it!";
                default: return "Make it bite the logs! " + LogsEaten + " / " + LogsNeeded;
            }
        }
    }

    protected override void Build()
    {
        startedAt = Time.time;
        var root = new GameObject("The Snapping Turtle");
        root.transform.SetParent(transform, false);
        turtle = root.transform;
        at = new Vector3(0f, 0f, 2f);
        GameObject m = StoryModel.Build("Turtle", turtle, 0.25f);
        if (m != null)
        {
            m.transform.localScale = Vector3.one * Scale;
            rig = m.transform.Find("Rig");
            head = rig.Find("Head"); jaw = rig.Find("Jaw"); tail = rig.Find("Tail");
            if (jaw != null && head != null) jaw.SetParent(head, true);
            for (int i = 0; i < 4; i++) legs[i] = rig.Find("Leg" + (i + 1));
        }
        else
        {
            GameObject ball = WorldBits.Ball(turtle, Vector3.zero, 6f, StoryModel.Inked(new Color(0.35f, 0.5f, 0.25f)));
            rig = ball.transform;
        }
        // You can sit on it, until it wakes.
        shell = root.AddComponent<Platform>();
        shell.Half = Vector2.one * 2.7f;
        shell.Top = 1.9f;
        Pose(0f);

        for (int i = 0; i < 6; i++) logs.Add(BossLog.Create(transform, i * 6.283f / 6f, i % 2 == 0 ? 9.2f : 11.6f));
        for (int i = 0; i < 34; i++)
        {
            float a = Range(0f, 6.283f), r = Range(4.8f, 14f), x = Mathf.Cos(a) * r * 1.25f, z = Mathf.Sin(a) * r;
            if (Shore(x, z) > -0.8f) continue;
            LilyPad.Create(new Vector3(x, Biome.WaterLevel + 0.02f, z), Range(0.7f, 1.15f), i % 4 == 0, transform);
        }
        string[] trees = { "CommonTree_1", "CommonTree_2", "Pine_1", "CommonTree_3", "Pine_2" };
        for (int i = 0; i < 60; i++)
        {
            float a = i * 6.283f / 60f;
            Plant(trees[i % trees.Length], Mathf.Clamp(Mathf.Cos(a) * 40f, -31f, 31f) + Range(-1f, 1f), Mathf.Clamp(Mathf.Sin(a) * 34f, -26f, 26f) + Range(-1f, 1f), Range(0.9f, 1.3f));
        }
        for (int i = 0; i < 40; i++)
        {
            float x = Range(-23f, 23f), z = Range(-19f, 19f);
            if (Shore(x, z) < 1f) continue;
            Plant(i % 3 == 0 ? "Bush_Common_Flowers" : i % 3 == 1 ? "Grass_Common_Tall" : "Mushroom_Common", x, z, Range(0.6f, 1f));
        }
        stars = WorldBits.Stream(turtle, "Dizzy stars", new Color(1f, 0.92f, 0.4f, 1f), 0f, 0.7f, 1.6f, 0.35f, 0.3f, 40f, 40);
        stars.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        Be(Mood.Asleep);
    }

    private Platform shell;

    private void Be(Mood next) { mood = next; since = Time.time; }

    // Put the turtle where it belongs, with this much of it out of the water (0 = just the shell).
    private void Pose(float up)
    {
        float y = Biome.WaterLevel - Mathf.Lerp(1.15f, 0.55f, up) * Scale * 0.42f + Mathf.Sin(Time.time * 1.1f) * 0.05f;
        turtle.position = new Vector3(at.x, y, at.z);
        turtle.rotation = Quaternion.LookRotation(facing);
        if (head != null)
        {
            // Tucked in, out, or stretched right out in a lunge.
            head.localPosition = new Vector3(0f, 0.42f + 0.10f * up, Mathf.LerpUnclamped(0.35f, 1.05f, headOut));
            head.localRotation = Quaternion.Euler(-10f * mouth + (mood == Mood.Chewing ? Mathf.Sin(Time.time * 16f) * 6f : 0f), mood == Mood.Chewing ? Mathf.Sin(Time.time * 7f) * 12f : 0f, 0f);
            head.gameObject.SetActive(headOut > 0.05f);
            if (jaw != null) jaw.localRotation = Quaternion.Euler(42f * mouth, 0f, 0f);
        }
        float paddle = Time.time * 3.2f;
        for (int i = 0; i < 4; i++)
        {
            if (legs[i] == null) continue;
            legs[i].gameObject.SetActive(up > 0.1f);
            float side = i % 2 == 0 ? 1f : -1f;
            legs[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(paddle + i * 1.6f) * 24f * side, Mathf.Sin(paddle + i * 1.6f + 1f) * 10f);
        }
        if (tail != null) { tail.gameObject.SetActive(up > 0.1f); tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(paddle * 0.7f) * 16f, 0f); }
    }

    protected override Vector3 OpenPush(Vector3 p)
    {
        bool wet = Storybook.HeightAt(p.x, p.z) < Biome.WaterLevel - 0.10f;
        SpeedFactor = wet && !Biome.OnLilyPad ? 0.80f : 1f;
        return Vector3.zero;
    }

    protected override void Tick(float dt)
    {
        foreach (BossLog l in logs) l.Drift(dt);
        float t = Time.time - since;
        if (mood != Mood.Lunging) prey = Frogs.Quarry(prey, at);
        Vector3 to = Flat(prey.Position - at);
        switch (mood)
        {
            case Mood.Asleep:
                headOut = 0f; mouth = 0f;
                Pose(0f);
                if (Time.time > nextSnore) { nextSnore = Time.time + 4.6f; AudioDirector.Play("Snore", 0.7f); } // (odd, for an island)
                if (t > 14f || to.magnitude < 3.4f && t > 1.2f) Wake();
                break;
            case Mood.Waking:
                headOut = Mathf.SmoothStep(0f, 1f, (t - 1f) / 0.8f);
                mouth = t > 1.9f && t < 2.8f ? Mathf.Sin((t - 1.9f) / 0.9f * Mathf.PI) : 0f;
                facing = Vector3.Slerp(facing, to.normalized, 2.5f * dt);
                Pose(Mathf.SmoothStep(0f, 1f, t / 1.4f));
                if (t > 3.1f) { shell.Solid = false; Be(Mood.Hunting); }
                break;
            case Mood.Hunting:
                headOut = Mathf.Lerp(headOut, 1f, 5f * dt);
                mouth = Mathf.Lerp(mouth, 0.08f, 6f * dt);
                facing = Vector3.Slerp(facing, to.normalized, 2.6f * dt).normalized;
                // Paddles after the frog, but keeps to the deep part.
                if (to.magnitude > 5.2f) at = InWater(at + facing * WorldBits.Hard(1.7f, 2.3f, 3f) * dt);
                Pose(1f);
                if (t > WorldBits.Hard(2.4f, 1.8f, 1.2f) && Vector3.Angle(facing, to) < 30f) Lunge();
                if (Time.time - startedAt > LongEnough) GiveUp("The turtle's had enough of chasing!");
                break;
            case Mood.Lunging:
                Vector3 aim = Flat(bite.transform.position - at);
                facing = Vector3.Slerp(facing, aim.normalized, 8f * dt).normalized;
                if (!bite.Struck)
                {
                    // Draws back, mouth open...
                    headOut = Mathf.Lerp(headOut, 0.55f, 6f * dt);
                    mouth = Mathf.Lerp(mouth, 1f, 5f * dt);
                    if (aim.magnitude > 6f) at = InWater(at + facing * 4.5f * dt);
                }
                else
                {
                    // ...and snap!
                    float reach = Mathf.Clamp((aim.magnitude / Scale - 0.35f) / 0.7f, 1f, 3.4f);
                    headOut = Mathf.Lerp(headOut, reach, 26f * dt);
                    mouth = Mathf.Lerp(mouth, target != null ? 0.45f : 0f, 24f * dt);
                    if (struckAt < 0f) Bitten();
                    if (Time.time - struckAt > 0.35f) { if (target != null) Chew(); else Be(Mood.Hunting); }
                }
                Pose(1f);
                break;
            case Mood.Chewing:
                headOut = Mathf.Lerp(headOut, 1.1f, 6f * dt);
                mouth = 0.45f;
                Pose(1f);
                if (chewing != null && head != null)
                {
                    chewing.transform.position = head.position + turtle.forward * 1.15f * Scale * 0.5f + Vector3.down * 0.12f;
                    chewing.transform.rotation = turtle.rotation * Quaternion.Euler(Mathf.Sin(Time.time * 16f) * 6f, 0f, 0f);
                }
                var spin = stars.emission;
                spin.rateOverTime = 22f;
                if (head != null) stars.transform.position = head.position + Vector3.up * 1.2f;
                if (t > 3.4f)
                {
                    spin.rateOverTime = 0f;
                    if (chewing != null) chewing.Spit();
                    chewing = null;
                    if (LogsEaten >= LogsNeeded) GiveUp("Ptooey! The turtle gives up!");
                    else { FrogEffects.Say(LogsEaten == 1 ? "It's working! Do that again" : "One more log!"); Be(Mood.Hunting); }
                }
                break;
            case Mood.Leaving:
                headOut = Mathf.Lerp(headOut, 0.9f, 3f * dt);
                mouth = 0f;
                facing = Vector3.Slerp(facing, Vector3.forward, 1.5f * dt).normalized;
                at += facing * 3.2f * dt;
                Pose(Mathf.Lerp(1f, -0.6f, (t - 1f) / 2.5f));
                if (t > 4.2f && LevelManager.Instance != null) { since = Time.time + 999f; LevelManager.Instance.TurtleBeaten(); }
                break;
        }
    }

    private FrogState prey;

    protected override void TickFrog(float dt) { if (Standing != null) SpeedFactor = 1f; }

    private static Vector3 InWater(Vector3 p)
    {
        for (int i = 0; i < 12 && Shore(p.x, p.z) > -3.4f; i++) p *= 0.97f;
        return p;
    }

    public void Wake()
    {
        if (mood != Mood.Asleep) return;
        Be(Mood.Waking);
        startedAt = Time.time;
        FrogEffects.Say("That's no island...");
        AudioDirector.Play("Growl", 1f);
        if (GameDirector.Instance != null) GameDirector.Instance.Shake(1.2f);
        Controllers.Rumble(0.8f, 0.4f, 0.8f);
        foreach (FrogState f in Frogs.All)
            using (Frogs.TurnOf(f))
            {
                FrogEffects.InvulnerableUntil = Mathf.Max(FrogEffects.InvulnerableUntil, Time.time + 3f);
                // Tips you off its back.
                if (Standing == shell) Shove((Flat(Frog.position - at).normalized + Vector3.back * 0.5f).normalized * 7f, 0.6f);
            }
        if (AudioDirector.Instance != null) AudioDirector.Instance.PlayMusic(AudioDirector.BossTrack);
        Online.Music(AudioDirector.BossTrack);
    }

    private float struckAt = -1f, nextSnore;

    public void Lunge()
    {
        prey = Frogs.Quarry(prey, at);
        Vector3 lead = prey.Position;
        if (prey.Body != null) lead += prey.Body.transform.forward * prey.Body.CurrentSpeed * 0.3f;
        lead.y = Mathf.Max(PowerUpSpawner.GroundHeight(lead), Biome.WaterLevel);
        bite = StrikeZone.Create(lead, 2.5f, WorldBits.Hard(1.7f, 1.35f, 1.05f), StrikeZone.Kind.Turtle);
        struckAt = -1f;
        target = null;
        Be(Mood.Lunging);
    }

    // The jaws have closed: on a log?
    private void Bitten()
    {
        struckAt = Time.time;
        StoryPuffs.Land(bite.transform.position, 1.4f, 1.2f);
        float best = 3.6f;
        foreach (BossLog l in logs)
        {
            if (!l.Floating) continue;
            float d = l.DistanceTo(bite.transform.position);
            if (d < best) { best = d; target = l; }
        }
    }

    private void Chew()
    {
        chewing = target;
        target = null;
        chewing.Bitten();
        LogsEaten++;
        AudioDirector.Play("Crunch", 1f);
        FrogEffects.Say("CRUNCH! It got a log!");
        if (GameDirector.Instance != null) GameDirector.Instance.Shake(0.4f);
        Be(Mood.Chewing);
    }

    private void GiveUp(string why)
    {
        FrogEffects.Say(why);
        AudioDirector.Play("Win", 0.9f);
        foreach (FrogState f in Frogs.All) f.InvulnerableUntil = Time.time + 8f;
        Be(Mood.Leaving);
    }

    // For the play tests: it gets this log.
    public void EatNow()
    {
        bite = null;
        target = logs.Find(l => l.Floating);
        Chew();
    }

    public override int Flies(int usual) { return Mathf.RoundToInt(usual * 0.5f); }

    public override Vector3 FlySpot()
    {
        float a = Random.Range(0f, 6.283f), r = Random.Range(7f, 16f);
        return new Vector3(Mathf.Cos(a) * r * 1.2f, 0f, Mathf.Sin(a) * r);
    }

    // On a friend's screen: is it awake? (It makes ripples.)
    public override void Describe(Wire w) { w.U8((int)mood); }
    public override void Follow(Wire w) { mood = (Mood)Mathf.Min(w.U8(), (int)Mood.Leaving); }

    public override void Ripple(Storybook book)
    {
        if (mood != Mood.Asleep) book.Press(turtle.position, 4.2f);
    }

    // ------------------------------------------------------------ the logs

    public class BossLog : Platform
    {
        private float angle, reach, gone = -20f;
        private bool held;
        private Transform model;
        public bool Floating { get { return !held && Time.time - gone > 5f; } }

        public static BossLog Create(Transform parent, float angle, float reach)
        {
            var go = new GameObject("Floating log");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<BossLog>();
            l.angle = angle;
            l.reach = reach;
            l.Round = false;
            l.Half = new Vector2(2.4f, 0.62f);
            l.Top = 0.42f;
            GameObject m = StoryModel.Build("RiverLog", go.transform, 0.05f);
            if (m == null)
            {
                m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(go.transform, false);
                m.transform.localScale = new Vector3(4.6f, 0.8f, 0.9f);
            }
            l.model = m.transform;
            l.Drift(0f);
            return l;
        }

        public void Drift(float dt)
        {
            if (held) return;
            angle += dt * 0.085f * (11f / reach);
            var p = new Vector3(Mathf.Cos(angle) * reach * 1.22f, 0f, Mathf.Sin(angle) * reach);
            var ahead = new Vector3(Mathf.Cos(angle + 0.02f) * reach * 1.22f, 0f, Mathf.Sin(angle + 0.02f) * reach);
            Vector3 way = (ahead - p).normalized;
            float back = Mathf.Clamp01((Time.time - gone - 3f) / 2f); // floats up again
            Solid = back >= 1f;
            p.y = Biome.WaterLevel + Mathf.Sin(Time.time * 1.4f + angle) * 0.04f - (1f - back) * 1.4f;
            Velocity = dt > 0f ? (p - transform.position) / dt : Vector3.zero;
            Velocity.y = 0f;
            if (Velocity.magnitude > 3f) Velocity = Vector3.zero;
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up);
        }

        public float DistanceTo(Vector3 p)
        {
            Vector3 d = Flat(p - transform.position);
            float along = Mathf.Clamp(Vector3.Dot(d, transform.right), -Half.x, Half.x);
            return Flat(d - Flat(transform.right) * along).magnitude;
        }

        public void Bitten() { held = true; Solid = false; Velocity = Vector3.zero; }

        public void Spit()
        {
            held = false;
            gone = Time.time;
            StoryPuffs.Land(transform.position, 1.4f, 1f);
        }
    }
}
