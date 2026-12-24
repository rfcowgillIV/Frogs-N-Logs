using UnityEngine;

// FrogTongue (added Nov 2026): the tongue flick. Press E (gamepad B, or the TONGUE button)
// and the frog's sticky tongue snaps out to grab the nearest fly up to 5 m away.
// It won't grab bees. Recharges in under a second. Slurp.
public class FrogTongue : MonoBehaviour
{
    public static FrogTongue Instance { get; private set; }

    public static float Range { get { return Rewards.TongueRange; } } // 5 m (Long tongue reward: 7.5 m)
    public const float Cooldown = 0.7f;
    public float ReadyAt { get; private set; }

    private Transform frog;
    private LineRenderer line;
    private FlyPickUp target;
    private FrogState friend;
    private FairTarget treat;
    public static int SecondCatches; // for the play tests
    private FlyPickUp secondTarget; // Sticky tongue reward: a second fly caught on the same flick
    private Vector3 targetPoint;
    private float flickStart = -10f;
    private const float OutSeconds = 0.09f, BackSeconds = 0.12f;

    // Dec 2026: whose tongue it is. (The first one lives with the menus; friends bring their own.)
    public FrogState Owner { get; private set; } = Frogs.One;

    void Awake()
    {
        if (PlayerMovement.Joining != null) Owner = PlayerMovement.Joining;
        else Instance = this;
        Owner.Tongue = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private Transform Frog
    {
        get
        {
            if (frog == null && Owner.Object != null) frog = Owner.Object.transform;
            return frog;
        }
    }

    void Update()
    {
        if (Online.Guest) { using (Frogs.TurnOf(Owner)) Animate(); return; } // (the host does the licking: Show)
        using (Frogs.TurnOf(Owner))
        {
            GameState game = GameState.Current;
            bool pressed = Party.Active ? Party.Pressed(Owner, KeyBindings.Tongue) : KeyBindings.TonguePressed();
            if (game != null && game.IsPlaying && !PauseLocked() && pressed) Flick();
            Animate();
        }
    }

    private static bool PauseLocked() { return Time.timeScale == 0f; }

    // Returns true if a fly was in reach.
    public static int Flicks { get; private set; } // Dec 2026: for the tutorial (FrogsUITutorial.cs)

    public bool Flick() { using (Frogs.TurnOf(Owner)) return TryFlick(); }

    private bool TryFlick()
    {
        if (Owner.Bubbled) return false;
        if (Time.time < ReadyAt || Frog == null || !Frog.gameObject.activeInHierarchy) return false;
        GameState game = GameState.Current;
        if (game == null || !game.IsPlaying) return false;
        Flicks++;
        ReadyAt = Time.time + Cooldown;

        FlyPickUp best = null;
        float bestD = Range;
        Vector3 mouth = Mouth();
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || !fly.activeInHierarchy) continue;
            FlyKind kind = fly.GetComponent<FlyKind>();
            if (kind != null && kind.Kind == FlyKind.Type.Bee) continue;
            FlyPickUp pickup = fly.GetComponentInChildren<FlyPickUp>();
            if (pickup == null) continue;
            float d = Vector3.Distance(Flat(pickup.transform.position), Flat(Frog.position));
            if (d < bestD) { bestD = d; best = pickup; }
        }

        // Sticky tongue: the next-closest fly in reach comes along too.
        secondTarget = null;
        if (best != null && Rewards.StickyTongueOn)
        {
            float secondD = Range;
            foreach (GameObject fly in FlySpawner.ActiveFlies)
            {
                if (fly == null || !fly.activeInHierarchy) continue;
                FlyKind kind = fly.GetComponent<FlyKind>();
                if (kind != null && kind.Kind == FlyKind.Type.Bee) continue;
                FlyPickUp pickup = fly.GetComponentInChildren<FlyPickUp>();
                if (pickup == null || pickup == best) continue;
                float d = Vector3.Distance(Flat(pickup.transform.position), Flat(Frog.position));
                if (d < secondD) { secondD = d; secondTarget = pickup; }
            }
        }

