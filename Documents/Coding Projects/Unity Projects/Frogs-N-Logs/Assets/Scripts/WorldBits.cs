using UnityEngine;
using UnityEngine.Rendering;

// WorldBits (added Dec 2026): small pieces the Chapter 2 places share - particle jets, warning
// stripes on the ground, and things that only show while they matter.
public static class WorldBits
{
    // A steady stream of soft dots (water from a sprinkler, bubbles from a vent, sand on the wind).
    public static ParticleSystem Stream(Transform parent, string name, Color color, float rate, float life, float speed, float size, float gravity, float spread, int max = 160)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life * 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.85f, speed * 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = rate * (GraphicsManager.ActiveTier == GraphicsTier.Low ? 0.5f : 1f);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = spread;
        shape.radius = 0.06f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Storybook.SoftDot();
        r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    // A strip of colour on the ground: something is about to come down here.
    public static LineRenderer Stripe(Transform parent, Vector3 from, Vector3 to, float width, Color color)
    {
        var go = new GameObject("Warning stripe");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lies flat
        var line = go.AddComponent<LineRenderer>();
        line.alignment = LineAlignment.TransformZ;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.sharedMaterial = PowerUpSpawner.Glow(color, 0f);
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        Online.Enter(Cast.Stripe, go);
        return line;
    }

    public static GameObject Ball(Transform parent, Vector3 local, float size, Material m)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(b.GetComponent<Collider>());
        b.transform.SetParent(parent, false);
        b.transform.localPosition = local;
        b.transform.localScale = Vector3.one * size;
        var r = b.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return b;
    }

    // Give a storybook model another colour (its masked parts, like a frog skin does).
    public static void Paint(GameObject go, Color color, float amount = 1f)
    {
        if (go == null) return;
        var block = new MaterialPropertyBlock();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(block);
            block.SetColor("_Recolor", new Color(color.r, color.g, color.b, amount));
            r.SetPropertyBlock(block);
        }
    }

    private static Texture2D picture;

    // A picture painted on the ground (Resources/Worlds), covering 100 x 100 m.
    public static void GroundPicture(string name)
    {
        var tex = Resources.Load<Texture2D>("Worlds/" + name);
        picture = tex; // (held on to, or the tidy-up after each level throws it away)
        if (tex != null) Shader.SetGlobalTexture("_FrogsPaint", tex);
        Shader.SetGlobalFloat("_FrogsPaintOn", tex != null ? 1f / 100f : 0f);
    }

    public static float Hard(float easy, float medium, float hard)
    {
        return GameSettings.Difficulty == Difficulty.Easy ? easy : GameSettings.Difficulty == Difficulty.Hard ? hard : medium;
    }
}
