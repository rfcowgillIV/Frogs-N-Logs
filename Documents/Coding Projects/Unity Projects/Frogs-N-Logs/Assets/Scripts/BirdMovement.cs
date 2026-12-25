using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BirdMovement : MonoBehaviour {

	[SerializeField]
	private Transform target;
	private UnityEngine.AI.NavMeshAgent birdAgent;
	private Animator birdAnimator;

	[SerializeField]
	private RandomSoundPlayer birdFootsteps;

	// Use this for initialization
	// Nov 2026: the bird's speed depends on the difficulty (Easy is slower, Hard is faster).
	// Hazards and the shop's laser can also slow it down for a while (1 = normal).
	public static float SpeedMultiplier = 1f;

	// Knocked dizzy (lily-pad shield, laser) until this time.
	public static float StunnedUntil;
	public static bool IsStunned { get { return Time.time < StunnedUntil; } }

	public static void Stun (float seconds) {
		StunnedUntil = Mathf.Max (StunnedUntil, Time.time + seconds);
	}
	private float baseSpeed;
	private float baseAcceleration;

	// Dec 2026: playing together, it soars off for a bit after it's caught somebody, so there's
	// time for a rescue.
	private static float restUntil;
	private Vector3 restSpot;
	private float nextRestSpot;
	// It also keeps its distance while a new player is still learning to hop (FrogsUITutorial.cs).
	public static bool Resting { get { return (Party.Active && Time.time < restUntil) || FrogsUI.BirdWaits; } }
	public static void Rest (float seconds) { restUntil = Mathf.Max (restUntil, Time.time + seconds); }

	void Start () {
		birdAgent = GetComponent<UnityEngine.AI.NavMeshAgent> ();
		birdAnimator = GetComponent<Animator> ();
		baseSpeed = birdAgent.speed;
		baseAcceleration = birdAgent.acceleration;
	}

	// Speed for this frame: difficulty x any temporary effect.
	private void ApplySpeed () {
		float m = DifficultyRules.BirdSpeedMultiplier (GameSettings.Difficulty) * SpeedMultiplier
		          * (Cheats.SlowBird ? 0.5f : 1f);
		birdAgent.speed = baseSpeed * m;
		birdAgent.acceleration = baseAcceleration * Mathf.Max (1f, m);
		birdAgent.isStopped = m <= 0.01f || IsStunned;
		if (IsStunned) {
			// Seeing stars: wobble on the spot.
			transform.Rotate (0f, 360f * Time.deltaTime, 0f);
		}
	}
	
	// Update is called once per frame
	public static FrogState Quarry { get; private set; } = Frogs.One;
	private float nextPick;
	private Vector3 lastSeen;
	private float nextSearch;

	// Dec 2026: playing online on somebody else's pond, it's where the host says it is (Online.cs).
	public static void Follow (bool stunned, bool resting) {
		StunnedUntil = stunned ? Time.time + 0.2f : 0f;
		restUntil = resting ? Time.time + 0.2f : 0f;
	}

	public void Copied (Vector3 at, float yaw) {
		if (birdAgent == null) birdAgent = GetComponent<UnityEngine.AI.NavMeshAgent> ();
		if (birdAgent.enabled) birdAgent.enabled = false;
		if (birdAnimator == null) birdAnimator = GetComponent<Animator> ();
		bool flying = (transform.position - at).sqrMagnitude > 0.000001f && !World.EagleAway;
		transform.SetPositionAndRotation (at, Quaternion.Euler (0f, yaw, 0f));
		if (birdFootsteps.enabled != flying) birdFootsteps.enabled = flying;
	}

	void Update () {
		if (Online.Guest) return;

		ApplySpeed ();

		// Dec 2026: with several frogs about, it goes for the nearest one it can see (FrogState.cs).
		if (Frogs.Several && Time.time > nextPick) {
			nextPick = Time.time + 0.4f;
			Quarry = Frogs.Quarry (Quarry, transform.position);
		}
		if (!Frogs.Several) Quarry = Frogs.One;
		if (Quarry.Object != null) target = Quarry.Object.transform;

		//Set the birds destination
		// Nov 2026: if the frog is hiding in the reeds, search around where it was last seen.
		if (Resting) {
			if (Time.time > nextRestSpot) {
				nextRestSpot = Time.time + 2.5f;
				Vector3 away = transform.position - Frogs.Middle;
				away.y = 0f;
				away = away.sqrMagnitude > 1f ? away.normalized : Vector3.forward;
				restSpot = Frogs.Middle + Quaternion.Euler (0f, Random.Range (-50f, 50f), 0f) * away * 17f;
				restSpot.x = Mathf.Clamp (restSpot.x, 4f - PlayArea.HalfX, PlayArea.HalfX - 4f);
				restSpot.z = Mathf.Clamp (restSpot.z, 4f - PlayArea.HalfZ, PlayArea.HalfZ - 4f);
				restSpot.y = PowerUpSpawner.GroundHeight (restSpot);
			}
			birdAgent.SetDestination (restSpot);
		} else if (!Quarry.Hidden) {
			lastSeen = target.position;
			birdAgent.SetDestination (target.position);
		} else if (Time.time > nextSearch) {
			nextSearch = Time.time + 1.5f;
			birdAgent.SetDestination (lastSeen + new Vector3 (Random.Range (-7f, 7f), 0f, Random.Range (-7f, 7f)));
		}

		//Measure the magnitude of the NavMeshAgent's Velocity
		float speed = birdAgent.velocity.magnitude;

		//pass the velocity to the animator compnent 
		birdAnimator.SetFloat ("Speed", speed);


		if (speed > 0f) {
			birdFootsteps.enabled = true;

		} else {
			birdFootsteps.enabled = false;
		}
	}
}
