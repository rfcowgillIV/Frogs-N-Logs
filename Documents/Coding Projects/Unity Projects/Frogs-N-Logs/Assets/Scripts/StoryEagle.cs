using UnityEngine;
using UnityEngine.Rendering;

// StoryEagle (added Dec 2026): the eagle's shadow sweeps over the grass before the eagle does.
//
// While it's far away the eagle glides high up and its shadow is big and soft; as it closes in
// it swoops down and the shadow sharpens. The shadow is always exactly where the eagle can
// catch you, on every graphics setting (Low has no real shadows), so it's a fair warning too.
// Only the picture flies higher - where the bird is, and when it catches you, are unchanged.
public class StoryEagle : MonoBehaviour
{
    public const float GlideHeight = 1.9f;
    public static float Height { get; private set; }

    private Transform shadow;
    private Material ink;
    private float closeness;

    public static void Attach(BirdMovement bird)
    {
        if (bird != null && bird.GetComponent<StoryEagle>() == null) bird.gameObject.AddComponent<StoryEagle>();
    }

    void Start()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Eagle Shadow";
        Destroy(go.GetComponent<Collider>());
        ink = new Material(Resources.Load<Shader>("FrogsStoryOverlay")) { hideFlags = HideFlags.DontSave };
        ink.SetTexture("_BaseMap", Resources.Load<Texture2D>("Storybook/EagleShadow"));
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = ink;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        shadow = go.transform;
        shadow.SetParent(transform, false);
        foreach (Renderer body in GetComponentsInChildren<Renderer>())
            if (body.transform != shadow) body.shadowCastingMode = ShadowCastingMode.Off;
        Height = GlideHeight;
    }

    void OnDestroy() { if (ink != null) Destroy(ink); }

    void LateUpdate()
    {
        if (shadow == null) return;
        GameObject frog = SceneRefs.Player;
        float away = 99f;
        if (frog != null)
        {
            Vector3 d = frog.transform.position - transform.position;
            d.y = 0f;
            away = d.magnitude;
        }
        float want = BirdMovement.IsStunned ? 1f : Mathf.InverseLerp(9f, 2.5f, away);
        closeness = Mathf.MoveTowards(closeness, want, Time.deltaTime * 1.6f);
        Height = Mathf.Lerp(GlideHeight, 0f, Mathf.SmoothStep(0f, 1f, closeness));

        Vector3 p = transform.position;
        p.y = Mathf.Max(PowerUpSpawner.GroundHeight(p), Biome.WaterLevel) + 0.09f;
        shadow.position = p;
        Vector3 f = transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude > 0.001f) shadow.rotation = Quaternion.LookRotation(Vector3.down, f.normalized);
        float size = Mathf.Lerp(4.6f, 3.0f, closeness) * (1f + 0.03f * Mathf.Sin(Time.time * 4f));
        Vector3 s = transform.lossyScale;
        shadow.localScale = Vector3.one * size / Mathf.Max(Mathf.Abs(s.x), 0.0001f);
        ink.SetColor("_BaseColor", new Color(0.03f, 0.05f, 0.05f, Mathf.Lerp(0.34f, 0.60f, closeness)));
    }
}
