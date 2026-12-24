using UnityEngine;

// BossOwl (added Nov 2026): the grand finale. When you reach the Winter Freeze's fly goal,
// the Great Owl swoops in. For 30 seconds it circles overhead and dives at you: a red ring
// marks where it will strike, so hop (or dodge-hop) out of the ring before it fills up.
// The dives get quicker as time goes on. Survive, and the owl gives up and flies away -
// and the credits roll. (The regular bird keeps its distance while the Great Owl hunts.)
public class BossOwl : MonoBehaviour
{
    public static BossOwl Active { get; private set; }
    public const float Duration = 30f;

    public float SecondsLeft { get { return Mathf.Max(0f, endAt - Time.time); } }
    public int Dives { get; private set; }

    private float endAt, nextDive;
    private Transform frog, model;
    private FrogState prey;
    private StrikeZone currentDive;
    private float angle;
    private bool leaving;
    private float leftAt;

    void Awake()
    {
        LevelManager.BossStarted += Begin;
        LevelManager.LevelChanged += OnLevelChanged;
    }

    void OnDestroy()
    {
        LevelManager.BossStarted -= Begin;
        LevelManager.LevelChanged -= OnLevelChanged;
        if (Active == this) Active = null;
    }

    // Off somewhere else (the "skip to the next level" cheat)? It doesn't come along.
    private void OnLevelChanged(int level, string name)
    {
        if (Active != this) return;
        if (model != null) Destroy(model.gameObject);
        if (currentDive != null) Destroy(currentDive.gameObject);
        if (!leaving) BirdMovement.StunnedUntil = 0f;
        Active = null;
    }

    private void Begin()
    {
        if (Active != null) return;
        Active = this;
        GameObject p = SceneRefs.Player;
        frog = p != null ? p.transform : null;
        endAt = Time.time + Duration;
        nextDive = Time.time + 2.5f;
        Dives = 0;
        leaving = false;

        // The Great Owl: the eagle model, huge and snowy white.
        // Dec 2026: the storybook owl, with a shadow that sweeps over the snow (StoryBird.cs).
        StoryBird painted = MakeBird();
        if (painted != null)
        {
            model = painted.transform;
            model.position = (frog != null ? frog.position : Vector3.zero) + new Vector3(0f, 14f, -20f);
            Online.Enter(Cast.Owl, painted.gameObject);
        }
        GameObject prefab = painted != null ? null : Resources.Load<GameObject>("Characters/Eagle");
        if (prefab != null)
        {
            GameObject owl = Instantiate(prefab);
            owl.name = "The Great Owl";
            foreach (Collider c in owl.GetComponentsInChildren<Collider>()) Destroy(c);
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in owl.GetComponentsInChildren<Renderer>(true))
            {
                Stylizer.ToToon(r);
                StoryModel.AddInk(r);
                block.SetColor("_Recolor", new Color(0.96f, 0.97f, 1f, 0.9f));
                r.SetPropertyBlock(block);
            }
            // Dec 2026: a fixed 5.5 m across. (It used to be so big that only a wing tip fitted on
            // the screen.)
            Bounds b = new Bounds(owl.transform.position, Vector3.zero);
            foreach (Renderer r in owl.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            owl.transform.localScale *= 5.5f / Mathf.Max(Mathf.Max(b.size.x, b.size.z), 0.01f);
            Animation anim = owl.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                foreach (AnimationState s in anim)
                {
                    s.wrapMode = WrapMode.Loop;
                    if (s.name.ToLowerInvariant().EndsWith("flying")) anim.Play(s.name);
                }
            }
            model = owl.transform;
            model.position = (frog != null ? frog.position : Vector3.zero) + new Vector3(0f, 14f, -20f);
        }

