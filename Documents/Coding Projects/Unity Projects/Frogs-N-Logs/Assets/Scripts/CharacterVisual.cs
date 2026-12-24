using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// CharacterVisual (added Nov 2026): puts the new cartoon models on the frog and the bird.
//
// The game logic (movement, physics, colliders, AI) stays exactly as it was on the original
// objects; this just hides the 2017 model and shows the new one in its place, sized to match,
// and plays its animations: "walk" / "idle" for the frog (by methodical pixel, CC0) and
// "Flying" / "Idle" for the eagle (Quaternius, CC0).
//
// Dec 2026: both are now storybook models sculpted for this game, which move themselves
// (StorybookFrog.cs, StoryBird.cs).
//
// If a model ever fails to load, the original 2017 look simply stays visible.
public class CharacterVisual : MonoBehaviour
{
    public const float EagleSpan = 3f; // metres, wing tip to wing tip

    public string modelName;
    public string moveClip;
    public string idleClip;
    public float yaw;           // turn the model to face the way the object moves
    public float sizeFactor = 1f;
    public float hover;          // lift above the ground (the eagle flies low)

    public Transform Visual { get; private set; }
    private Animation anim;
    private string playing;
    private Rigidbody body;
    private NavMeshAgent agent;
    private PlayerMovement frogMovement;
    private Vector3 baseLocalPosition;
    private Vector3 baseLocalScale = Vector3.one;
    private Vector3 lastPosition;
    private float smoothedSpeed;

    public static CharacterVisual Attach(GameObject host, string model, string move, string idle, float yaw, float size, float hover)
    {
        var v = host.GetComponent<CharacterVisual>();
        if (v == null) v = host.AddComponent<CharacterVisual>();
        v.modelName = model;
        v.moveClip = move;
        v.idleClip = idle;
        v.yaw = yaw;
        v.sizeFactor = size;
        v.hover = hover;
        v.Build();
        return v;
    }

    private static bool BoundsOf(Transform root, Transform exclude, out Bounds bounds)
    {
        bounds = new Bounds(root.position, Vector3.zero);
        bool any = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (exclude != null && r.transform.IsChildOf(exclude)) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any;
    }

    private void Build()
    {
        if (Visual != null) return;
        // Dec 2026: the storybook frog and eagle, sculpted for this game (StorybookFrog.cs, StoryBird.cs).
        bool frogModel = modelName == "Frog", storybook = (frogModel || modelName == "Eagle") && StoryModel.Exists(modelName);
        GameObject prefab = storybook ? null : Resources.Load<GameObject>("Characters/" + modelName);
        if (prefab == null && !storybook)
        {
            Debug.LogWarning("[Characters] Model " + modelName + " not found; keeping the original look");
            return;
        }

        Bounds old;
        bool hadOld = BoundsOf(transform, null, out old);

        GameObject instance = !storybook ? Instantiate(prefab, transform) : frogModel ? StorybookFrog.Create(transform) : StoryBird.Create(transform, modelName).gameObject;
        if (storybook && !frogModel) instance.GetComponent<StoryBird>().FollowsEagleHeight = true;
        instance.name = modelName + " (new model)";
        Visual = instance.transform;
        Visual.localPosition = Vector3.zero;
        Visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Visual.localScale = Vector3.one;
        foreach (Collider c in instance.GetComponentsInChildren<Collider>()) Destroy(c);

        // Size the new model to match the old one (times sizeFactor).
        Bounds fresh;
        if (BoundsOf(Visual, null, out fresh) && hadOld)
        {
            float oldSize = Mathf.Max(old.size.x, old.size.z);
            float newSize = Mathf.Max(fresh.size.x, fresh.size.z);
            if (storybook && !frogModel) oldSize = EagleSpan / sizeFactor; // (its wings are spread)
            if (newSize > 0.0001f) Visual.localScale = Vector3.one * (oldSize / newSize * sizeFactor * (storybook && frogModel ? 0.52f : 1f)) / Mathf.Max(transform.lossyScale.x, 0.0001f);
            BoundsOf(Visual, null, out fresh);
            // Stand on the same ground the old model stood on.
            Vector3 shift = new Vector3(old.center.x - fresh.center.x, old.min.y - fresh.min.y + hover, old.center.z - fresh.center.z);
            Visual.position += shift;
        }
        baseLocalPosition = Visual.localPosition;
        baseLocalScale = Visual.localScale;

        // Hide the 2017 model (its game logic keeps running untouched).
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (!r.transform.IsChildOf(Visual) && !(r is ParticleSystemRenderer)) r.enabled = false;
        }
        Animator oldAnimator = GetComponent<Animator>();
        if (oldAnimator != null) oldAnimator.cullingMode = AnimatorCullingMode.CullCompletely;

