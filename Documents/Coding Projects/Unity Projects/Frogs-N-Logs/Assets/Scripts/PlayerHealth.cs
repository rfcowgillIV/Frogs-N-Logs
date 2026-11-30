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

	// Nov 2026: snakes, foxes and other ground hunters the frog jumped over. If one is still
	// underneath when the frog lands, it catches it after all.
	private readonly HashSet<Collider> jumpedOver = new HashSet<Collider> ();
	public static int JumpedOverCount { get; private set; }

	void OnTriggerEnter(Collider other) {
		if (other.CompareTag ("Enemy")) {
			if (JumpsOver (other)) return;
			Catch (other);
		}
	}

	void OnTriggerStay(Collider other) {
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
	public void Catch (Collider attacker) {
		if (!alive) {
			return;
		}
		// A lily-pad shield, a dodge hop (or the moment right after either) saves the frog.
		if (FrogEffects.TryAbsorbHit (attacker)) {
			return;
		}
		alive = false;

		//create the pickup particles
		GameObject particles = Instantiate(pickupPrefab, transform.position, Quaternion.identity);
		AudioManager.Register (particles);
	}
}
