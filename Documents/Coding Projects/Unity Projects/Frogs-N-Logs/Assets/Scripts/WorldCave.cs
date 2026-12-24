using System.Collections.Generic;
using UnityEngine;

// WorldCave (added Dec 2026): Level 12, Glowworm Cave. The quickest way home is straight through.
//
//   Glow       it's pitch dark, but every fly you eat makes you glow, and you can see further.
//              It fades again, so keep eating
//   Glowworms  and crystals light a few safe-feeling corners
//   Bats       can't see you either. They hunt by sound: jump or dodge, and one swoops on the
//              spot you did it from. So don't be there any more
//   The roof   sheds the odd stalactite
public class WorldCave : World
{
    protected override Vector2 Size { get { return new Vector2(34f, 28f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-25f, 0f, -18f); } }
    protected override bool EagleHunts { get { return false; } }
    public override float Grass(float x, float z) { return 0f; }

    // An underground stream winds through, and glows.
    private static float Stream(float x) { return 7f * Mathf.Sin(x * 0.09f + 1.2f) + 2f; }

    public override float Ground(float x, float z)
    {
        float d = Mathf.Abs(z - Stream(x)) + (Mathf.PerlinNoise(x * 0.4f, z * 0.4f) - 0.5f) * 1.4f;
        float h = Mathf.Lerp(-0.30f, 0.12f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 2.6f, d)));
        return h + 0.10f * Mathf.PerlinNoise(x * 0.3f + 7f, z * 0.3f + 2f) * Mathf.Clamp01(d - 2f);
    }

    private float glow;
    public float Glow { get { return glow; } set { glow = value; } }

    private class Bat { public StoryBird body; public Vector3 home; public float turn; public StrikeZone dive; public float busyUntil; }
    private readonly List<Bat> bats = new List<Bat>();
    private struct Sound { public Vector3 at; public float when; }
    private readonly List<Sound> sounds = new List<Sound>();
    private LineRenderer echo;
    private float echoAt = -10f, nextProwl, nextRock;
    public static int Swoops { get; private set; }

    protected override void Build()
    {
        Swoops = 0;
        glow = 0.75f;
        foreach (FrogState f in Frogs.All) f.Meter = glow;
        MeterName = "Glow";
        MeterColor = new Color(0.72f, 1f, 0.45f);
        // Walls: big rocks and stalagmites all the way round, more pillars inside.
        for (int i = 0; i < 74; i++)
        {
            float a = i * 6.283f / 74f, rx = 36.5f + Range(0f, 4f), rz = 30.5f + Range(0f, 4f);
            float x = Mathf.Clamp(Mathf.Cos(a) * rx * 1.25f, -rx, rx), z = Mathf.Clamp(Mathf.Sin(a) * rz * 1.25f, -rz, rz);
            if (i % 2 == 0) Prop("Stalagmite", x, z, Range(0f, 360f), Range(1.6f, 2.8f));
            else Prop("CaveRock", x, z, Range(0f, 360f), Range(2.0f, 3.2f));
        }
        for (int i = 0; i < 46; i++)
        {
            float x = Range(-33f, 33f), z = Range(-27f, 27f);
            if (Mathf.Abs(z - Stream(x)) < 3.4f || new Vector2(x + 25f, z + 18f).magnitude < 4.5f) continue;
            float s = Range(0.7f, 1.5f);
            Prop(i % 4 == 0 ? "CaveRock" : "Stalagmite", x, z, Range(0f, 360f), s, (i % 4 == 0 ? 0.9f : 0.55f) * s);
        }
        // Light: glowworms on threads, and crystals.
        for (int i = 0; i < 9; i++)
        {
            float x = -30f + i * 7.4f + Range(-2f, 2f), z = (i % 2 == 0 ? 1f : -1f) * Range(9f, 24f);
            GameObject g = StoryModel.Build("Glowworms", transform, 0.2f);
            var at = new GameObject("Glowworms").transform;
            at.SetParent(transform, false);
            at.position = new Vector3(x, Storybook.HeightAt(x, z) + 3.1f, z);
            if (g != null)
            {
                g.transform.SetParent(at, false);
                g.transform.localScale = Vector3.one * 1.3f;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = new[] { PowerUpSpawner.Glow(new Color(0.40f, 0.90f, 0.78f, 0.55f), 1.0f) };
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            for (int k = 0; k < 7; k++)
                WorldBits.Ball(at, new Vector3(Range(-1.2f, 1.2f), Range(-1.5f, 0.1f), Range(-1f, 1f)), Range(0.13f, 0.22f), PowerUpSpawner.Glow(new Color(0.55f, 1f, 0.86f, 0.95f), 1.6f));
            AddLamp(at, Vector3.down * 2.6f, Range(5.5f, 7.5f), new Color(0.30f, 0.85f, 0.75f));
        }
        for (int i = 0; i < 13; i++)
        {
            float x = Range(-32f, 32f), z = Range(-26f, 26f);
            if (Mathf.Abs(z - Stream(x)) < 2.4f) z += 5f * Mathf.Sign(z - Stream(x));
            GameObject c = Prop("Crystal", x, z, Range(0f, 360f), Range(0.9f, 1.6f), 0.6f, 0.9f);
            if (c == null) continue;
            Color hue = i % 3 == 0 ? new Color(0.95f, 0.45f, 0.95f) : i % 3 == 1 ? new Color(0.45f, 0.65f, 1f) : new Color(0.40f, 1f, 0.72f);
            WorldBits.Paint(c, hue);
            AddLamp(c.transform, Vector3.up * 0.6f, Range(3.6f, 5f), hue * 0.75f);
        }
        for (int i = 0; i < 26; i++) Plant("Mushroom_Laetiporus", Range(-33f, 33f), Range(-27f, 27f), Range(0.5f, 1f));
        for (int i = 0; i < 5; i++)
        {
            // the stream lights its own banks
            var l = new GameObject("Stream glow").transform;
            l.SetParent(transform, false);
            float x = -28f + i * 14f;
            l.position = new Vector3(x, Biome.WaterLevel, Stream(x));
            AddLamp(l, Vector3.zero, 6.5f, new Color(0.10f, 0.55f, 0.62f));
        }
        for (int i = 0; i < 3; i++)
        {
            StoryBird b = StoryBird.Create(transform, "Bat");
            if (b == null) break;
            b.transform.localScale = Vector3.one * 1.25f;
            b.transform.position = new Vector3(Range(-20f, 20f), Storybook.BaseWater + 5f, Range(-15f, 15f));
            foreach (Renderer r in b.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bats.Add(new Bat { body = b, home = Flat(b.transform.position), turn = Range(0f, 6f) });
        }
        // The ring of sound a jump makes.
        var go = new GameObject("Echo");
        go.transform.SetParent(transform, false);
        echo = go.AddComponent<LineRenderer>();
        echo.loop = true;
        echo.positionCount = 40;
        echo.useWorldSpace = true;
        echo.widthMultiplier = 0.08f;
        echo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        echo.sharedMaterial = PowerUpSpawner.Glow(new Color(0.8f, 0.9f, 1f, 0.6f), 0.5f);
        echo.enabled = false;
        nextProwl = Time.time + 9f;
        nextRock = Time.time + 12f;
    }

    public override void Jumped() { Noise(); }
    public override void Dodged() { Noise(); }

    // Every noise can be heard: a bat is on its way to where it came from.
    public void Noise()
    {
        if (!Playing) return;
        if (sounds.Count < 3) sounds.Add(new Sound { at = Frog.position, when = Time.time + 0.25f });
        echoAt = Time.time;
        for (int i = 0; i < 40; i++) echo.SetPosition(i, Frog.position);
        echoFrom = Frog.position + Vector3.up * 0.12f;
        Vector3 from = echoFrom;
        Online.Odd(1, w => w.Place(from));
    }

    // On a friend's screen: how bright everybody's glowing, and the ring of sound.
    public override void Describe(Wire w) { w.Part(glow); }
    public override void Follow(Wire w) { glow = w.Part(); }
    public override void Hear(int what, Wire w)
    {
        if (what != 1) { base.Hear(what, w); return; }
        echoFrom = w.Place();
        echoAt = Time.time;
    }
    protected override void Watch(float dt)
    {
        shown = Mathf.MoveTowards(shown, glow, dt * 0.8f);
        Shine(shown);
        DrawEcho();
    }
    private float shown = 0.5f;

    private void Shine(float glow)
    {
        float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 3f);
        FrogLamp = Mathf.Lerp(3.0f, 11.5f, glow) * pulse;
        FrogLampColor = Color.Lerp(new Color(0.55f, 0.60f, 0.45f), new Color(1.15f, 1.20f, 0.85f), Mathf.Sqrt(glow));
    }

    private void DrawEcho()
    {
        float since = Time.time - echoAt;
        echo.enabled = since < 0.7f;
        if (!echo.enabled) return;
        float r = 0.6f + since * 9f;
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * 6.2832f;
            echo.SetPosition(i, echoFrom + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
        }
        echo.widthMultiplier = 0.09f * (1f - since / 0.7f);
    }

    private Vector3 echoFrom;

    public override void FlyEaten(FlyKind.Type kind) { glow = Mathf.Clamp01(glow + 0.24f); }

    protected override void Tick(float dt)
    {
        glow = Mathf.Max(0f, glow - dt / WorldBits.Hard(26f, 20f, 15f) * (glow > 0.12f ? 1f : 0.35f));
        if (Shop.EquippedHat == "hat.lamp") glow = Mathf.Max(glow, 0.45f); // the miner's lamp really works
        foreach (FrogState f in Frogs.All) f.Meter = glow;
        Shine(glow);
        DrawEcho();

        if (sounds.Count > 0 && Time.time >= sounds[0].when && Swoop(sounds[0].at, WorldBits.Hard(1.4f, 1.15f, 0.9f))) sounds.RemoveAt(0);
        // Now and then one just goes looking.
        if (Time.time > nextProwl)
        {
            nextProwl = Time.time + Random.Range(7f, 11f);
            Vector2 o = Random.insideUnitCircle * 2.5f;
            Swoop(Frogs.Any().Position + new Vector3(o.x, 0f, o.y), 1.6f);
        }
        if (Time.time > nextRock)
        {
            nextRock = Time.time + Random.Range(9f, 15f);
            Vector2 o = Random.insideUnitCircle * 5f;
            StrikeZone.Create(OnGround(Frogs.Any().Position + new Vector3(o.x, 0f, o.y)), 1.35f, 1.5f, StrikeZone.Kind.Rock);
        }
        foreach (Bat b in bats) Fly(b, dt);
    }

    private static Vector3 OnGround(Vector3 p) { p.y = Mathf.Max(PowerUpSpawner.GroundHeight(p), Biome.WaterLevel); return p; }

    private bool Swoop(Vector3 at, float warn)
    {
        Bat best = null;
        float near = 999f;
        foreach (Bat b in bats)
        {
            if (Time.time < b.busyUntil) continue;
            float d = FlatDistance(b.body.transform.position, at);
            if (d < near) { near = d; best = b; }
        }
        if (best == null && bats.Count > 0) return false; // all busy
        StrikeZone zone = StrikeZone.Create(OnGround(at), 1.9f, warn, StrikeZone.Kind.Bat);
        Swoops++;
        AudioDirector.Play("BatSqueak", 0.7f);
        if (best == null) return true;
        best.dive = zone;
        best.busyUntil = Time.time + warn + 1.3f;
        return true;
    }

    private void Fly(Bat b, float dt)
    {
        b.turn += dt * 0.7f;
        Vector3 goal = Frogs.Middle + new Vector3(Mathf.Cos(b.turn) * 8f, 0f, Mathf.Sin(b.turn * 1.13f) * 6f);
        goal.y = Storybook.BaseWater + 4.4f + Mathf.Sin(b.turn * 3f) * 0.6f;
        float quick = 2.2f;
        if (b.dive != null)
        {
            goal = b.dive.transform.position + Vector3.up * (b.dive.Struck ? 0.7f : 2.6f);
            quick = b.dive.Struck ? 12f : 5f;
        }
        Vector3 from = b.body.transform.position, to = Vector3.Lerp(from, goal, 1f - Mathf.Exp(-quick * dt));
        b.body.transform.position = to;
        Vector3 way = Flat(to - from);
        if (way.sqrMagnitude > 0.0001f) b.body.transform.rotation = Quaternion.Slerp(b.body.transform.rotation, Quaternion.LookRotation(way), 7f * dt);
    }

    public override FlyKind.Type FlyRoll(float roll) { return FlyKind.Type.Firefly; }
    public override int Flies(int usual) { return Mathf.RoundToInt(usual * 0.9f); }
    public override Vector3 FlySpot() { return new Vector3(Random.Range(-31f, 31f), 0f, Random.Range(-25f, 25f)); }
}
