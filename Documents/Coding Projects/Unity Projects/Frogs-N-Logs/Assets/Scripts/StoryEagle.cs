using UnityEngine;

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

    private GroundShadow shadow;
    private float closeness;

    public static void Attach(BirdMovement bird)
    {
        if (bird != null && bird.GetComponent<StoryEagle>() == null) bird.gameObject.AddComponent<StoryEagle>();
    }

    void Start()
    {
        shadow = GroundShadow.Attach(gameObject, "Eagle Shadow", 4.6f, 0.48f);
        Height = GlideHeight;
    }

    void Update()
    {
        if (shadow == null) return;
        GameObject frog = (Frogs.Nearest(transform.position) ?? Frogs.One).Object;
        float away = 99f;
        if (frog != null)
        {
            Vector3 d = frog.transform.position - transform.position;
            d.y = 0f;
            away = d.magnitude;
        }
        float want = BirdMovement.IsStunned ? 1f : BirdMovement.Resting ? 0f : Mathf.InverseLerp(9f, 2.5f, away);
        closeness = Mathf.MoveTowards(closeness, want, Time.deltaTime * 1.6f);
        Height = Mathf.Lerp(GlideHeight, 0f, Mathf.SmoothStep(0f, 1f, closeness));
        shadow.Size = Mathf.Lerp(4.6f, 3.0f, closeness);
        shadow.Strength = Mathf.Lerp(0.48f, 0.72f, closeness);
    }
}
