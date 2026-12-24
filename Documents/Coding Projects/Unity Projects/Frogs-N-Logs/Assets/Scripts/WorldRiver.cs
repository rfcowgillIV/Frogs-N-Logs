using System.Collections.Generic;
using UnityEngine;

// WorldRiver (added Dec 2026): Level 7, River Run. The snow has melted and the pond has become a
// river. Logs and slabs of ice drift down it in lanes, and for once the frog can ride them:
//
//   Logs   start to roll after a few seconds, and then tip you in. They come back up again.
//   Ice    melts under you, a little faster each second.
//   Water  sweeps you downstream, and wading against it is slow work.
//   The waterfall at the far end washes you back to the start, three flies poorer.
//
// At last: Frogs ON Logs.
public class WorldRiver : World
{
    public const float FallsAt = 40f;       // x of the edge
    private const float Current = 2.3f;
    private const float Bank = 10.2f;       // half the river's width

    protected override Vector2 Size { get { return new Vector2(45f, 20f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-36f, 0f, Middle(-36f) - Bank - 2.6f); } }

    public static float Middle(float x) { return 2.6f * Mathf.Sin(x * 0.075f + 0.6f); }
    private static Vector3 Along(float x)
    {
        return new Vector3(1f, 0f, 2.6f * 0.075f * Mathf.Cos(x * 0.075f + 0.6f)).normalized;
    }