        // The regular bird backs off while the Great Owl hunts.
        BirdMovement.Stun(Duration + 2f);
        if (AudioDirector.Instance != null) AudioDirector.Instance.PlayMusic(AudioDirector.OwlTrack);
        Online.Music(AudioDirector.OwlTrack);
        AudioDirector.Play("Hoot", 0.9f);
        FrogEffects.Say("The Great Owl! Survive " + Mathf.RoundToInt(Duration) + " seconds!");
    }

    // The storybook owl, with a shadow that sweeps over the snow.
    public static StoryBird MakeBird()
    {
        StoryBird painted = StoryBird.Create(null, "Owl");
        if (painted == null) return null;
        painted.gameObject.name = "The Great Owl";
        painted.transform.localScale = Vector3.one * 2f; // about 6 m from wing tip to wing tip
        GroundShadow.Attach(painted.gameObject, "Owl Shadow", 7f, 0.42f);
        return painted;
    }

    void Update()
    {
        if (Active != this) return;
        GameState game = GameState.Current;
        if (Frogs.Several && !leaving) frog = (prey != null && prey.Alive ? prey : prey = Frogs.Any()).Object.transform;
        if (game == null || !game.IsPlaying || frog == null || !frog.gameObject.activeInHierarchy) return;

        if (leaving)
        {
            if (model != null) model.position += new Vector3(0f, 6f, 14f) * Time.deltaTime;
            if (Time.time - leftAt > 3f) { if (model != null) Destroy(model.gameObject); Active = null; }
            return;
        }

        // Circle overhead, diving down towards each strike.
        angle += Time.deltaTime * 0.6f;
        // Low and close enough to see on screen.
        // (Kept ahead of the frog so it never sits between the camera and you.)
        Vector3 circle = frog.position + new Vector3(Mathf.Cos(angle) * 8f, 4f, Mathf.Sin(angle) * 3f + 7f);
        if (model != null)
        {
            Vector3 goal = circle;
            if (currentDive != null)
            {
                goal = Vector3.Lerp(circle, currentDive.transform.position + Vector3.up * 1.5f, Mathf.SmoothStep(0f, 1f, DiveProgress()));
            }
            Vector3 move = goal - model.position;
            model.position = Vector3.Lerp(model.position, goal, 4f * Time.deltaTime);
            move.y = 0f;
            if (move.sqrMagnitude > 0.01f) model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(move.normalized), 5f * Time.deltaTime);
        }

        if (Time.time >= endAt)
        {
            Survive();
            return;
        }

        if (Time.time >= nextDive && (currentDive == null || currentDive.Struck))
        {
            // (Playing together: somebody different each time.)
            if (Frogs.Several) { prey = Frogs.Any(); frog = prey.Object.transform; }
            // Aim a little ahead of where the frog is going.
            Vector3 lead = frog.position;
            PlayerMovement move = frog.GetComponent<PlayerMovement>();
            if (move != null) lead += frog.forward * move.CurrentSpeed * 0.5f;
            lead.y = PowerUpSpawner.GroundHeight(lead);
            float progress = 1f - SecondsLeft / Duration; // 0 -> 1 over the fight
            float warn = Mathf.Lerp(1.4f, 0.95f, progress);
            currentDive = StrikeZone.Create(lead, 2.6f, warn, StrikeZone.Kind.Owl);
            Dives++;
            nextDive = Time.time + warn + Mathf.Lerp(1.6f, 0.7f, progress);
        }
    }

    private float DiveProgress()
    {
        if (currentDive == null) return 0f;
        return currentDive.Struck ? 1f : 0.5f;
    }

    // You made it: the owl gives up. (Also used by the play tests.)
    public void Survive()
    {
        if (leaving) return;
        leaving = true;
        leftAt = Time.time;
        BirdMovement.Stun(0.1f);
        FrogEffects.Say("You outlasted the Great Owl!");
        AudioDirector.Play("Win", 0.8f);
        if (LevelManager.Instance != null) LevelManager.Instance.FinishGame();
    }
}