        AudioDirector.Play("Tongue", 0.8f);
        // At the fair: a wooden fly (FairGames.cs).
        treat = FairGame.Active != null ? FairGame.Active.Aim(Owner) : null;
        if (treat != null)
        {
            target = secondTarget = null;
            friend = null;
            flickStart = Time.time;
            Vector3 way = Flat(treat.Spot - Frog.position);
            if (way.sqrMagnitude > 0.01f) Frog.rotation = Quaternion.LookRotation(way.normalized, Vector3.up);
            Online.Tongue(Owner, treat.Spot);
            return true;
        }
        // Playing together: a friend's bubble, or a rival's flies, if they're closer (Party.cs).
        friend = Party.Active ? Party.TongueTarget(Owner, bestD) : null;
        if (friend != null)
        {
            target = secondTarget = null;
            flickStart = Time.time;
            Vector3 to = Flat(friend.Position - Frog.position);
            if (to.sqrMagnitude > 0.01f) Frog.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            Online.Tongue(Owner, friend.Position + Vector3.up * (0.5f + friend.Perch));
            return true;
        }
        target = best;
        targetPoint = best != null ? best.transform.position : mouth + Frog.forward * 2f;
        flickStart = Time.time;
        Online.Tongue(Owner, targetPoint);
        if (best == null) return false;

        // Turn to face it.
        Vector3 look = Flat(best.transform.position - Frog.position);
        if (look.sqrMagnitude > 0.01f) Frog.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        return true;
    }

    // Playing online: the host says he's stuck his tongue out at this (Online.cs).
    public void Show(Vector3 at)
    {
        target = secondTarget = null;
        friend = null;
        treat = null;
        targetPoint = at;
        flickStart = Time.time;
    }

    private Vector3 Mouth()
    {
        return Frog != null ? Frog.position + Vector3.up * (0.45f + World.Perch + PlayerMovement.JumpLift) + Frog.forward * 0.35f : Vector3.zero;
    }

    private void Animate()
    {
        float t = Time.time - flickStart;
        bool showing = t >= 0f && t < OutSeconds + BackSeconds && Frog != null;
        if (line == null)
        {
            var go = new GameObject("Frog Tongue");
            go.transform.SetParent(transform, false);
            line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.widthMultiplier = 0.12f;
            line.numCapVertices = 4;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = SnakeHazard.Toon(new Color(1f, 0.45f, 0.55f), 0.6f);
        }
        line.enabled = showing;
        if (!showing) return;

        if (target != null && target.gameObject.activeInHierarchy) targetPoint = target.transform.position;
        if (treat != null && treat.root != null) targetPoint = treat.Spot;
        if (friend != null) targetPoint = friend.Position + Vector3.up * (0.5f + friend.Perch);
        float reach = t < OutSeconds ? t / OutSeconds : 1f - (t - OutSeconds) / BackSeconds;
        Vector3 mouth = Mouth();
        line.SetPosition(0, mouth);
        line.SetPosition(1, Vector3.Lerp(mouth, targetPoint, Mathf.Clamp01(reach)));

        if (t >= OutSeconds && treat != null)
        {
            if (FairGame.Active != null) FairGame.Active.Hit(treat, Owner);
            treat = null;
        }
        if (t >= OutSeconds && friend != null)
        {
            Party.Licked(Owner, friend);
            friend = null;
        }
        // Got it at full stretch.
        if (t >= OutSeconds && target != null)
        {
            if (secondTarget != null && secondTarget.gameObject.activeInHierarchy && secondTarget.Eat()) SecondCatches++;
            secondTarget = null;
            if (target.Eat())
            {
                int caught = PlayerPrefs.GetInt("FNL.tongueCatches", 0) + 1;
                PlayerPrefs.SetInt("FNL.tongueCatches", caught);
                if (caught >= 25) Achievements.Unlock("tongue");
            }
            target = null;
        }
    }

    private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
}
