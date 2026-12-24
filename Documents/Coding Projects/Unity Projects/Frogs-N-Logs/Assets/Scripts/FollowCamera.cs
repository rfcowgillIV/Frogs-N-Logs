using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// The camera that follows the frog.
//
// Dec 2026: three views (Settings > Game > Camera, or press the right stick in / V to switch):
//
//   Classic        high above the pond, looking down (the original 2017 view)
//   Third person   just behind and above the frog
//   First person   through the frog's eyes (the frog itself is hidden; its shadow stays)
//
// The right stick (or holding the right mouse button and moving the mouse) turns the camera in
// third and first person. "Camera follows the frog" (on by default):
//   third person   the camera swings round behind the frog as it hops
//   first person   left / right on the stick turns your head, up / down hops forward / back
// With it off (free look), the camera stays where you point it and the stick moves the frog
// relative to the camera, sideways included. Hops always go the way the camera faces
// (PlayerMovement.CameraRelative); in Classic that's simply up = north as before.
//
// Clock mode always uses Classic. Lights, camera, frog's-eye view!
public enum CameraView { Classic = 0, ThirdPerson = 1, FirstPerson = 2 }

public class FollowCamera : MonoBehaviour {

	[SerializeField]
	private Transform player;
	[SerializeField]
	private Vector3 offset;
	private float cameraFollowSpeed = 5f;

	// Nov 2026: how much farther back to sit on very tall screens (see ScreenFitCamera).
	public static float DistanceScale = 1f;

	// ---- Dec 2026: camera views ----
	public const float ThirdPersonDistance = 6.5f;
	public const float ThirdPersonHeight = 1.0f;   // what the camera looks at, above the frog's feet
	public const float EyeHeight = 0.55f;
	public const float TurnSpeed = 130f;           // degrees a second at full stick
	public const float FollowTurnSpeed = 90f;      // how quickly the camera swings behind the frog

	public static FollowCamera Instance { get; private set; }

	// Where the camera points, in degrees: yaw round the pond, pitch down from level.
	public float Yaw { get; private set; }
	public float Pitch { get; private set; }

	// For the play tests: move the camera as if the right stick were held.
	public static Vector2? TestLook;

	// The 2017 camera only ever looked down at the ground, so it never drew a sky. Looking out
	// across the pond needs one: a soft sky blue behind everything (Classic is left untouched).
	public static readonly Color SkyColor = new Color (0.56f, 0.74f, 0.93f);
	private Camera cam;
	private CameraClearFlags classicClear;
	private Color classicBackground;
	private bool classicStopNaN;

	private Quaternion classicRotation;
	private CameraView shownView = CameraView.Classic;
	private float lastLookTime = -10f;
	private bool needsSwitch = true;
	private Vector3 lastMouse;
	private readonly Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> hiddenFrog =
		new Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> ();

	// The view in use right now (Classic in clock mode).
	public static CameraView ActiveView {
		get { return ClockMode.Active || Party.Active ? CameraView.Classic : GameSettings.CameraView; }
	}

	// The direction "up" on the stick means, flattened onto the ground.
	public static float ForwardYaw {
		get {
			// Classic: up is north, exactly as it always was.
			return Instance != null && Instance.enabled && Instance.shownView != CameraView.Classic ? Instance.Yaw : 0f;
		}
	}

	void Awake () {
		Instance = this;
		classicRotation = transform.rotation;
		cam = GetComponent<Camera> ();
		if (cam != null) {
			classicClear = cam.clearFlags;
			classicBackground = cam.backgroundColor;
			UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData ();
			classicStopNaN = data != null && data.stopNaN;
		}
	}

	// Dec 2026: the start screen (TitleScene.cs) looks out across the pond too.
	public Quaternion ClassicRotation { get { return classicRotation; } }
	public void ShowSky (bool show) { ApplySky (!show); }
	private bool drawsSky;
	private static Material paintedSky;

