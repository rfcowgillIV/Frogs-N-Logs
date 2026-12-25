using UnityEngine;

// StorybookDog (added Dec 2026): Biscuit the dog - and Marmalade the cat, Shadow the wolf and the
// fox, who share his skeleton. He trots with diagonal pairs of legs like a real dog,
// his ears flap, his tail wags (faster when he's just waiting for you) and his head bobs.
public class StorybookDog : MonoBehaviour
{
    private Transform rig, head, earL, earR, tail, fl, fr, bl, br;
    private GameObject tuft; // Biscuit's hair, which goes under a hat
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
        Transform hair = rig.Find("Tuft");
        if (hair != null) { hair.SetParent(head, true); tuft = hair.gameObject; }
        floppy = name == "Biscuit";
        cat = name == "Cat";
        head.localScale = Vector3.one * (floppy || cat ? 1.12f : 1.04f); // a big puppy head
        tail = rig.Find("Tail");
        fl = rig.Find("LegFL"); fr = rig.Find("LegFR"); bl = rig.Find("LegBL"); br = rig.Find("LegBR");
        last = transform.position;
        Bounds b = head.GetComponent<MeshFilter>().sharedMesh.bounds;
        HatSpot = new GameObject("Hat spot").transform;
        HatSpot.SetParent(head, false);
        HatSpot.localPosition = new Vector3(0f, b.max.y + (tuft != null ? 0.018f : 0f), Mathf.Lerp(b.min.z, b.max.z, 0.36f));
        Brim = b.size.x;
    }

    void LateUpdate()
    {
        if (rig == null) return;
        if (tuft != null && tuft.activeSelf == (HatSpot.childCount > 0)) tuft.SetActive(HatSpot.childCount == 0);
        if (PhotoMode.Active) { Hold(PhotoMode.Pose); return; }
        if (holding) { PutBack(); holding = false; }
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

    // ---- holding still for a photo (PhotoMode.cs): sitting nicely, a paw up, a leap, up on two legs ----
    private bool holding;
    private Transform[] joints;
    private Vector3 rigAt;
    private Quaternion[] jointTurn;

    private void Hold(PhotoPose pose)
    {
        if (!holding)
        {
            holding = true;
            joints = new[] { rig, head, tail, fl, fr, bl, br };
            jointTurn = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) jointTurn[i] = joints[i].localRotation;
            rigAt = rig.localPosition;
        }
        PutBack();
        switch (pose)
        {
            case PhotoPose.AsYouWere: return;
            case PhotoPose.Hop:
            case PhotoPose.Jump:
                Stand(-16f, pose == PhotoPose.Jump ? 0.75f : 0.22f, 4f, 0f, -68f, -68f, 0f, 62f);
                return;
            case PhotoPose.Cheer: Stand(-52f, 0.06f, 44f, 0f, -40f, -40f, 12f, 46f); return;
            case PhotoPose.Wave: Stand(-28f, -0.13f, 20f, -8f, 28f, -62f, 10f, -52f); return;
            case PhotoPose.Wink: Stand(-28f, -0.13f, 22f, 16f, 28f, 28f, 0f, -52f); return;   // (dogs can't wink, but they can tilt their heads)
            case PhotoPose.Sleepy: Stand(0f, -0.26f, 16f, 5f, -84f, -84f, 6f, -84f); return;   // lying down, chin on his paws
            default: Stand(-28f, -0.13f, 24f, 0f, 28f, 28f, 0f, -52f); return;
        }
    }

    private void Stand(float lean, float lift, float nod, float tilt, float left, float right, float apart, float back)
    {
        rig.localPosition = new Vector3(0f, lift, 0f);
        rig.localRotation = Quaternion.Euler(lean, 0f, 0f);
        head.localRotation = Quaternion.Euler(nod, 0f, tilt);
        fl.localRotation = Quaternion.Euler(left, 0f, -apart);
        fr.localRotation = Quaternion.Euler(right, 0f, apart);
        bl.localRotation = Quaternion.Euler(back, 0f, -8f);
        br.localRotation = Quaternion.Euler(back, 0f, 8f);
        tail.localRotation = Quaternion.identity;
    }

    private void PutBack()
    {
        rig.localPosition = rigAt;
        for (int i = 0; i < joints.Length; i++) joints[i].localRotation = jointTurn[i];
    }
}
