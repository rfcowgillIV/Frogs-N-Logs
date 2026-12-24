using UnityEngine;

// HidingSpot (added Nov 2026): clumps of tall reeds around the pond. Duck into one and keep
// still (or creep slowly) and the bird and the fox lose sight of you - they search around
// where they last saw you. You can only hide for 6 seconds before you're spotted, and then
// that clump is no good for a little while.
public class HidingSpot : MonoBehaviour, IRunsItself
{
    public const float MaxHideSeconds = 6f;
    public const float SneakSpeed = 2.2f;   // move slower than this to stay hidden
    public const float Cooldown = 8f;

    private float spottedAt = -100f;

    // Is the frog hidden right now? (Read by BirdMovement and GroundHunter.)
    // (The one whose turn it is: FrogState.cs.)
    public static bool FrogHidden { get { return Frogs.Now.Hidden; } }
    public static float HiddenSecondsLeft { get { return Mathf.Max(0f, MaxHideSeconds - Frogs.Now.HiddenFor); } }

    public static HidingSpot Create(Vector3 position, Transform parent)
    {
        var root = new GameObject("Hiding Spot (reeds)");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        // Dec 2026: storybook cattails.
        bool story = false;
        for (int i = 0; i < 6; i++)
        {
            float a = i / 5f * Mathf.PI * 2f, r = i == 5 ? 0f : Random.Range(0.55f, 0.95f);
            Vector3 p = position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            p.y = PowerUpSpawner.GroundHeight(p) - 0.04f;
            if (SceneDressing.StoryPlant("Grass_Common_Tall", p, Random.Range(0f, 360f), Random.Range(1.05f, 1.35f), root.transform) != null) story = true;
        }
        GameObject reeds = story ? null : Resources.Load<GameObject>("Nature/Grass_Common_Tall");
        GameObject fern = story ? null : Resources.Load<GameObject>("Nature/Fern_1");
        for (int i = 0; i < 7; i++)
        {
            GameObject prefab = i % 3 == 2 && fern != null ? fern : reeds;
            if (prefab == null) continue;
            float a = i / 7f * Mathf.PI * 2f;
            float r = i == 0 ? 0f : Random.Range(0.5f, 1.1f);
            Vector3 p = position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            p.y = PowerUpSpawner.GroundHeight(p);
            GameObject g = Instantiate(prefab, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), root.transform);
            g.transform.localScale *= Random.Range(1.5f, 2.1f);
            foreach (Collider c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (Renderer rend in g.GetComponentsInChildren<Renderer>()) SceneDressing.DressPlant(rend);
        }
        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.5f;
        trigger.center = new Vector3(0f, 0.5f, 0f);
        return root.AddComponent<HidingSpot>();
    }

    // Dec 2026: other good places to hide (tall grass, under an umbrella: Chapter 2).
    public static void HideHere() { Frogs.Now.LastInside = Time.time; Frogs.Now.Spot = null; }

    void Awake()
    {
        foreach (FrogState f in Frogs.All)
        {
            f.Hidden = false;
            f.HiddenFor = 0f;
            f.LastInside = -10f;
        }
    }

    void OnTriggerStay(Collider other)
    {
        FrogState frog;
        if (!Frogs.Is(other, out frog)) return;
        if (Time.time - spottedAt < Cooldown) return;
        PlayerMovement move = other.GetComponentInParent<PlayerMovement>();
        if (move == null || move.CurrentSpeed > SneakSpeed) return;
        frog.LastInside = Time.time;
        frog.Spot = this;
    }

    // The shared "hidden" state is updated once per frame (by whichever spot runs first).
    private static int updatedFrame = -1;

    void Update()
    {
        if (updatedFrame == Time.frameCount || Online.Guest) return;
        updatedFrame = Time.frameCount;
        foreach (FrogState f in Frogs.All) Check(f);
    }

    private static void Check(FrogState f)
    {
        bool inside = Time.time - f.LastInside < 0.15f;
        GameState game = GameState.Current;
        if (game == null || !game.IsPlaying) inside = false;
        if (inside)
        {
            f.HiddenFor += Time.deltaTime;
            if (f.HiddenFor >= MaxHideSeconds && f.Spot != null)
            {
                f.Spot.spottedAt = Time.time;
                FrogEffects.Say("Spotted! Find another hiding place");
                f.HiddenFor = 0f;
                inside = false;
                f.LastInside = -10f;
            }
        }
        else
        {
            f.HiddenFor = Mathf.Max(0f, f.HiddenFor - Time.deltaTime * 0.5f);
        }
        if (inside && !f.Hidden) FrogEffects.Say("Hiding... keep still");
        f.Hidden = inside;
    }
}
