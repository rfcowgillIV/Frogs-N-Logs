using System.Collections.Generic;
using UnityEngine;

// WorldDesert (added Dec 2026): Level 10, Desert Oasis. A bicycle basket is no way to travel.
//
//   Water meter   the sun dries you out. In a pool it fills up again; in the shade it lasts longer
//   Melons        juicy: hop up to one for a quick drink (they need a while to swell up again)
//   Sandstorms    blow you along and make it hard to see
//   Tumbleweeds   bowl you over
//   A scorpion    trots after you, like the fox did
//
// Run dry and you slow right down, and flies start slipping away. Stay moist, my friends.
public class WorldDesert : World
{
    protected override Vector2 Size { get { return new Vector2(38f, 32f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-22f, 0f, -14f); } }

    // x, z, radius
    private static readonly Vector3[] Pools =
    {
        new Vector3(-20f, -9.5f, 3.9f), new Vector3(-3f, 7f, 4.4f), new Vector3(20f, -7f, 4.0f), new Vector3(25f, 18f, 3.7f), new Vector3(-26f, 17f, 3.6f), new Vector3(3f, -22f, 3.6f),
    };

    private static float PoolEdge(float x, float z)
    {
        float wob = (Mathf.PerlinNoise(x * 0.33f + 21f, z * 0.33f + 8f) - 0.5f) * 2f, best = 99f;
        foreach (Vector3 p in Pools) best = Mathf.Min(best, Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y)) - p.z + wob);
        return best; // negative inside
    }

    public override float Ground(float x, float z)
    {
        float e = PoolEdge(x, z);
        float dunes = 0.12f + 0.55f * Mathf.PerlinNoise(x * 0.055f + 30f, z * 0.075f + 12f) * Mathf.Clamp01((e - 1f) / 5f);
        return Mathf.Lerp(-0.34f, dunes, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.6f, 0.9f, e)));
    }

    public override float Grass(float x, float z)
    {
        float e = PoolEdge(x, z);
        return e > 0.4f && e < 3.4f ? 1.25f * Mathf.InverseLerp(3.4f, 1.2f, e) + 0.25f : 0f;
    }

    private readonly float[] waters = { 1f, 1f, 1f, 1f }, thirsts = new float[FrogState.Most];
    private float water { get { return waters[Frogs.Now.Index]; } set { waters[Frogs.Now.Index] = value; } }
    private float thirst { get { return thirsts[Frogs.Now.Index]; } set { thirsts[Frogs.Now.Index] = value; } }
    private readonly List<Vector4> shades = new List<Vector4>();     // x, z, radius
    private class Melon { public Transform at; public float ripeAt; public float size; }
    private readonly List<Melon> melons = new List<Melon>();
    private class Weed { public Transform at; public Vector3 way; public float speed, hop; }
    private readonly List<Weed> weeds = new List<Weed>();
    private float stormAt, stormEnds = -1f, scorpionAt;
    private Vector3 wind = new Vector3(1f, 0f, 0.25f);
    private ParticleSystem sand;
    public bool Storming { get { return Time.time < stormEnds; } }
    public float Water { get { return water; } set { water = value; } }

    protected override void Build()
    {
        MeterName = "Water";
        MeterColor = new Color(0.32f, 0.72f, 1f);
        foreach (FrogState f in Frogs.All) f.Meter = 1f;
        foreach (Vector3 p in Pools)
        {
            int n = p.z > 3.8f ? 4 : 3;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.28f / n + Range(-0.4f, 0.4f), r = p.z + Range(1.3f, 2.4f);
                float x = p.x + Mathf.Cos(a) * r, z = p.y + Mathf.Sin(a) * r;
                if (Prop("Palm", x, z, Range(0f, 360f), Range(1.1f, 1.45f), 0.4f) != null) shades.Add(new Vector4(x, z, 2.6f, 0f));
            }
            for (int i = 0; i < 4; i++) Plant("Grass_Common_Tall", p.x + Range(-1f, 1f) * p.z, p.y + Range(-1f, 1f) * p.z, Range(0.7f, 1f));
        }
        for (int i = 0; i < 34; i++)
        {
            float x = Range(-37f, 37f), z = Range(-31f, 31f);
            if (PoolEdge(x, z) < 4f || new Vector2(x + 22f, z + 14f).magnitude < 4f) continue;
            bool tall = i % 3 != 0;
            if (Prop(tall ? "CactusTall" : "Cactus", x, z, Range(0f, 360f), Range(0.9f, 1.35f), tall ? 0.5f : 0.6f) != null) shades.Add(new Vector4(x, z, 1.5f, 0f));
        }
        for (int i = 0; i < 16; i++)
        {
            float x = Range(-37f, 37f), z = Range(-31f, 31f);
            if (PoolEdge(x, z) < 4f || new Vector2(x + 22f, z + 14f).magnitude < 5f) continue;
            GameObject rock = Prop("DesertRock", x, z, Range(0f, 360f), Range(0.9f, 1.7f), 1.3f);
            if (rock != null) shades.Add(new Vector4(x, z, 2.2f, 0f));
        }
        for (int i = 0; i < 26; i++)
        {
            // big rocks and cactuses all round the edge
            float a = i * 6.283f / 26f;
            Prop(i % 3 == 0 ? "CactusTall" : "DesertRock", Mathf.Cos(a) * Range(42f, 46f), Mathf.Sin(a) * Range(35f, 39f), Range(0f, 360f), Range(1.4f, 2.6f));
        }
        foreach (Vector2 m in new[] { new Vector2(-12f, -2f), new Vector2(9f, -3f), new Vector2(12f, 13f), new Vector2(-14f, 12f), new Vector2(-10f, -20f), new Vector2(27f, 4f), new Vector2(-32f, 3f), new Vector2(15f, -20f) })
        {
            GameObject g = Prop("Melon", m.x, m.y, Range(0f, 360f), 1f, 0.45f, 0.4f);
            if (g != null) melons.Add(new Melon { at = g.transform, size = 1f });
        }
        for (int i = 0; i < 4; i++)
        {
            GameObject g = StoryModel.Build("Tumbleweed", transform, 0.05f);
            if (g == null) break;
            g.name = "Tumbleweed";
            g.transform.localScale = Vector3.one * Range(0.9f, 1.25f);
            weeds.Add(new Weed { at = g.transform });
            Launch(weeds[i], true);
        }
        sand = WorldBits.Stream(transform, "Blowing sand", new Color(0.96f, 0.84f, 0.60f, 0.5f), 0f, 2.2f, 13f, 0.5f, 0f, 4f, 400);
        var shape = sand.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 3f, 1f);
        stormAt = Time.time + 18f;
        scorpionAt = Time.time + 6f;
    }

    private void Launch(Weed w, bool anywhere)
    {
        w.speed = Random.Range(3f, 5f);
        w.way = (wind + new Vector3(0f, 0f, Random.Range(-0.35f, 0.35f))).normalized;
        w.at.position = new Vector3(anywhere ? Random.Range(-36f, 36f) : -41f, 0f, Random.Range(-28f, 26f));
    }

    protected override void OnDestroy()
    {
        bool mine = Active == this;
        base.OnDestroy();
        if (mine && GroundHunter.Active != null) Destroy(GroundHunter.Active.gameObject);
    }

    public override Vector3? Refuge(Vector3 at)
    {
        Vector3 best = Vector3.zero;
        float near = 999f;
        foreach (Vector3 p in Pools)
        {
            float d = new Vector2(p.x - at.x, p.y - at.z).magnitude;
            if (d < near) { near = d; best = new Vector3(p.x, 0f, p.y); }
        }
        return best;
    }

    protected override Vector3 OpenPush(Vector3 at)
    {
        return Storming ? wind.normalized * 1.7f : Vector3.zero;
    }

    protected override void Tick(float dt)
    {
        foreach (Weed w in weeds) Roll(w, dt);
        Weather_(dt);
        foreach (Melon m in melons) m.at.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(1f - (m.ripeAt - Time.time) / 18f));
        if (GroundHunter.Active == null && Time.time > scorpionAt)
        {
            scorpionAt = Time.time + 20f;
            Vector3 spot = PlayArea.RandomPoint(6f);
            if (FlatDistance(spot, Near(spot).position) > 16f)
            {
                spot.y = PowerUpSpawner.GroundHeight(spot);
                GroundHunter.Create(spot, "Scorpion", 1.15f).BelongsHere = true;
            }
            else scorpionAt = Time.time + 0.5f;
        }
    }

    protected override void TickFrog(float dt)
    {
        Vector3 at = Frog.position;
        bool wet = Storybook.HeightAt(at.x, at.z) < Biome.WaterLevel - 0.04f, shady = false;
        foreach (Vector4 s in shades) if ((new Vector2(at.x, at.z) - new Vector2(s.x, s.y)).sqrMagnitude < s.z * s.z) { shady = true; break; }
        if (wet) water += dt / 1.3f;
        else water -= dt / WorldBits.Hard(42f, 32f, 24f) * (shady ? 0.3f : 1f);
        foreach (Melon m in melons)
        {
            float ripe = Mathf.Clamp01(1f - (m.ripeAt - Time.time) / 18f);
            if (ripe >= 1f && water < 0.92f && FlatDistance(m.at.position, at) < 1.35f)
            {
                m.ripeAt = Time.time + 18f;
                water += 0.45f;
                AudioDirector.Play("Slurp", 0.8f);
                StoryPuffs.Land(m.at.position, 0.8f, 0.4f);
                FrogEffects.Say("Slurp! Juicy melon");
            }
        }
        water = Mathf.Clamp01(water);
        Meter = water;
        MeterName = wet ? "Aaah!" : shady ? "Shade" : water <= 0f ? "Too dry!" : "Water";
        SpeedFactor = water <= 0f ? 0.55f : 1f;
        if (water <= 0f)
        {
            thirst += dt;
            if (thirst > 2.6f) { thirst = 0f; Lose(1, "Too dry! Find some water!"); }
        }
        else thirst = 1.8f;

        foreach (Weed w in weeds) Bowl(w);
    }

    private void Roll(Weed w, float dt)
    {
        float speed = w.speed * (Storming ? 2f : 1f);
        w.hop += dt * speed * 1.1f;
        Vector3 p = w.at.position + w.way * speed * dt;
        float bounce = Mathf.Abs(Mathf.Sin(w.hop)) * 0.45f;
        p.y = Storybook.HeightAt(Mathf.Clamp(p.x, -48f, 48f), Mathf.Clamp(p.z, -48f, 48f)) + 0.62f + bounce;
        w.at.position = p;
        w.at.Rotate(Vector3.Cross(Vector3.up, w.way), speed * dt * 75f, Space.World);
        if (p.x > 41f) Launch(w, false);
    }

    // Bowled over.
    private void Bowl(Weed w)
    {
        Vector3 p = w.at.position;
        float speed = w.speed * (Storming ? 2f : 1f);
        if (FlatDistance(p, Frog.position) < 1.15f && !FrogUp && Time.time > FrogEffects.InvulnerableUntil)
        {
            Shove(w.way * speed * 1.6f, 0.35f);
            AudioDirector.Play("Rustle", 0.7f);
        }
    }

    private void Weather_(float dt)
    {
        if (!Storming && Time.time > stormAt) StartStorm(8f);
        var emission = sand.emission;
        emission.rateOverTime = Storming ? (GraphicsManager.ActiveTier == GraphicsTier.Low ? 70f : 170f) : 0f;
        sand.transform.position = Frogs.Middle + new Vector3(-17f, 1.4f, -3f);
        sand.transform.rotation = Quaternion.LookRotation(wind);
        Haze(Storming, dt);
    }

    private void Haze(bool thick, float dt) { RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, thick ? 0.045f : Style.fogDensity, dt * 0.02f); }

    // On a friend's screen: is the sand blowing?
    public override void Describe(Wire w) { w.Flag(Storming); }
    public override void Follow(Wire w) { blowing = w.Flag(); }
    protected override void Watch(float dt) { Haze(blowing, dt); }
    private bool blowing;

    public void StartStorm(float seconds)
    {
        stormEnds = Time.time + seconds;
        stormAt = stormEnds + Random.Range(24f, 36f);
        FrogEffects.Say("Sandstorm! Lean into the wind");
        AudioDirector.Play("Wind", 0.8f);
    }

    // Flies like it near the water, but the best ones are out in the sun.
    public override int Flies(int usual) { return Mathf.RoundToInt(usual * 1.25f); }
    public override Vector3 FlySpot()
    {
        if (Random.value < 0.6f)
        {
            Vector3 p = Pools[Random.Range(0, Pools.Length)];
            Vector2 o = Random.insideUnitCircle * (p.z + 4f);
            return new Vector3(p.x + o.x, 0f, p.y + o.y);
        }
        return new Vector3(Random.Range(-35f, 35f), 0f, Random.Range(-29f, 29f));
    }

    public override FlyKind.Type FlyRoll(float roll) { return roll < 0.10f ? FlyKind.Type.Bee : roll < 0.28f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }
}
