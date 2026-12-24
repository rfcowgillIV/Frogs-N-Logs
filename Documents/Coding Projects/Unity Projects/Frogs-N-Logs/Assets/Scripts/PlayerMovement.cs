using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// PlayerMovement: steers the frog.
//
// LAG FIX (Nov 2026): in the 2017 version the frog had no speed of its own. It only moved
// when its hop animation pushed it forward ("root motion"), so pressing a key meant:
// wait for the hop to start -> lunge -> pause -> lunge. Letting go was worse: the
// animator was set to finish the whole hop before stopping, so the frog kept going.
//
// Now the frog moves at a steady speed the moment you press a key (reaching full speed
// in about a tenth of a second), and stops as soon as you let go. The hop animation
// still plays on top so it looks the same - it just doesn't steer anymore.
// The animator's Hop -> Idle transition no longer waits for the hop to finish, either.
//
// No more hop-scotch delays. Just hop.
public class PlayerMovement : MonoBehaviour {

	private Animator playerAnimator;
	private Vector3 movement;
	private float turningSpeed = 20f;
	private Rigidbody playerRigidbody;

	[SerializeField]
	private RandomSoundPlayer playerFootsteps;

	// Metres per second at full speed. Tuned to roughly match the old hop's average pace.
	[SerializeField]
	private float hopSpeed = 4.5f;

	// How quickly the frog gets up to speed / stops (metres per second, per second).
	[SerializeField]
	private float acceleration = 45f;

	// Dec 2026: what this frog is up to (FrogState.cs). The statics below are about the frog whose
	// turn it is (Frogs.Now), which is the only frog there is unless you're playing together.
	public FrogState State { get; private set; }
	public static FrogState Joining; // the next frog to wake up is this one (Party.cs)

	// Power-ups and shop upgrades multiply this (1 = normal speed).
	public static float SpeedMultiplier { get { return Frogs.Now.SpeedMultiplier; } set { Frogs.Now.SpeedMultiplier = value; } }

	// For the automated play tests: pretend a direction is being held.
	public static Vector3? TestMoveOverride;

	// Clock mode's autopilot steers here (ClockPilot.cs).
	public static Vector3 AutoMove;

	// For the automated play tests: the old 2017 root-motion movement, to compare speeds.
	public static bool ClassicRootMotion;

	public float CurrentSpeed { get; private set; }
	private Vector3 velocity;

	// ---- Nov 2026: dodge hop and slippery ice ----
	// Dodge hop (Shift / gamepad A / DODGE button): a quick 4 m leap. You can't be caught
	// while leaping. Recharges in a couple of seconds.
	public const float DodgeSpeed = 18f;
	public const float DodgeSeconds = 0.22f;
	public static float DodgeCooldown { get { return Rewards.DodgeCooldown * Heroes.DodgeRest; } } // 2.5 s (Quick dodge reward: 1.6 s)
	public static float DodgeReadyAt { get { return Frogs.Now.DodgeReadyAt; } set { Frogs.Now.DodgeReadyAt = value; } }
	public static bool Dodging { get { return Online.Guest ? Frogs.Now.CopyLeaping : Time.time < Frogs.Now.DodgeUntil; } }
	public static int DodgeCount { get; private set; } // Dec 2026: for the tutorial

	// ---- Nov 2026: jump ----
	// Jump (Space or J / controller left button / JUMP button): straight up and down, no
	// recharge: jump again the moment you land (a press just before landing is remembered).
	// The frog sails over snakes, foxes and thin ice, but the bird can still snatch it from
	// the air. The frog's body stays on the ground (it's pinned there for physics); only
	// the model rises (CharacterVisual.cs).
	// 0.55 s and 1.3 m (Super jump reward: 0.7 s and 1.9 m).
	public static float JumpSeconds { get { return Rewards.JumpSeconds; } }
	public static float JumpHeight { get { return Rewards.JumpHeight * Heroes.JumpScale; } }
	private const float JumpBuffer = 0.15f;
	public static float JumpReadyAt { get { return Frogs.Now.JumpReadyAt; } set { Frogs.Now.JumpReadyAt = value; } }
	public static int JumpCount { get; private set; }
	public static bool Airborne { get { return Online.Guest ? Frogs.Now.CopyUp : Time.time < Frogs.Now.JumpStart + JumpSeconds || Gliding || Afloat; } }

