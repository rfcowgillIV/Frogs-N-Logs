using UnityEngine;

// ScreenFitCamera (added Nov 2026): keeps the same amount of pond in view on every screen
// shape. On a phone held upright the view widens (and the camera lifts a little on very
// tall phones), so you can still see the bird coming from the sides.
[RequireComponent(typeof(Camera))]
public class ScreenFitCamera : MonoBehaviour
{
    private Camera cam;
    private float appliedAspect = -1f;

    // The view this screen needs during a round (the start screen uses a closer one: TitleScene.cs).
    public static float Fov { get; private set; } = ScreenLayout.DesignFov;

    void Awake()
    {
        cam = GetComponent<Camera>();
        Apply();
    }

    void LateUpdate()
    {
        Apply();
    }

    private void Apply()
    {
        float aspect = ScreenLayout.Aspect;
        if (Mathf.Abs(aspect - appliedAspect) < 0.001f) return;
        appliedAspect = aspect;
        float distance;
        Fov = ScreenLayout.CameraFov(aspect, out distance);
        cam.fieldOfView = Fov;
        FollowCamera.DistanceScale = distance;
    }
}
