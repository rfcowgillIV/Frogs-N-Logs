using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// World (added Dec 2026): the places in Chapter 2 (WorldStyles.cs has the list and the colours).
//
// The first six levels dress up the same pond. These don't: arriving at one turns a page
// (FrogsUIChapters.cs), and behind the page the old scenery is put away, the ground is reshaped,
// new grass grows, and the frog is set down somewhere new. Each place is its own script
// (WorldRiver.cs, WorldBackyard.cs...) built on this one, which looks after what they share:
//
//   - platforms you can stand on, that carry you along (Platform.cs)
//   - being pushed: currents, wind, sprinklers
//   - falling off, and being put back
//   - a meter for places where you need something (air, water, glow)
//   - lamps, for places that are dark
[DefaultExecutionOrder(-50)] // before the frog moves
public abstract class World : MonoBehaviour
{
    public static World Active { get; private set; }
    public static bool Arriving { get; private set; }

    public int Level { get; private set; }
    public WorldStyle Style { get; private set; }

    // ---- what a place can change ----
    protected virtual Vector2 Size { get { return new Vector2(40f, 40f); } }      // half the width and depth
    protected virtual Vector3 StartSpot { get { return Vector3.zero; } }
    public virtual float Ground(float x, float z) { return 0.09f; }               // metres above the water line
    public virtual float Grass(float x, float z) { return 1f; }                   // 0 none, 1 meadow, 2 tall
    public virtual bool GrassUnderwater { get { return false; } }
    protected virtual bool EagleHunts { get { return true; } }
    protected virtual bool ShowsWater { get { return true; } }
    protected virtual bool ShowsGround { get { return true; } }
    protected virtual bool BuddyComes { get { return true; } }
    protected virtual bool KeepsHome { get { return false; } }                    // the pond's own trees and rocks
    public virtual bool CanGlide { get { return false; } }
    public virtual bool Swims { get { return false; } }
    public virtual float WaterRise { get { return 0f; } }
    public virtual int Flies(int usual) { return usual; }
    public virtual FlyKind.Type FlyRoll(float roll) { return roll < 0.16f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }
    // What the level text says instead of "x / y flies" (null = the usual).
    public virtual string GoalText { get { return null; } }

    protected abstract void Build();
    // What the place itself does, once a frame...
    protected virtual void Tick(float dt) { }
    // ...and what it does to a frog: once a frame for each of them (Frog is the one whose turn it is).
    protected virtual void TickFrog(float dt) { }
    // The frog is down, and not on a platform: what does this spot do to him?
    protected virtual Vector3 OpenPush(Vector3 at) { return Vector3.zero; }
    protected virtual bool FallsAt(Vector3 at) { return false; }
    public virtual void FlyEaten(FlyKind.Type kind) { }
    public virtual void Jumped() { }
    public virtual void Dodged() { }
    // Return true if the place deals with a jump itself (swimming).
    public virtual bool TakesJump() { return false; }
    // For the robots (PartyInput.cs): where to go when the meter's running low, and which way is trouble.
    public virtual Vector3? Refuge(Vector3 at) { return null; }
    public virtual Vector3 Caution(Vector3 at) { return Vector3.zero; }
    // Things that bend the grass or make rings on the water (book.Press).
    public virtual void Ripple(Storybook book) { }

    // ---- shared by all of them ----
    // (All of these are about the frog whose turn it is: FrogState.cs.)
    public static Vector3 Push { get { return Frogs.Now.Push; } private set { Frogs.Now.Push = value; } }        // PlayerMovement.cs adds this to the frog's own speed
    public static float Perch { get { return Frogs.Now.Perch; } protected set { Frogs.Now.Perch = value; } }     // how far his picture is lifted (CharacterVisual.cs)
    public static float Tilt { get { return Frogs.Now.Tilt; } private set { Frogs.Now.Tilt = value; } }          // tumbling, while he falls
    public static float SpeedFactor { get { return Frogs.Now.GroundSpeed; } protected set { Frogs.Now.GroundSpeed = value; } }
    public static float Meter { get { return Frogs.Now.Meter; } protected set { Frogs.Now.Meter = value; } }     // 0-1, or -1 for no meter
    public static string MeterName { get; protected set; } = "";
    public static Color MeterColor { get; protected set; } = Color.white;
    public Platform Standing { get { return Frogs.Now.Standing; } private set { Frogs.Now.Standing = value; } }
    public bool Falling { get { return Frogs.Now.Falling; } private set { Frogs.Now.Falling = value; } }
    // Nothing that bites is where the eagle lives (caves, under water, the fair).
    public static bool EagleAway { get; private set; }