        Texture2D skin = Resources.Load<Texture2D>("Characters/Textures/" + modelName.ToLowerInvariant());
        foreach (Renderer r in Visual.GetComponentsInChildren<Renderer>(true))
        {
            if (storybook) continue; // (already painted and inked)
            Stylizer.ToToon(r);
            // If the model's own material lost its texture link, use its texture directly.
            if (skin != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.GetTexture("_BaseMap") == null)
            {
                r.sharedMaterial = Stylizer.Toon(skin, Color.white, 0f, false, 0.5f);
            }
            StoryModel.AddInk(r);
            if (r is SkinnedMeshRenderer) ((SkinnedMeshRenderer)r).updateWhenOffscreen = true;
        }

        anim = Visual.GetComponentInChildren<Animation>();
        if (anim != null)
        {
            foreach (AnimationState s in anim) s.wrapMode = WrapMode.Loop;
            anim.playAutomatically = false;
        }
        body = GetComponent<Rigidbody>();
        agent = GetComponent<NavMeshAgent>();
        frogMovement = GetComponent<PlayerMovement>();
        lastPosition = transform.position;
        Play(idleClip, 1f);
        Debug.Log("[Characters] " + modelName + " model in place (scale " + Visual.localScale.x.ToString("0.000") + ")");
    }

    private string FindClip(string key)
    {
        if (anim == null || string.IsNullOrEmpty(key)) return null;
        string lower = key.ToLowerInvariant();
        foreach (AnimationState s in anim)
        {
            string n = s.name.ToLowerInvariant();
            if (n == lower || n.EndsWith("|" + lower)) return s.name;
        }
        return null;
    }

    private void Play(string key, float speed)
    {
        string clip = FindClip(key);
        if (clip == null) return;
        if (playing != clip)
        {
            anim.CrossFade(clip, 0.15f);
            playing = clip;
        }
        anim[clip].speed = speed;
    }

    // ------------------------------------------------------------ Dec 2026: who he is (Heroes.cs)

    public Hero Wearing { get; private set; } = Hero.Frog;
    private Transform frogVisual, petVisual, oldRoot;
    private Vector3 frogPosition, frogScale, oldPosition;
    private readonly List<Renderer> oldModel = new List<Renderer>();

    // A friend joining in (Party.cs): the same size and place on the body as the first frog's.
    public static CharacterVisual Copy(GameObject host, CharacterVisual like)
    {
        var v = host.GetComponent<CharacterVisual>();
        if (v == null) v = host.AddComponent<CharacterVisual>();
        // (what was copied along with the body can't move: its parts don't know each other)
        foreach (StorybookFrog f in host.GetComponentsInChildren<StorybookFrog>(true)) DestroyImmediate(f.gameObject);
        foreach (StorybookDog d in host.GetComponentsInChildren<StorybookDog>(true)) DestroyImmediate(d.gameObject);
        GameObject model = StorybookFrog.Create(host.transform);
        if (model == null) return v;
        model.name = "Frog (new model)";
        v.modelName = "Frog";
        v.Visual = model.transform;
        v.baseLocalPosition = like.frogVisual != null ? like.frogPosition : like.baseLocalPosition;
        v.baseLocalScale = like.frogVisual != null ? like.frogScale : like.baseLocalScale;
        v.Visual.localPosition = v.baseLocalPosition;
        v.Visual.localScale = v.baseLocalScale;
        v.Visual.localRotation = Quaternion.identity;
        v.body = host.GetComponent<Rigidbody>();
        v.frogMovement = host.GetComponent<PlayerMovement>();
        v.lastPosition = host.transform.position;
        foreach (Renderer r in host.GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(v.Visual) && !(r is ParticleSystemRenderer)) r.enabled = false;
        return v;
    }

    // Change into somebody else.
    public void Wear(Hero hero)
    {
        if (Visual == null || frogMovement == null || hero == Wearing) return;
        if (frogVisual == null) { frogVisual = Visual; frogPosition = baseLocalPosition; frogScale = baseLocalScale; }
        Wearing = hero;
        if (petVisual != null) { petVisual.gameObject.SetActive(false); Destroy(petVisual.gameObject); petVisual = null; }
        ShowOld(hero == Hero.Frog2017);
        Heroes.About who = Heroes.Of(hero);
        GameObject pet = who.model != null ? StorybookDog.Create(transform, who.model) : null;
        frogVisual.gameObject.SetActive(pet == null && hero != Hero.Frog2017);
        if (pet == null)
        {
            Visual = frogVisual;
            baseLocalPosition = frogPosition;
            baseLocalScale = frogScale;
            return;
        }
        // Stand him where the frog stands.
        frogVisual.localPosition = frogPosition;
        frogVisual.localScale = frogScale;
        frogVisual.gameObject.SetActive(true);
        Bounds feet;
        float ground = BoundsOf(frogVisual, null, out feet) ? feet.min.y : transform.position.y;
        frogVisual.gameObject.SetActive(false);
        pet.name = who.name + " (hero)";
        petVisual = Visual = pet.transform;
        Quaternion facing = transform.rotation;
        transform.rotation = Quaternion.identity; // (just to measure him, nose to tail)
        Visual.localRotation = Quaternion.identity;
        Bounds size;
        if (BoundsOf(Visual, null, out size))
        {
            Visual.localScale *= who.length / Mathf.Max(size.size.z, 0.01f);
            BoundsOf(Visual, null, out size);
            Visual.position += Vector3.up * (ground - size.min.y);
        }
        transform.rotation = facing;
        baseLocalPosition = Visual.localPosition;
        baseLocalScale = Visual.localScale;
    }

    // The 2017 frog has been here all along, just not drawn.
    private void ShowOld(bool show)
    {
        if (oldModel.Count == 0)
        {
            if (!show) return;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.transform.IsChildOf(frogVisual)) continue;
                Stylizer.ToToon(r);
                r.updateWhenOffscreen = true;
                oldModel.Add(r);
                if (oldRoot == null && r.rootBone != null)
                {
                    oldRoot = r.rootBone;
                    while (oldRoot.parent != null && oldRoot.parent != transform) oldRoot = oldRoot.parent;
                    oldPosition = oldRoot.localPosition;
                }
            }
        }
        foreach (Renderer r in oldModel) if (r != null) r.enabled = show;
        Animator animator = GetComponent<Animator>();
        if (animator != null) animator.cullingMode = show ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullCompletely;
        if (!show && oldRoot != null) oldRoot.localPosition = oldPosition;
    }

    void LateUpdate()
    {
        if (frogMovement != null && frogMovement.State != null) { using (Frogs.TurnOf(frogMovement.State)) Move(); }
        else Move();
    }

    private void Move()
    {
        if (Visual == null) return;

        float speed;
        if (frogMovement != null && frogMovement.enabled) speed = frogMovement.CurrentSpeed;
        else if (agent != null && agent.enabled && agent.isOnNavMesh) speed = agent.velocity.magnitude;
        else
        {
            speed = Time.deltaTime > 0f ? Vector3.Distance(lastPosition, transform.position) / Time.deltaTime : 0f;
        }
        lastPosition = transform.position;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-12f * Time.deltaTime));

        bool moving = smoothedSpeed > 0.3f;
        if (moving) Play(moveClip, Mathf.Clamp(smoothedSpeed / 3.5f, 0.8f, 2f));
        else Play(idleClip, 1f);

        // The frog's jump lifts the model (its body stays on the ground), and the frog grows a
        // little toward the top so the jump reads clearly from the camera high above.
        if (frogMovement != null)
        {
            float lift = PlayerMovement.JumpLift;
            // (World.Perch: standing up on a log or a leaf. World.Tilt: tumbling as he falls.)
            Vector3 up = Vector3.up * (lift + World.Perch) / Mathf.Max(transform.lossyScale.y, 0.0001f);
            Visual.localPosition = baseLocalPosition + up;
            if (Wearing == Hero.Frog2017 && oldRoot != null) oldRoot.localPosition = oldPosition + up;
            Visual.localRotation = Quaternion.Euler(World.Tilt, yaw, 0f);
            Visual.localScale = baseLocalScale * (1f + 0.15f * lift / PlayerMovement.JumpHeight);
        }
        // The eagle bobs gently while it flies.
        else if (hover > 0f)
        {
            float bob = (moving ? Mathf.Sin(Time.time * 4f) * 0.12f : -hover * 0.8f) + StoryEagle.Height; // (glides high, swoops low)
            Visual.localPosition = Vector3.Lerp(Visual.localPosition, baseLocalPosition + Vector3.up * bob / Mathf.Max(transform.lossyScale.y, 0.0001f), 0.2f);
        }
    }
}
