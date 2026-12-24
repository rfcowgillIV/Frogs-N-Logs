using System.Collections.Generic;
using UnityEngine;

// WorldStreet (added Dec 2026): Level 9, Rainy Street. Out of the garden gate and into the rain.
//
//   Puddles     frogs love them: you hop a quarter faster while your feet are wet
//   Umbrellas   people hurry along the pavement; underneath, the eagle can't see you
//   Bicycles    ring their bell, then shoot past. They splash you, and worse if you're in the lane
//   Drains      sit on one for a moment and whoosh: out of another one, somewhere else
public class WorldStreet : World
{
    public override string HidingIn { get { return "Under an umbrella"; } }
    protected override Vector2 Size { get { return new Vector2(42f, 17f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-30f, 0f, -11f); } }

    private const float Kerb = 8.2f, BikeLane = 5.4f;

    // x, z, radius (Paint_Street has the road, the pavement and the crossings).
    private static readonly Vector3[] Puddles =
    {
        new Vector3(-24f, 2f, 2.6f), new Vector3(-13f, -3.5f, 2.1f), new Vector3(-3f, 1.5f, 3f), new Vector3(8f, -2f, 2.3f), new Vector3(17f, 3f, 2.7f),
        new Vector3(27f, -1.5f, 2.4f), new Vector3(36f, 2.5f, 2.2f), new Vector3(-35f, -2.5f, 2.2f), new Vector3(3f, 6.4f, 1.7f), new Vector3(-18f, 6.2f, 1.5f), new Vector3(22f, -6.3f, 1.6f),
        new Vector3(-8f, -10.6f, 1.6f), new Vector3(13f, 10.4f, 1.7f), new Vector3(30f, 11f, 1.4f),
    };

