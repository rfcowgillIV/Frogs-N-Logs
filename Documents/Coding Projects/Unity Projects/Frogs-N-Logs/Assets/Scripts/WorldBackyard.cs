using System.Collections.Generic;
using UnityEngine;

// WorldBackyard (added Dec 2026): Level 8, The Backyard. Washed up in somebody's garden at dusk.
//
//   Tall grass   hides you from the eagle while you sit still (for a few seconds in one spot)
//   Lawnmower    comes along in stripes and mows your hiding places down. Don't be in its way!
//   Sprinklers   sweep round and knock you sideways
//   Porch light  comes on now and then, and every fly in the garden goes to look
//
// The grass is always greener on the other side of the mower.
public class WorldBackyard : World
{
    public override string HidingIn { get { return "Hidden in the tall grass"; } }
    protected override Vector2 Size { get { return new Vector2(33f, 26f); } }
    protected override Vector3 StartSpot { get { return new Vector3(PathX(-20f), 0f, -20f); } }

    private static readonly Vector3 Pool = new Vector3(-26f, 0f, 19f);
    private const float PoolSize = 4.6f;
    public static readonly Vector3 Porch = new Vector3(2f, 0f, 22f);

    // The stepping-stone path from the gate to the porch (Paint_Backyard is drawn to match).
    public static float PathX(float z) { return 5f * Mathf.Sin(z * 0.11f) + 1f; }

