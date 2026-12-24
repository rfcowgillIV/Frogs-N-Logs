using System.Collections.Generic;
using UnityEngine;

// WorldUnderPond (added Dec 2026): Level 13, Under the Pond. Nearly home: right underneath it.
//
//   Swimming   jump to kick upwards, and drift slowly down. High up, you pass over the pike
//   Air        runs out. Bubbles fill you up again: the big streams, or single ones drifting by
//   The pike   patrols. When it sees you it lines up (a red stripe), then shoots forward
//   Clams      open and shut. Hop on one while it's open for a pearl, worth three flies
public class WorldUnderPond : World
{
    protected override Vector2 Size { get { return new Vector2(36f, 29f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-24f, 0f, -17f); } }
    protected override bool EagleHunts { get { return false; } }
    protected override bool ShowsWater { get { return false; } }
    protected override bool BuddyComes { get { return false; } } // Biscuit waits on the bank
    public override bool GrassUnderwater { get { return true; } }
    public override bool Swims { get { return true; } }

    public override float Ground(float x, float z)
    {
        return 0.05f + 0.75f * Mathf.PerlinNoise(x * 0.06f + 2f, z * 0.07f + 5f) + 0.05f * Mathf.Sin(x * 1.1f + 2f * Mathf.PerlinNoise(x * 0.1f, z * 0.1f));
    }

    // Forests of waterweed, and open sand between them.
    public override float Grass(float x, float z)
    {
        float n = Mathf.PerlinNoise(x * 0.085f + 41f, z * 0.085f + 17f);
        return n > 0.56f ? 2.7f : n > 0.48f ? 0.5f : 0f;
    }

    private readonly float[] airs = { 1f, 1f, 1f, 1f }, rises = new float[FrogState.Most], kicks = new float[FrogState.Most], gasps = new float[FrogState.Most];
    private float air { get { return airs[Frogs.Now.Index]; } set { airs[Frogs.Now.Index] = value; } }
    private float rise { get { return rises[Frogs.Now.Index]; } set { rises[Frogs.Now.Index] = value; } }
    private float kick { get { return kicks[Frogs.Now.Index]; } set { kicks[Frogs.Now.Index] = value; } }
    private float gasped { get { return gasps[Frogs.Now.Index]; } set { gasps[Frogs.Now.Index] = value; } }
    public float Air { get { return air; } set { air = value; } }
    public float Depth { get { return rise; } }
    private readonly List<Transform> vents = new List<Transform>();
    private class Bubble { public Transform at; public float speed; }
    private readonly List<Bubble> bubbles = new List<Bubble>();
    private class Clam { public Transform root, lid; public float phase, emptyUntil; public GameObject pearl; }
    private readonly List<Clam> clams = new List<Clam>();
    private readonly List<Pike> pikes = new List<Pike>();
    private class School { public readonly List<Transform> fish = new List<Transform>(); public Vector3 at, way; public float turnAt; }
    private readonly List<School> schools = new List<School>();
    private ParticleSystem trail;

