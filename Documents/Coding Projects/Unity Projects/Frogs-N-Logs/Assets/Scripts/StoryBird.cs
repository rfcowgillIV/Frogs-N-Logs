using UnityEngine;
using UnityEngine.Rendering;

// StoryBird (added Dec 2026): the storybook eagle and owls, sculpted for this game
// (tools/storybook/animals.py). They flap in easy strokes and glide in between, the wing tips
// trailing behind the wings; they lean into turns, and sweep their wings back to dive.
// It only moves the picture: where the bird is and when it catches you haven't changed.
public class StoryBird : MonoBehaviour
{
    // The hunting eagle's wings follow its height (StoryEagle.cs). The Great Owl flies its own way.
    public bool FollowsEagleHeight;
    public string Model { get; private set; }

    private GameObject outfit;
    private Transform rig, wingL, wingR, tipL, tipR, tail;
    private Vector3 last;
    private float lastYaw, phase, speed, bank, effort;

    public static StoryBird Create(Transform parent, string model)
    {
        if (!StoryModel.Exists(model)) return null;
        var go = new GameObject(model);
        if (parent != null) go.transform.SetParent(parent, false);
        var bird = go.AddComponent<StoryBird>();
        bird.Wear(model);
        return bird;
    }

    // Change into another bird (in Winter the eagle puts on its winter coat: a snowy owl).
    public void Wear(string model)
    {
        if (Model == model || !StoryModel.Exists(model)) return;
        ShadowCastingMode shadows = ShadowCastingMode.On;
        if (outfit != null)
        {
            Renderer old = outfit.GetComponentInChildren<Renderer>();
            if (old != null) shadows = old.shadowCastingMode;
            outfit.SetActive(false);
            Destroy(outfit);
        }
        Model = model;
        outfit = StoryModel.Build(model, transform, 0.12f);
        foreach (Renderer r in outfit.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = shadows;
        rig = outfit.transform.Find("Rig");
        wingL = rig.Find("WingL"); wingR = rig.Find("WingR");
        tipL = rig.Find("TipL"); tipR = rig.Find("TipR");
        tail = rig.Find("Tail");
        tipL.SetParent(wingL, true); tipR.SetParent(wingR, true);
        last = transform.position;
        lastYaw = transform.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (rig == null) return;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f), ease = 1f - Mathf.Exp(-6f * dt);
        Vector3 d = transform.position - last;
        last = transform.position;
        d.y = 0f;
        speed = Mathf.Lerp(speed, d.magnitude / dt, ease);
        float yaw = transform.eulerAngles.y, turn = Mathf.DeltaAngle(lastYaw, yaw) / dt;
        lastYaw = yaw;
        bool dizzy = FollowsEagleHeight && BirdMovement.IsStunned;
        bank = Mathf.Lerp(bank, dizzy ? 0f : Mathf.Clamp(-turn * 0.16f, -28f, 28f), ease);

        float dive = FollowsEagleHeight ? Mathf.Clamp01(1f - StoryEagle.Height / StoryEagle.GlideHeight) : 0f;
        // A few strong beats, then a glide.
        float beat = Mathf.SmoothStep(0.25f, 1f, Mathf.InverseLerp(-0.5f, 0.4f, Mathf.Sin(Time.time * 1.1f)));
        effort = Mathf.Lerp(effort, dizzy ? 1.2f : speed > 0.3f ? beat : 0.55f, ease);
        phase += dt * (dizzy ? 15f : Mathf.Lerp(6f, 9.5f, dive));
        float stroke = Mathf.Lerp(30f, 15f, dive) * effort;
        float up = Mathf.Sin(phase) * stroke + Mathf.Lerp(7f, 18f, dive), sweep = 26f * dive;
        float tip = Mathf.Sin(phase - 0.95f) * stroke * 0.9f + 3f;
        wingR.localRotation = Quaternion.Euler(0f, sweep, up);
        wingL.localRotation = Quaternion.Euler(0f, -sweep, -up);
        tipR.localRotation = Quaternion.Euler(0f, sweep * 0.7f, tip);
        tipL.localRotation = Quaternion.Euler(0f, -sweep * 0.7f, -tip);
        tail.localRotation = Quaternion.Euler(Mathf.Sin(phase - 0.6f) * 5f * effort - 8f * dive, 0f, bank * 0.5f);
        rig.localPosition = new Vector3(0f, -Mathf.Sin(phase - 0.3f) * 0.05f * effort, 0f);
        rig.localRotation = Quaternion.Euler(12f * dive, 0f, bank + (dizzy ? Mathf.Sin(Time.time * 9f) * 14f : 0f));
    }
}