    protected Transform Frog { get { return Frogs.Now.Object != null ? Frogs.Now.Object.transform : null; } }
    // The frog nearest to something (for whatever is chasing, or looking).
    protected static Transform Near(Vector3 at)
    {
        FrogState f = Frogs.Nearest(at) ?? Frogs.One;
        return f.Object != null ? f.Object.transform : null;
    }
    protected System.Random Dice;
    protected float Range(float a, float b) { return a + (float)Dice.NextDouble() * (b - a); }
    private static float footing;
    private static bool footingKnown;

    // How far a frog's middle is above the ground when he's sitting on it. (Measured on him, so
    // it's only taken when his feet are down; otherwise it's worked out from his shape.)
    public static void MeasureFooting()
    {
        FrogState f = Frogs.One;
        if (footingKnown || f.Object == null) return;
        Transform t = f.Object.transform;
        bool up;
        using (Frogs.TurnOf(f)) up = PlayerMovement.Airborne;
        if (!up && Active == null)
        {
            float here = t.position.y - PowerUpSpawner.GroundHeight(t.position);
            if (here > 0f && here < 1.2f)
            {
                footing = here;
                footingKnown = true;
                return;
            }
        }
        Collider c = f.Object.GetComponent<Collider>();
        if (c != null) footing = t.position.y - c.bounds.min.y;
    }

    // ------------------------------------------------------------ arriving

    // Turns the page, swaps the world behind it, and turns the page again.
    public static IEnumerator Arrive(int level, System.Action swap)
    {
        Arriving = true;
        FrogsUI ui = FrogsUI.Instance;
        foreach (FrogState f in Frogs.All) f.InvulnerableUntil = Mathf.Max(f.InvulnerableUntil, Time.time + 6f);
        Time.timeScale = 0f;
        if (ui != null) yield return ui.TurnPage(true, level);
        float shown = Time.realtimeSinceStartup;
        swap();
        // Playing online, everybody turns the page together (but nobody waits for ever).
        bool guest = Online.Guest;
        yield return null;
        yield return null;
        float least = Quick ? 0.05f : 1.1f, most = Quick ? 0.1f : 6.5f;
        while (StoryGrass.Instance != null && !StoryGrass.Instance.Ready && Time.realtimeSinceStartup - shown < 12f) yield return null;
        while (Time.realtimeSinceStartup - shown < most)
        {
            if (Time.realtimeSinceStartup - shown > least && ui != null && ui.PageDismissed() && !guest) break;
            if (guest && Time.realtimeSinceStartup - shown > least) break;
            yield return null;
        }
        if (Online.On)
        {
            Online.There(level);
            shown = Time.realtimeSinceStartup;
            if (ui != null) ui.PageWaiting();
            while (Time.realtimeSinceStartup - shown < (guest ? 20f : 9f) && (Online.Guest ? !Online.HostThere(level) : Online.Hosting && !Online.EveryoneThere(level))) yield return null;
        }
        if (ui == null || !ui.IsPaused) Time.timeScale = 1f;
        if (Active != null) Active.PlaceEveryone();
        foreach (FrogState f in Frogs.All)
        {
            f.InvulnerableUntil = Time.time + 2.5f;
            f.JumpReadyAt = Time.time + 0.25f; // (the press that turned the page doesn't jump)
        }
        Arriving = false;
        if (ui != null) yield return ui.TurnPage(false, level);
    }

    public static bool Quick; // (the play tests don't stop to read)