	// ---- Dec 2026, Chapter 2 (World.cs) ----
	// Treetops: press jump again in the air and the frog glides on a leaf, further and slower down.
	public const float GlideSeconds = 1.25f;
	public const float GlideSpeed = 1.45f;
	public static bool Gliding { get { return Time.time < Frogs.Now.GlideStart + GlideSeconds; } }
	public static void EndGlide () { Frogs.Now.GlideStart = -10f; }
	// Under the Pond: high enough off the bottom to pass over things.
	public static bool Afloat { get { return Frogs.Now.Afloat; } set { Frogs.Now.Afloat = value; } }

	// How high the frog is right now (metres): a smooth arc up and back down.
	public static float JumpLift {
		get {
			if (Online.Guest) return Frogs.Now.CopyLift;
			if (Gliding) return Frogs.Now.GlideFrom * (1f - Mathf.Pow ((Time.time - Frogs.Now.GlideStart) / GlideSeconds, 2.2f));
			float t = (Time.time - Frogs.Now.JumpStart) / JumpSeconds;
			if (t < 0f || t >= 1f) return 0f;
			return JumpHeight * 4f * t * (1f - t);
		}
	}

	// Returns true if the frog left the ground (false while already in the air or stuck).
	public bool Jump () { using (Frogs.TurnOf (State)) return TryJump (); }

	private bool TryJump () {
		if (!enabled || Time.timeScale == 0f || Time.time < JumpReadyAt) return false; // not while paused
		if (World.Active != null && World.Active.TakesJump ()) return true; // swimming
		if (Airborne) {
			if (World.Active != null && World.Active.CanGlide && !Gliding && JumpLift > 0.25f) {
				State.GlideFrom = Mathf.Max (JumpLift, JumpHeight * 0.75f);
				State.GlideStart = Time.time;
				State.JumpStart = -10f;
				AudioDirector.Play ("Glide", 0.7f);
				return true;
			}
			State.JumpQueuedUntil = Time.time + JumpBuffer; // jump again on landing
			return false;
		}
		if (Stuck) return false;
		State.JumpStart = Time.time;
		State.JumpQueuedUntil = 0f;
		JumpCount++;
		if (World.Active != null) World.Active.Jumped (); // (the bats heard that)
		AudioDirector.Play ("Hop", 0.55f);
		return true;
	}

	// Dec 2026: camera views (FollowCamera.cs). Up on the stick or keys hops the way the
	// camera faces (in Classic that's north, as always). In first person with "Camera follows
	// the frog" on, left / right turn your head instead (SteerInput) and up / down hop
	// forward / back.
	public static float SteerInput { get; private set; }

	public static Vector3 CameraRelative (Vector3 raw) {
		SteerInput = 0f;
		if (raw == Vector3.zero) return raw;
		if (FollowCamera.ActiveView == CameraView.FirstPerson && GameSettings.CameraFollow) {
			SteerInput = raw.x;
			raw = new Vector3 (0f, 0f, raw.z);
		}
		float yaw = FollowCamera.ForwardYaw;
		return Mathf.Abs (yaw) < 0.01f ? raw : Quaternion.Euler (0f, yaw, 0f) * raw;
	}

	// 1 = normal grip. Lower = slippery (Winter ice): the frog takes longer to speed up,
	// turn and stop, so it slides.
	public static float Grip { get { return Frogs.Now.Grip; } set { Frogs.Now.Grip = value; } }

	public static PlayerMovement Instance { get; private set; }

	void Awake () {
		State = Joining ?? Frogs.One;
		if (State == Frogs.One) {
			Instance = this;
			Frogs.JustOne ();
		}
		State.Reset ();
		State.Body = this;
		State.Object = gameObject;
	}

	// Giant mushrooms (Autumn Woods) launch the frog forward. Not limited by the dodge recharge.
	public void Bounce (float seconds = 0.35f) { using (Frogs.TurnOf (State)) BounceOn (seconds); }

