using System.Collections.Generic;
using UnityEngine;

// TitleScene (added Dec 2026): the start screen. The camera sits low in the grass so the frog
// and his buddy look right at you, framed in the space the menu leaves free (left of the board,
// or above it on a phone held upright). When the round starts it sweeps up to the usual view.
[DefaultExecutionOrder(200)] // after FollowCamera, so the sweep has the last word
public class TitleScene : MonoBehaviour
{
    public const float SweepSeconds = 0.9f;

    // The free part of the screen, 0-1 from the bottom left (FrogsUI.ArrangeTitle).
    public static Rect Space = new Rect(0f, 0f, 1f, 1f);
    public static bool Showing { get; private set; }

    private Camera cam;
    private Quaternion from;
    private float fromFov, sweep = -1f;
    private readonly List<GameObject> hidden = new List<GameObject>();
    private bool posed;

    void Awake()
    {
        cam = GetComponent<Camera>();
        Showing = false;
    }

    void OnDestroy() { Showing = false; }

    void LateUpdate()
    {
        GameState game = GameState.Current;
        if (game == null) return;
        if (!game.HasStarted)
        {
            Pose();
            return;
        }
        Showing = false;
        if (!posed) { enabled = false; return; } // (Restart goes straight into a round)
        if (sweep < 0f)
        {
            sweep = 0f;
            ShowFlies();
            from = transform.rotation;
            fromFov = cam.fieldOfView;
        }
        FollowCamera follow = FollowCamera.Instance;
        sweep += Mathf.Min(Time.unscaledDeltaTime, 0.12f); // (carries on if you pause straight away)
        float k = Mathf.Clamp01(sweep / SweepSeconds);
        bool classic = FollowCamera.ActiveView == CameraView.Classic;
        if (!classic || k >= 1f || follow == null)
        {
            cam.fieldOfView = ScreenFitCamera.Fov;
            if (follow != null)
            {
                follow.ShowSky(!classic);
                if (classic) transform.rotation = follow.ClassicRotation;
            }
            enabled = false;
            return;
        }
        float s = Mathf.SmoothStep(0f, 1f, k);
        follow.ShowSky(k < 0.7f);
        transform.rotation = Quaternion.Slerp(from, follow.ClassicRotation, s);
        cam.fieldOfView = Mathf.Lerp(fromFov, ScreenFitCamera.Fov, s);
    }

    private void Pose()
    {
        GameObject frog = SceneRefs.Player;
        if (frog == null || FollowCamera.Instance == null) return;
        Showing = posed = true;
        FollowCamera.Instance.ShowSky(true);
        if (Party.Staging && Party.Instance != null)
        {
            // Everybody lining up to play together (Party.cs).
            Party.Instance.PoseCamera(cam);
            if (Time.frameCount % 10 == 0) HideNearFlies(transform.position, 6f);
            return;
        }
        // A longer lens than the game's, so faces look right.
        float fov = Mathf.Clamp(ScreenFitCamera.Fov * 0.62f, 34f, 56f);
        cam.fieldOfView = fov;
        float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), aspect = ScreenLayout.Aspect;

        // Far enough back for the frog and his buddy to fit in the free space.
        bool pair = HelperBuddy.Current != null;
        float wide = pair ? 3.75f : 2.5f, tall = 1.7f;
        float distance = Mathf.Clamp(Mathf.Max(tall / (2f * tan * Mathf.Max(Space.height, 0.1f)), wide / (2f * tan * aspect * Mathf.Max(Space.width, 0.1f))), 3f, 14f);

        Transform f = frog.transform;
        Vector3 forward = f.forward;
        forward.y = 0f;
        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
        Vector3 toCamera = Quaternion.Euler(0f, 14f + 2.5f * Mathf.Sin(Time.unscaledTime * 0.25f), 0f) * forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        Vector3 subject = f.position + Vector3.up * 0.56f - side * (pair ? 0.42f : 0f);
        Vector3 at = subject + toCamera * distance + Vector3.up * (0.085f * distance);
        at.y = Mathf.Max(at.y, PowerUpSpawner.GroundHeight(at) + 0.35f);
        transform.position = at;
        // Turn away from the frog just enough to put him in the middle of the free space.
        Vector2 aim = Space.center;
        float yaw = Mathf.Atan((aim.x * 2f - 1f) * tan * aspect) * Mathf.Rad2Deg, pitch = Mathf.Atan((aim.y * 2f - 1f) * tan) * Mathf.Rad2Deg;
        Vector3 look = Quaternion.LookRotation(subject - at, Vector3.up).eulerAngles;
        transform.rotation = Quaternion.Euler(look.x + pitch, look.y - yaw, 0f);
        if (Time.frameCount % 10 == 0) HideNearFlies(at, distance);
    }

    // A fly buzzing past the lens would fill half the screen, so the close ones aren't drawn.
    private void HideNearFlies(Vector3 lens, float distance)
    {
        ShowFlies();
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null) continue;
            StoryFly picture = fly.GetComponentInChildren<StoryFly>();
            if (picture == null || Vector3.Distance(picture.transform.position, lens) > Mathf.Max(distance * 0.75f, 3f)) continue;
            Transform rig = picture.transform.Find("Rig");
            if (rig == null) continue;
            rig.gameObject.SetActive(false);
            hidden.Add(rig.gameObject);
        }
    }

    private void ShowFlies()
    {
        foreach (GameObject rig in hidden) if (rig != null) rig.SetActive(true);
        hidden.Clear();
    }
}
