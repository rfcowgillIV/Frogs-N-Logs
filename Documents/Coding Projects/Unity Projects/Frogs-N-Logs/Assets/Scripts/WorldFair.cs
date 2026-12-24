using System.Collections.Generic;
using UnityEngine;

// WorldFair (added Dec 2026): Level 14, the County Fair. He made it home, and the whole pond has
// thrown a party. Sixty seconds, three times the flies, and nothing that bites:
//
//   Balloons      pop them for an extra fly
//   Teacups       spin you round and fling you off
//   Popcorn       bouncy
//   Fireworks     because why not
//
// Then the credits roll. Take a bow, frog.
public class WorldFair : World
{
    public const float Seconds = 60f;
    protected override Vector2 Size { get { return new Vector2(28f, 22f); } }
    protected override Vector3 StartSpot { get { return new Vector3(0f, 0f, -15f); } }
    protected override bool EagleHunts { get { return false; } }
    public override float Ground(float x, float z) { return 0.10f; }

    // Sawdust paths (Paint_Fair is drawn to match).
    public override float Grass(float x, float z)
    {
        if (Mathf.Abs(x) < 2.6f || Mathf.Abs(z + 2f) < 2.4f) return 0f;
        foreach (Vector3 c in Cups) if ((new Vector2(x, z) - new Vector2(c.x, c.y)).magnitude < c.z + 0.6f) return 0f;
        return z > 15f ? 0f : 0.9f;
    }

    private static readonly Vector3[] Cups = { new Vector3(-13f, 6.5f, 3f), new Vector3(13f, 6.5f, 3f), new Vector3(-13f, -11f, 2.6f) };

    // The booths (FairGames.cs) are set up in the middle of the same fair, with the rides packed away.
    protected virtual bool Rides { get { return true; } }

    private float left = Seconds;
    private bool done;
    public float SecondsLeft { get { return left; } set { left = value; } }
    private Transform wheel;
    private readonly List<Transform> gondolas = new List<Transform>();
    private class Balloon { public Transform at; public float speed, sway; }
    private readonly List<Balloon> balloons = new List<Balloon>();
    private ParticleSystem rockets;
    private float nextRocket;
    private readonly List<Transform> bulbs = new List<Transform>();
    private Material[] bulbColours;
    public static int Popped { get; private set; }

    public override string GoalText { get { return done ? "What a night!" : Mathf.CeilToInt(left) + "s of party left!"; } }
    public override int Flies(int usual) { return usual * 3; }