	private void BounceOn (float seconds) {
		Vector3 dir = movement.sqrMagnitude > 0.01f ? movement.normalized : transform.forward;
		dir.y = 0f;
		State.DodgeDirection = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
		State.DodgeUntil = Time.time + seconds;
		State.DodgePace = 1f;
		FrogEffects.InvulnerableUntil = Mathf.Max (FrogEffects.InvulnerableUntil, Time.time + seconds);
	}

	// Thin ice (Winter Freeze): stuck for a moment after falling through.
	public static float StuckUntil { get { return Frogs.Now.StuckUntil; } set { Frogs.Now.StuckUntil = value; } }
	public static bool Stuck { get { return Time.time < StuckUntil; } }

	// Leap in the direction you're steering (or the way you're facing). Returns true if it
	// happened (false while recharging).
	public bool Dodge () { using (Frogs.TurnOf (State)) return TryDodge (); }

	private bool TryDodge () {
		if (!enabled || Time.time < DodgeReadyAt) return false;
		Vector3 dir = movement.sqrMagnitude > 0.01f ? movement.normalized : transform.forward;
		dir.y = 0f;
		if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
		State.DodgeDirection = dir.normalized;
		State.DodgeUntil = Time.time + DodgeSeconds;
		State.DodgePace = Heroes.DodgeReach;
		DodgeReadyAt = Time.time + DodgeCooldown;
		DodgeCount++;
		if (World.Active != null) World.Active.Dodged ();
		// Can't be caught mid-leap (and for a moment after landing).
		FrogEffects.InvulnerableUntil = Mathf.Max (FrogEffects.InvulnerableUntil, Time.time + DodgeSeconds + 0.15f);
		velocity = State.DodgeDirection * hopSpeed * SpeedMultiplier;
		AudioDirector.Play ("Dodge", 0.7f);
		Heroes.Dodged (State); // (Biscuit barks, Marmalade pounces...)
		return true;
	}

	void Start () {
		//Gather the components from the Player GameObject
		playerAnimator = GetComponent<Animator> ();
		playerRigidbody = GetComponent<Rigidbody> ();
		// Nov 2026: physics runs 50 times a second; interpolate so the frog glides smoothly
		// on 120 Hz+ screens instead of stepping.
		if (playerRigidbody != null) playerRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
	}

	void OnEnable () {
		// The Start / A press that began the round shouldn't also dodge.
		State.DodgeReadyAt = Mathf.Max (State.DodgeReadyAt, Time.time + 0.3f);
		State.JumpReadyAt = Time.time + 0.3f; // ...or jump (Space starts a round too)
	}

	void OnDisable () {
		// Stop dead when the game pauses controls (title screen, game over).
		if (playerRigidbody != null && !playerRigidbody.isKinematic) {
			playerRigidbody.linearVelocity = new Vector3 (0f, playerRigidbody.linearVelocity.y, 0f);
		}
		CurrentSpeed = 0f;
		velocity = Vector3.zero;
		if (playerAnimator != null) {
			playerAnimator.SetFloat ("Speed", 0f);
		}
		if (playerFootsteps != null) {
			playerFootsteps.enabled = false;
		}
	}

	// Update is called once per frame
	void Update () {
		if (Online.Guest) return; // (the host's looking after him: Copied)
		using (Frogs.TurnOf (State)) Steer ();
	}

	private void Steer () {

		if (Party.Active) {
			// Playing together: everyone has their own controls (PartyInput.cs).
			movement = Party.MoveFor (State);
		} else if (TestMoveOverride.HasValue) {
			movement = TestMoveOverride.Value;
		} else if (ClockMode.Active) {
			// Clock mode: the frog plays by itself (ClockPilot.cs).
			movement = AutoMove;
		} else {
			// Keyboard (changeable in Pause > Controls; arrow keys always work too) and
			// controller sticks.
			movement = CameraRelative (KeyBindings.KeyboardMove ());

			// Touch & mouse: if no key is pressed, hop toward the finger/mouse while it's held
			// (see PointerInput.cs). Keyboard always wins if both are used.
			if (movement == Vector3.zero) {
				movement = PointerInput.WorldDirectionTowardPointer (Camera.main, transform.position);
			}
		}

		// Stuck in thin ice: can't move for a moment.
		if (Stuck) {
			movement = Vector3.zero;
		}

		// Diagonals shouldn't be faster than straight lines.
		if (movement.sqrMagnitude > 1f) {
			movement.Normalize ();
		}

		if (Party.Active ? Party.Pressed (State, KeyBindings.DodgeHop) : KeyBindings.DodgePressed ()) {
			Dodge ();
		}

		if ((Party.Active ? Party.Pressed (State, KeyBindings.Jump) : KeyBindings.JumpPressed ()) || (!Airborne && Time.time < State.JumpQueuedUntil)) {
			Jump ();
		}
	}

