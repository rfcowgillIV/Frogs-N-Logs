using UnityEngine;

// StoryPuffs (added Dec 2026): little bursts that make the world feel solid - bits of grass
// where the frog lands, splashes in the ponds, dust behind the rolling logs, snow in Winter and
// leaves in Autumn. Two shared particle systems, so they cost next to nothing.
public static class StoryPuffs
{
    private static ParticleSystem bits, dust;

    private static ParticleSystem Make(string name, float gravity, int max)
    {
        var go = new GameObject(name);
        if (Storybook.Instance != null) go.transform.SetParent(Storybook.Instance.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        main.maxParticles = max;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, gravity > 0f
            ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0f))
            : new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(1f, 1.6f)));
        if (gravity <= 0f)
        {
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Storybook.SoftDot();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    private static Color BitColor()
    {
        switch (Biome.Current)
        {
            case 2: return new Color(0.45f, 0.58f, 0.24f);
            case 3: return new Color(0.35f, 0.55f, 0.42f);
            case 5: return Random.value < 0.5f ? new Color(0.92f, 0.52f, 0.16f) : new Color(0.80f, 0.32f, 0.12f);
            case 6: return new Color(0.96f, 0.98f, 1f);
            case WorldStyles.Street: return new Color(0.80f, 0.90f, 1f);
            case WorldStyles.Desert: return new Color(0.94f, 0.80f, 0.52f);
            case WorldStyles.Cave: return new Color(0.42f, 0.48f, 0.62f);
            case WorldStyles.UnderPond: return new Color(0.85f, 1f, 1f);
            default: return Random.value < 0.5f ? new Color(0.55f, 0.75f, 0.24f) : new Color(0.72f, 0.80f, 0.36f);
        }
    }

    // Something lands (or a log rolls) here. "force" is about 0.3 for a hop and 1 for a big jump.
    public static void Land(Vector3 at, float force, float radius = 0.35f)
    {
        Online.Puffed(Online.Puff.Land, at, force, radius); // (friends see it too)
        if (Time.timeScale == 0f || Storybook.Instance == null) return;
        if (bits == null) bits = Make("Splashes and grass", 0.9f, 160);
        float ground = PowerUpSpawner.GroundHeight(at);
        if (World.Active != null && World.Active.Standing != null) ground = World.Active.Standing.Height; // on a log or a leaf
        bool wet = ground < Biome.WaterLevel - 0.03f && Biome.Current != 6 && Biome.Current != WorldStyles.UnderPond;
        at.y = wet ? Biome.WaterLevel + 0.03f : ground + 0.05f;
        int n = Mathf.RoundToInt((wet ? 13f : 7f) * force) + 1;
        for (int i = 0; i < n; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float power = Random.Range(0.6f, 1.2f) * (0.5f + 0.5f * force);
            var p = new ParticleSystem.EmitParams
            {
                position = at + dir * radius * Random.Range(0.5f, 1f),
                velocity = dir * (wet ? 1.5f : 1.1f) * power + Vector3.up * (wet ? 3.1f : 1.9f) * power,
                startColor = wet ? new Color(0.80f, 0.95f, 1f, 0.95f) : BitColor(),
                startSize = Random.Range(0.06f, 0.13f) * (wet ? 1.25f : 1f),
                startLifetime = Random.Range(0.35f, 0.6f),
            };
            bits.Emit(p, 1);
        }
        if (!wet && force > 0.6f) using (Online.Hush()) Dust(at, Mathf.RoundToInt(4f * force), 0.5f);
    }

    public static void Dust(Vector3 at, int count, float size)
    {
        Online.Puffed(Online.Puff.Dust, at, count, size);
        if (Time.timeScale == 0f || Storybook.Instance == null) return;
        if (dust == null) dust = Make("Dust", 0f, 60);
        Color c = Biome.Current == 6 ? new Color(1f, 1f, 1f, 0.5f) : Biome.Current == 3 ? new Color(0.45f, 0.5f, 0.6f, 0.25f) : new Color(0.93f, 0.87f, 0.70f, 0.38f);
        for (int i = 0; i < count; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var p = new ParticleSystem.EmitParams
            {
                position = at + dir * 0.25f + Vector3.up * 0.08f,
                velocity = dir * Random.Range(0.3f, 0.8f) + Vector3.up * Random.Range(0.1f, 0.35f),
                startColor = c,
                startSize = size * Random.Range(0.7f, 1.2f),
                startLifetime = Random.Range(0.5f, 0.9f),
            };
            dust.Emit(p, 1);
        }
    }

    // A ring that sweeps outwards along the ground (Biscuit's bark, a bubble popping).
    public static void Ring(Vector3 at, float radius, Color color)
    {
        Online.Puffed(Online.Puff.Ring, at, radius, 0f, color);
        if (Time.timeScale == 0f || Storybook.Instance == null) return;
        if (dust == null) dust = Make("Dust", 0f, 60);
        var main = dust.main;
        if (main.maxParticles < 200) main.maxParticles = 200;
        const float seconds = 0.45f;
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            dust.Emit(new ParticleSystem.EmitParams
            {
                position = at + dir * 0.4f,
                velocity = dir * (radius - 0.4f) / seconds,
                startColor = color,
                startSize = 0.5f,
                startLifetime = seconds,
            }, 1);
        }
    }

    // Something's hiding here...
    public static void Twinkle(Vector3 at, int count)
    {
        Online.Puffed(Online.Puff.Twinkle, at, count);
        if (Time.timeScale == 0f || Storybook.Instance == null) return;
        if (dust == null) dust = Make("Dust", 0f, 60);
        for (int i = 0; i < count; i++)
        {
            dust.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitSphere * 0.45f,
                velocity = Vector3.up * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * 0.3f,
                startColor = new Color(1f, 0.95f, 0.55f, 1f),
                startSize = Random.Range(0.14f, 0.26f),
                startLifetime = Random.Range(0.7f, 1.2f),
            }, 1);
        }
    }

    public static void Hearts(Vector3 at, int count)
    {
        Online.Puffed(Online.Puff.Hearts, at, count);
        if (Time.timeScale == 0f || Storybook.Instance == null) return;
        if (dust == null) dust = Make("Dust", 0f, 60);
        for (int i = 0; i < count; i++)
        {
            dust.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitSphere * 0.4f,
                velocity = Vector3.up * Random.Range(0.8f, 1.6f) + Random.insideUnitSphere * 0.4f,
                startColor = Random.value < 0.6f ? new Color(1f, 0.45f, 0.58f, 1f) : new Color(1f, 0.78f, 0.84f, 1f),
                startSize = Random.Range(0.18f, 0.32f),
                startLifetime = Random.Range(0.8f, 1.3f),
            }, 1);
        }
    }

    // Hooray!
    public static void Confetti(Vector3 at, int count, float power = 1f)
    {
        Online.Puffed(Online.Puff.Confetti, at, count, power);
        if (Storybook.Instance == null) return;
        if (bits == null) bits = Make("Splashes and grass", 0.9f, 160);
        var main = bits.main;
        if (main.maxParticles < 500) main.maxParticles = 500;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 1.3f + 0.5f;
            bits.Emit(new ParticleSystem.EmitParams
            {
                position = at,
                velocity = dir * Random.Range(3f, 6.5f) * power,
                startColor = Color.HSVToRGB(Random.value, 0.62f, 1f),
                startSize = Random.Range(0.10f, 0.22f),
                startLifetime = Random.Range(0.9f, 1.6f),
            }, 1);
        }
    }

    // A pile of leaves goes flying.
    public static void Leaves(Vector3 at)
    {
        Online.Puffed(Online.Puff.Leaves, at);
        if (Storybook.Instance == null) return;
        if (bits == null) bits = Make("Splashes and grass", 0.9f, 160);
        Color[] colours = { new Color(0.95f, 0.52f, 0.16f), new Color(0.85f, 0.28f, 0.12f), new Color(0.97f, 0.72f, 0.20f) };
        for (int i = 0; i < 36; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.4f;
            var p = new ParticleSystem.EmitParams
            {
                position = at + new Vector3(dir.x, 0.2f, dir.z) * 0.7f,
                velocity = dir * Random.Range(2.2f, 4.2f),
                startColor = colours[i % 3],
                startSize = Random.Range(0.12f, 0.24f),
                startLifetime = Random.Range(0.6f, 1.1f),
            };
            bits.Emit(p, 1);
        }
    }
}
