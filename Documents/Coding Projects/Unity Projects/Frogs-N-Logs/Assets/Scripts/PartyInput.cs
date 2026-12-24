using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// PartyInput (added Dec 2026): one player's controls when people are playing together (Party.cs).
//
//   Controller    any of them, one each: the same buttons as always
//   Left keys     W A S D to hop, E tongue, Space jump, left Shift dodge
//   Right keys    arrows to hop, / tongue, Enter jump, right Shift dodge
//   Touch         one player on the touch screen (or mouse): hold where to hop, and the buttons
//   Robot         a computer frog (PartyRobot, below)
//   Solo          everything at once: just you, at the fair
//
// Two on a keyboard, two on controllers: that's a full pond.
public class PartyPad
{
    public enum Kind { LeftKeys, RightKeys, Controller, Touch, Robot, Solo, Online }

    public readonly Kind Type;
    public readonly int Id;                 // which controller (Controllers.PadIds)
    public PartyRobot Robot;                // (robots only; null = a puppet for the play tests)

    // What a robot (or a play test) is doing with its controls.
    public Vector2 Steering;
    private readonly HashSet<string> pressing = new HashSet<string>();

    public PartyPad(Kind type, int id = 0)
    {
        Type = type;
        Id = id;
        if (type == Kind.Robot) Robot = new PartyRobot();
    }

    public string Name
    {
        get
        {
            switch (Type)
            {
                case Kind.LeftKeys: return "W A S D keys";
                case Kind.RightKeys: return "Arrow keys";
                case Kind.Touch: return TouchScreen.Present ? "Touch" : "Mouse";
                case Kind.Robot: return "Robot";
                case Kind.Solo: return "You";
                case Kind.Online: return "Playing online";
                default: return Controllers.PadName(Id);
            }
        }
    }

    // The button to press, by name, for hints.
    public string ButtonFor(string action)
    {
        switch (Type)
        {
            case Kind.LeftKeys: return action == KeyBindings.Jump ? "Space" : action == KeyBindings.DodgeHop ? "Left Shift" : KeyBindings.KeyName(KeyBindings.Get(KeyBindings.Tongue));
            case Kind.RightKeys: return action == KeyBindings.Jump ? "Enter" : action == KeyBindings.DodgeHop ? "Right Shift" : "/";
            case Kind.Controller: return Controllers.ActionButtonNames(action, Controllers.PadKind(Id), 1);
            default: return action == KeyBindings.Jump ? "JUMP" : action == KeyBindings.DodgeHop ? "DODGE" : "TONGUE";
        }
    }

    // ------------------------------------------------------------ hopping

    // x = right, y = up the screen.
    public Vector2 Move(FrogState frog)
    {
        switch (Type)
        {
            case Kind.LeftKeys:
            {
                Vector2 v = Vector2.zero;
                if (Input.GetKey(KeyBindings.Get(KeyBindings.Right))) v.x += 1f;
                if (Input.GetKey(KeyBindings.Get(KeyBindings.Left))) v.x -= 1f;
                if (Input.GetKey(KeyBindings.Get(KeyBindings.Up))) v.y += 1f;
                if (Input.GetKey(KeyBindings.Get(KeyBindings.Down))) v.y -= 1f;
                // (The arrows too, if nobody else is using them.)
                if (v == Vector2.zero && !Party.Has(Kind.RightKeys)) v = Arrows();
                return v;
            }
            case Kind.RightKeys: return Arrows();
            case Kind.Controller: return Controllers.PadStick(Id);
            case Kind.Solo:
            {
                Vector3 k = KeyBindings.KeyboardMove();
                if (k != Vector3.zero) return new Vector2(k.x, k.z);
                goto case Kind.Touch;
            }
            case Kind.Touch:
            {
                if (FairGame.Active is MoonBounceGame) return Vector2.zero;
                Vector3 d = frog != null && frog.Object != null ? PointerInput.WorldDirectionTowardPointer(Camera.main, frog.Position) : Vector3.zero;
                return new Vector2(d.x, d.z);
            }
            default: return Steering;
        }
    }