    protected override void Build()
    {
        MeterName = "Air";
        MeterColor = new Color(0.62f, 0.93f, 1f);
        foreach (FrogState f in Frogs.All)
        {
            f.Meter = 1f;
            f.Grip = 0.24f; // everything's slow and floaty
        }
        string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
        for (int i = 0; i < 26; i++) Plant(rocks[i % 3], Range(-35f, 35f), Range(-28f, 28f), Range(0.7f, 1.5f), i % 2 == 0);
        for (int i = 0; i < 54; i++)
        {
            float a = i * 6.283f / 54f;
            Plant(rocks[i % 3], Mathf.Clamp(Mathf.Cos(a) * 50f, -40f, 40f), Mathf.Clamp(Mathf.Sin(a) * 42f, -33f, 33f), Range(2f, 3.4f));
        }
        foreach (Material m in SceneDressing.Mosses) if (m.HasProperty("_Recolor")) m.SetColor("_Recolor", new Color(0.25f, 0.62f, 0.52f, 0.8f));
        // Things people have dropped in, over the years.
        Prop("Boot", 9f, 5f, 40f, 2.6f, 1.0f, 0.3f, 0.1f);
        Prop("Bottle", -9f, 12f, 120f, 1.5f, 0.6f, 0.9f, 0.05f);
        Prop("Bottle", 24f, -16f, 20f, 1.3f, 0.6f, 0.9f, 0.05f);
        Prop("Chest", 20f, 13f, 200f, 1.5f, 1.2f, 0.4f, 0.1f);
        Prop("RiverLog", -15f, -4f, 25f, 1.2f, 0f, 0.05f, -0.2f);
        Prop("RiverLog", 13f, -10f, 140f, 1.1f, 0f, 0.05f, -0.2f);
        for (int i = 0; i < 24; i++) Prop("PondPlant", Range(-34f, 34f), Range(-27f, 27f), Range(0f, 360f), Range(0.8f, 1.6f));

        foreach (Vector2 v in new[] { new Vector2(-19f, -11f), new Vector2(-4f, 3f), new Vector2(12f, 17f), new Vector2(18f, -4f), new Vector2(-23f, 16f), new Vector2(3f, -21f), new Vector2(30f, 9f) })
        {
            var at = new GameObject("Bubble stream").transform;
            at.SetParent(transform, false);
            at.position = new Vector3(v.x, Storybook.HeightAt(v.x, v.y) + 0.1f, v.y);
            ParticleSystem ps = WorldBits.Stream(at, "Bubbles", new Color(0.86f, 0.98f, 1f, 0.75f), 16f, 2.6f, 2.0f, 0.36f, -0.05f, 9f, 70);
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            GameObject ring = Prop("CaveRock", v.x, v.y, Range(0f, 360f), 0.6f);
            if (ring != null) ring.transform.position += Vector3.down * 0.25f;
            vents.Add(at);
        }
        Material film = PowerUpSpawner.Glow(new Color(0.75f, 0.95f, 1f, 0.35f), 2.2f);
        for (int i = 0; i < 9; i++)
        {
            GameObject b = WorldBits.Ball(transform, Vector3.zero, Range(0.6f, 0.85f), film);
            b.name = "Air bubble";
            var bubble = new Bubble { at = b.transform, speed = Range(0.35f, 0.65f) };
            bubbles.Add(bubble);
            Send(bubble);
            bubble.at.position += Vector3.up * Range(0f, 3f);
        }
        Material pearlGlow = PowerUpSpawner.Glow(new Color(1f, 0.96f, 0.98f, 1f), 1.8f);
        foreach (Vector2 c in new[] { new Vector2(-11f, -16f), new Vector2(5f, 11f), new Vector2(26f, 2f), new Vector2(-28f, 4f), new Vector2(15f, -22f) })
        {
            GameObject g = Prop("Clam", c.x, c.y, Range(120f, 240f), 1.35f, 0f, 0.4f);
            if (g == null) break;
            clams.Add(new Clam { root = g.transform, lid = g.transform.Find("Rig/Lid"), phase = Range(0f, 6f), pearl = WorldBits.Ball(g.transform, new Vector3(0f, 0.20f, 0.12f), 0.30f, pearlGlow) });
        }
        for (int i = 0; i < 4; i++)
        {
            var s = new School { at = new Vector3(Range(-25f, 25f), 0f, Range(-20f, 20f)), way = Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward };
            Color hue = i % 2 == 0 ? new Color(1f, 0.66f, 0.22f) : new Color(0.55f, 0.85f, 1f);
            for (int k = 0; k < 7; k++)
            {
                GameObject f = StoryModel.Build("MiniFish", transform, 0.5f);
                if (f == null) break;
                WorldBits.Paint(f, hue);
                f.transform.localScale = Vector3.one * Range(0.7f, 1.05f);
                foreach (Renderer r in f.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s.fish.Add(f.transform);
            }
            schools.Add(s);
        }
        int hunters = GameSettings.Difficulty == Difficulty.Easy ? 1 : 2;
        for (int i = 0; i < hunters; i++) pikes.Add(Pike.Create(transform, new Vector3(20f - i * 34f, 0f, 14f)));
        trail = WorldBits.Stream(transform, "Frog bubbles", new Color(0.9f, 1f, 1f, 0.7f), 4f, 1.3f, 0.7f, 0.16f, -0.06f, 25f, 40);
        trail.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
    }

    protected override void OnDestroy()
    {
        bool mine = Active == this;
        base.OnDestroy();
        if (mine) foreach (FrogState f in Frogs.All) f.Afloat = false;
    }

    // Jump is a kick towards the surface.
    public override bool TakesJump()
    {
        if (PlayerMovement.Stuck) return true;
        kick = Mathf.Min(kick + 3.4f, 4.6f);
        PlayerMovement.JumpReadyAt = Time.time + 0.18f;
        AudioDirector.Play("Bubbles", 0.5f);
        trail.transform.position = Frog.position + Vector3.up * (0.7f + rise);
        for (int i = 0; i < 6; i++) trail.Emit(1);
        return true;
    }

    protected override void Tick(float dt)
    {
        foreach (Bubble b in bubbles) Float(b, dt);
        foreach (Clam c in clams) Mind(c);
        foreach (School s in schools) Swim(s, dt);
        foreach (Pike p in pikes)
        {
            FrogState f = Frogs.Nearest(p.transform.position) ?? Frogs.One;
            using (Frogs.TurnOf(f)) p.Hunt(Frog, rise, dt);
        }
    }

    protected override void TickFrog(float dt)
    {
        PlayerMovement.Grip = 0.24f;
        SpeedFactor = 1.05f;
        // Up with every kick, then slowly down again.
        rise += (kick - 0.75f) * dt;
        kick = Mathf.MoveTowards(kick, 0f, dt * 6.5f);
        if (rise <= 0f) rise = 0f;
        if (rise > 3.4f) { rise = 3.4f; kick = Mathf.Min(kick, 0.5f); }
        Perch = rise + (rise > 0.05f ? Mathf.Sin(Time.time * 2.1f) * 0.05f : 0f);
        PlayerMovement.Afloat = rise > 0.85f;
        trail.transform.position = Frog.position + Vector3.up * (0.7f + rise);

        Breathe(dt);
        foreach (Bubble b in bubbles) Catch(b);
        foreach (Clam c in clams) Pearl(c);
    }

    public override Vector3? Refuge(Vector3 at)
    {
        Transform best = null;
        foreach (Transform v in vents) if (best == null || FlatDistance(v.position, at) < FlatDistance(best.position, at)) best = v;
        return best != null ? best.position : (Vector3?)null;
    }

    private void Breathe(float dt)
    {
        bool breathing = false;
        foreach (Transform v in vents) if (FlatDistance(v.position, Frog.position) < 1.7f) breathing = true;
        air += breathing ? dt / 1.1f : -dt / WorldBits.Hard(34f, 26f, 20f);
        air = Mathf.Clamp01(air);
        Meter = air;
        MeterName = breathing ? "Ahhh!" : air < 0.28f ? "Find bubbles!" : "Air";
        if (air > 0f || Time.time - gasped < 2f) return;
        gasped = Time.time;
        air = 0.55f;
        Lose(3, "Gasp! -3 flies");
        for (int i = 0; i < 20; i++) trail.Emit(1);
        AudioDirector.Play("Bubbles", 1f);
    }

    private void Send(Bubble b)
    {
        Vector2 o = Random.insideUnitCircle * 14f;
        Vector3 p = Frogs.Any().Position + new Vector3(o.x, 0f, o.y);
        p.x = Mathf.Clamp(p.x, -34f, 34f);
        p.z = Mathf.Clamp(p.z, -27f, 27f);
        p.y = Storybook.HeightAt(p.x, p.z) + 0.2f;
        b.at.position = p;
    }

    private void Float(Bubble b, float dt)
    {
        Vector3 p = b.at.position;
        p.y += b.speed * dt;
        p.x += Mathf.Sin(Time.time * 1.7f + b.speed * 40f) * 0.25f * dt;
        b.at.position = p;
        float ground = Storybook.HeightAt(p.x, p.z);
        if (p.y - ground > 4.6f) Send(b);
    }

    private void Catch(Bubble b)
    {
        Vector3 p = b.at.position;
        float ground = Storybook.HeightAt(p.x, p.z);
        // Close enough, and about the right height?
        if (FlatDistance(p, Frog.position) > 1.0f || Mathf.Abs(p.y - ground - rise - 0.5f) > 1.15f) return;
        air = Mathf.Clamp01(air + 0.30f);
        AudioDirector.Play("ShieldPop", 0.5f);
        Send(b);
    }

    private void Mind(Clam c)
    {
        float open = Open(c);
        if (c.lid != null) c.lid.localRotation = Quaternion.Euler(-58f * open, 0f, 0f);
        bool has = Time.time > c.emptyUntil;
        if (c.pearl.activeSelf != has) c.pearl.SetActive(has);
    }

    private static float Open(Clam c) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.5f, Mathf.Sin(Time.time * 0.8f + c.phase))); }

    private void Pearl(Clam c)
    {
        if (Time.time <= c.emptyUntil || Open(c) < 0.55f || rise > 1.2f || FlatDistance(c.root.position, Frog.position) > 1.15f) return;
        c.emptyUntil = Time.time + 20f;
        Frogs.Eat(3 * Shop.PointsMultiplier);
        AudioDirector.Play("Pearl", 0.8f);
        FrogEffects.Say("A pearl! +" + 3 * Shop.PointsMultiplier);
    }

    private void Swim(School s, float dt)
    {
        if (Time.time > s.turnAt) { s.turnAt = Time.time + Random.Range(2f, 5f); s.way = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * s.way; }
        Vector3 away = Flat(s.at - Near(s.at).position);
        if (away.magnitude < 4f) s.way = Vector3.Lerp(s.way, away.normalized, 4f * dt).normalized; // scatter from the frog
        s.at += s.way * (away.magnitude < 5f ? 5f : 1.8f) * dt;
        if (Mathf.Abs(s.at.x) > 31f || Mathf.Abs(s.at.z) > 24f) { s.way = Flat(-s.at).normalized; s.at = new Vector3(Mathf.Clamp(s.at.x, -31f, 31f), 0f, Mathf.Clamp(s.at.z, -24f, 24f)); }
        Quaternion face = Quaternion.LookRotation(s.way);
        for (int i = 0; i < s.fish.Count; i++)
        {
            Vector3 o = face * new Vector3((i % 3 - 1) * 0.75f, 0f, -(i / 3) * 0.95f) + new Vector3(Mathf.Sin(Time.time * 1.6f + i) * 0.25f, 0f, Mathf.Cos(Time.time * 1.3f + i * 2f) * 0.25f);
            Vector3 p = s.at + o;
            p.y = Storybook.HeightAt(p.x, p.z) + 1.5f + 0.3f * Mathf.Sin(Time.time + i * 1.7f);
            s.fish[i].position = Vector3.Lerp(s.fish[i].position, p, 5f * dt);
            s.fish[i].rotation = Quaternion.Slerp(s.fish[i].rotation, face * Quaternion.Euler(0f, Mathf.Sin(Time.time * 11f + i * 2f) * 11f, 0f), 6f * dt);
        }
    }

    public override FlyKind.Type FlyRoll(float roll) { return roll < 0.22f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }
    public override Vector3 FlySpot() { return new Vector3(Random.Range(-33f, 33f), 0f, Random.Range(-26f, 26f)); }

    // ------------------------------------------------------------ the pike

    public class Pike : MonoBehaviour
    {
        private enum Mood { Cruise, Aim, Dash, Rest }
        private Mood mood;
        private float until, wag;
        private Vector3 goal, way = Vector3.forward;
        private LineRenderer line;
        private Transform tail, body;
        private Collider teeth;
        public bool Dashing { get { return mood == Mood.Dash; } }

        public static Pike Create(Transform parent, Vector3 at)
        {
            var go = new GameObject("Pike");
            go.transform.SetParent(parent, false);
            at.y = Storybook.HeightAt(at.x, at.z) + 0.7f;
            go.transform.position = at;
            var p = go.AddComponent<Pike>();
            GameObject m = StoryModel.Build("Pike", go.transform, 0.5f);
            if (m != null)
            {
                m.transform.localScale = Vector3.one * 1.55f;
                p.body = m.transform;
                p.tail = m.transform.Find("Rig/Tail");
            }
            Bites(go, 0.75f, new Vector3(0f, 0f, 1.0f));
            p.teeth = go.GetComponent<SphereCollider>();
            p.goal = at;
            return p;
        }

        public void Hunt(Transform frog, float frogHeight, float dt)
        {
            Vector3 at = transform.position, to = Flat(frog.position - at);
            float speed = 2.4f;
            switch (mood)
            {
                case Mood.Cruise:
                    if (FlatDistance(at, goal) < 1.5f || Time.time > until)
                    {
                        // Wander, but never too far from the frog.
                        Vector2 o = Random.insideUnitCircle * 13f;
                        goal = new Vector3(Mathf.Clamp(frog.position.x + o.x, -34f, 34f), 0f, Mathf.Clamp(frog.position.z + o.y, -27f, 27f));
                        until = Time.time + 7f;
                    }
                    way = Vector3.Slerp(way, Flat(goal - at).normalized, 2f * dt);
                    if (to.magnitude < 9.5f && Time.time > restUntil && Time.time > FrogEffects.InvulnerableUntil)
                    {
                        mood = Mood.Aim;
                        until = Time.time + WorldBits.Hard(1.25f, 1.0f, 0.75f);
                        line = WorldBits.Stripe(transform.parent, at, at, 1.3f, new Color(1f, 0.25f, 0.2f, 0.28f));
                    }
                    break;
                case Mood.Aim:
                    speed = 0f;
                    if (until - Time.time > 0.3f) way = Vector3.Slerp(way, to.normalized, 8f * dt); // locks on at the end
                    if (line != null)
                    {
                        Vector3 a = at, b = at + way * 13f;
                        a.y = b.y = Storybook.HeightAt(at.x, at.z) + 0.5f;
                        line.SetPosition(0, a);
                        line.SetPosition(1, b);
                    }
                    if (Time.time > until) { mood = Mood.Dash; until = Time.time + 0.85f; AudioDirector.Play("Bubbles", 0.8f); }
                    break;
                case Mood.Dash:
                    speed = 15f;
                    if (Time.time > until) { mood = Mood.Rest; until = Time.time + 1.6f; if (line != null) Destroy(line.gameObject); line = null; }
                    break;
                default:
                    speed = 1f;
                    if (Time.time > until) { mood = Mood.Cruise; restUntil = Time.time + WorldBits.Hard(4f, 2.5f, 1.2f); until = 0f; }
                    break;
            }
            if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
            at += way * speed * dt;
            at.x = Mathf.Clamp(at.x, -36f, 36f);
            at.z = Mathf.Clamp(at.z, -29f, 29f);
            at.y = Mathf.Lerp(at.y, Storybook.HeightAt(at.x, at.z) + 0.75f, 6f * dt);
            transform.position = at;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 10f * dt);
            wag += dt * (mood == Mood.Dash ? 26f : mood == Mood.Aim ? 14f : 6f);
            if (tail != null) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(wag) * (mood == Mood.Dash ? 30f : 18f), 0f);
            if (body != null) body.localRotation = Quaternion.Euler(0f, Mathf.Sin(wag - 0.8f) * 4f, 0f);
            // It only bites when it's really coming for you.
            if (teeth != null) teeth.enabled = mood == Mood.Dash || mood == Mood.Cruise;
        }

        private float restUntil;
        void OnDestroy() { if (line != null) Destroy(line.gameObject); }
    }
}
