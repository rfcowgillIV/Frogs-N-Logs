using UnityEngine;

// BouncePad (added Nov 2026): Autumn Woods' giant springy mushrooms. Hop onto one and it
// launches you forward - great for escaping the fox. Boing!
public class BouncePad : MonoBehaviour
{
    private float lastBounce = -10f;
    private readonly float[] bouncedAt = { -10f, -10f, -10f, -10f };
    private Transform cap;
    private Vector3 capScale;

    public static BouncePad Create(Vector3 position, Transform parent)
    {
        var root = new GameObject("Giant Mushroom");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        var pad = root.AddComponent<BouncePad>();

        // Dec 2026: the storybook toadstool.
        GameObject model = StoryModel.Build("Toadstool", root.transform, 0.35f);
        if (model != null) model.transform.localScale = Vector3.one * 2f;
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(model.GetComponent<Collider>());
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = new Vector3(1.6f, 0.6f, 1.6f);
            model.transform.localPosition = Vector3.up * 0.6f;
            model.GetComponent<Renderer>().sharedMaterial = SnakeHazard.Toon(new Color(0.9f, 0.2f, 0.15f), 0.5f);
        }
        pad.cap = model.transform;
        pad.capScale = model.transform.localScale;

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.6f;
        trigger.center = new Vector3(0f, 0.6f, 0f);
        return pad;
    }

    void Update()
    {
        if (Online.Guest) return; // (the host's bounces: OnlineMirror.cs)
        // A little squash and stretch after a bounce.
        float since = Time.time - lastBounce;
        float squash = since < 0.4f ? 1f + Mathf.Sin(since / 0.4f * Mathf.PI * 3f) * 0.18f * (1f - since / 0.4f) : 1f;
        float side = 1f / Mathf.Sqrt(squash);
        cap.localScale = Vector3.Scale(capScale, new Vector3(side, squash, side));
    }

    void OnTriggerEnter(Collider other)
    {
        FrogState who;
        if (!Frogs.Is(other, out who) || Time.time - bouncedAt[who.Index] < 0.8f) return;
        PlayerMovement frog = other.GetComponentInParent<PlayerMovement>();
        if (frog == null || !frog.enabled) return;
        lastBounce = bouncedAt[who.Index] = Time.time;
        frog.Bounce(0.38f);
        AudioDirector.Play("Bounce", 0.8f);
        if (World.Active is WorldFair) AudioDirector.Play("Popcorn", 0.8f);
        FrogEffects.Say("Boing!");
    }
}