    private static Vector2 Arrows()
    {
        Vector2 v = Vector2.zero;
        if (Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
        if (Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
        if (Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
        if (Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
        return v;
    }

    // ------------------------------------------------------------ buttons

    public bool Down(string action)
    {
        switch (Type)
        {
            case Kind.LeftKeys:
                if (action == KeyBindings.Jump) return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyBindings.Get(KeyBindings.Jump));
                if (action == KeyBindings.DodgeHop) return Input.GetKeyDown(KeyBindings.Get(KeyBindings.DodgeHop)) || (!Party.Has(Kind.RightKeys) && Input.GetKeyDown(KeyCode.RightShift));
                return Input.GetKeyDown(KeyBindings.Get(action));
            case Kind.RightKeys:
                if (action == KeyBindings.Jump) return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                if (action == KeyBindings.DodgeHop) return Input.GetKeyDown(KeyCode.RightShift);
                return action == KeyBindings.Tongue && (Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.Keypad1));
            case Kind.Controller: return Controllers.PadActionDown(Id, action);
            case Kind.Solo:
                if (pressing.Remove(action)) return true;
                return action == KeyBindings.Jump ? KeyBindings.JumpPressed() : action == KeyBindings.DodgeHop ? KeyBindings.DodgePressed() : action == KeyBindings.Tongue && KeyBindings.TonguePressed();
            default:
                return pressing.Remove(action);
        }
    }

    // On-screen buttons, robots and play tests.
    public void Press(string action) { pressing.Add(action); }
    public void LetGo() { pressing.Clear(); }

    // ------------------------------------------------------------ getting ready (FrogsUIParty.cs)

    // "Yes": the bottom button, tongue or jump. "No": the right button, or dodge.
    public bool Yes { get { return Type == Kind.Controller ? Controllers.PadDown(Id, Controllers.Button.South) : Down(KeyBindings.Tongue) || Down(KeyBindings.Jump); } }
    public bool No { get { return Type == Kind.Controller ? Controllers.PadDown(Id, Controllers.Button.East) : Down(KeyBindings.DodgeHop); } }

    // One step left / right / up / down, repeating slowly while it's held.
    private Vector2 stepping;
    private float stepAgain;

    public Vector2 Step()
    {
        if (Type == Kind.Robot || Type == Kind.Touch || Type == Kind.Online) return Vector2.zero;
        Vector2 v = Move(null), dir = Vector2.zero;
        if (Mathf.Abs(v.x) > 0.55f || Mathf.Abs(v.y) > 0.55f)
            dir = Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0f) : new Vector2(0f, Mathf.Sign(v.y));
        if (dir == stepping && (dir == Vector2.zero || Time.unscaledTime < stepAgain)) return Vector2.zero;
        stepAgain = Time.unscaledTime + (dir == stepping ? 0.22f : 0.42f);
        stepping = dir;
        return dir;
    }

    public void Rumble(float low, float high, float seconds)
    {
        if (Type == Kind.Controller) Controllers.RumblePad(Id, low, high, seconds);
        else if (Type == Kind.Solo) Controllers.Rumble(low, high, seconds);
        else if (Type == Kind.Touch) PhoneVibration.Play(Mathf.Max(low, high), seconds);
        else if (Type == Kind.Online) Online.Rumble(Id, low, high, seconds);
    }
}

// A computer frog: to make up the numbers, or for when nobody else is home. It goes after flies,
// keeps clear of trouble, and comes to let its friends out of their bubbles. It isn't perfect: it
// has a think now and then, and on Easy it thinks for longer.
public class PartyRobot
{
    private Vector3 wander, checkedAt;
    private float wanderUntil, nextFlick, nextCheck, daydreamUntil, nextDream, sidestepUntil, side = 1f, wanting;
    private int stuck;
    private StrikeZone leaptFrom;
    private float leapAt;
    private readonly Dictionary<GameObject, float> given = new Dictionary<GameObject, float>(); // flies it can't get to, and when to try again
    private NavMeshPath path;
    private float nextPath;
    private Vector3 corner;
    private bool routed;
    private Vector3 sidestep;
    private GameObject fancy;           // the fly it's after
    private float fancyUntil;

