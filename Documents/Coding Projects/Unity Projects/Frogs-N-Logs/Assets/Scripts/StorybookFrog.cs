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
        if (PhotoMode.Active) { using (Frogs.TurnOf(frog != null ? frog.State : Frogs.One)) Hold(PhotoMode.Pose); return; }
        if (holding) LetGo();
        // (Online, everybody's frogs hop by themselves, so the puffs and patters aren't passed on.)
        using (Online.Hush()) using (Frogs.TurnOf(frog != null ? frog.State : Frogs.One)) Move();
    }

    // ---- holding still for a photo (PhotoMode.cs) ----
    private bool holding;
    private Transform[] joints;
    private Vector3[] jointAt, jointSize;
    private Quaternion[] jointTurn;

    private void Hold(PhotoPose pose)
    {
        if (!holding)
        {
            // Remember how he was, to the last toe.
            holding = true;
            joints = new[] { rig, eyeL, eyeR, legL, legR, armL, armR };
            jointAt = new Vector3[joints.Length];
            jointSize = new Vector3[joints.Length];
            jointTurn = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) { jointAt[i] = joints[i].localPosition; jointSize[i] = joints[i].localScale; jointTurn[i] = joints[i].localRotation; }
        }
        if (pose == PhotoPose.AsYouWere) { PutBack(); return; }

        float lift = 0f, pitch = 0f, roll = 0f, squash = 0f, kick = 0f, left = 1f, right = 1f;
        Vector3 armTurnL = Vector3.zero, armTurnR = Vector3.zero, armAt = ArmRest;
        bool bothUp = false, oneUp = false;
        switch (pose)
        {
            case PhotoPose.Sit: squash = 0.03f; break;
            case PhotoPose.Wave: pitch = -10f; roll = 8f; oneUp = true; armTurnR = ArmUp; armAt = ArmUpAt; break;
            case PhotoPose.Cheer: lift = 0.12f; pitch = -26f; squash = -0.08f; bothUp = true; armTurnR = ArmUp; armAt = ArmUpAt; break;
            case PhotoPose.Hop: lift = 0.28f; pitch = -6f; squash = -0.10f; kick = 1f; armTurnL = armTurnR = new Vector3(-46f, 0f, 0f); break;
            case PhotoPose.Jump: lift = 1.05f; pitch = -24f; squash = -0.16f; kick = 1.15f; armTurnR = new Vector3(-72f, 0f, 12f); armTurnL = new Vector3(-72f, 0f, -12f); break;
            case PhotoPose.Tongue: pitch = -5f; break;
            case PhotoPose.Wink: pitch = -3f; roll = 9f; left = 0.08f; break;
            case PhotoPose.Sleepy: pitch = 7f; squash = 0.13f; left = right = 0.08f; armTurnL = armTurnR = new Vector3(-30f, 0f, 0f); break;
        }
        if (bothUp) armTurnL = new Vector3(armTurnR.x, -armTurnR.y, -armTurnR.z);
        rig.localPosition = new Vector3(0f, lift, 0f);
        if (frog != null) rig.position -= Vector3.up * PlayerMovement.JumpLift; // (paused in the middle of a jump: come down first)
        rig.localRotation = Quaternion.Euler(pitch, 0f, roll);
        rig.localScale = new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.35f);
        legL.localRotation = legR.localRotation = Quaternion.Euler(58f * kick, 0f, 0f);
        legL.localPosition = new Vector3(-0.34f, 0.26f, -0.24f - 0.12f * kick);
        legR.localPosition = new Vector3(0.34f, 0.26f, -0.24f - 0.12f * kick);
        armL.localRotation = Quaternion.Euler(armTurnL);
        armR.localRotation = Quaternion.Euler(armTurnR);
        armR.localPosition = oneUp || bothUp ? armAt : ArmRest;
        armL.localPosition = Vector3.Scale(bothUp ? armAt : ArmRest, new Vector3(-1f, 1f, 1f));
        eyeL.localScale = new Vector3(1f, left, 1f);
        eyeR.localScale = new Vector3(1f, right, 1f);
    }

    // His right arm: where it joins on, and right up in the air (palm out).
    private static readonly Vector3 ArmRest = new Vector3(0.28f, 0.30f, 0.12f), ArmUpAt = new Vector3(0.40f, 0.50f, 0.20f), ArmUp = new Vector3(-92f, 50f, 10f);

    private void PutBack()
    {
        for (int i = 0; i < joints.Length; i++) { joints[i].localPosition = jointAt[i]; joints[i].localScale = jointSize[i]; joints[i].localRotation = jointTurn[i]; }
    }

    private void LetGo()
    {
        PutBack();
        holding = false;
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
        armR.localPosition = ArmRest;
        // On the start screen he gives you a wave now and then.
        if (TitleScene.Showing && Time.time > waveAt)
        {
            float w = (Time.time - waveAt) / 1.8f;
            if (w >= 1f) waveAt = Time.time + Random.Range(4f, 7f);
            else
            {
                float raise = Mathf.SmoothStep(0f, 1f, Mathf.Min(w, 1f - w) * 5f);
                armR.localRotation = Quaternion.Slerp(front, Quaternion.Euler(ArmUp.x, ArmUp.y, ArmUp.z + Mathf.Sin(Time.time * 13f) * 17f), raise);
                armR.localPosition = Vector3.Lerp(ArmRest, ArmUpAt, raise);
                rig.localRotation = Quaternion.Euler(pitch - 9f * raise, 0f, 6f * raise);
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
