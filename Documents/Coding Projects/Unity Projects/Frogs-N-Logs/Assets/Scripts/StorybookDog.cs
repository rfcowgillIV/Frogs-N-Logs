using UnityEngine;

// StorybookDog (added Dec 2026): Biscuit the dog - and Marmalade the cat, Shadow the wolf and the
// fox, who share his skeleton. He trots with diagonal pairs of legs like a real dog,
// his ears flap, his tail wags (faster when he's just waiting for you) and his head bobs.
public class StorybookDog : MonoBehaviour
{
    private Transform rig, head, earL, earR, tail, fl, fr, bl, br;
    // Hats sit here (GameDirector.BuildHat); Brim is how wide his head is.
    public Transform HatSpot { get; private set; }
    public float Brim { get; private set; }
    private Vector3 last;
    private float phase, speed;
    private bool floppy; // Biscuit's ears flap; pointy ones only twitch
    private bool cat;

    public static GameObject Create(Transform parent, string model = "Biscuit")
    {
        GameObject go = StoryModel.Exists(model) ? StoryModel.Build(model, parent, 0.06f) : null;
        if (go != null) go.AddComponent<StorybookDog>().Find();
        return go;
    }

    private void Find()
    {
        rig = transform.Find("Rig");
        head = rig.Find("Head");
        earL = rig.Find("EarL"); earR = rig.Find("EarR");
        // The ears belong to the head; the bandana stays on his neck.
        earL.SetParent(head, true); earR.SetParent(head, true);
        floppy = name == "Biscuit";
        cat = name == "Cat";
        head.localScale = Vector3.one * (floppy || cat ? 1.12f : 1.04f); // a big puppy head
        tail = rig.Find("Tail");
        fl = rig.Find("LegFL"); fr = rig.Find("LegFR"); bl = rig.Find("LegBL"); br = rig.Find("LegBR");
        last = transform.position;
        Bounds b = head.GetComponent<MeshFilter>().sharedMesh.bounds;
        HatSpot = new GameObject("Hat spot").transform;
        HatSpot.SetParent(head, false);
        HatSpot.localPosition = new Vector3(0f, b.max.y, Mathf.Lerp(b.min.z, b.max.z, 0.36f));
        Brim = b.size.x;
    }

    void LateUpdate()
    {
        if (rig == null) return;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 d = transform.position - last;
        d.y = 0f;
        last = transform.position;
        speed = Mathf.Lerp(speed, d.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
        float run = Mathf.Clamp01(speed / 2.5f);
        phase += dt * Mathf.Clamp(speed * 2.1f, 5f, 17f);
        float s = Mathf.Sin(phase), swing = 38f * run;
        fl.localRotation = br.localRotation = Quaternion.Euler(s * swing, 0f, 0f);
        fr.localRotation = bl.localRotation = Quaternion.Euler(-s * swing, 0f, 0f);
        rig.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.07f * run, 0f);
        rig.localRotation = Quaternion.Euler(Mathf.Sin(phase * 2f) * 3f * run, 0f, 0f);
        float idle = 1f - run;
        head.localRotation = Quaternion.Euler(Mathf.Sin(phase * 2f + 0.8f) * 5f * run + Mathf.Sin(Time.time * 1.7f) * 3f * idle,
                                              Mathf.Sin(Time.time * 0.6f) * 16f * idle, Mathf.Sin(Time.time * 0.9f) * 7f * idle);
        float flap = floppy ? Mathf.Abs(Mathf.Sin(phase + 0.5f)) * 34f * run : Mathf.Max(0f, Mathf.Sin(Time.time * 1.9f) - 0.92f) * 160f;
        earL.localRotation = Quaternion.Euler(0f, 0f, -flap);
        earR.localRotation = Quaternion.Euler(0f, 0f, flap);
        // Dogs wag, foxes and wolves swish, cats think about it.
        float wag = floppy ? (idle > 0.5f ? 13f : 9f) : cat ? 2.2f : 5f;
        tail.localRotation = Quaternion.Euler(cat ? Mathf.Sin(Time.time * 1.3f) * 6f : 0f, Mathf.Sin(Time.time * wag) * (floppy ? 28f : 18f), 0f);
    }
}