    public void Think(FrogState me, PartyPad pad)
    {
        pad.Steering = Vector2.zero;
        if (me.Object == null || me.Bubbled) return;
        Vector3 at = Flat(me.Position);
        float now = Time.time;
        Difficulty d = GameSettings.Difficulty;

        // Now and then it stops to look at a cloud.
        if (now > nextDream)
        {
            nextDream = now + Random.Range(5f, 11f);
            daydreamUntil = now + (d == Difficulty.Easy ? 1.4f : d == Difficulty.Hard ? 0.2f : 0.8f) * Random.Range(0.5f, 1.2f);
        }

        Vector3 want = Vector3.zero;
        World place = World.Active;
        // 1. A friend in a bubble.
        FrogState friend = Party.TeamUp ? Party.NeedsHelp(me) : null;
        // 2. Somewhere to get your breath back.
        Vector3? refuge = place != null && me.Meter >= 0f && me.Meter < 0.38f ? place.Refuge(at) : null;
        if (refuge.HasValue) want = Flat(refuge.Value) - at;
        else if (friend != null)
        {
            want = Flat(friend.Position) - at;
            if (want.magnitude < FrogTongue.Range * 0.8f && now > nextFlick) { pad.Press(KeyBindings.Tongue); nextFlick = now + 0.8f; }
        }
        else
        {
            Transform fly = PickFly(at);
            if (fly != null)
            {
                want = Flat(fly.position) - at;
                bool near = want.magnitude < FrogTongue.Range * 0.72f;
                if (place == null && !near) want = Route(me.Position, fly.position, want);
                if (near && now > nextFlick)
                {
                    pad.Press(KeyBindings.Tongue);
                    nextFlick = now + (d == Difficulty.Easy ? 1.7f : d == Difficulty.Hard ? 0.85f : 1.2f) * Random.Range(0.8f, 1.3f);
                }
            }
            else
            {
                if (now > wanderUntil || (wander - at).magnitude < 1.5f)
                {
                    wander = Flat(PlayArea.RandomPoint(6f));
                    wanderUntil = now + 6f;
                }
                want = wander - at;
            }
        }
        want = want.sqrMagnitude > 0.04f ? want.normalized : Vector3.zero;
        if (now < daydreamUntil && !refuge.HasValue) want *= 0.25f;

        // 3. Whatever's hunting.
        Vector3 away = Vector3.zero;
        float closest = 99f;
        BirdMovement bird = World.EagleAway || BirdMovement.IsStunned || BirdMovement.Resting ? null : SceneRefs.Bird;
        if (bird != null) Shy(at, bird.transform.position, 9f, 2.8f, ref away, ref closest);
        foreach (GameObject e in Party.Hunters) if (e != null && e.activeInHierarchy) Shy(at, e.transform.position, 4.5f, 1.8f, ref away, ref closest);
        foreach (StrikeZone z in StrikeZone.All)
            if (z != null && !z.Struck)
            {
                Shy(at, z.transform.position, z.Radius + 1f, 3f, ref away, ref closest, false);
                // Standing right in the ring? Leap out of it (usually).
                if (Flat(z.transform.position - at).magnitude > z.Radius + 0.2f || z == leaptFrom) continue;
                leaptFrom = z;
                if (now >= me.DodgeReadyAt && Random.value < (d == Difficulty.Easy ? 0.6f : d == Difficulty.Hard ? 0.92f : 0.8f)) leapAt = now + Random.Range(0.15f, 0.5f);
            }
        if (leapAt > 0f && now > leapAt) { leapAt = 0f; pad.Press(KeyBindings.DodgeHop); }
        want += away;
        if (closest < 2.7f && now >= me.DodgeReadyAt) pad.Press(KeyBindings.DodgeHop);
        if (place != null) want += place.Caution(at);

        // 4. Stay in the pond, and with the others.
        float hx = PlayArea.HalfX - 3f, hz = PlayArea.HalfZ - 3f;
        if (Mathf.Abs(at.x) > hx) want.x -= Mathf.Sign(at.x) * 1.6f;
        if (Mathf.Abs(at.z) > hz) want.z -= Mathf.Sign(at.z) * 1.6f;
        Vector3 home = Flat(Party.Heart) - at;
        if (home.magnitude > 11f) want += home.normalized * Mathf.InverseLerp(11f, 17f, home.magnitude) * 1.4f;

        // 5. Something in the way? Step round it.
        if (want.magnitude > 0.4f && now > me.StuckUntil) wanting += Time.deltaTime;
        if (now > nextCheck)
        {
            // Trying to get somewhere for a second, but hardly any further on?
            bool jammed = wanting > 0.6f && (at - checkedAt).magnitude < 0.9f && now > sidestepUntil;
            stuck = jammed ? stuck + 1 : 0;
            if (jammed)
            {
                if (stuck % 2 == 1) side = Random.value < 0.5f ? 1f : -1f; else side = -side;
                sidestep = Quaternion.Euler(0f, side * Random.Range(75f, 80f + 25f * Mathf.Min(stuck, 4)), 0f) * want.normalized;
                sidestepUntil = now + 0.6f + 0.3f * Mathf.Min(stuck, 4);
                pad.Press(KeyBindings.Jump);
                GiveUp(8f);
            }
            nextCheck = now + 0.9f;
            checkedAt = at;
            wanting = 0f;
        }
        if (now < sidestepUntil) want = sidestep;
        if (want.magnitude > 1f) want.Normalize();

        // 6. High up in the trees: look before you leap.
        if (place != null && place.CanGlide) Leap(me, pad, at, ref want);
        else if (place != null && place.Swims && Random.value < 0.4f * Time.deltaTime) pad.Press(KeyBindings.Jump);

        pad.Steering = new Vector2(want.x, want.z);
    }