    public override float Ground(float x, float z)
    {
        float h = Mathf.Lerp(0.09f, 0.22f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Kerb - 0.25f, Kerb + 0.25f, Mathf.Abs(z))));
        float wob = (Mathf.PerlinNoise(x * 0.55f + 11f, z * 0.55f + 4f) - 0.5f) * 1.3f;
        foreach (Vector3 p in Puddles)
        {
            float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y)) + wob;
            h = Mathf.Lerp(-0.13f, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.z - 1.1f, p.z + 0.2f, d)));
        }
        return h;
    }

    public override float Grass(float x, float z) { return Mathf.Abs(z) > 13.4f ? 0.9f : 0f; } // front gardens
    public override int Flies(int usual) { return Mathf.RoundToInt(usual * 0.9f); }

    private class Walker { public Transform root, canopy, bootL, bootR; public Renderer[] cloth; public Material[] normal; public Vector3 way; public float speed, step; public bool seeThrough; }
    private readonly List<Walker> walkers = new List<Walker>();
    private Material ghost;
    private readonly List<Transform> drains = new List<Transform>();
    private readonly float[] onDrain = new float[FrogState.Most], drainRest = new float[FrogState.Most];
    public static int Whooshes { get; private set; }

    private class Bike { public Transform root, front, back; public float at, dir, z; public bool riding; public LineRenderer lane; public float wait; public float splashAt; }
    private readonly List<Bike> bikes = new List<Bike>();
    private ParticleSystem rain;

    protected override void Build()
    {
        Whooshes = 0;
        WorldBits.GroundPicture("Paint_Street");
        rain = Weather.MakeFalling("Street rain", new Color(0.80f, 0.90f, 1f, 0.5f), 0.05f, 14f, 340f, true);

        // Houses either side, in cheerful colours.
        Color[] paint = { new Color(0.95f, 0.62f, 0.52f), new Color(0.98f, 0.86f, 0.56f), new Color(0.58f, 0.80f, 0.86f), new Color(0.74f, 0.86f, 0.62f), new Color(0.86f, 0.72f, 0.90f) };
        for (int i = 0; i < 8; i++)
        {
            float x = -42f + i * 12f;
            GameObject a = Prop("House", x, 23.5f, 180f, 1.55f);
            GameObject b = Prop("House", x + 5f, -24f, 0f, 1.55f);
            WorldBits.Paint(a, paint[i % paint.Length]);
            WorldBits.Paint(b, paint[(i + 2) % paint.Length]);
        }
        for (int i = 0; i < 14; i++) Plant(i % 3 == 0 ? "CommonTree_2" : "Bush_Common_Flowers", -42f + i * 6.4f, (i % 2 == 0 ? 1f : -1f) * Range(15f, 16.4f), Range(0.7f, 0.95f));
        // Street furniture.
        for (int i = 0; i < 6; i++)
        {
            float x = -35f + i * 14f, z = i % 2 == 0 ? 9.4f : -9.4f;
            GameObject post = Prop("StreetLamp", x, z, z > 0f ? 180f : 0f, 1.5f, 0.35f);
            var light = new GameObject("Lamp light").transform;
            light.SetParent(transform, false);
            light.position = new Vector3(x, Storybook.HeightAt(x, z) + (post != null ? 3.6f : 3f), z - Mathf.Sign(z) * 1.0f);
            WorldBits.Ball(light, Vector3.zero, 0.42f, PowerUpSpawner.Glow(new Color(1f, 0.92f, 0.66f, 1f), 1.3f));
            AddLamp(light, Vector3.down * 2f, 8.5f, new Color(0.75f, 0.62f, 0.38f));
        }
        Prop("Hydrant", -21f, 9.2f, 180f, 1.15f, 0.45f, 0.5f);
        Prop("Hydrant", 25f, -9.2f, 0f, 1.15f, 0.45f, 0.5f);
        Prop("Mailbox", 6f, 12.4f, 180f, 1.2f, 0.45f, 0.4f);
        Prop("Mailbox", -14f, -12.4f, 0f, 1.2f, 0.45f, 0.4f);
        foreach (Vector2 c in new[] { new Vector2(31f, -6.6f), new Vector2(33f, -6.2f), new Vector2(35f, -6.7f), new Vector2(-29f, 6.7f) }) Prop("Cone", c.x, c.y, Range(0f, 360f), 1f, 0.35f);

        foreach (Vector2 d in new[] { new Vector2(-27f, -7.2f), new Vector2(-6f, 7.2f), new Vector2(12f, -7.2f), new Vector2(30f, 7.2f) })
        {
            GameObject g = Prop("Drain", d.x, d.y, 0f, 1.25f, 0f, 0.4f, -0.005f);
            var at = g != null ? g.transform : new GameObject("Drain").transform;
            at.SetParent(transform, true);
            at.position = new Vector3(d.x, Storybook.HeightAt(d.x, d.y) + 0.01f, d.y);
            drains.Add(at);
        }

        ghost = PowerUpSpawner.Glow(new Color(0.9f, 0.95f, 1f, 0.22f), 0.8f);
        Color[] cloth = { new Color(0.92f, 0.26f, 0.24f), new Color(1f, 0.78f, 0.20f), new Color(0.24f, 0.52f, 0.88f), new Color(0.36f, 0.72f, 0.42f), new Color(0.90f, 0.46f, 0.68f), new Color(0.52f, 0.38f, 0.74f) };
        for (int i = 0; i < 9; i++)
        {
            bool crossing = i >= 7;
            var w = new Walker { root = new GameObject("Someone with an umbrella").transform, speed = Range(1.1f, 1.9f) };
            w.root.SetParent(transform, false);
            GameObject top = StoryModel.Build("Umbrella", w.root, 0.35f);
            if (top != null)
            {
                top.transform.localPosition = Vector3.up * 1.95f;
                top.transform.localScale = Vector3.one * 1.45f;
                WorldBits.Paint(top, cloth[i % cloth.Length]);
                w.canopy = top.transform;
                w.cloth = top.GetComponentsInChildren<Renderer>();
                w.normal = new Material[w.cloth.Length];
                for (int k = 0; k < w.cloth.Length; k++) w.normal[k] = w.cloth[k].sharedMaterial;
            }
            GameObject l = StoryModel.Build("Boot", w.root, 0.5f), r = StoryModel.Build("Boot", w.root, 0.5f);
            if (l != null && r != null)
            {
                WorldBits.Paint(l, cloth[(i + 2) % cloth.Length]);
                WorldBits.Paint(r, cloth[(i + 2) % cloth.Length]);
                l.transform.localScale = r.transform.localScale = Vector3.one * 1.1f;
                w.bootL = l.transform; w.bootR = r.transform;
            }
            float dir = i % 2 == 0 ? 1f : -1f;
            w.way = crossing ? new Vector3(0f, 0f, dir) : new Vector3(dir, 0f, 0f);
            w.root.position = crossing ? new Vector3(i == 7 ? -20f : 12f, 0f, Range(-12f, 12f)) : new Vector3(-40f + i * 12f, 0f, (i % 4 < 2 ? 1f : -1f) * 10.8f + Range(-0.5f, 0.5f));
            walkers.Add(w);
        }

        for (int i = 0; i < 2; i++)
        {
            var b = new Bike { root = new GameObject("Bicycle").transform, dir = i == 0 ? 1f : -1f, z = i == 0 ? -BikeLane : BikeLane, wait = 4f + i * 4f };
            b.root.SetParent(transform, false);
            b.root.position = new Vector3(-70f, 1f, b.z);
            GameObject m = StoryModel.Build("Bike", b.root, 0.4f);
            if (m != null)
            {
                m.transform.localScale = Vector3.one * 1.35f;
                WorldBits.Paint(m, i == 0 ? new Color(1f, 0.80f, 0.15f) : new Color(0.95f, 0.35f, 0.25f));
                b.front = m.transform.Find("Rig/WheelF");
                b.back = m.transform.Find("Rig/WheelB");
            }
            Bites(b.root.gameObject, 0.85f, new Vector3(0f, 0.7f, 0.1f));
            bikes.Add(b);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rain != null) Destroy(rain.gameObject);
    }

    protected override Vector3 OpenPush(Vector3 at)
    {
        SpeedFactor = Storybook.HeightAt(at.x, at.z) < Biome.WaterLevel - 0.03f ? 1.25f : 1f;
        return Vector3.zero;
    }

    protected override void Tick(float dt)
    {
        Walk(dt);
        foreach (Bike b in bikes) Ride(b, dt);
    }

    protected override void TickFrog(float dt)
    {
        foreach (Walker w in walkers)
            if (FlatDistance(w.root.position, Frog.position) < 1.55f && !FrogUp) HidingSpot.HideHere(); // keep up with it and stay hidden
        foreach (Bike b in bikes) Splash(b);
        MindTheDrains(dt);
    }

    // On a friend's screen: which umbrellas you can see through.
    public override void Describe(Wire w)
    {
        int bits = 0;
        for (int i = 0; i < walkers.Count && i < 16; i++) if (walkers[i].seeThrough) bits |= 1 << i;
        w.U16(bits);
    }
    public override void Follow(Wire w)
    {
        int bits = w.U16();
        for (int i = 0; i < walkers.Count && i < 16; i++)
        {
            bool under = (bits & 1 << i) != 0;
            if (under != walkers[i].seeThrough && walkers[i].cloth != null) SeeThrough(walkers[i], under);
        }
    }

    private void SeeThrough(Walker w, bool under)
    {
        w.seeThrough = under; // so you can see yourself
        for (int k = 0; k < w.cloth.Length; k++) w.cloth[k].sharedMaterial = under ? ghost : w.normal[k];
    }

    private void Walk(float dt)
    {
        foreach (Walker w in walkers)
        {
            Vector3 p = w.root.position + w.way * w.speed * dt;
            if (w.way.x != 0f && Mathf.Abs(p.x) > 44f) p.x = -Mathf.Sign(p.x) * 44f;
            if (w.way.z != 0f && Mathf.Abs(p.z) > 12.5f) { w.way = -w.way; p.z = Mathf.Clamp(p.z, -12.5f, 12.5f); }
            p.y = Storybook.HeightAt(p.x, p.z);
            w.root.position = p;
            w.root.rotation = Quaternion.LookRotation(w.way);
            w.step += w.speed * dt * 2.6f;
            if (w.bootL != null)
            {
                w.bootL.localPosition = new Vector3(-0.24f, Mathf.Max(0f, Mathf.Sin(w.step)) * 0.22f, Mathf.Cos(w.step) * 0.34f);
                w.bootR.localPosition = new Vector3(0.24f, Mathf.Max(0f, -Mathf.Sin(w.step)) * 0.22f, -Mathf.Cos(w.step) * 0.34f);
            }
            if (w.canopy != null) w.canopy.localRotation = Quaternion.Euler(6f + Mathf.Sin(w.step) * 2f, 0f, Mathf.Cos(w.step) * 2.5f);
            bool under = FlatDistance(p, Near(p).position) < 1.55f;
            if (under != w.seeThrough && w.cloth != null)
            {
                SeeThrough(w, under);
                if (under) AudioDirector.Play("Fwump", 0.5f);
            }
        }
    }

    private void Ride(Bike b, float dt)
    {
        if (!b.riding)
        {
            b.wait -= dt;
            if (b.lane == null && b.wait < 1.5f)
            {
                float y = Storybook.BaseWater + 0.13f;
                b.lane = WorldBits.Stripe(transform, new Vector3(-43f, y, b.z), new Vector3(43f, y, b.z), 1.7f, new Color(1f, 0.85f, 0.25f, 0.26f));
                AudioDirector.Play("BikeBell", 0.8f);
            }
            if (b.wait > 0f) return;
            b.riding = true;
            b.at = -b.dir * 47f;
        }
        float speed = WorldBits.Hard(11f, 13f, 16f);
        b.at += b.dir * speed * dt;
        var p = new Vector3(b.at, Storybook.HeightAt(Mathf.Clamp(b.at, -48f, 48f), b.z), b.z);
        b.root.position = p;
        b.root.rotation = Quaternion.Euler(0f, b.dir > 0f ? 90f : -90f, Mathf.Sin(Time.time * 6f) * 2f);
        if (b.front != null) b.front.Rotate(speed * dt * 130f, 0f, 0f, Space.Self);
        if (b.back != null) b.back.Rotate(speed * dt * 130f, 0f, 0f, Space.Self);
        if (Time.time > b.splashAt)
        {
            b.splashAt = Time.time + 0.07f;
            StoryPuffs.Land(p, Storybook.HeightAt(p.x, p.z) < Biome.WaterLevel ? 1.1f : 0.35f, 0.4f);
        }
        if (b.dir * b.at > 47f)
        {
            b.riding = false;
            b.root.position = new Vector3(-70f, 1f, b.z);
            if (b.lane != null) { Destroy(b.lane.gameObject); b.lane = null; }
            b.wait = WorldBits.Hard(7f, 5f, 3.4f) + Random.Range(0f, 3f);
        }
    }

    // A good soaking if you're standing beside it.
    private void Splash(Bike b)
    {
        if (!b.riding) return;
        Vector3 off = Flat(Frog.position - b.root.position);
        if (off.magnitude < 2.7f && Mathf.Abs(off.z) > 0.9f && Time.time > FrogEffects.InvulnerableUntil && !FrogUp)
        {
            Shove(new Vector3(0f, 0f, Mathf.Sign(off.z) * 6f), 0.3f);
        }
    }

    private void MindTheDrains(float dt)
    {
        int me = Frogs.Now.Index;
        drainRest[me] -= dt;
        int here = -1;
        for (int i = 0; i < drains.Count; i++) if (FlatDistance(drains[i].position, Frog.position) < 0.95f) here = i;
        if (here < 0 || drainRest[me] > 0f || FrogUp) { onDrain[me] = 0f; return; }
        onDrain[me] += dt;
        if (onDrain[me] < 0.32f) return;
        Whoosh(here);
    }

    // Down one drain and up another: the one farthest from the eagle.
    public void Whoosh(int from)
    {
        onDrain[Frogs.Now.Index] = 0f;
        drainRest[Frogs.Now.Index] = 3.5f;
        Whooshes++;
        int to = (from + 1) % drains.Count;
        BirdMovement bird = SceneRefs.Bird;
        float best = -1f;
        for (int i = 0; i < drains.Count; i++)
        {
            float d = i == from ? -2f : bird != null ? FlatDistance(drains[i].position, bird.transform.position) : i;
            if (d > best) { best = d; to = i; }
        }
        AudioDirector.Play("Drain", 0.9f);
        if (FrogsUI.Instance != null) FrogsUI.Instance.WashOver(new Color(0.30f, 0.42f, 0.55f));
        Vector3 at = drains[to].position + new Vector3(0f, 0f, -Mathf.Sign(drains[to].position.z) * 1.3f);
        PlaceFrog(at);
        FrogEffects.InvulnerableUntil = Mathf.Max(FrogEffects.InvulnerableUntil, Time.time + 1f);
        StoryPuffs.Land(at, 1.2f, 0.5f);
        FrogEffects.Say("Whoosh! Down the drain!");
    }

    public Vector3 DrainAt(int i) { return drains[i].position; }

    public override void Ripple(Storybook book)
    {
        foreach (Bike b in bikes) if (b.riding && FlatDistance(b.root.position, Near(b.root.position).position) < 16f) book.Press(b.root.position, 1.4f);
    }

    public override FlyKind.Type FlyRoll(float roll) { return roll < 0.18f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }
    public override Vector3 FlySpot() { return new Vector3(Random.Range(-39f, 39f), 0f, Random.Range(-12.5f, 12.5f)); }
}