    public override float Ground(float x, float z)
    {
        float d = Mathf.Abs(z - Middle(x)) + (Mathf.PerlinNoise(x * 0.31f + 5f, z * 0.31f + 9f) - 0.5f) * 1.6f;
        float h = Mathf.Lerp(-0.42f, 0.10f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Bank - 1.4f, Bank + 0.5f, d)));
        return h + 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Bank + 5f, Bank + 16f, d)) + 0.03f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f);
    }

    public override float Grass(float x, float z) { return Snowy(x, z) ? 0f : 1f; }
    private static bool Snowy(float x, float z) { return Mathf.PerlinNoise(x * 0.12f + 3f, z * 0.12f + 8f) > 0.66f; }

    private readonly List<Drifter> drifters = new List<Drifter>();
    private Transform mist;
    private readonly float[] washed = { -10f, -10f, -10f, -10f };
    private float lastHint = -30f;
    public static int Washes { get; private set; }

    protected override void Build()
    {
        Washes = 0;
        Shader.SetGlobalVector("_FrogsFlow", new Vector4(Current, 0f, FallsAt, 1f));
        // Lanes: distance from the middle, speed, spacing, and what floats there.
        float[] lane = { -7.4f, -3.8f, 0f, 3.7f, 7.3f }, speed = { 1.7f, 2.6f, 2.1f, 3.0f, 1.9f }, gap = { 9.5f, 11.5f, 9f, 12.5f, 10f };
        for (int l = 0; l < lane.Length; l++)
        {
            int n = Mathf.FloorToInt((FallsAt + 7f + 48f) / gap[l]);
            for (int i = 0; i < n; i++)
            {
                bool ice = (i + l * 2) % 4 == 3;
                Drifter d = Drifter.Create(transform, ice, lane[l] + Range(-0.5f, 0.5f), speed[l], -48f + i * gap[l] + Range(-1f, 1f), Range(0.92f, 1.15f), Range(-9f, 9f));
                drifters.Add(d);
            }
        }
        // Boulders at the edges of the stream, trees and flowers on the banks, the last of the snow.
        for (int i = 0; i < 14; i++)
        {
            float x = Range(-44f, 44f), side = i % 2 == 0 ? 1f : -1f;
            Plant("Rock_Medium_" + (1 + i % 3), x, Middle(x) + side * (Bank + Range(-0.4f, 0.9f)), Range(0.8f, 1.5f), true);
        }
        string[] trees = { "Pine_1", "Pine_2", "CommonTree_1", "Pine_1", "CommonTree_3" };
        for (int i = 0; i < 46; i++)
        {
            float x = Range(-49f, 49f), side = i % 2 == 0 ? 1f : -1f, z = Middle(x) + side * Range(Bank + 8.2f, Bank + 15f);
            Plant(trees[i % trees.Length], x, z, Range(0.8f, 1.25f), Mathf.Abs(z) < 19f);
        }
        string[] small = { "Bush_Common", "Bush_Common_Flowers", "Grass_Common_Tall", "Grass_Common_Tall", "Mushroom_Common" };
        for (int i = 0; i < 40; i++)
        {
            float x = Range(-45f, 45f), side = i % 2 == 0 ? 1f : -1f;
            Plant(small[i % small.Length], x, Middle(x) + side * Range(Bank + 1.6f, Bank + 7f), Range(0.55f, 0.95f));
        }
        Snow();
        // Reeds to hide in on both banks.
        for (int i = 0; i < 6; i++)
        {
            float x = -30f + i * 12f, side = i % 2 == 0 ? 1f : -1f;
            HidingSpot.Create(new Vector3(x, Storybook.HeightAt(x, Middle(x) + side * (Bank + 3f)), Middle(x) + side * (Bank + 3f)), transform);
        }
        BuildFalls();
    }

    // Patches of old snow: flat white mounds.
    private void Snow()
    {
        for (int i = 0; i < 90; i++)
        {
            float x = Range(-46f, 46f), z = Range(-22f, 22f);
            if (!Snowy(x, z) || Mathf.Abs(z - Middle(x)) < Bank + 1.4f) continue;
            GameObject heap = StoryModel.Build("SnowHeap", transform, 0.1f);
            if (heap == null) return;
            heap.name = "Old snow";
            float s = Range(1.6f, 3.4f);
            heap.transform.position = new Vector3(x, Storybook.HeightAt(x, z) - 0.02f, z);
            heap.transform.localScale = new Vector3(s * 0.5f, Range(0.9f, 1.4f), s * 0.5f);
            heap.transform.rotation = Quaternion.Euler(0f, Range(0f, 180f), 0f);
        }
    }

    // A wall of spray where the river goes over the edge.
    private void BuildFalls()
    {
        mist = new GameObject("Waterfall mist").transform;
        mist.SetParent(transform, false);
        mist.position = new Vector3(FallsAt + 4.5f, Storybook.BaseWater + 0.4f, Middle(FallsAt));
        var ps = mist.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 5f);
        main.startColor = new Color(0.95f, 0.99f, 1f, 0.42f);
        main.maxParticles = 220;
        main.prewarm = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = GraphicsManager.ActiveTier == GraphicsTier.Low ? 35f : 80f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(6f, 0.6f, Bank * 2.3f);
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.scale = new Vector3(6f, Bank * 2.3f, 0.6f);
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var r = mist.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Storybook.SoftDot();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // (Robots keep well back from the edge.)
    public override Vector3 Caution(Vector3 at) { return at.x > FallsAt - 14f ? Vector3.left * 2.5f * Mathf.InverseLerp(FallsAt - 14f, FallsAt - 6f, at.x) : Vector3.zero; }

    private bool InStream(Vector3 at) { return Storybook.HeightAt(at.x, at.z) < Biome.WaterLevel - 0.10f; }

    protected override Vector3 OpenPush(Vector3 at)
    {
        bool wet = InStream(at);
        SpeedFactor = wet ? 0.62f : 1f;
        if (!wet) return Vector3.zero;
        // Faster and faster towards the edge.
        float pull = Current * (1f + 1.2f * Mathf.InverseLerp(FallsAt - 14f, FallsAt - 2f, at.x));
        return Along(at.x) * pull;
    }

    protected override void Tick(float dt)
    {
        foreach (Drifter d in drifters) d.Drift(dt);
    }

    protected override void TickFrog(float dt)
    {
        if (Standing != null) SpeedFactor = 1f;
        Vector3 at = Frog.position;
        if (at.x > FallsAt - 0.5f && InStream(at) && !FrogUp && Time.time - washed[Frogs.Now.Index] > 2f) OverTheFalls();
        else if (at.x > FallsAt - 13f && InStream(at) && Time.time - lastHint > 20f)
        {
            lastHint = Time.time;
            FrogEffects.Say("Waterfall ahead! Hop back upstream!");
        }
    }

    // Down he goes, round and round, and comes up spluttering where he started.
    public void OverTheFalls()
    {
        washed[Frogs.Now.Index] = Time.time;
        Washes++;
        AudioDirector.Play("Splash", 1f);
        StoryPuffs.Land(Frog.position, 1.4f, 0.8f);
        Lose(3, "Over the falls! -3 flies");
        if (FrogsUI.Instance != null) FrogsUI.Instance.WashOver(new Color(0.75f, 0.93f, 1f));
        PlaceFrog(Party.BackWithFriends(StartSpot));
        FrogEffects.InvulnerableUntil = Time.time + 2.5f;
        PlayerMovement.StuckUntil = Time.time + 0.5f;
    }

    // Rings round the nearest logs.
    public override void Ripple(Storybook book)
    {
        foreach (Drifter d in drifters)
            if (d.Solid && FlatDistance(d.transform.position, Near(d.transform.position).position) < 7f) book.Press(d.transform.position, 1.6f);
    }

    public override Vector3 FlySpot()
    {
        float x = Random.Range(-40f, FallsAt - 5f);
        // Mostly over the water: that's what the logs are for.
        float off = Random.value < 0.78f ? Random.Range(-Bank + 1f, Bank - 1f) : (Random.value < 0.5f ? -1f : 1f) * Random.Range(Bank + 1f, Bank + 5f);
        return new Vector3(x, 0f, Middle(x) + off);
    }

    // ------------------------------------------------------------ things that float

    public class Drifter : Platform
    {
        private bool ice;
        private float lane, speed, x, size, slant, ridden, sunkAt = -10f, roll, bob, phase;
        private Transform model;
        private bool warned;
        public const float RollAfter = 3.4f, TipAfter = 5.4f;   // seconds
        public const float MeltSeconds = 4.2f;
        public float Ridden { get { return ridden; } }

        public static Drifter Create(Transform parent, bool ice, float lane, float speed, float x, float size, float slant)
        {
            var go = new GameObject(ice ? "Ice slab" : "River log");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<Drifter>();
            d.ice = ice; d.lane = lane; d.speed = speed; d.x = x; d.size = size; d.slant = slant;
            d.phase = Random.value * 6.28f;
            GameObject m = StoryModel.Build(ice ? "IceFloe" : "RiverLog", go.transform, ice ? 0.5f : 0.05f);
            if (m == null)
            {
                m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(go.transform, false);
                m.transform.localScale = ice ? new Vector3(2.4f, 0.3f, 2.4f) : new Vector3(4.6f, 0.8f, 0.9f);
            }
            else m.transform.localScale = Vector3.one * (ice ? 1.15f : 1.12f) * size;
            d.model = m.transform;
            d.Round = ice;
            d.Half = ice ? new Vector2(1.35f * size, 1.35f * size) : new Vector2(2.55f * size, 0.62f * size);
            d.Top = ice ? 0.18f : 0.54f * size;
            d.Drift(0f);
            return d;
        }

        public void Drift(float dt)
        {
            x += speed * dt;
            if (x > FallsAt + 5f)
            {
                // Over the edge; a fresh one floats in upstream.
                x -= FallsAt + 5f + 50f;
                ridden = 0f; sunkAt = -10f; warned = false; Solid = true;
            }
            float since = Time.time - sunkAt;
            bool down = since < 2.4f;
            Solid = !down;
            // Not being ridden: it settles again.
            if (Time.time - lastRide > 0.3f) ridden = Mathf.Max(0f, ridden - dt * 1.2f);
            Vector3 way = Along(x);
            float dip = down ? Mathf.Sin(Mathf.Clamp01(since / 2.4f) * Mathf.PI) * 0.75f : 0f;
            bob = Mathf.Sin(Time.time * 1.5f + phase) * 0.035f - (Time.time - lastRide < 0.3f ? 0.05f : 0f);
            transform.position = new Vector3(x, Biome.WaterLevel + bob - dip + (ice ? 0.02f : 0.0f), Middle(x) + lane);
            transform.rotation = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up) * Quaternion.Euler(0f, slant, 0f);
            Velocity = way * speed;
            if (ice)
            {
                float left = Mathf.Clamp01(1f - ridden / MeltSeconds);
                float s = 1.15f * size * Mathf.Lerp(0.45f, 1f, left);
                model.localScale = new Vector3(s, 1.15f * size, s);
                Half = Vector2.one * 1.35f * size * Mathf.Lerp(0.45f, 1f, left);
            }
            else
            {
                float wobble = Mathf.InverseLerp(RollAfter - 0.6f, TipAfter, ridden);
                if (ridden > RollAfter) roll += dt * Mathf.Lerp(60f, 380f, wobble);
                else roll = Mathf.LerpAngle(roll, 0f, dt * 3f);
                model.localRotation = Quaternion.Euler(roll + Mathf.Sin(Time.time * 9f) * 9f * (ridden > 1.8f ? Mathf.Min(1f, wobble + 0.25f) : 0f), 0f, 0f);
            }
        }

        private float lastRide = -10f;

        public override void Stood(float dt)
        {
            lastRide = Time.time;
            ridden += dt;
            if (ice)
            {
                if (ridden < MeltSeconds) return;
            }
            else
            {
                if (ridden > RollAfter && !warned) { warned = true; AudioDirector.Play("Creak", 0.9f); }
                if (ridden < TipAfter) return;
            }
            sunkAt = Time.time;
            ridden = 0f;
            warned = false;
            Solid = false;
            AudioDirector.Play("Splash", 0.7f);
            StoryPuffs.Land(transform.position, 1f, 0.8f);
            FrogEffects.Say(ice ? "It melted!" : "The log rolled over!");
        }
    }
}