    private void Leap(FrogState me, PartyPad pad, Vector3 at, ref Vector3 want)
    {
        if (me.Falling || want == Vector3.zero) return;
        bool up;
        using (Frogs.TurnOf(me)) up = PlayerMovement.Airborne;
        if (up)
        {
            if (Platform.Under(me.Position + want * 0.9f) == null) pad.Press(KeyBindings.Jump); // glide
            return;
        }
        // Head for the leaf that gets it closest to where it's going.
        Platform best = null;
        float bestScore = 999f;
        Vector3 goal = at + want * 9f;
        foreach (Platform p in Platform.All)
        {
            if (!p.Solid || p == me.Standing) continue;
            Vector3 c = Flat(p.transform.position);
            float gap = (c - at).magnitude;
            if (gap > 6.2f) continue;
            float score = (goal - c).magnitude + gap * 0.4f + Random.value * 0.6f;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        if (best == null) { want = Vector3.zero; return; }
        want = (Flat(best.transform.position) - at).normalized;
        if (Platform.Under(me.Position + want * 0.75f) == null) pad.Press(KeyBindings.Jump);
    }

    private static void Shy(Vector3 at, Vector3 from, float reach, float power, ref Vector3 away, ref float closest, bool counts = true)
    {
        Vector3 d = at - Flat(from);
        float m = d.magnitude;
        if (counts) closest = Mathf.Min(closest, m);
        if (m < reach) away += (m > 0.05f ? d / m : Vector3.right) * (reach - m) / reach * power;
    }

    private void GiveUp(float seconds)
    {
        if (fancy == null) return;
        if (given.Count > 40) given.Clear();
        given[fancy] = Time.time + seconds;
        fancy = null;
    }

    // Round the rocks and logs of the pond, the way the bird finds its way about.
    private Vector3 Route(Vector3 from, Vector3 to, Vector3 straight)
    {
        if (Time.time > nextPath)
        {
            nextPath = Time.time + Random.Range(0.35f, 0.55f);
            routed = false;
            if (path == null) path = new NavMeshPath();
            NavMeshHit a, b;
            to.y = PowerUpSpawner.GroundHeight(to);
            if (NavMesh.SamplePosition(from, out a, 3f, NavMesh.AllAreas))
            {
                if (!NavMesh.SamplePosition(to, out b, 3.4f, NavMesh.AllAreas) || !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                {
                    GiveUp(15f); // (no way there)
                    return straight;
                }
                foreach (Vector3 c in path.corners)
                {
                    if (Flat(c - from).magnitude < 0.9f) continue;
                    corner = Flat(c);
                    routed = true;
                    break;
                }
            }
        }
        Vector3 way = corner - Flat(from);
        return routed && way.magnitude > 0.3f ? way : straight;
    }

    private Transform PickFly(Vector3 at)
    {
        if (fancy != null && fancy.activeInHierarchy && Time.time < fancyUntil) return fancy.transform;
        float best = 26f * 26f;
        fancy = null;
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || !fly.activeInHierarchy) continue;
            FlyKind kind = fly.GetComponent<FlyKind>();
            if (kind != null && kind.Kind == FlyKind.Type.Bee) continue;
            float later;
            if (given.TryGetValue(fly, out later) && Time.time < later) continue;
            float d = (Flat(fly.transform.position) - at).sqrMagnitude * Random.Range(0.7f, 1.3f);
            if (kind != null && kind.Points > 1) d *= 0.6f;
            if (d < best) { best = d; fancy = fly; }
        }
        fancyUntil = Time.time + 2.5f;
        return fancy != null ? fancy.transform : null;
    }

    private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
}
