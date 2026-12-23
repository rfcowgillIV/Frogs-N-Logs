using UnityEngine;
using UnityEngine.Rendering;

// GroundShadow (added Dec 2026): a soft bird-shaped shadow painted on the ground under something
// flying (the eagle: StoryEagle.cs, and the Great Owl). It shows on every graphics setting.
public class GroundShadow : MonoBehaviour
{
    public float Size = 4f;
    public float Strength = 0.5f;

    private Transform quad;
    private Material ink;

    public static GroundShadow Attach(GameObject flyer, string name, float size, float strength)
    {
        var s = flyer.AddComponent<GroundShadow>();
        s.Size = size;
        s.Strength = strength;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        s.ink = new Material(Resources.Load<Shader>("FrogsStoryOverlay")) { hideFlags = HideFlags.DontSave };
        s.ink.SetTexture("_BaseMap", Resources.Load<Texture2D>("Storybook/EagleShadow"));
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = s.ink;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        s.quad = go.transform;
        s.quad.SetParent(flyer.transform, false);
        // The real shadow would fall somewhere else and confuse things.
        foreach (Renderer body in flyer.GetComponentsInChildren<Renderer>(true))
            if (body.transform != s.quad) body.shadowCastingMode = ShadowCastingMode.Off;
        return s;
    }

    void OnDestroy() { if (ink != null) Destroy(ink); }

    void LateUpdate()
    {
        if (quad == null) return;
        Vector3 p = transform.position;
        p.y = Mathf.Max(PowerUpSpawner.GroundHeight(p), Biome.WaterLevel) + 0.09f;
        quad.position = p;
        Vector3 f = transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude > 0.001f) quad.rotation = Quaternion.LookRotation(Vector3.down, f.normalized);
        quad.localScale = Vector3.one * Size * (1f + 0.03f * Mathf.Sin(Time.time * 4f)) / Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
        ink.SetColor("_BaseColor", new Color(0.03f, 0.05f, 0.05f, Strength));
    }
}