	// Unity calls this instead of applying the hop animation's own movement, because this
	// script now does the moving. (Only the 2017 comparison mode uses the animation's push.)
	void OnAnimatorMove () {
		if (ClassicRootMotion && playerAnimator != null && playerRigidbody != null) {
			playerRigidbody.MovePosition (playerRigidbody.position + playerAnimator.deltaPosition);
		}
	}

	void FixedUpdate () {
		if (Online.Guest) return;
		using (Frogs.TurnOf (State)) Hop ();
	}

	// Dec 2026: playing online on somebody else's pond, he's where the host says he is (Online.cs).
	private bool tame;

	public void Copied (Vector3 at, float yaw, float speed) {
		if (!tame) {
			// (He doesn't bump into anything or set anything off here.)
			tame = true;
			foreach (Collider c in GetComponentsInChildren<Collider> ()) c.enabled = false;
			if (playerRigidbody == null) playerRigidbody = GetComponent<Rigidbody> ();
			if (playerRigidbody != null) {
				playerRigidbody.interpolation = RigidbodyInterpolation.None;
				playerRigidbody.isKinematic = true;
			}
		}
		transform.SetPositionAndRotation (at, Quaternion.Euler (0f, yaw, 0f));
		CurrentSpeed = speed;
		bool hopping = speed > 0.4f && !State.Bubbled && GameState.Current != null && GameState.Current.IsPlaying;
		if (playerFootsteps != null && playerFootsteps.enabled != hopping) playerFootsteps.enabled = hopping;
		if (playerAnimator != null) playerAnimator.SetFloat ("Speed", hopping ? 3f : 0f);
	}

	private void Hop () {
		bool moving = movement != Vector3.zero;

		if (!ClassicRootMotion) {
			// Ease toward the target speed so starts and stops feel snappy but not robotic.
			// The frog is moved directly (like the old hop did) rather than pushed with physics
			// forces: its body sits slightly in the ground, and ground friction would otherwise
			// hold it in place.
			Vector3 target = movement * hopSpeed * SpeedMultiplier * (Gliding ? GlideSpeed : 1f);
			velocity = Vector3.MoveTowards (velocity, target, acceleration * Mathf.Clamp (Grip, 0.05f, 1f) * Time.fixedDeltaTime);
			// (World.Push: riding a log, a current, the wind - Chapter 2.)
			Vector3 pace = (Dodging ? State.DodgeDirection * DodgeSpeed * State.DodgePace : velocity) + World.Push + State.Nudge;
			if (pace != Vector3.zero) playerRigidbody.MovePosition (playerRigidbody.position + pace * Time.fixedDeltaTime);
			// No leftover sliding from bumps.
			playerRigidbody.linearVelocity = new Vector3 (0f, playerRigidbody.linearVelocity.y, 0f);
			CurrentSpeed = velocity.magnitude;
		}

		//if the player is steering...
		if (moving) {

			//...then turn toward the movement direction...
			Quaternion targetRotation = Quaternion.LookRotation (movement, Vector3.up);
			Quaternion newRotation = Quaternion.Lerp (playerRigidbody.rotation, targetRotation, turningSpeed * Time.fixedDeltaTime);
			playerRigidbody.MoveRotation (newRotation);

			//... play the hop animation (a little faster when the frog is boosted)...
			playerAnimator.SetFloat ("Speed", 3f);
			playerAnimator.speed = Mathf.Clamp (SpeedMultiplier, 1f, 2f);

			//... and play footstep sounds.
			playerFootsteps.enabled = true;

		} else {
			//Otherwise, don't play the hop animation or footsteps.
			playerAnimator.SetFloat ("Speed", 0f);
			playerAnimator.speed = 1f;
			playerFootsteps.enabled = false;
		}
	}
}