    public override float Ground(float x, float z)
    {
        float d = Mathf.Sqrt((x - Pool.x) * (x - Pool.x) + (z - Pool.z) * (z - Pool.z));
        return Mathf.Lerp(-0.40f, 0.10f + 0.03f * Mathf.PerlinNoise(x * 0.15f, z * 0.15f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PoolSize - 0.9f, PoolSize, d)));
    }

    public override float Grass(float x, float z)
    {
        if (z > 18.6f || Mathf.Abs(x) > 31f || z < -24.4f) return 0f;                 // patio and flower beds
        if (Mathf.Abs(x - PathX(z)) < 1.15f) return 0f;
        if ((new Vector2(x, z) - new Vector2(Pool.x, Pool.z)).magnitude < PoolSize + 1f) return 0f;
        return 2.15f;
    }

    // ---- the lawn ----
    private const int Cells = 128;           // over 100 m
    private readonly byte[] mown = new byte[Cells * Cells];
    private Texture2D mownPicture;
    private float nextGrow, nextApply;
    private bool mownChanged;

    private static int Cell(float x) { return Mathf.Clamp(Mathf.FloorToInt((x / 100f + 0.5f) * Cells), 0, Cells - 1); }
    public bool TallAt(Vector3 p) { return Grass(p.x, p.z) > 1.5f && mown[Cell(p.z) * Cells + Cell(p.x)] < 110; }

    private void Mow(Vector3 at, float radius)
    {
        int r = Mathf.CeilToInt(radius / 100f * Cells);
        int cx = Cell(at.x), cz = Cell(at.z);
        for (int j = Mathf.Max(0, cz - r); j <= Mathf.Min(Cells - 1, cz + r); j++)
            for (int i = Mathf.Max(0, cx - r); i <= Mathf.Min(Cells - 1, cx + r); i++)
            {
                float x = ((i + 0.5f) / Cells - 0.5f) * 100f - at.x, z = ((j + 0.5f) / Cells - 0.5f) * 100f - at.z;
                if (x * x + z * z <= radius * radius) mown[j * Cells + i] = 255;
            }
        mownChanged = true;
    }

    // ---- what's in the garden ----
    private class Sprinkler { public Transform head; public ParticleSystem jet; public float middle, phase, sweep; }
    private readonly List<Sprinkler> sprinklers = new List<Sprinkler>();
    private const float JetReach = 8.2f;
    private readonly float[] wetUntil = new float[FrogState.Most];
    public static int Soakings { get; private set; }

    private Transform mower;
    private readonly Transform[] wheels = new Transform[4];
    private LineRenderer lane;
    private float mowerAt, mowerWait = 5f, mowerDir = 1f, mowerZ;
    private bool mowing;
    private ParticleSystem clippings;
    public Transform Mower { get { return mower; } }

    private int porchLamp;
    private Renderer bulb;
    private Material bulbOn, bulbOff;
    private float porchChange;
    public bool PorchOn { get; private set; }
    private readonly Dictionary<GameObject, Vector3> gathering = new Dictionary<GameObject, Vector3>();

    protected override void Build()
    {
        Soakings = 0;
        WorldBits.GroundPicture("Paint_Backyard");
        mownPicture = new Texture2D(Cells, Cells, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        // (somebody made a start on it already)
        for (float x = -31f; x < 31f; x += 0.7f) Mow(new Vector3(x, 0f, -21.6f), 1.5f);
        ApplyMown();
        Shader.SetGlobalTexture("_FrogsMown", mownPicture);
        Shader.SetGlobalFloat("_FrogsMownOn", 1f / 100f);

        // Fences on three sides, the house on the fourth.
        for (float x = -32f; x <= 32f; x += 4f) Prop("Fence", x, -26.6f, 0f, 1f);
        for (float z = -24f; z <= 24f; z += 4f) { Prop("Fence", -33.8f, z, 90f, 1f); Prop("Fence", 33.8f, z, 90f, 1f); }
        GameObject house = Prop("House", 2f, 33.5f, 180f, 2.7f);
        if (house != null) WorldBits.Paint(house, new Color(0.98f, 0.86f, 0.62f));
        string[] back = { "CommonTree_1", "CommonTree_2", "CommonTree_3" };
        for (int i = 0; i < 26; i++)
        {
            float a = Range(-46f, 46f);
            if (i % 3 == 0) Plant(back[i % 3], a, Range(-34f, -29.5f), Range(0.8f, 1.1f));
            else Plant(back[i % 3], (i % 2 == 0 ? 1f : -1f) * Range(37f, 42f), Range(-28f, 34f), Range(0.8f, 1.2f));
        }
        // Flower beds along the fence.
        for (int i = 0; i < 34; i++)
        {
            bool side = i % 2 == 0;
            float x = side ? (i % 4 == 0 ? 1f : -1f) * Range(31.4f, 32.6f) : Range(-31f, 31f), z = side ? Range(-24f, 18f) : Range(-25.6f, -24.8f);
            Plant(i % 3 == 0 ? "Bush_Common" : "Bush_Common_Flowers", x, z, Range(0.6f, 0.95f));
        }
        Prop("Gnome", -14f, 17.2f, 160f, 1.25f, 0.6f);
        Prop("Gnome", 24.5f, -20f, -30f, 1.0f, 0.5f);
        Prop("WateringCan", 18f, 17.4f, 40f, 1.1f, 0.7f);
        Prop("Ball", 11f, -9f, 10f, 1f, 0.8f);
        foreach (float x in new[] { -12f, -8f, 12f, 16f }) Prop("FlowerPot", x, 20.4f, Range(0f, 360f), Range(1f, 1.3f), 0.6f);
        GameObject rim = Prop("PaddlingPool", Pool.x, Pool.z, 0f, PoolSize / 4.6f, 0f, 0.3f, -0.02f);
        if (rim == null) Debug.Log("[Worlds] (no pool rim)");

        foreach (Vector3 s in new[] { new Vector3(-15f, 40f, -12f), new Vector3(16f, 130f, -13f), new Vector3(-9f, 100f, 8.2f), new Vector3(21f, 220f, 8.2f) })
        {
            GameObject body = Prop("Sprinkler", s.x, s.z, 0f, 1f);
            var head = new GameObject("Jet").transform;
            head.SetParent(transform, false);
            head.position = new Vector3(s.x, Storybook.HeightAt(s.x, s.z) + 0.45f, s.z);
            var jet = WorldBits.Stream(head, "Water", new Color(0.86f, 0.97f, 1f, 0.75f), 90f, 0.95f, 10.4f, 0.20f, 1f, 3.5f, 130);
            jet.transform.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            sprinklers.Add(new Sprinkler { head = head, jet = jet, middle = s.y, phase = Range(0f, 6f), sweep = 75f });
            if (body != null) body.transform.SetParent(transform, true);
        }

        BuildMower();
        BuildPorch();
    }

    private void BuildMower()
    {
        var go = new GameObject("Lawnmower");
        go.transform.SetParent(transform, false);
        mower = go.transform;
        mower.position = new Vector3(-60f, 1f, 0f);
        GameObject body = StoryModel.Build("Mower", mower, 0.5f);
        if (body != null)
        {
            body.transform.localScale = Vector3.one * 1.5f;
            for (int i = 0; i < 4; i++) wheels[i] = body.transform.Find("Rig/Wheel" + (i + 1));
        }
        Bites(go, 1.25f, new Vector3(0f, 0.6f, 0.2f));
        clippings = WorldBits.Stream(mower, "Clippings", new Color(0.55f, 0.78f, 0.28f, 1f), 0f, 0.8f, 4.5f, 0.16f, 1f, 24f, 90);
        clippings.transform.localPosition = new Vector3(0.9f, 0.5f, 0f);
        clippings.transform.localRotation = Quaternion.Euler(-35f, 90f, 0f);
    }

    private void BuildPorch()
    {
        GameObject post = Prop("PorchLamp", Porch.x, Porch.z + 0.6f, 180f, 1.35f, 0.4f);
        var hang = new GameObject("Porch bulb").transform;
        hang.SetParent(transform, false);
        hang.position = new Vector3(Porch.x, Storybook.HeightAt(Porch.x, Porch.z) + (post != null ? 3.0f : 2.4f), Porch.z);
        bulbOn = PowerUpSpawner.Glow(new Color(1f, 0.9f, 0.55f, 1f), 1.4f);
        bulbOff = PowerUpSpawner.Glow(new Color(0.75f, 0.72f, 0.65f, 0.7f), 0.2f);
        bulb = WorldBits.Ball(hang, Vector3.zero, 0.55f, bulbOff).GetComponent<Renderer>();
        porchLamp = AddLamp(hang, Vector3.down, 0f, Color.white);
        porchChange = Time.time + 9f;
        // Warm windows, and little lights along the path.
        foreach (float x in new[] { -9f, 13f })
        {
            var w = new GameObject("Window light").transform;
            w.SetParent(transform, false);
            w.position = new Vector3(x, 2f, 24f);
            AddLamp(w, Vector3.zero, 9f, new Color(0.9f, 0.62f, 0.32f));
        }
        for (float z = -20f; z < 16f; z += 9f)
        {
            float x = PathX(z) + 1.7f;
            var l = new GameObject("Path light").transform;
            l.SetParent(transform, false);
            l.position = new Vector3(x, Storybook.HeightAt(x, z) + 0.45f, z);
            WorldBits.Ball(l, Vector3.zero, 0.26f, bulbOn);
            AddLamp(l, Vector3.up * 0.3f, 4f, new Color(0.75f, 0.62f, 0.34f));
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (mownPicture != null) Destroy(mownPicture);
    }

    private void ApplyMown()
    {
        var px = new Color32[mown.Length];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(mown[i], mown[i], mown[i], 255);
        mownPicture.SetPixels32(px);
        mownPicture.Apply(false);
        mownChanged = false;
        nextApply = Time.time + 0.12f;
    }

    // ------------------------------------------------------------ every frame

    private readonly Vector3[] hidAt = new Vector3[FrogState.Most];
    private readonly float[] hidFor = new float[FrogState.Most];

    protected override void Tick(float dt)
    {
        Regrow();
        foreach (Sprinkler s in sprinklers) Turn(s);
        DriveMower(dt);
        MindThePorch(dt);
    }

    // On a friend's screen: the host drives the mower, and the grass here is cut behind it.
    public override void Describe(Wire w) { w.Flag(PorchOn); }
    public override void Follow(Wire w)
    {
        bool on = w.Flag();
        if (on == PorchOn) return;
        PorchOn = on;
        LightPorch();
    }
    protected override void Watch(float dt)
    {
        Regrow();
        if (Mathf.Abs(mower.position.x) < 31f) Mow(mower.position, 1.7f);
    }

    private void Regrow()
    {
        // The grass grows back, slowly.
        if (Time.time >= nextGrow)
        {
            nextGrow = Time.time + 0.5f;
            for (int i = 0; i < mown.Length; i++) if (mown[i] > 0) mown[i] = (byte)Mathf.Max(0, mown[i] - 3);
            mownChanged = true;
        }
        if (mownChanged && Time.time >= nextApply) ApplyMown();
    }

    protected override void TickFrog(float dt)
    {
        // Sitting still in the tall grass hides you, but not for ever in one place.
        PlayerMovement move = Frogs.Now.Body;
        int me = Frogs.Now.Index;
        if (TallAt(Frog.position) && move != null && move.CurrentSpeed < 1.2f && !FrogUp)
        {
            if (FlatDistance(hidAt[me], Frog.position) > 3f) { hidAt[me] = Frog.position; hidFor[me] = 0f; }
            hidFor[me] += dt;
            if (hidFor[me] < 5f) HidingSpot.HideHere();
        }
        foreach (Sprinkler s in sprinklers) Spray(s);
    }

    private static void Turn(Sprinkler s)
    {
        float yaw = s.middle + Mathf.Sin(Time.time * 0.55f + s.phase) * s.sweep;
        s.head.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void Spray(Sprinkler s)
    {
        Vector3 to = Flat(Frog.position - s.head.position);
        if (Time.time < wetUntil[Frogs.Now.Index] || to.magnitude > JetReach || to.magnitude < 0.5f) return;
        if (Vector3.Angle(s.head.forward, to) > 11f) return;
        wetUntil[Frogs.Now.Index] = Time.time + 1.1f;
        Soakings++;
        Shove(s.head.forward * 7.5f, 0.42f);
        StoryPuffs.Land(Frog.position, 0.8f, 0.4f);
        AudioDirector.Play("Sprinkler", 0.8f);
        AudioDirector.Play("Splash", 0.4f);
        if (Soakings % 4 == 1) FrogEffects.Say("Sprinkler!");
        Controllers.Rumble(0.3f, 0.3f, 0.15f);
    }

    private const float MowerLeft = -31f, MowerRight = 31f;

    private void DriveMower(float dt)
    {
        if (!mowing)
        {
            mowerWait -= dt;
            if (lane == null && mowerWait < 1.7f)
            {
                // Pick a stripe: often the one the frog is in.
                mowerZ = Random.value < 0.6f ? Mathf.Clamp(Frogs.Any().Position.z + Random.Range(-2f, 2f), -20f, 14f) : Random.Range(-20f, 14f);
                foreach (Sprinkler s in sprinklers) if (Mathf.Abs(s.head.position.z - mowerZ) < 1.9f) mowerZ = s.head.position.z + 2.4f;
                mowerDir = Random.value < 0.5f ? 1f : -1f;
                float y = Storybook.BaseWater + 0.24f;
                lane = WorldBits.Stripe(transform, new Vector3(MowerLeft, y, mowerZ), new Vector3(MowerRight, y, mowerZ), 2.9f, new Color(1f, 0.35f, 0.2f, 0.22f));
                AudioDirector.Play("Mower", 0.8f);
                FrogEffects.Say("Lawnmower! Get out of its stripe!");
            }
            if (mowerWait > 0f) return;
            mowing = true;
            mowerAt = mowerDir > 0f ? MowerLeft - 4f : MowerRight + 4f;
        }
        float speed = WorldBits.Hard(5f, 6.2f, 7.5f);
        mowerAt += mowerDir * speed * dt;
        var at = new Vector3(mowerAt, 0f, mowerZ);
        at.y = Storybook.HeightAt(Mathf.Clamp(at.x, -40f, 40f), at.z) + 0.02f + Mathf.Abs(Mathf.Sin(Time.time * 23f)) * 0.03f;
        mower.position = at;
        mower.rotation = Quaternion.Euler(0f, mowerDir > 0f ? 90f : -90f, 0f);
        foreach (Transform w in wheels) if (w != null) w.Rotate(speed * dt * 160f, 0f, 0f, Space.Self);
        bool cutting = Mathf.Abs(mowerAt) < 31f;
        var emission = clippings.emission;
        emission.rateOverTime = cutting ? 60f : 0f;
        if (cutting) Mow(at, 1.7f);
        if (lane != null && Mathf.Abs(mowerAt) > 30f && Mathf.Sign(mowerAt) == mowerDir) { Destroy(lane.gameObject); lane = null; }
        if (mowerDir * mowerAt > 38f)
        {
            mowing = false;
            mower.position = new Vector3(-60f, 1f, 0f);
            mowerWait = WorldBits.Hard(10f, 7f, 4.5f) + Random.Range(0f, 3f);
        }
    }

    // For the play tests: send the mower along a stripe now.
    public void MowNow(float z) { mowerZ = z; mowerDir = 1f; mowerAt = MowerLeft - 4f; mowing = true; }

    private void MindThePorch(float dt)
    {
        if (Time.time >= porchChange) SetPorch(!PorchOn);
        // Flies on their way to have a look.
        if (gathering.Count == 0) return;
        foreach (KeyValuePair<GameObject, Vector3> g in new List<KeyValuePair<GameObject, Vector3>>(gathering))
        {
            if (g.Key == null || !g.Key.activeInHierarchy) { gathering.Remove(g.Key); continue; }
            Vector3 p = Vector3.MoveTowards(g.Key.transform.position, g.Value, 8f * dt);
            g.Key.transform.position = p;
            if ((p - g.Value).sqrMagnitude < 0.05f) gathering.Remove(g.Key);
        }
    }

    private void LightPorch()
    {
        bulb.sharedMaterial = PorchOn ? bulbOn : bulbOff;
        SetLamp(porchLamp, PorchOn ? 15f : 0f, new Color(1.5f, 1.15f, 0.6f));
    }

    public void SetPorch(bool on)
    {
        PorchOn = on;
        porchChange = Time.time + (on ? 13f : 14f);
        LightPorch();
        AudioDirector.Play("LampOn", 0.8f);
        gathering.Clear();
        if (!on) return;
        FrogEffects.Say("The porch light's on! Flies love it");
        int n = 0;
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || n >= 10) continue;
            if (FlatDistance(fly.transform.position, Porch) < 6f) continue;
            float a = n * 2.4f, r = 1.6f + 0.45f * n;
            var to = new Vector3(Porch.x + Mathf.Cos(a) * r, 0f, Porch.z - 3.5f + Mathf.Sin(a) * r * 0.7f);
            to.z = Mathf.Min(to.z, 23.5f);
            to.y = PowerUpSpawner.GroundHeight(to) + 1f;
            gathering[fly] = to;
            n++;
        }
    }

    public override FlyKind.Type FlyRoll(float roll)
    {
        return roll < 0.10f ? FlyKind.Type.Bee : roll < 0.45f ? FlyKind.Type.Firefly : FlyKind.Type.Fly;
    }

    public override Vector3 FlySpot() { return new Vector3(Random.Range(-30f, 30f), 0f, Random.Range(-23f, 17f)); }
}
