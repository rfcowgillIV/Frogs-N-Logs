using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// PhotoMode (added Dec 2026): Pause > Photo. Everything stands still while you walk the camera
// round the frog, ask him for a pose, and take his picture. This is the camera and the posing;
// the buttons are in FrogsUIPhoto.cs, the borders in PhotoFrames.cs and the album in PhotoAlbum.cs.
//
//   drag, arrow keys or the right stick     look round him
//   pinch, wheel, Q / E or the triggers     nearer and farther
//   two fingers or the right mouse button   shift the picture along
//
// Nothing in the game moves or counts while it's open, and everything goes back exactly as it was.
// Say "flies"!
public enum PhotoPose { AsYouWere, Sit, Wave, Cheer, Hop, Jump, Tongue, Wink, Sleepy }

[DefaultExecutionOrder(210)] // after the frog's and the other cameras' LateUpdate
public class PhotoMode : MonoBehaviour
{
    public static PhotoMode Current { get; private set; }
    public static bool Active { get { return Current != null; } }

    public static readonly string[] PoseNames = { "As you were", "Sit", "Wave", "Hooray!", "Hop", "Big jump", "Tongue out", "Wink", "Sleepy" };

    // The looks, and which pass of FrogsFilters.shader paints each one.
    public static readonly string[] LookNames = { "Just as it is", "Golden hour", "Dreamy", "Bubblegum", "Comic", "Old photo", "Black & white", "Moonlight", "8-bit" };
    private static readonly int[] LookPasses = { -1, 6, 7, 8, 2, 9, 0, 1, 5 };

    // What you last chose (for as long as the game's open).
    public static PhotoPose Pose = PhotoPose.AsYouWere;
    public static int Look;
    public static bool LookHere = false, BirdAway = false;

    // Which filter to draw: the photo's own look, or the one from Pause > Graphics (FrogsFilterFeature.cs).
    public static int FilterPass
    {
        get { return Active && Look > 0 ? LookPasses[Look] : ScreenFilter.PassFor(GameSettings.Filter); }
    }

    // The camera that puts the border on (FrogsUIPhoto.cs): no filter for that one.
    public static Camera Booth;

    // Where on the screen he should be, 0-1 from the bottom left (the middle of the border's window).
    public Vector2 Centre = new Vector2(0.5f, 0.5f);

    // How much of the screen the picture covers. A narrower window needs a step back.
    private Vector2 room = Vector2.one;
    public Vector2 Room
    {
        get { return room; }
        set
        {
            if ((room - value).sqrMagnitude < 0.0001f) return;
            float before = FitDistance;
            room = value;
            wantDistance = Mathf.Clamp(wantDistance * FitDistance / before, Nearest, Farthest);
        }
    }