    public static World Enter(int level, GameObject root)
    {
        World w;
        switch (level)
        {
            case WorldStyles.River: w = root.AddComponent<WorldRiver>(); break;
            case WorldStyles.Backyard: w = root.AddComponent<WorldBackyard>(); break;
            case WorldStyles.Street: w = root.AddComponent<WorldStreet>(); break;
            case WorldStyles.Desert: w = root.AddComponent<WorldDesert>(); break;
            case WorldStyles.Treetops: w = root.AddComponent<WorldTreetops>(); break;
            case WorldStyles.Cave: w = root.AddComponent<WorldCave>(); break;
            case WorldStyles.UnderPond: w = root.AddComponent<WorldUnderPond>(); break;
            case WorldStyles.Fair: w = Party.AtFair ? FairGame.Set(root, Party.Game) : root.AddComponent<WorldFair>(); break;
            default: w = root.AddComponent<BossTurtle>(); break;
        }
        w.Begin(level);
        return w;
    }

    private void Begin(int level)
    {
        Active = this;
        Level = level;
        Style = WorldStyles.For(level);
        Dice = new System.Random(7000 + level);
        OnlineScenery.StillLife.Clear();
        ResetShared();
        MeasureFooting();

        if (KeepsHome) ShowHome(); else HideHome();
        Storybook.Reshape(Ground);
        PlayArea.SetSize(Size.x, Size.y);
        if (Biome.Instance != null) Biome.Instance.DressFor(this, ShowsWater, WaterRise);
        Terrain t = Terrain.activeTerrain;
        if (t != null) t.drawHeightmap = ShowsGround;
        if (ShowsGround) Storybook.Beyond(transform);
        SetEagle(EagleHunts);
        if (HelperBuddy.Current != null) HelperBuddy.Current.gameObject.SetActive(BuddyComes);
        Build();
        if (StoryGrass.Instance != null) StoryGrass.Instance.Regrow(ShowsGround ? Grass : (System.Func<float, float, float>)null, GrassUnderwater);
        PlayArea.RebuildMap();
        PlaceEveryone();
        PlaceEagle();
        FlySpawner.Scatter();
        Debug.Log("[Worlds] Arrived: " + level + " " + Style.shortName + ", " + Platform.All.Count + " platforms");
    }

    private static void ResetShared()
    {
        foreach (FrogState f in Frogs.All)
        {
            f.ClearFooting();
            f.Grip = 1f;
            f.GlideStart = -10f;
            f.Afloat = false;
        }
        lamps.Clear();
        // A clean page: no dark, no river, no road painted on the ground, nothing mown.
        Shader.SetGlobalVector("_FrogsGloom", Vector4.zero);
        Shader.SetGlobalVector("_FrogsFlow", Vector4.zero);
        Shader.SetGlobalFloat("_FrogsPaintOn", 0f);
        Shader.SetGlobalFloat("_FrogsMownOn", 0f);
    }

    protected virtual void OnDestroy()
    {
        if (Active != this) return;
        Active = null;
        Arriving = false;
        ResetShared();
        EagleAway = false;
        hiddenRenderers.Clear();
        hiddenColliders.Clear();
        OnlineScenery.StillLife.Clear();
    }

    // ------------------------------------------------------------ playing online (Online.cs)

    // On a friend's screen the host moves everything about (OnlineMirror.cs). These are for what
    // can't be seen from where things are: the host's place describes it a few times a second...
    public virtual void Describe(Wire w) { }
    // ...a friend's copy listens...
    public virtual void Follow(Wire w) { }
    // ...and does its own small things, once a frame.
    protected virtual void Watch(float dt) { }
    // Something that happens all at once (Online.Odd).
    public virtual void Hear(int what, Wire w) { }

    public static void FollowMeter(string name, Color color)
    {
        MeterName = name;
        MeterColor = color;
    }

    // ------------------------------------------------------------ putting the old pond away

    private static readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private static readonly List<Collider> hiddenColliders = new List<Collider>();

    private static bool Stays(Component c)
    {
        Transform t = c.transform;
        return t.GetComponentInParent<PlayerHealth>() != null || t.GetComponentInParent<BirdMovement>() != null
            || t.GetComponentInParent<FlyKind>() != null || t.GetComponentInParent<HelperBuddy>() != null
            || t.GetComponentInParent<PowerUpPickup>() != null || t.GetComponentInParent<Camera>() != null
            || t.GetComponentInParent<Canvas>() != null || t.GetComponentInParent<StoryBird>() != null
            || t.GetComponentInParent<World>() != null || t.name.StartsWith("Meadow") || t.name == "Shield Bubble"
            || t.GetComponentInParent<FlyMovement>() != null || t.name == "Eagle Shadow";
    }

