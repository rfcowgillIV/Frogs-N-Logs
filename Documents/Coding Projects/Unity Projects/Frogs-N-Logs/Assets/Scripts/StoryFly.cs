using UnityEngine;
using UnityEngine.Rendering;

// StoryFly (added Dec 2026): the storybook fly - big red eyes, buzzing wings, no bee stripes -
// in place of the 2017 one. FlyKind.cs still tints it for dragonflies, fireflies and bees.
public class StoryFly : MonoBehaviour
{
    private Transform wingL, wingR;
    private Vector3 last;
    private float offset;

    // Swap the picture on a fly (and leave its movement and colliders alone).
    public static void Attach(GameObject fly)
    {
        if (fly == null || fly.GetComponentInChildren<StoryFly>(true) != null || !StoryModel.Exists("Fly")) return;
        Renderer old = null;
        foreach (Renderer r in fly.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (old == null) old = r;
            r.enabled = false;
        }
        if (old == null) return;
        Bounds b = old.bounds;
        GameObject model = StoryModel.Build("Fly", old.transform, 0.5f, 9f);
        model.name = "Storybook Fly";
        float size = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z), 0.45f, 0.8f); // easy to spot from high up
        Vector3 s = old.transform.lossyScale;
        model.transform.localScale = new Vector3(size / Mathf.Max(Mathf.Abs(s.x), 0.0001f), size / Mathf.Max(Mathf.Abs(s.y), 0.0001f), size / Mathf.Max(Mathf.Abs(s.z), 0.0001f));
        if (b.size.sqrMagnitude > 0f) model.transform.position = b.center;
        var f = model.AddComponent<StoryFly>();
        f.wingL = model.transform.Find("Rig/WingL");
        f.wingR = model.transform.Find("Rig/WingR");
        f.wingL.GetComponent<Renderer>().shadowCastingMode = f.wingR.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        f.last = model.transform.position;
        f.offset = Random.value * 10f;
    }

    void LateUpdate()
    {
        // Face the way it's flying, whichever way the thing carrying it is turned.
        Vector3 d = transform.position - last;
        d.y = 0f;
        if (d.sqrMagnitude > 0.000004f)
        {
            last = transform.position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized, Vector3.up), 1f - Mathf.Exp(-14f * Time.deltaTime));
        }
        float flap = Mathf.Sin((Time.time + offset) * 70f) * 34f;
        wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
        wingR.localRotation = Quaternion.Euler(0f, 0f, flap);
    }
}