    protected override void Build()
    {
        Popped = 0;
        left = Seconds;
        WorldBits.GroundPicture("Paint_Fair");
        Color[] hues = { new Color(1f, 0.36f, 0.36f), new Color(1f, 0.82f, 0.26f), new Color(0.36f, 0.78f, 1f), new Color(0.52f, 0.95f, 0.45f), new Color(1f, 0.55f, 0.88f) };
        bulbColours = new Material[hues.Length];
        for (int i = 0; i < hues.Length; i++) bulbColours[i] = PowerUpSpawner.Glow(hues[i], 1.3f);

        // The Ferris wheel, turning over everything at the back.
        GameObject big = Prop("FerrisWheel", 0f, 23.5f, 180f, 3.1f);
        if (big != null)
        {
            wheel = big.transform.Find("Rig/Wheel");
            for (int i = 0; i < 8 && wheel != null; i++)
            {
                GameObject g = StoryModel.Build("Gondola", big.transform, 0.35f);
                if (g == null) break;
                WorldBits.Paint(g, hues[i % hues.Length]);
                gondolas.Add(g.transform);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            GameObject tent = Prop("Tent", i == 0 ? -21f : i == 1 ? 21f : -24f, i == 2 ? -4f : 16.5f, i == 2 ? 90f : 180f, 2.0f, 2.8f);
            WorldBits.Paint(tent, hues[i * 2 % hues.Length]);
        }
        // Teacups you can ride.
        for (int i = 0; i < Cups.Length && Rides; i++)
        {
            var go = new GameObject("Teacup ride");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(Cups[i].x, Storybook.HeightAt(Cups[i].x, Cups[i].y), Cups[i].y);
            var p = go.AddComponent<Platform>();
            p.Half = Vector2.one * Cups[i].z;
            p.Top = 0.24f;
            p.Spin = i % 2 == 0 ? 85f : -105f;
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(Cups[i].z * 2f, 0.12f, Cups[i].z * 2f);
            disc.transform.localPosition = Vector3.up * 0.12f;
            disc.GetComponent<Renderer>().sharedMaterial = StoryModel.Inked(hues[(i + 2) % hues.Length] * 0.85f, 0.3f);
            for (int k = 0; k < 4; k++)
            {
                GameObject cup = StoryModel.Build("TeaCup", go.transform, 0.5f);
                if (cup == null) break;
                float a = k * Mathf.PI / 2f;
                cup.transform.localPosition = new Vector3(Mathf.Cos(a), 0.12f / Cups[i].z, Mathf.Sin(a)) * Cups[i].z * 0.72f;
                cup.transform.localScale = Vector3.one * 0.72f;
                WorldBits.Paint(cup, hues[(i + k) % hues.Length]);
            }
            spinners.Add(p);
        }
        foreach (Vector2 c in new[] { new Vector2(-6f, 9f), new Vector2(7f, 11f), new Vector2(20f, -3f), new Vector2(-20f, 3f), new Vector2(8f, -9f), new Vector2(-6f, -16f) })
        {
            GameObject candy = Prop("CottonCandy", c.x, c.y, Range(0f, 360f), 1.5f, 0.4f);
            WorldBits.Paint(candy, c.x > 0f ? new Color(1f, 0.62f, 0.82f) : new Color(0.60f, 0.86f, 1f));
        }
        if (Rides) foreach (Vector2 c in new[] { new Vector2(6f, 3.5f), new Vector2(-7f, 1.5f), new Vector2(15f, -12f), new Vector2(-18f, -8f), new Vector2(19f, 9f) }) Popcorn(c.x, c.y);

        // Strings of lights between posts.
        var posts = new List<Vector3>();
        for (int i = 0; i < 10; i++)
        {
            float x = -27f + (i % 5) * 13.5f, z = i < 5 ? 13.5f : -19.5f;
            posts.Add(new Vector3(x, Storybook.HeightAt(x, z) + 3.6f, z));
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(transform, false);
            pole.transform.position = new Vector3(x, Storybook.HeightAt(x, z) + 1.8f, z);
            pole.transform.localScale = new Vector3(0.14f, 1.8f, 0.14f);
            pole.GetComponent<Renderer>().sharedMaterial = StoryModel.Inked(new Color(0.85f, 0.75f, 0.60f), 0.1f);
        }
        for (int i = 0; i < posts.Count; i++)
        {
            if (i % 5 == 4) continue;
            for (int k = 1; k < 9; k++)
            {
                float t = k / 9f;
                Vector3 p = Vector3.Lerp(posts[i], posts[i + 1], t) + Vector3.down * 0.9f * 4f * t * (1f - t);
                bulbs.Add(WorldBits.Ball(transform, p, 0.30f, bulbColours[(i + k) % bulbColours.Length]).transform);
                OnlineScenery.StillLife.Add(bulbs[bulbs.Count - 1]); // (they twinkle by themselves: Twinkle)
            }
            var l = new GameObject("String light").transform;
            l.SetParent(transform, false);
            l.position = Vector3.Lerp(posts[i], posts[i + 1], 0.5f) + Vector3.down * 2f;
            AddLamp(l, Vector3.zero, 10f, new Color(0.95f, 0.72f, 0.42f));
        }
        for (int i = 0; i < Cups.Length && Rides; i++)
        {
            var l = new GameObject("Ride light").transform;
            l.SetParent(transform, false);
            l.position = new Vector3(Cups[i].x, 2.4f, Cups[i].y);
            AddLamp(l, Vector3.zero, 8f, hues[(i + 1) % hues.Length]);
        }
        var glow = new GameObject("Wheel light").transform;
        glow.SetParent(transform, false);
        glow.position = new Vector3(0f, 5f, 20f);
        AddLamp(glow, Vector3.zero, 17f, new Color(1f, 0.70f, 0.90f));

        for (int i = 0; i < 18; i++)
        {
            GameObject b = StoryModel.Build("Balloon", transform, 0.8f);
            if (b == null) break;
            WorldBits.Paint(b, hues[i % hues.Length]);
            var balloon = new Balloon { at = b.transform, speed = Range(0.35f, 0.7f), sway = Range(0f, 6f) };
            balloons.Add(balloon);
            Release(balloon);
            b.transform.position += Vector3.up * Range(0f, 3f);
        }
        string[] trees = { "CommonTree_1", "CommonTree_2", "CommonTree_3" };
        for (int i = 0; i < 40; i++)
        {
            float a = i * 6.283f / 40f;
            if (!Rides && Mathf.Sin(a) < -0.3f) continue; // (the fair games look in from here)
            Plant(trees[i % 3], Mathf.Clamp(Mathf.Cos(a) * 46f, -34f, 34f), Mathf.Clamp(Mathf.Sin(a) * 40f, -28f, 36f), Range(0.9f, 1.3f));
        }
        rockets = WorldBits.Stream(transform, "Fireworks", Color.white, 0f, 1.2f, 6f, 0.42f, 0.35f, 180f, 500);
        var shape = rockets.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;
        nextRocket = Time.time + 2f;
    }

    private readonly List<Platform> spinners = new List<Platform>();

    private void Popcorn(float x, float z)
    {
        BouncePad pad = BouncePad.Create(new Vector3(x, Storybook.HeightAt(x, z), z), transform);
        GameObject tub = StoryModel.Build("Popcorn", pad.transform, 0.2f);
        if (tub == null) return;
        // (a bouncy tub of popcorn instead of a mushroom)
        for (int i = 0; i < pad.transform.childCount; i++)
        {
            GameObject child = pad.transform.GetChild(i).gameObject;
            if (child != tub) foreach (Renderer r in child.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }
        tub.transform.localScale = Vector3.one * 1.5f;
    }

    private void Release(Balloon b)
    {
        float x = Random.Range(-24f, 24f), z = Random.Range(-19f, 12f);
        if (!Rides) { x = Random.Range(11f, 24f) * (Random.value < 0.5f ? -1f : 1f); z = Random.Range(3f, 14f); } // (a fair game: not in front of the camera)
        b.at.position = new Vector3(x, Storybook.HeightAt(x, z) + 0.6f, z);
    }

    protected override void Tick(float dt)
    {
        foreach (Platform p in spinners) p.transform.Rotate(0f, p.Spin * dt, 0f);
        if (wheel != null)
        {
            wheel.localRotation *= Quaternion.Euler(0f, 0f, 14f * dt);
            for (int i = 0; i < gondolas.Count; i++)
            {
                float a = i * Mathf.PI / 4f;
                gondolas[i].position = wheel.TransformPoint(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 2.05f);
            }
        }
        Twinkle();
        foreach (Balloon b in balloons)
        {
            b.sway += dt;
            Vector3 p = b.at.position + new Vector3(Mathf.Sin(b.sway * 1.3f) * 0.3f, b.speed, Mathf.Cos(b.sway) * 0.2f) * dt;
            b.at.position = p;
            b.at.rotation = Quaternion.Euler(Mathf.Sin(b.sway * 1.7f) * 7f, 0f, Mathf.Cos(b.sway * 1.4f) * 7f);
            float up = p.y - Storybook.HeightAt(p.x, p.z);
            if (up > 9f) { Release(b); continue; }
            if (!Rides) continue;
            FrogState f = Frogs.Nearest(p) ?? Frogs.One;
            float reach;
            using (Frogs.TurnOf(f)) reach = 3.2f + PlayerMovement.JumpLift;
            if (up > reach || FlatDistance(p, f.Position) > 1.15f) continue;
            Popped++;
            using (Frogs.TurnOf(f)) Frogs.Eat(1);
            AudioDirector.Play("BalloonPop", 0.7f);
            Burst(p + Vector3.up * 0.8f, bulbColours[Popped % bulbColours.Length].GetColor("_Color"), 14, 0.4f);
            Release(b);
        }
        if (Time.time > nextRocket)
        {
            nextRocket = Time.time + (left < 8f ? 0.35f : Random.Range(1.2f, 2.6f)) * (Rides ? 1f : 3f);
            Vector3 at = Frogs.Middle + new Vector3(Random.Range(-13f, 13f), Random.Range(4f, 7f), Random.Range(5f, 13f));
            Burst(at, Color.HSVToRGB(Random.value, 0.65f, 1f), 46, 1f);
            AudioDirector.Play("Firework", 0.45f);
        }
        if (done || !Rides) return;
        left -= dt;
        if (left > 0f) return;
        done = true;
        FrogEffects.Say("What a night!");
        if (LevelManager.Instance != null) LevelManager.Instance.FinishGame();
    }

    private void Twinkle()
    {
        for (int i = 0; i < bulbs.Count; i++) bulbs[i].localScale = Vector3.one * (0.26f + 0.10f * Mathf.Max(0f, Mathf.Sin(Time.time * 4f + i * 0.9f)));
    }

    // On a friend's screen the bulbs twinkle by themselves.
    protected override void Watch(float dt) { Twinkle(); }

    public override void Hear(int what, Wire w)
    {
        if (what != 0) return;
        Vector3 at = w.Place();
        Color c = w.Hue();
        Burst(at, c, Mathf.Min(w.U8(), 60), w.Half());
    }

    protected void Burst(Vector3 at, Color color, int sparks, float power)
    {
        Online.Odd(0, w => w.Place(at).Hue(color).U8(sparks).Half(power)); // (friends see it too)
        for (int i = 0; i < sparks; i++)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = Random.onUnitSphere * 6f * power * Random.Range(0.6f, 1f),
                startColor = Color.Lerp(color, Color.white, Random.value * 0.4f),
                startLifetime = Random.Range(0.6f, 1.3f) * Mathf.Lerp(0.6f, 1f, power),
                startSize = Random.Range(0.16f, 0.36f),
            };
            rockets.Emit(p, 1);
        }
    }

    public override FlyKind.Type FlyRoll(float roll) { return roll < 0.4f ? FlyKind.Type.Firefly : roll < 0.6f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }
    public override Vector3 FlySpot() { return new Vector3(Random.Range(-26f, 26f), 0f, Random.Range(-20f, 13f)); }
}