    private static void HideHome()
    {
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || Stays(r)) continue;
            if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "Frogs/ToonWater") continue;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }
        foreach (Collider c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (!c.enabled || c is TerrainCollider || c.name.StartsWith("Wall") || Stays(c)) continue;
            c.enabled = false;
            hiddenColliders.Add(c);
        }
    }

    // From one of these places back to the pond (Endless Hop goes there and back all the time).
    public static void BackToPond(int level)
    {
        ShowHome();
        ResetShared();
        Active = null; // (it's on its way out)
        EagleAway = false;
        Storybook.ReshapeToPond();
        Terrain t = Terrain.activeTerrain;
        if (t != null) t.drawHeightmap = true;
        PlayArea.Home(level);
        if (StoryGrass.Instance != null) StoryGrass.Instance.Regrow(null, false, true);
        if (HelperBuddy.Current != null) HelperBuddy.Current.gameObject.SetActive(true);
        PlayArea.RebuildMap();
        SettleAtPond();
        BirdMovement bird = SceneRefs.Bird;
        if (bird != null && !Online.Guest)
        {
            var agent = bird.GetComponent<NavMeshAgent>();
            Vector3 far = new Vector3(0f, 0f, PlayArea.HalfSize * 0.75f);
            far.y = PowerUpSpawner.GroundHeight(far);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(far, out hit, 14f, NavMesh.AllAreas)) far = hit.position;
            bird.transform.position = far;
            if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) agent.Warp(far); }
            if (GameState.Current != null && GameState.Current.IsPlaying) bird.enabled = true;
        }
        FlySpawner.Scatter();
    }

    // The frog's usual spot in the middle of the pond.
    public static void SettleAtPond()
    {
        MeasureFooting();
        int n = Frogs.All.Count;
        for (int i = 0; i < n; i++)
        {
            FrogState f = Frogs.All[i];
            if (f.Object == null) continue;
            Vector3 at = Party.Beside(i, n);
            at.y = PowerUpSpawner.GroundHeight(at) + footing;
            var body = f.Object.GetComponent<Rigidbody>();
            f.Object.transform.position = at;
            if (body != null) { body.position = at; if (!body.isKinematic) body.linearVelocity = Vector3.zero; }
            f.ClearFooting();
        }
        if (HelperBuddy.Current != null) HelperBuddy.Current.transform.position = Frogs.One.Position + new Vector3(-1.4f, 0f, -0.8f);
        if (FollowCamera.Instance != null) FollowCamera.Instance.Snap();
    }

    private static void ShowHome()
    {
        foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
        foreach (Collider c in hiddenColliders) if (c != null) c.enabled = true;
        hiddenRenderers.Clear();
        hiddenColliders.Clear();
    }

    private static void SetEagle(bool hunts)
    {
        EagleAway = !hunts;
        BirdMovement bird = SceneRefs.Bird;
        if (bird == null) return;
        var agent = bird.GetComponent<NavMeshAgent>();
        if (!hunts)
        {
            bird.enabled = false;
            if (agent != null) agent.enabled = false;
            bird.transform.position = new Vector3(400f, 0f, 400f); // off hunting somewhere else
        }
    }

    private void PlaceEagle()
    {
        BirdMovement bird = SceneRefs.Bird;
        if (bird == null || EagleAway) return;
        if (Online.Guest) return;
        var agent = bird.GetComponent<NavMeshAgent>();
        Vector3 far = new Vector3(StartSpot.x > 0f ? -Size.x * 0.8f : Size.x * 0.8f, 0f, Size.y * 0.7f);
        far.y = PowerUpSpawner.GroundHeight(far);
        NavMeshHit hit;
        if (NavMesh.SamplePosition(far, out hit, 12f, NavMesh.AllAreas)) far = hit.position;
        bird.transform.position = far;
        if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) agent.Warp(far); }
        if (GameState.Current != null && GameState.Current.IsPlaying) bird.enabled = true;
    }

    // Everybody at the start, side by side.
    public void PlaceEveryone()
    {
        int n = Frogs.All.Count;
        for (int i = 0; i < n; i++)
            using (Frogs.TurnOf(Frogs.All[i])) PlaceFrog(StartFor(i, n));
    }

    protected virtual Vector3 StartFor(int i, int n) { return n == 1 ? StartSpot : StartSpot + Party.Beside(i, n); }

    public void PlaceFrog(Vector3 at)
    {
        if (Frog == null) return;
        at.y = PowerUpSpawner.GroundHeight(at) + footing;
        var body = Frog.GetComponent<Rigidbody>();
        Frog.position = at;
        if (body != null) { body.position = at; if (!body.isKinematic) body.linearVelocity = Vector3.zero; }
        Push = Frogs.Now.Shove = Vector3.zero;
        Falling = false;
        Tilt = 0f;
        Frogs.Now.OffSince = -1f;
        Frogs.Now.LastSafe = at;
        Platform under = Platform.Under(at);
        Perch = under != null ? under.Height - (at.y - footing) : 0f;
        if (HelperBuddy.Current != null && BuddyComes) HelperBuddy.Current.transform.position = at + new Vector3(-1.4f, 0f, -0.8f);
        if (FollowCamera.Instance != null && (!Frogs.Several || Arriving)) FollowCamera.Instance.Snap();
    }

    // ------------------------------------------------------------ every step

    protected bool Playing { get { return GameState.Current != null && GameState.Current.IsPlaying && !Arriving && Frog != null && Frog.gameObject.activeInHierarchy; } }
    protected static bool FrogUp { get { return PlayerMovement.Airborne || PlayerMovement.Dodging; } }

    protected virtual void FixedUpdate()
    {
        if (Online.Guest) return;
        foreach (FrogState f in Frogs.All) using (Frogs.TurnOf(f)) Carry(f);
    }

    private void Carry(FrogState now)
    {
        if (!Playing || now.Bubbled) { Push = Vector3.zero; return; }
        float dt = Time.fixedDeltaTime;
        Vector3 at = Frog.position;
        if (Falling) { Fall(); return; }
        Platform under = Standing != null && Standing.Holds(at) ? Standing : Platform.Under(at);
        float ground = at.y - footing;
        Vector3 carried;
        if (FrogUp)
        {
            // In the air: keep the speed he left with.
            Standing = null;
            carried = Vector3.MoveTowards(now.Steady, Vector3.zero, dt * 1.5f);
            if (under != null) Lift(under.Height - ground, dt);
            now.OffSince = -1f;
        }
        else if (under != null)
        {
            if (Standing != under) { now.RideFrom = under.transform.position; now.Ridden = Vector3.zero; }
            Standing = under;
            under.Stood(dt);
            carried = under.VelocityAt(at);
            if (under.Spin == 0f && under.Velocity != Vector3.zero)
            {
                // Never slip: make up any difference between how far it has gone and how far it has carried him.
                Vector3 slip = Flat(under.transform.position - now.RideFrom) - now.Ridden;
                if (slip.magnitude > 6f) { now.RideFrom = under.transform.position; now.Ridden = slip = Vector3.zero; } // (it went over the falls)
                now.Ridden += Flat(carried) * dt;
                carried += Vector3.ClampMagnitude(slip * 4f, 3f);
                now.Ridden += Vector3.ClampMagnitude(slip * 4f, 3f) * dt;
            }
            if (under.Spin != 0f) Frog.Rotate(0f, under.Spin * dt, 0f);
            Lift(under.Height - ground, dt);
            now.LastSafe = under.transform.position;
            now.OffSince = -1f;
        }
        else
        {
            Standing = null;
            carried = OpenPush(at);
            if (!Swims) Lift(0f, dt);
            if (FallsAt(at))
            {
                if (now.OffSince < 0f) now.OffSince = Time.time;
                if (Time.time - now.OffSince > 0.10f) { StartFall(); return; }
            }
            else { now.OffSince = -1f; if (!FallsNear(at)) now.LastSafe = at; }
        }
        now.Steady = carried;
        Push = carried + (Time.time < now.ShoveUntil ? now.Shove : Vector3.zero);
    }

    protected virtual bool FallsNear(Vector3 at) { return false; }

    private static void Lift(float to, float dt) { Perch = Mathf.Lerp(Perch, to, 1f - Mathf.Exp(-18f * dt)); }

    // A sudden push: a sprinkler, a splash from a bike.
    public void Shove(Vector3 velocity, float seconds)
    {
        Frogs.Now.Shove = velocity;
        Frogs.Now.ShoveUntil = Time.time + seconds;
    }

    void Update()
    {
        if (Online.Guest) { if (!Arriving) Watch(Time.deltaTime); return; }
        // (If the first frog is out of it for a moment, the place carries on for the others.)
        FrogState lead = Frogs.One.Alive ? Frogs.One : Frogs.Nearest(Frogs.One.Position) ?? Frogs.One;
        using (Frogs.TurnOf(lead)) if (Playing) Tick(Time.deltaTime);
        foreach (FrogState f in Frogs.All)
            if (!f.Bubbled) using (Frogs.TurnOf(f)) if (Playing) TickFrog(Time.deltaTime);
    }

    void LateUpdate() { PushLamps(); }

    // ------------------------------------------------------------ falling

    // What the frog is hiding in here.
    public virtual string HidingIn { get { return "Hidden in the reeds"; } }

    protected virtual int FallCost { get { return 2; } }
    protected virtual string FallText { get { return "Whoops! -" + FallCost + " flies"; } }

    protected void StartFall()
    {
        if (Falling) return;
        Falling = true;
        Frogs.Now.FallStart = Time.time;
        PlayerMovement.StuckUntil = Time.time + 1.0f;
        FrogEffects.InvulnerableUntil = Mathf.Max(FrogEffects.InvulnerableUntil, Time.time + 2.5f);
        AudioDirector.Play("Dodge", 0.7f);
    }

    private void Fall()
    {
        float t = Time.time - Frogs.Now.FallStart;
        Push = Vector3.zero;
        Perch -= (1.5f + 16f * t) * Time.fixedDeltaTime;
        Tilt = t * 420f;
        if (t < 0.85f) return;
        Lose(FallCost, FallText);
        PlaceFrog(SafeSpot(Frogs.Now.LastSafe));
        PlayerMovement.StuckUntil = Time.time + 0.25f;
    }

    protected virtual Vector3 SafeSpot(Vector3 last) { return last; }

    // Lose some of the flies from this level (never below what you arrived with).
    protected static void Lose(int flies, string message)
    {
        int floor = LevelManager.Instance != null ? LevelManager.Instance.LevelStartScore : 0;
        Frogs.Lose(flies, floor);
        FrogEffects.Say(message);
        AudioDirector.Play("Ouch", 0.8f);
        if (GameDirector.Instance != null) GameDirector.Instance.Shake(0.25f);
        Controllers.Rumble(0.5f, 0.5f, 0.2f);
    }

    // ------------------------------------------------------------ where flies and goodies go

    public virtual Vector3 FlySpot()
    {
        return new Vector3(Random.Range(-Size.x + 3f, Size.x - 3f), 0f, Random.Range(-Size.y + 3f, Size.y - 3f));
    }

    // Somewhere the frog can really get to.
    public virtual Vector3 GoodieSpot() { return FlySpot(); }

    // ------------------------------------------------------------ lamps

    protected struct Lamp { public Transform at; public Vector3 offset; public float radius; public Color color; }
    private static readonly List<Lamp> lamps = new List<Lamp>();
    protected static readonly List<Lamp> Lamps = lamps;
    private static readonly Vector4[] lampAt = new Vector4[8], lampColor = new Vector4[8];
    // The frog's own glow (the cave).
    protected float FrogLamp = 0f;
    protected Color FrogLampColor = new Color(1f, 0.95f, 0.75f);

    protected int AddLamp(Transform at, Vector3 offset, float radius, Color color)
    {
        lamps.Add(new Lamp { at = at, offset = offset, radius = radius, color = color });
        return lamps.Count - 1;
    }

    protected void SetLamp(int i, float radius, Color color)
    {
        Lamp l = lamps[i];
        l.radius = radius;
        l.color = color;
        lamps[i] = l;
    }

    private readonly List<KeyValuePair<float, int>> nearest = new List<KeyValuePair<float, int>>();

    private void PushLamps()
    {
        Color gloom = Style != null ? Style.gloom : Color.clear;
        Shader.SetGlobalVector("_FrogsGloom", new Vector4(gloom.r, gloom.g, gloom.b, MapPicture ? gloom.a * 0.35f : gloom.a));
        if (gloom.a <= 0f) return;
        int n = 0;
        Vector3 eye = Frogs.Middle;
        if (FrogLamp > 0.05f)
        {
            foreach (FrogState f in Frogs.All)
            {
                if (f.Object == null || !f.Object.activeInHierarchy) continue;
                Vector3 p = f.Position;
                lampAt[n] = new Vector4(p.x, p.y + 0.6f + f.Perch, p.z, FrogLamp);
                lampColor[n++] = FrogLampColor;
            }
        }
        nearest.Clear();
        for (int i = 0; i < lamps.Count; i++)
        {
            if (lamps[i].at == null || lamps[i].radius <= 0.05f) continue;
            nearest.Add(new KeyValuePair<float, int>((lamps[i].at.position + lamps[i].offset - eye).magnitude - lamps[i].radius, i));
        }
        nearest.Sort((a, b) => a.Key.CompareTo(b.Key));
        for (int k = 0; k < nearest.Count && n < 8; k++)
        {
            Lamp l = lamps[nearest[k].Value];
            Vector3 p = l.at.position + l.offset;
            lampAt[n] = new Vector4(p.x, p.y, p.z, l.radius);
            lampColor[n++] = l.color;
        }
        while (n < 8) { lampAt[n] = Vector4.zero; lampColor[n++] = Vector4.zero; }
        Shader.SetGlobalVectorArray("_FrogsLampAt", lampAt);
        Shader.SetGlobalVectorArray("_FrogsLampColor", lampColor);
    }

    public static bool MapPicture; // the mini map takes its picture with the lights up
    public void LightsForMap(bool on) { MapPicture = on; PushLamps(); }

    // ------------------------------------------------------------ building bits

    // One of the storybook models, standing on the ground here.
    protected GameObject Prop(string model, float x, float z, float turn, float size, float solidRadius = 0f, float shine = 0.12f, float sink = 0.03f)
    {
        GameObject go = StoryModel.Build(model, transform, shine);
        if (go == null) return null;
        go.transform.position = new Vector3(x, Storybook.HeightAt(x, z) - sink, z);
        go.transform.rotation = Quaternion.Euler(0f, turn, 0f);
        go.transform.localScale = Vector3.one * size;
        if (solidRadius > 0f)
        {
            var trunk = go.AddComponent<CapsuleCollider>();
            trunk.radius = solidRadius / size;
            trunk.height = 4f / size;
            trunk.center = new Vector3(0f, 1.5f / size, 0f);
        }
        return go;
    }

    protected GameObject Plant(string kitName, float x, float z, float size, bool solid = false)
    {
        var at = new Vector3(x, Storybook.HeightAt(x, z) - 0.05f, z);
        GameObject go = SceneDressing.StoryPlant(kitName, at, Range(0f, 360f), size, transform);
        if (go != null) OnlineScenery.StillLife.Add(go.transform);
        if (go != null && solid)
        {
            var trunk = go.AddComponent<CapsuleCollider>();
            float s = Mathf.Max(go.transform.lossyScale.x, 0.01f);
            trunk.radius = 0.55f / s;
            trunk.height = 4f / s;
            trunk.center = new Vector3(0f, 2f / s, 0f);
        }
        return go;
    }

    // A trigger ball that catches the frog (like the snake's head).
    protected static void Bites(GameObject go, float radius, Vector3 center)
    {
        go.tag = "Enemy";
        var rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var ball = go.AddComponent<SphereCollider>();
        ball.isTrigger = true;
        ball.radius = radius / Mathf.Max(go.transform.lossyScale.x, 0.01f);
        ball.center = center / Mathf.Max(go.transform.lossyScale.x, 0.01f);
    }

    protected static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
    protected static float FlatDistance(Vector3 a, Vector3 b) { return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)); }
}