	// Sky behind the low views; the original settings in Classic.
	private void ApplySky (bool classic) {
		if (cam == null) return;
		drawsSky = !classic;
		if (paintedSky == null) {
			Shader shader = Resources.Load<Shader> ("FrogsSky"); // clouds, and stars at Night
			if (shader != null && shader.isSupported) paintedSky = new Material (shader) { hideFlags = HideFlags.DontSave };
		}
		if (!classic && paintedSky != null) RenderSettings.skybox = paintedSky;
		cam.clearFlags = classic ? classicClear : paintedSky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
		cam.backgroundColor = classic ? classicBackground : SkyColor;
		UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData ();
		if (data != null) data.stopNaN = classic ? classicStopNaN : true; // no black blocks from the bright sky
	}

	// For the play tests.
	public bool DrawsSky { get { return cam != null && drawsSky && cam.backgroundColor == SkyColor; } }

	void OnDestroy () {
		if (Instance == this) Instance = null;
	}

	// Dec 2026: jump straight to the frog (he's just been put somewhere new).
	public void Snap () {
		if (player == null) return;
		if (Party.Active) {
			Party.ResetZoom ();
			transform.rotation = classicRotation;
			transform.position = Frogs.Middle + offset * DistanceScale;
			return;
		}
		if (ActiveView == CameraView.Classic) {
			transform.rotation = classicRotation;
			transform.position = player.position + offset * DistanceScale;
		} else {
			transform.position = player.position + Vector3.up * ThirdPersonHeight - Quaternion.Euler (Pitch, Yaw, 0f) * Vector3.forward * ThirdPersonDistance;
		}
	}

	void OnDisable () {
		ShowFrog (true);
	}

	void OnEnable () {
		needsSwitch = true; // re-apply the view (e.g. hide the frog again in first person)
	}

	// BUG FIX (2026): LateUpdate instead of Update. LateUpdate runs after the
	// frog has moved this frame, so the camera follows smoothly instead of
	// lagging one frame behind and jittering. Lights, camera, smooth action!
	void LateUpdate () {
		if (player == null) return;
		CameraView view = ActiveView;
		if (view != shownView || needsSwitch) {
			needsSwitch = false;
			SwitchTo (view);
		}

		// Playing together: everyone in view (Party.cs), unless the game has a camera of its own (FairGames.cs).
		if (Party.Active) {
			if (FairGame.Active != null && FairGame.Active.PoseCamera (cam)) return;
			Vector3 away = offset * DistanceScale;
			transform.rotation = classicRotation;
			Vector3 at = Party.Heart + away * Party.ZoomFor (cam, classicRotation, away);
			transform.position = Vector3.Lerp (transform.position, at, cameraFollowSpeed * Time.deltaTime);
			return;
		}

		if (view == CameraView.Classic) {
			Vector3 newPosition = player.position + offset * DistanceScale;
			transform.position = Vector3.Lerp (transform.position, newPosition, cameraFollowSpeed * Time.deltaTime);
			return;
		}

		Look (view);
		Quaternion aim = Quaternion.Euler (Pitch, Yaw, 0f);
		float lift = PlayerMovement.JumpLift + World.Perch;
		if (view == CameraView.ThirdPerson) {
			Vector3 target = player.position + Vector3.up * (ThirdPersonHeight + lift * 0.5f);
			Vector3 wanted = target - aim * Vector3.forward * ThirdPersonDistance;
			// Never dip under the ground.
			float ground = PowerUpSpawner.GroundHeight (wanted) + 0.4f;
			if (wanted.y < ground) wanted.y = ground;
			transform.position = Vector3.Lerp (transform.position, wanted, 10f * Time.deltaTime);
			transform.rotation = Quaternion.LookRotation (target - transform.position, Vector3.up);
		} else {
			if (Time.frameCount % 30 == 0) ShowFrog (false); // a skin or hat put on since
			transform.position = player.position + Vector3.up * (EyeHeight + lift) + Quaternion.Euler (0f, Yaw, 0f) * Vector3.forward * 0.25f;
			transform.rotation = aim;
		}
	}

