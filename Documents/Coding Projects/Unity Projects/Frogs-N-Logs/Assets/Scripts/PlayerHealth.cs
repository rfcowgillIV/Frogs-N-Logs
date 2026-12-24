using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour {

	public bool alive;
	[SerializeField]
	private GameObject pickupPrefab;


	// Use this for initialization
	void Start () {
		alive = true;
	}

	// Dec 2026: whose health it is (there can be several frogs: FrogState.cs).
	private PlayerMovement body;
	private FrogState State {
		get {
			if (body == null) body = GetComponent<PlayerMovement> ();
			return body != null && body.State != null ? body.State : Frogs.One;
		}
	}

	// Nov 2026: snakes, foxes and other ground hunters the frog jumped over. If one is still
	// underneath when the frog lands, it catches it after all.
	private readonly HashSet<Collider> jumpedOver = new HashSet<Collider> ();
	public static int JumpedOverCount { get; private set; }

	void OnTriggerEnter(Collider other) { using (Frogs.TurnOf (State)) Touched (other); }
	void OnTriggerStay(Collider other) { using (Frogs.TurnOf (State)) Touching (other); }

	private void Touched(Collider other) {
		if (other.CompareTag ("Enemy")) {
			if (JumpsOver (other)) return;
			Catch (other);
		}
	}

	private void Touching(Collider other) {
		if (jumpedOver.Count == 0 || !jumpedOver.Contains (other)) return;
		if (JumpsOver (other)) return;
		jumpedOver.Remove (other);
		Catch (other);
	}

	void OnTriggerExit(Collider other) {
		jumpedOver.Remove (other);
	}

	// True while the frog is in the air above something that hunts on the ground. The bird
	// flies, so it can still grab a jumping frog.
	private bool JumpsOver (Collider other) {
		if (!PlayerMovement.Airborne || other == null || other.GetComponentInParent<BirdMovement> () != null) return false;
		if (jumpedOver.Add (other)) JumpedOverCount++;
		return true;
	}

	// Nov 2026: also used by attacks that aren't touching (the pike, the Great Owl's dive).
	// attacker may be null.
	public void Catch (Collider attacker) { using (Frogs.TurnOf (State)) CatchHim (attacker); }

	private void CatchHim (Collider attacker) {
		if (!alive || Online.Guest) { // (online, the host decides)
			return;
		}
		if (attacker != null && BirdMovement.Resting && attacker.GetComponentInParent<BirdMovement> () != null) return; // (it's not hunting just now)
		// A lily-pad shield, a dodge hop (or the moment right after either) saves the frog.
		if (FrogEffects.TryAbsorbHit (attacker)) {
			return;
		}
		// Playing together: into a bubble, for a friend to pop (Party.cs).
		if (Party.Active) {
			Party.CaughtOne (State);
			return;
		}
		alive = false;

		//create the pickup particles
		GameObject particles = Instantiate(pickupPrefab, transform.position, Quaternion.identity);
		AudioManager.Register (particles);
	}
}
