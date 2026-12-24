using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// DriftingLog (added Nov 2026): logs that roll slowly across the swamp.
//
// They shove the frog out of the way (and can push you right into trouble), but the bird
// has to go AROUND them, so a log between you and the bird buys you precious seconds.
// Frogs-N-LOGS finally lives up to its name.
//
// Dec 2026: a jumping frog sails over them (PlayerMovement.Jump). Land on one and it shoves
// you off again.
public class DriftingLog : MonoBehaviour
{
    // Every log in the pond (Storybook.cs flattens the grass under them).
    public static readonly List<DriftingLog> All = new List<DriftingLog>();
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    private float nextDust;
    private Vector3 direction;
    private float speed;
    private float travelled;
    private float distance;
    private Rigidbody body;
    private Transform visual;
    private Collider solid;
    private readonly Collider[][] frogColliders = new Collider[FrogState.Most][];
    private readonly GameObject[] frogSeen = new GameObject[FrogState.Most];
    private readonly bool[] ignoring = new bool[FrogState.Most];

    // For the play tests: true while this log lets a jumping frog pass over it.
    public bool LettingFrogOver { get { return ignoring[0]; } }

    public static DriftingLog Create(Material bark)
    {
        // Start just inside one wall and roll to the opposite one.
        bool alongX = Random.value < 0.5f;
        float lane = Random.Range(-PlayArea.Inner(8f), PlayArea.Inner(8f));
        float edge = PlayArea.HalfSize - 3f; // start just inside the (growing) walls
        float sign = Random.value < 0.5f ? 1f : -1f;
        Vector3 dir = alongX ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);
        Vector3 start = alongX ? new Vector3(-edge * sign, 0f, lane) : new Vector3(lane, 0f, -edge * sign);

        var root = new GameObject("Drifting Log");
        start.y = PowerUpSpawner.GroundHeight(start) + 0.5f;
        root.transform.position = start;
        // Lie the log across its direction of travel.
        root.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log.name = "Log";
        log.transform.SetParent(root.transform, false);
        log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // cylinder axis -> sideways
        log.transform.localScale = new Vector3(0.9f, 2.2f, 0.9f);    // 4.4 m long, 0.9 m thick
        Destroy(log.GetComponent<Collider>());
        var renderer = log.GetComponent<Renderer>();
        renderer.sharedMaterial = bark != null ? bark : SnakeHazard.Toon(new Color(0.45f, 0.30f, 0.17f), 0.1f);

        // Dec 2026: the storybook log (moss, rings, a sprouting twig) instead of the plain cylinder.
        GameObject mossy = StoryModel.Build("Log", log.transform, 0.05f);
        if (mossy != null)
        {
            renderer.enabled = false;
            log.transform.localScale = Vector3.one;
            mossy.transform.localRotation = Quaternion.Euler(0f, 0f, -90f); // (the model lies along x)
        }

        var capsule = root.AddComponent<CapsuleCollider>();
        capsule.direction = 0; // x axis
        capsule.height = 4.4f;
        capsule.radius = 0.45f;

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = Online.Guest ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;

        // The bird (and snake) path around it.
        var obstacle = root.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box; // boxes follow the log's rotation
        obstacle.size = new Vector3(4.4f, 1f, 1f);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;

        var drift = root.AddComponent<DriftingLog>();
        drift.direction = dir;
        drift.speed = Random.Range(1.3f, 2.2f);
        drift.distance = edge * 2f;
        drift.body = rb;
        drift.visual = log.transform;
        drift.solid = capsule;
        Online.Enter(Cast.Log, root);
        return drift;
    }

    void FixedUpdate()
    {
        GameState game = GameState.Current;
        if (game == null || !game.IsPlaying || Online.Guest) return;

        LetJumpingFrogOver();

        float step = speed * Time.fixedDeltaTime;
        travelled += step;
        Vector3 next = body.position + direction * step;
        next.y = PowerUpSpawner.GroundHeight(next) + 0.5f;
        body.MovePosition(next);

        // A little dust (or spray) kicked up as it rolls.
        if (Time.time >= nextDust)
        {
            nextDust = Time.time + 0.22f;
            Vector3 at = body.position + transform.right * Random.Range(-2f, 2f) - direction * 0.35f;
            if (PowerUpSpawner.GroundHeight(at) < Biome.WaterLevel - 0.03f) StoryPuffs.Land(at, 0.35f, 0.3f);
            else StoryPuffs.Dust(at, 1, 0.55f);
        }

        // Roll as it goes (purely visual).
        visual.Rotate(Vector3.up, -step / 0.45f * Mathf.Rad2Deg, Space.Self);

        if (travelled >= distance) Destroy(gameObject);
    }

    // While a frog is in the air, he and this log don't bump into each other.
    private void LetJumpingFrogOver()
    {
        if (solid == null) return;
        foreach (FrogState f in Frogs.All)
        {
            GameObject frog = f.Object;
            if (frog == null || !frog.activeInHierarchy) continue;
            int i = f.Index;
            if (frog != frogSeen[i])
            {
                frogSeen[i] = frog;
                frogColliders[i] = frog.GetComponentsInChildren<Collider>();
                ignoring[i] = false;
            }
            bool over;
            using (Frogs.TurnOf(f)) over = PlayerMovement.Airborne || f.Bubbled;
            if (over == ignoring[i]) continue;
            ignoring[i] = over;
            foreach (Collider c in frogColliders[i])
            {
                if (c != null && !c.isTrigger) Physics.IgnoreCollision(solid, c, over);
            }
        }
    }
}