	private void SwitchTo (CameraView view) {
		CameraView from = shownView;
		shownView = view;
		ApplySky (view == CameraView.Classic);
		if (view == CameraView.Classic && from == CameraView.Classic) {
			ShowFrog (true); // keep the classic glide in from the title screen
			return;
		}
		if (view == CameraView.Classic) {
			transform.rotation = classicRotation;
			transform.position = player.position + offset * DistanceScale;
		} else if (from == CameraView.Classic) {
			// Start looking the way the frog faces.
			Vector3 f = player.forward;
			f.y = 0f;
			Yaw = f.sqrMagnitude > 0.001f ? Mathf.Atan2 (f.x, f.z) * Mathf.Rad2Deg : 0f;
		}
		Pitch = view == CameraView.ThirdPerson ? 25f : 8f;
		if (view == CameraView.ThirdPerson) {
			transform.position = player.position + Vector3.up * ThirdPersonHeight - Quaternion.Euler (Pitch, Yaw, 0f) * Vector3.forward * ThirdPersonDistance;
		}
		ShowFrog (view != CameraView.FirstPerson);
	}

	private void Look (CameraView view) {
		bool frozen = GameState.MenuOpen || Time.timeScale == 0f;
		Vector2 look = frozen ? Vector2.zero : (TestLook ?? Controllers.RightStick ());
		if (look.sqrMagnitude > 0.0001f) {
			lastLookTime = Time.time;
			Yaw += look.x * TurnSpeed * Time.deltaTime;
			Pitch -= look.y * TurnSpeed * 0.6f * Time.deltaTime;
		}
		// Desktop: hold the right mouse button and move the mouse.
		Vector3 mouse = Input.mousePosition;
		if (!frozen && Input.GetMouseButton (1) && !Application.isMobilePlatform) {
			Vector3 d = mouse - lastMouse;
			if (d.sqrMagnitude > 0f) {
				lastLookTime = Time.time;
				Yaw += d.x * 0.25f;
				Pitch -= d.y * 0.15f;
			}
		}
		lastMouse = mouse;
		float minPitch = view == CameraView.ThirdPerson ? 5f : -35f;
		float maxPitch = view == CameraView.ThirdPerson ? 70f : 70f;
		Pitch = Mathf.Clamp (Pitch, minPitch, maxPitch);

		if (!GameSettings.CameraFollow) return;
		if (view == CameraView.FirstPerson) {
			// Steering: left / right on the stick (or A / D) turns your head.
			Yaw += PlayerMovement.SteerInput * TurnSpeed * 0.85f * Time.deltaTime;
		} else if (PlayerMovement.Instance != null && PlayerMovement.Instance.CurrentSpeed > 0.5f && Time.time - lastLookTime > 1.2f) {
			// Third person: swing round behind the frog as it hops (not while you're aiming).
			Vector3 f = player.forward;
			f.y = 0f;
			if (f.sqrMagnitude > 0.001f) {
				float behind = Mathf.Atan2 (f.x, f.z) * Mathf.Rad2Deg;
				Yaw = Mathf.MoveTowardsAngle (Yaw, behind, FollowTurnSpeed * Time.deltaTime);
			}
		}
		Yaw = Mathf.Repeat (Yaw + 180f, 360f) - 180f;
	}

	// First person hides the frog (you're looking out of its eyes) but keeps its shadow.
	private void ShowFrog (bool show) {
		if (show) {
			foreach (KeyValuePair<Renderer, UnityEngine.Rendering.ShadowCastingMode> pair in hiddenFrog) {
				if (pair.Key != null) pair.Key.shadowCastingMode = pair.Value;
			}
			hiddenFrog.Clear ();
			return;
		}
		if (player == null) return;
		foreach (Renderer r in player.GetComponentsInChildren<Renderer> (true)) {
			if (r is LineRenderer || r is TrailRenderer || r is ParticleSystemRenderer) continue; // the tongue etc. stay
			if (hiddenFrog.ContainsKey (r)) continue;
			hiddenFrog[r] = r.shadowCastingMode;
			r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
		}
	}

	// For the play tests.
	public bool FrogHidden { get { return hiddenFrog.Count > 0; } }
	public CameraView ShownView { get { return shownView; } }

	// Switch to the next view: Classic -> Third person -> First person -> Classic.
	public static void NextView () {
		GameSettings.CameraView = (CameraView) (((int) GameSettings.CameraView + 1) % 3);
	}

	public static string ViewName (CameraView view) {
		switch (view) {
			case CameraView.ThirdPerson: return "Third person";
			case CameraView.FirstPerson: return "First person";
			default: return "Classic";
		}
	}
}
