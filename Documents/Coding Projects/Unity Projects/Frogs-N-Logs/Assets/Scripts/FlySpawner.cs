using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// FlySpawner: keeps the pond stocked with flies.
//
// Nov 2026:
//  - How many flies there are depends on the difficulty (Easy has more, Hard has fewer).
//  - Flies are now REUSED instead of being destroyed and re-created every time one is
//    eaten ("object pooling"). Creating objects mid-game causes tiny stutters, especially
//    in a web browser, so an eaten fly just hides and pops back up somewhere new.
//    Reduce, reuse, re-fly-cle.
public class FlySpawner : MonoBehaviour {

	[SerializeField]
	private GameObject flyPrefab;

	[SerializeField]
	private int totalyFlyMinimum = 12;

	private float spawnArea = 25f;

	// Number of flies currently out and about.
	public static int totalFlies;

	// Flies that are out right now (used by the shop's fly magnet).
	public static readonly List<GameObject> ActiveFlies = new List<GameObject> ();

	private static FlySpawner instance;
	private readonly Stack<GameObject> sleepingFlies = new Stack<GameObject> ();

	// The fly model, shared with the golden-fly power-up.
	public GameObject FlyPrefab {
		get { return flyPrefab; }
	}

	public int FlyMinimum {
		get {
			int n = DifficultyRules.FlyMinimum (GameSettings.Difficulty, totalyFlyMinimum);
			// A bigger pond gets a few more flies; the Fly frenzy cheat doubles them.
			n += Mathf.RoundToInt ((PlayArea.HalfSize - 30f) / 3f);
			n = Mathf.RoundToInt (n * Weather.FlyFactor); // rainstorms bring out more flies
			n = Mathf.RoundToInt (n * Party.FlyFactor); // more frogs, more flies
			if (World.Active != null) n = World.Active.Flies (n); // Chapter 2
			return Cheats.FlyFrenzy ? n * 2 : n;
		}
	}

	void Awake () {
		instance = this;
		ActiveFlies.Clear ();
	}

	void OnDestroy () {
		if (instance == this) {
			instance = null;
		}
	}

	// Use this for initialization
	void Start () {
		totalFlies = 0;
	}
	
	// Update is called once per frame
	void Update () {
		if (Online.Guest) return; // (the host's flies: Copy)

		//while the total number of flies is less than the minimum...
		int minimum = FlyMinimum;
		while (totalFlies < minimum) {

			//... then increment the total number of flies...
			totalFlies++;

			//... and put a fly somewhere random.
			Spawn (RandomPosition ());
		}
	}

	// Dec 2026: send every fly somewhere new (a new place to explore).
	public static void Scatter () {
		if (Online.Guest) return;
		foreach (GameObject fly in new List<GameObject> (ActiveFlies)) if (fly != null) Recycle (fly);
	}

	public Vector3 RandomPosition () {
		if (World.Active != null) {
			Vector3 p = World.Active.FlySpot ();
			p.y = Mathf.Max (PowerUpSpawner.GroundHeight (p), Biome.WaterLevel - 0.1f) + 1f;
			return p;
		}
		// Nov 2026: the pond grows each level (PlayArea), and the flies spread out with it.
		float area = Mathf.Max (spawnArea, PlayArea.Inner (5f));
		Vector3 spot = Vector3.zero;
		for (int i = 0; i < 14; i++) {
			spot = new Vector3 (Random.Range (-area, area), 2f, Random.Range (-area, area));
			// Dec 2026: only where somebody can get to it.
			if (!PlayArea.BuildingDone || PlayArea.CanReach (spot)) break;
		}
		return spot;
	}

	private void Spawn (Vector3 position) {
		GameObject fly;
		if (sleepingFlies.Count > 0) {
			// Wake up a fly that was eaten earlier.
			fly = sleepingFlies.Pop ();
			fly.transform.SetPositionAndRotation (position, Quaternion.identity);
			fly.SetActive (true);
		} else {
			// First time: create a new fly.
			fly = Instantiate (flyPrefab, position, Quaternion.identity);
			AudioManager.Register (fly);
		}
		ActiveFlies.Add (fly);
		// Nov 2026: dragonflies, fireflies and bees in the later levels.
		FlyKind.Assign (fly);
		Online.Enter (Cast.Fly, fly);
	}

	// Dec 2026: playing online on somebody else's pond (OnlineMirror.cs). One of the host's flies,
	// to look at: it buzzes round and round, but nobody can eat it here.
	public static GameObject Copy (FlyKind.Type kind, Vector3 at) {
		if (instance == null) return null;
		GameObject fly = Instantiate (instance.flyPrefab, at, Quaternion.identity);
		foreach (FlyPickUp p in fly.GetComponentsInChildren<FlyPickUp> (true)) p.enabled = false;
		foreach (Collider c in fly.GetComponentsInChildren<Collider> (true)) c.enabled = false;
		AudioManager.Register (fly);
		ActiveFlies.Add (fly);
		FlyKind k = fly.GetComponent<FlyKind> ();
		if (k == null) k = fly.AddComponent<FlyKind> ();
		k.Set (kind);
		return fly;
	}

	// All of them, away!
	public static void Shoo () {
		foreach (GameObject fly in ActiveFlies) if (fly != null) Destroy (fly);
		ActiveFlies.Clear ();
	}

	// Called by FlyPickUp when a fly is eaten.
	public static void Recycle (GameObject fly) {
		totalFlies--;
		ActiveFlies.Remove (fly);
		if (instance != null) {
			fly.SetActive (false);
			instance.sleepingFlies.Push (fly);
		} else {
			Destroy (fly);
		}
	}
}
