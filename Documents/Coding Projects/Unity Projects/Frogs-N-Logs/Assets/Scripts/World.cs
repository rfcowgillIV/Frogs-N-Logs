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
    protected virtual void Tick(float dt) { }
    // The frog is down, and not on a platform: what does this spot do to him?
    protected virtual Vector3 OpenPush(Vector3 at) { return Vector3.zero; }
    protected virtual bool FallsAt(Vector3 at) { return false; }
    public virtual void FlyEaten(FlyKind.Type kind) { }
    public virtual void Jumped() { }
    public virtual void Dodged() { }
    // Return true if the place deals with a jump itself (swimming).
    public virtual bool TakesJump() { return false; }
    // Things that bend the grass or make rings on the water (book.Press).
    public virtual void Ripple(Storybook book) { }

    // ---- shared by all of them ----
    public static Vector3 Push { get; private set; }      // PlayerMovement.cs adds this to the frog's own speed
    public static float Perch { get; protected set; }     // how far his picture is lifted (CharacterVisual.cs)
    public static float Tilt { get; private set; }        // tumbling, while he falls
    public static float SpeedFactor { get; protected set; } = 1f;
    public static float Meter { get; protected set; } = -1f;   // 0-1, or -1 for no meter
    public static string MeterName { get; protected set; } = "";
    public static Color MeterColor { get; protected set; } = Color.white;
    public Platform Standing { get; private set; }
    public bool Falling { get; private set; }
    // Nothing that bites is where the eagle lives (caves, under water, the fair).
    public static bool EagleAway { get; private set; }

    protected Transform Frog { get; private set; }
    protected System.Random Dice;
    protected float Range(float a, float b) { return a + (float)Dice.NextDouble() * (b - a); }
    private Vector3 shove, lastSafe;
    private float shoveUntil, offSince = -1f, fallStart;
    private static float footing;
    private static bool footingKnown;

    // ------------------------------------------------------------ arriving

    // Turns the page, swaps the world behind it, and turns the page again.
    public static IEnumerator Arrive(int level, System.Action swap)
    {
        Arriving = true;
        FrogsUI ui = FrogsUI.Instance;
        FrogEffects.InvulnerableUntil = Mathf.Max(FrogEffects.InvulnerableUntil, Time.time + 6f);
        Time.timeScale = 0f;
        if (ui != null) yield return ui.TurnPage(true, level);
        float shown = Time.realtimeSinceStartup;
        swap();
        yield return null;
        yield return null;
        float least = Quick ? 0.05f : 1.1f, most = Quick ? 0.1f : 6.5f;
        while (StoryGrass.Instance != null && !StoryGrass.Instance.Ready && Time.realtimeSinceStartup - shown < 12f) yield return null;
        while (Time.realtimeSinceStartup - shown < most)
        {
            if (Time.realtimeSinceStartup - shown > least && ui != null && ui.PageDismissed()) break;
            yield return null;
        }
        if (ui == null || !ui.IsPaused) Time.timeScale = 1f;
        if (Active != null) Active.PlaceFrog(Active.StartSpot);
        FrogEffects.InvulnerableUntil = Time.time + 2.5f;
        PlayerMovement.JumpReadyAt = Time.time + 0.25f; // (the press that turned the page doesn't jump)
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
            case WorldStyles.Fair: w = root.AddComponent<WorldFair>(); break;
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
        ResetShared();
        GameObject p = SceneRefs.Player;
        Frog = p != null ? p.transform : null;
        if (Frog != null && !footingKnown)
        {
            footing = Frog.position.y - PowerUpSpawner.GroundHeight(Frog.position);
            footingKnown = true;
        }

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
        PlaceFrog(StartSpot);
        PlaceEagle();
        FlySpawner.Scatter();
        Debug.Log("[Worlds] Arrived: " + level + " " + Style.shortName + ", " + Platform.All.Count + " platforms");
    }

    private static void ResetShared()
    {
        Push = Vector3.zero;
        Perch = 0f;
        Tilt = 0f;
        SpeedFactor = 1f;
        Meter = -1f;
        PlayerMovement.Grip = 1f;
        PlayerMovement.EndGlide();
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
        var agent = bird.GetComponent<NavMeshAgent>();
        Vector3 far = new Vector3(StartSpot.x > 0f ? -Size.x * 0.8f : Size.x * 0.8f, 0f, Size.y * 0.7f);
        far.y = PowerUpSpawner.GroundHeight(far);
        NavMeshHit hit;
        if (NavMesh.SamplePosition(far, out hit, 12f, NavMesh.AllAreas)) far = hit.position;
        bird.transform.position = far;
        if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) agent.Warp(far); }
        if (GameState.Current != null && GameState.Current.IsPlaying) bird.enabled = true;
    }

    public void PlaceFrog(Vector3 at)
    {
        if (Frog == null) return;
        at.y = PowerUpSpawner.GroundHeight(at) + footing;
        var body = Frog.GetComponent<Rigidbody>();
        Frog.position = at;
        if (body != null) { body.position = at; if (!body.isKinematic) body.linearVelocity = Vector3.zero; }
        Push = shove = Vector3.zero;
        Falling = false;
        Tilt = 0f;
        offSince = -1f;
        lastSafe = at;
        Platform under = Platform.Under(at);
        Perch = under != null ? under.Height - (at.y - footing) : 0f;
        if (HelperBuddy.Current != null && BuddyComes) HelperBuddy.Current.transform.position = at + new Vector3(-1.4f, 0f, -0.8f);
        if (FollowCamera.Instance != null) FollowCamera.Instance.Snap();
    }

    // ------------------------------------------------------------ every step

    protected bool Playing { get { return GameState.Current != null && GameState.Current.IsPlaying && !Arriving && Frog != null && Frog.gameObject.activeInHierarchy; } }
    protected static bool FrogUp { get { return PlayerMovement.Airborne || PlayerMovement.Dodging; } }

    void FixedUpdate()
    {
        if (!Playing) { Push = Vector3.zero; return; }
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
            carried = Vector3.MoveTowards(steady, Vector3.zero, dt * 1.5f);
            if (under != null) Lift(under.Height - ground, dt);
            offSince = -1f;
        }
        else if (under != null)
        {
            if (Standing != under) { rideFrom = under.transform.position; ridden = Vector3.zero; }
            Standing = under;
            under.Stood(dt);
            carried = under.VelocityAt(at);
            if (under.Spin == 0f && under.Velocity != Vector3.zero)
            {
                // Never slip: make up any difference between how far it has gone and how far it has carried him.
                Vector3 slip = Flat(under.transform.position - rideFrom) - ridden;
                if (slip.magnitude > 6f) { rideFrom = under.transform.position; ridden = slip = Vector3.zero; } // (it went over the falls)
                ridden += Flat(carried) * dt;
                carried += Vector3.ClampMagnitude(slip * 4f, 3f);
                ridden += Vector3.ClampMagnitude(slip * 4f, 3f) * dt;
            }
            if (under.Spin != 0f) Frog.Rotate(0f, under.Spin * dt, 0f);
            Lift(under.Height - ground, dt);
            lastSafe = under.transform.position;
            offSince = -1f;
        }
        else
        {
            Standing = null;
            carried = OpenPush(at);
            if (!Swims) Lift(0f, dt);
            if (FallsAt(at))
            {
                if (offSince < 0f) offSince = Time.time;
                if (Time.time - offSince > 0.10f) { StartFall(); return; }
            }
            else { offSince = -1f; if (!FallsNear(at)) lastSafe = at; }
        }
        steady = carried;
        Push = carried + (Time.time < shoveUntil ? shove : Vector3.zero);
    }

    private Vector3 steady, rideFrom, ridden;
    protected virtual bool FallsNear(Vector3 at) { return false; }

    private static void Lift(float to, float dt) { Perch = Mathf.Lerp(Perch, to, 1f - Mathf.Exp(-18f * dt)); }

    // A sudden push: a sprinkler, a splash from a bike.
    public void Shove(Vector3 velocity, float seconds)
    {
        shove = velocity;
        shoveUntil = Time.time + seconds;
    }

    void Update()
    {
        if (Playing) Tick(Time.deltaTime);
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
        fallStart = Time.time;
        PlayerMovement.StuckUntil = Time.time + 1.0f;
        FrogEffects.InvulnerableUntil = Mathf.Max(FrogEffects.InvulnerableUntil, Time.time + 2.5f);
        AudioDirector.Play("Dodge", 0.7f);
    }

    private void Fall()
    {
        float t = Time.time - fallStart;
        Push = Vector3.zero;
        Perch -= (1.5f + 16f * t) * Time.fixedDeltaTime;
        Tilt = t * 420f;
        if (t < 0.85f) return;
        Lose(FallCost, FallText);
        PlaceFrog(SafeSpot(lastSafe));
        PlayerMovement.StuckUntil = Time.time + 0.25f;
    }

    protected virtual Vector3 SafeSpot(Vector3 last) { return last; }

    // Lose some of the flies from this level (never below what you arrived with).
    protected static void Lose(int flies, string message)
    {
        int floor = LevelManager.Instance != null ? LevelManager.Instance.LevelStartScore : 0;
        ScoreCounter.score = Mathf.Max(Mathf.Min(floor, ScoreCounter.score), ScoreCounter.score - flies);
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
        Vector3 eye = Frog != null ? Frog.position : Vector3.zero;
        if (FrogLamp > 0.05f)
        {
            lampAt[n] = new Vector4(eye.x, eye.y + 0.6f + Perch, eye.z, FrogLamp);
            lampColor[n++] = FrogLampColor;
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