    // Far enough back for him to fit, hat and all, with a friend beside him.
    private float FitDistance
    {
        get
        {
            float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), wide = 3.5f + (Frogs.Several ? Spread * 1.6f : 0f);
            return 1.2f + Mathf.Max(3.1f / (2f * tan * Mathf.Max(room.y, 0.1f)), wide / (2f * tan * ScreenLayout.Aspect * Mathf.Max(room.x, 0.1f)));
        }
    }

    public const float Nearest = 1.7f, Farthest = 18f;
    public float Yaw { get { return yaw; } }
    public float Distance { get { return distance; } }

    private Camera cam;
    private FollowCamera follow;
    private bool followed;
    private Vector3 oldPosition;
    private Quaternion oldRotation;
    private float oldFov, oldNear;

    private float yaw, pitch, distance, wantYaw, wantPitch, wantDistance;
    private Vector3 pan, wantPan;
    private Vector2 centreNow = new Vector2(0.5f, 0.5f);
    private float openedAt;
    private const float GlideSeconds = 0.55f;

    private readonly List<Transform> cast = new List<Transform>();
    private readonly List<Quaternion> castTurns = new List<Quaternion>();
    private readonly List<LineRenderer> tongues = new List<LineRenderer>();
    private readonly List<Transform> tongueOwners = new List<Transform>();
    private readonly HashSet<Renderer> hidden = new HashSet<Renderer>(), birdParts = new HashSet<Renderer>(), licks = new HashSet<Renderer>();
    private readonly List<bool> buddies = new List<bool>();
    private float rise;

    // ---------------------------------------------------------------- in and out

    // In a round, not on somebody else's pond (their game goes on without you), and not as a clock.
    public static bool Possible
    {
        get { return GameState.Current != null && GameState.Current.IsPlaying && !Online.On && !ClockMode.Active && Camera.main != null; }
    }

    public static PhotoMode Open()
    {
        if (Active) return Current;
        if (!Possible) return null;
        return Camera.main.gameObject.AddComponent<PhotoMode>();
    }

    void Awake()
    {
        Current = this;
        cam = GetComponent<Camera>();
        follow = GetComponent<FollowCamera>();
        oldPosition = transform.position;
        oldRotation = transform.rotation;
        oldFov = cam.fieldOfView;
        oldNear = cam.nearClipPlane;
        followed = follow != null && follow.enabled;
        if (follow != null)
        {
            follow.enabled = false; // (brings the frog back, if we were looking through his eyes)
            follow.ShowSky(true);
        }
        cam.nearClipPlane = 0.08f;

        foreach (StorybookFrog f in FindObjectsByType<StorybookFrog>(FindObjectsSortMode.None)) Meet(f.transform, true);
        foreach (StorybookDog d in FindObjectsByType<StorybookDog>(FindObjectsSortMode.None)) Meet(d.transform, false);
        BirdMovement bird = FindFirstObjectByType<BirdMovement>();
        if (bird != null) foreach (Renderer r in bird.GetComponentsInChildren<Renderer>()) birdParts.Add(r);

        // Things that belong to the game, not the picture: tongues in mid-lick (once he's posing) and
        // the rings that show whose frog is whose.
        foreach (FrogTongue t in FindObjectsByType<FrogTongue>(FindObjectsSortMode.None)) foreach (LineRenderer r in t.GetComponentsInChildren<LineRenderer>(true)) licks.Add(r);
        if (Party.Instance != null) foreach (LineRenderer r in Party.Instance.Rings) if (r != null) Hide(r, true);

        // Start in front of him, a little to one side: wherever nothing's in the way and nobody's hidden
        // behind anybody else.
        Vector3 facing = Star != null ? Star.forward : Vector3.forward;
        float front = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg + 180f;
        wantPitch = pitch = Frogs.Several ? 18f : 10f; // (a bit higher for a crowd, so nobody's lost at the back)
        wantDistance = distance = Mathf.Clamp(FitDistance, 5f, Farthest);
        HelperBuddy pal = HelperBuddy.Current;
        Vector3 beside = pal != null && Star != null ? pal.transform.position - Star.position : Vector3.zero;
        beside.y = 0f;
        if (!Frogs.Several && beside.magnitude < 3f) wantPan = pan = beside * 0.32f; // (both of them in the picture)
        float best = float.MinValue;
        for (int i = 0; i < 28; i++)
        {
            float side = (i % 2 == 0 ? 1f : -1f) * (24f + (i / 2) * 12f); // 24, -24, 36, -36... all the way round
            Vector3 at = Heart - Quaternion.Euler(pitch, front + side, 0f) * Vector3.forward * distance;
            float good = Elbows(front + side) - Mathf.Abs(side) * (Frogs.Several ? 0.002f : 0.006f);
            if (Physics.Linecast(Heart + Vector3.up * 0.4f, at, ~0, QueryTriggerInteraction.Ignore)) good -= 10f;
            if (good <= best) continue;
            best = good;
            yaw = wantYaw = front + side;
        }
        openedAt = Time.unscaledTime;
    }

    // How far apart the two who are closest together would be in the picture, seen from this side.
    // (Beyond a frog and a half it doesn't matter.)
    private float Elbows(float way)
    {
        Vector3 across = Quaternion.Euler(0f, way, 0f) * Vector3.right;
        float gap = 1.5f;
        for (int i = 0; i < cast.Count; i++) for (int j = 0; j < i; j++)
        {
            Vector3 between = cast[i].position - cast[j].position;
            if (between.sqrMagnitude < 36f || Frogs.Several) gap = Mathf.Min(gap, Mathf.Abs(Vector3.Dot(between, across)));
        }
        return gap;
    }

    private void Meet(Transform t, bool hasTongue)
    {
        cast.Add(t);
        buddies.Add(t.GetComponentInParent<PlayerMovement>() == null);
        castTurns.Add(t.localRotation);
        if (hasTongue) tongueOwners.Add(t);
    }

    public void Close()
    {
        if (Current != this) return;
        Current = null;
        for (int i = 0; i < cast.Count; i++) if (cast[i] != null) cast[i].localRotation = castTurns[i];
        foreach (LineRenderer t in tongues) if (t != null) Destroy(t.gameObject);
        foreach (Renderer r in hidden) if (r != null) r.forceRenderingOff = false;
        cam.nearClipPlane = oldNear;
        cam.fieldOfView = GetComponent<ScreenFitCamera>() != null ? ScreenFitCamera.Fov : oldFov; // (the phone may have been turned round since)
        transform.position = oldPosition;
        transform.rotation = oldRotation;
        if (follow != null)
        {
            follow.ShowSky(FollowCamera.ActiveView != CameraView.Classic);
            follow.enabled = followed;
        }
        Destroy(this);
    }

    void OnDestroy() { if (Current == this) Current = null; }

    // ---------------------------------------------------------------- who's in the picture

    private static Transform Star { get { return Frogs.One.Object != null ? Frogs.One.Object.transform : null; } }

    // The middle of everybody.
    private static Vector3 Heart
    {
        get
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (FrogState f in Frogs.All)
            {
                if (f.Object == null) continue;
                sum += f.Position + Vector3.up * f.Perch;
                n++;
            }
            return n > 0 ? sum / n : Vector3.zero;
        }
    }

    private static float Spread
    {
        get
        {
            float far = 0f;
            Vector3 h = Heart;
            foreach (FrogState f in Frogs.All) if (f.Object != null) far = Mathf.Max(far, Vector3.Distance(f.Position, h));
            return far;
        }
    }

    // ---------------------------------------------------------------- moving the camera

    public void Turn(float across, float up)
    {
        wantYaw += across;
        wantPitch = Mathf.Clamp(wantPitch + up, -12f, 84f);
    }

    // More than 1 comes nearer.
    public void Zoom(float by) { wantDistance = Mathf.Clamp(wantDistance / Mathf.Max(by, 0.01f), Nearest, Farthest); }

    // Slide the picture along (in screen heights).
    public void Shift(Vector2 by)
    {
        float size = 2f * distance * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
        wantPan -= (transform.right * by.x + transform.up * by.y) * size;
        wantPan = Vector3.ClampMagnitude(wantPan, 5f);
    }

    // Straight there, without the glide (for the play tests, and "reduce motion").
    public void Settle()
    {
        openedAt = -10f;
        yaw = wantYaw; pitch = wantPitch; distance = wantDistance; pan = wantPan; centreNow = Centre; rise = RiseOf(Pose);
        LateUpdate();
    }

    public void Aim(float side, float height, float away)
    {
        Vector3 facing = Star != null ? Star.forward : Vector3.forward;
        wantYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg + 180f + side;
        wantPitch = height;
        wantDistance = Mathf.Clamp(away, Nearest, Farthest);
        wantPan = Vector3.zero;
        Settle();
    }

    private static float Fov { get { return ScreenLayout.IsPortrait ? 52f : 38f; } }

    void LateUpdate()
    {
        if (Current != this) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f), k = 1f - Mathf.Exp(-13f * dt);
        yaw = Mathf.Lerp(yaw, wantYaw, k);
        pitch = Mathf.Lerp(pitch, wantPitch, k);
        distance = Mathf.Lerp(distance, wantDistance, k);
        pan = Vector3.Lerp(pan, wantPan, k);
        centreNow = Vector2.Lerp(centreNow, Centre, k);
        rise = Mathf.Lerp(rise, RiseOf(Pose), k); // (keep him in the picture when he jumps)

        Vector3 subject = Heart + Vector3.up * (0.75f + rise) + pan;
        Vector3 at = subject - Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * distance;
        at.y = Mathf.Max(at.y, PowerUpSpawner.GroundHeight(at) + 0.2f); // never under the grass
        float fov = Fov, tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        Vector3 look = Quaternion.LookRotation(subject - at, Vector3.up).eulerAngles;
        // Turn away just enough to put him in the middle of the border's window.
        float across = Mathf.Atan((centreNow.x * 2f - 1f) * tan * ScreenLayout.Aspect) * Mathf.Rad2Deg, up = Mathf.Atan((centreNow.y * 2f - 1f) * tan) * Mathf.Rad2Deg;
        Quaternion turn = Quaternion.Euler(look.x + up, look.y - across, 0f);

        float glide = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openedAt) / GlideSeconds);
        transform.position = Vector3.Lerp(oldPosition, at, glide);
        transform.rotation = Quaternion.Slerp(oldRotation, turn, glide);
        cam.fieldOfView = Mathf.Lerp(oldFov, fov, glide);

        FaceTheCamera();
        StickOutTongues();
        ClearTheView();
    }

    private static float RiseOf(PhotoPose pose) { return pose == PhotoPose.Jump ? 1.35f : pose == PhotoPose.Hop ? 0.15f : 0f; }

    // "Look here!": everybody turns to the camera. (Buddies do anyway, once there's posing going on.)
    private void FaceTheCamera()
    {
        for (int i = 0; i < cast.Count; i++)
        {
            Transform t = cast[i];
            if (t == null) continue;
            if (!LookHere && !(buddies[i] && Pose != PhotoPose.AsYouWere)) { t.localRotation = castTurns[i]; continue; }
            Vector3 to = transform.position - t.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }
    }

    // A long curly one, with a fly just out of reach.
    private void StickOutTongues()
    {
        bool out_ = Pose == PhotoPose.Tongue;
        if (!out_ && tongues.Count == 0) return;
        while (tongues.Count < tongueOwners.Count)
        {
            var go = new GameObject("Photo tongue");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 16;
            line.numCapVertices = 8;
            line.numCornerVertices = 4;
            line.useWorldSpace = true;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.10f), new Keyframe(0.75f, 0.11f), new Keyframe(1f, 0.19f));
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.sharedMaterial = SnakeHazard.Toon(new Color(1f, 0.45f, 0.55f), 0.6f);
            tongues.Add(line);
        }
        for (int i = 0; i < tongues.Count; i++)
        {
            Transform t = tongueOwners[i];
            LineRenderer line = tongues[i];
            line.enabled = out_ && t != null;
            if (!line.enabled) continue;
            Transform rig = t.Find("Rig");
            if (rig == null) rig = t;
            Vector3 a = rig.TransformPoint(new Vector3(0f, 0.355f, 0.60f)), b = rig.TransformPoint(new Vector3(0f, 0.27f, 1.30f)), c = rig.TransformPoint(new Vector3(0f, 0.86f, 1.72f));
            for (int p = 0; p < line.positionCount; p++)
            {
                float s = p / (line.positionCount - 1f);
                line.SetPosition(p, Vector3.Lerp(Vector3.Lerp(a, b, s), Vector3.Lerp(b, c, s), s));
            }
        }
    }

    // Flies right in front of the lens aren't drawn, nor is the bird if you've asked him to pop out.
    private void ClearTheView()
    {
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null) continue;
            foreach (Renderer r in fly.GetComponentsInChildren<Renderer>()) Hide(r, Vector3.Distance(r.bounds.center, transform.position) < 1.5f);
        }
        foreach (Renderer r in birdParts) if (r != null) Hide(r, BirdAway);
        foreach (Renderer r in licks) if (r != null) Hide(r, Pose != PhotoPose.AsYouWere);
    }

    private void Hide(Renderer r, bool hide)
    {
        if (r.forceRenderingOff == hide) return;
        r.forceRenderingOff = hide;
        if (hide) hidden.Add(r); else hidden.Remove(r);
    }

    // ---------------------------------------------------------------- fingers, mouse, keys and sticks

    private bool dragging, pinching;
    private Vector2 last, lastRight;
    private float dragged, pressedAt, spread;

    // Every frame from FrogsUIPhoto.cs. Returns true if the picture was tapped (not dragged).
    public bool ReadInput()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f), height = Mathf.Max(Screen.height, 1f);
        bool tapped = false;

        // Two fingers: pinch, and slide.
        if (Input.touchCount >= 2)
        {
            Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position, mid = (a + b) * 0.5f;
            float apart = Vector2.Distance(a, b);
            if (pinching)
            {
                if (spread > 1f && apart > 1f) Zoom(apart / spread);
                Shift((mid - last) / height);
            }
            pinching = true;
            dragging = false;
            spread = apart;
            last = mid;
            return false;
        }
        if (pinching)
        {
            if (Input.touchCount > 0 || Input.GetMouseButton(0)) return false; // (wait for the last finger to go)
            pinching = false;
        }

        Vector2 at = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
        {
            dragging = !PointerInput.PointerOverMenu();
            last = at;
            dragged = 0f;
            pressedAt = Time.unscaledTime;
        }
        else if (dragging && Input.GetMouseButton(0))
        {
            Vector2 d = at - last;
            last = at;
            dragged += d.magnitude;
            if (dragged > height * 0.012f) Turn(d.x * 190f / height, -d.y * 130f / height);
        }
        if (Input.GetMouseButtonUp(0))
        {
            tapped = dragging && dragged <= height * 0.012f && Time.unscaledTime - pressedAt < 0.4f;
            dragging = false;
        }
        if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) lastRight = at;
        else if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
        {
            Shift((at - lastRight) / height);
            lastRight = at;
        }
        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f && !PointerInput.PointerOverMenu()) Zoom(Mathf.Pow(1.1f, Mathf.Clamp(wheel, -4f, 4f)));

        Vector2 keys = Vector2.zero;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) keys.x += 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) keys.x -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) keys.y += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) keys.y -= 1f;
        Vector2 stick = Controllers.RightStick();
        Turn((keys.x * 90f - stick.x * 130f) * dt, (keys.y * 60f - stick.y * 80f) * dt);
        float nearer = Controllers.TriggerPull();
        if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus)) nearer += 1f;
        if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus)) nearer -= 1f;
        if (nearer != 0f) Zoom(Mathf.Exp(nearer * 1.3f * dt));
        return tapped;
    }

    // ---------------------------------------------------------------- click!

    // Draws what the camera sees, bigger and smoother than the screen, whatever the graphics setting.
    // (Whoever asked gives it back with Destroy.)
    public RenderTexture Take()
    {
        float aspect = ScreenLayout.Aspect;
        int longest = Mathf.Clamp(Mathf.Max(Screen.width, Screen.height), 1920, 2560);
        int w = aspect >= 1f ? longest : Mathf.RoundToInt(longest * aspect), h = aspect >= 1f ? Mathf.RoundToInt(longest / aspect) : longest;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float scale = urp != null ? urp.renderScale : 1f;
        try
        {
            if (urp != null) urp.renderScale = 1f;
            return Draw(cam, w, h, urp != null ? urp.msaaSampleCount : 1);
        }
        finally { if (urp != null) urp.renderScale = scale; }
    }

    public static RenderTexture Draw(Camera camera, int w, int h, int smooth)
    {
        var big = new RenderTexture(w, h, 24) { antiAliasing = Mathf.Clamp(Mathf.ClosestPowerOfTwo(Mathf.Max(smooth, 1)), 1, 4) };
        RenderTexture before = camera.targetTexture;
        camera.aspect = w / (float)h;
        var request = new RenderPipeline.StandardRequest { destination = big };
        if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
        else
        {
            camera.targetTexture = big;
            camera.Render();
            camera.targetTexture = before;
        }
        camera.ResetAspect();
        if (big.antiAliasing == 1) return big;
        // (Reading straight from a smoothed picture isn't allowed in every browser.)
        var flat = new RenderTexture(w, h, 0);
        Graphics.Blit(big, flat);
        big.Release();
        Destroy(big);
        return flat;
    }

    // The part of it inside this window (0-1 from the bottom left), as a picture to keep.
    public static Texture2D Read(RenderTexture from, Rect window)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt(window.x * from.width), 0, from.width - 2), y = Mathf.Clamp(Mathf.RoundToInt(window.y * from.height), 0, from.height - 2);
        int w = Mathf.Clamp(Mathf.RoundToInt(window.width * from.width), 2, from.width - x), h = Mathf.Clamp(Mathf.RoundToInt(window.height * from.height), 2, from.height - y);
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = from;
        var picture = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        picture.ReadPixels(new Rect(x, y, w, h), 0, 0);
        picture.Apply();
        RenderTexture.active = before;
        return picture;
    }
}
