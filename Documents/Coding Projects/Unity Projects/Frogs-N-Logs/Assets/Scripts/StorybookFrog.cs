using UnityEngine;

// StorybookFrog (added Dec 2026): brings the storybook frog to life. He squashes and stretches
// with every hop, kicks his back legs out behind him, tucks up at the top of a jump, blinks,
// and breathes while he waits. It only moves the picture: how the frog plays hasn't changed.
public class StorybookFrog : MonoBehaviour
{
    private Transform rig, body, eyeL, eyeR, legL, legR, armL, armR;
    // Hats sit here, just behind the eyes (GameDirector.BuildHat).
    public Transform HatSpot { get; private set; }

    private float phase, stretch, blinkAt, sway;
    private float moving;
    private bool wasJumping, wasDodging;
    private float waveAt = 3f;

    public static GameObject Create(Transform parent)
    {
        GameObject go = StoryModel.Build("Frog", parent, 0.35f, 2.6f);
        if (go != null) go.AddComponent<StorybookFrog>().Find();
        return go;
    }

    // Put on a patterned coat (Shop.cs), or "Plain" to be painted one colour, or null to be green.
    public string Coat { get; private set; }
    public void Paint(string coat)
    {
        if (coat == Coat) return;
        Coat = coat;
        StoryModel.Repaint(gameObject, "Frog", coat);
    }

    private void Find()
    {
        rig = transform.Find("Rig");
        body = rig.Find("Body");
        eyeL = rig.Find("EyeL"); eyeR = rig.Find("EyeR");
        legL = rig.Find("LegL"); legR = rig.Find("LegR");
        armL = rig.Find("ArmL"); armR = rig.Find("ArmR");
        HatSpot = new GameObject("Head").transform;
        HatSpot.SetParent(rig, false);
        HatSpot.localPosition = new Vector3(0f, 0.76f, 0.16f);
        blinkAt = Time.time + 2f;
    }

    private PlayerMovement frog;
    private Vector3 last;

    void LateUpdate()
    {
        if (rig == null) return;
        if (frog == null) frog = GetComponentInParent<PlayerMovement>();
        // (Online, everybody's frogs hop by themselves, so the puffs and patters aren't passed on.)
        using (Online.Hush()) using (Frogs.TurnOf(frog != null ? frog.State : Frogs.One)) Move();
    }

    private void Move()
    {
        float dt = Time.deltaTime;
        // (As somebody's buddy he has no controls of his own, so go by how far he's moved.)
        float speed = frog != null ? (frog.enabled ? frog.CurrentSpeed : 0f) : (transform.position - last).magnitude / Mathf.Max(dt, 0.0001f);
        last = transform.position;
        moving = Mathf.Lerp(moving, speed > 0.3f ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));

        float lift = 0f, pitch = 0f, kick = 0f, squash = 0f;
        bool jumping = frog != null && PlayerMovement.Airborne;
        if (jumping)
        {
            // Up: long and stretched. Down: legs reaching for the ground.
            float t = Mathf.Clamp01(PlayerMovement.JumpLift / Mathf.Max(PlayerMovement.JumpHeight, 0.01f));
            kick = Mathf.Lerp(0.5f, 1f, t);
            squash = -0.16f * t;
            pitch = -12f * t;
            phase = 0f;
        }
        else if (moving > 0.02f)
        {
            // Little hops: about two and a half a second at normal speed.
            float before = phase;
            phase += dt * Mathf.Clamp(speed * 0.75f, 2.2f, 4.6f);
            if (Mathf.Floor(before) != Mathf.Floor(phase) && moving > 0.6f) StoryPuffs.Land(transform.position, 0.3f);
            float hop = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
            float down = 1f - hop;
            lift = hop * 0.24f * moving;
            kick = Mathf.SmoothStep(0f, 1f, hop) * moving;
            squash = (down * down * down * 0.20f - hop * 0.10f) * moving;
            pitch = Mathf.Cos(phase * Mathf.PI * 2f + 0.6f) * -7f * moving;
        }
        // Landing from a jump, and pushing off for a dodge hop.
        if (wasJumping && !jumping) { StoryPuffs.Land(transform.position, 1f, 0.5f); AudioDirector.Play("Land", 0.4f); }
        bool dodging = frog != null && PlayerMovement.Dodging;
        if (dodging && !wasDodging) StoryPuffs.Land(transform.position, 0.8f, 0.4f);
        wasJumping = jumping;
        wasDodging = dodging;
        // Breathing.
        squash += Mathf.Sin(Time.time * 2.4f) * 0.018f * (1f - moving);

        stretch = Mathf.Lerp(stretch, squash, 1f - Mathf.Exp(-24f * dt));
        rig.localPosition = new Vector3(0f, lift, 0f);
        rig.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        rig.localScale = new Vector3(1f + stretch * 0.6f, 1f - stretch, 1f + stretch * 0.35f);

        // Back legs swing out behind, front legs reach forward.
        Quaternion back = Quaternion.Euler(58f * kick, 0f, 0f), front = Quaternion.Euler(-46f * kick, 0f, 0f);
        legL.localRotation = back; legR.localRotation = back;
        armL.localRotation = front; armR.localRotation = front;
        // On the start screen he gives you a wave now and then.
        if (TitleScene.Showing && Time.time > waveAt)
        {
            float w = (Time.time - waveAt) / 1.8f;
            if (w >= 1f) waveAt = Time.time + Random.Range(4f, 7f);
            else
            {
                float raise = Mathf.SmoothStep(0f, 1f, Mathf.Min(w, 1f - w) * 5f);
                armR.localRotation = Quaternion.Euler(-118f * raise, (18f + Mathf.Sin(Time.time * 15f) * 20f) * raise, 26f * raise);
                rig.localRotation = Quaternion.Euler(pitch - 7f * raise, 0f, -5f * raise);
            }
        }
        legL.localPosition = new Vector3(-0.34f, 0.26f, -0.24f - 0.12f * kick);
        legR.localPosition = new Vector3(0.34f, 0.26f, -0.24f - 0.12f * kick);

        // Blink (twice in a row now and then).
        float open = 1f;
        if (Time.time >= blinkAt)
        {
            float b = (Time.time - blinkAt) / 0.16f;
            open = Mathf.Clamp(Mathf.Abs(b * 2f - 1f), 0.08f, 1f);
            if (b >= 1f) blinkAt = Time.time + (Random.value < 0.25f ? 0.15f : Random.Range(1.8f, 4.5f));
        }
        eyeL.localScale = eyeR.localScale = new Vector3(1f, open, 1f);
    }
}
