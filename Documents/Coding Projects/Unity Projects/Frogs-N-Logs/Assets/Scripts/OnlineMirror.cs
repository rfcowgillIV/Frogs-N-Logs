using System.Collections.Generic;
using UnityEngine;

// Dec 2026: playing online, the copying part. The game runs on the host's device; everybody else's
// screen is a copy of it. There are two sorts of thing to copy:
//
//   THE SCENERY. Both sides build every place themselves, from the same dice (World.Begin,
//   Biome.Apply), so all the host has to say is "number 212 has moved to here". OnlineScenery
//   makes the same numbered list on both sides, and only what's moving is ever mentioned.
//
//   THE CAST. Flies, logs, snakes, power-ups, rings on the ground... come and go while you play. The
//   host says what has turned up, and a friend's game makes one with the very same code (minus its
//   brain: everything that hunts, bites or decides does it on the host's side only).
//
// Friends see it all about a tenth of a second late, gliding from one report to the next, so it's
// smooth even when the reports aren't.

// Everything that can turn up in the middle of a round.
public enum Cast { Fly, PowerUp, Snake, Hunter, Log, Zone, Owl, Stripe, Critter }

// Things that bob or sway by the clock do it by themselves on everybody's screen, so they needn't be mentioned.
public interface IRunsItself { }

public static class OnlineScenery
{
    // Plants and so on: they never move, so they're left out (World.Plant).
    public static readonly HashSet<Transform> StillLife = new HashSet<Transform>();

    // Every bit of the place, in an order that's the same for everybody.
    public static List<Transform> List(Transform root, out uint print)
    {
        var all = new List<Transform>(256);
        if (root != null) foreach (Transform t in root) Walk(t, all);
        print = 2166136261;
        foreach (Transform t in all)
            foreach (char c in t.name) print = (print ^ c) * 16777619;
        return all;
    }

    private static void Walk(Transform t, List<Transform> all)
    {
        if (StillLife.Contains(t) || t.GetComponent<IRunsItself>() != null) return;
        all.Add(t);
        if (t.GetComponent<StoryBird>() != null) return; // (it flaps its own wings)
        foreach (Transform child in t) Walk(child, all);
    }
}

// Where something has been lately, so it can glide from one report to the next.
public class OnlineTrack
{
    private const int Most = 6;
    private readonly double[] when = new double[Most];
    private readonly Vector3[] at = new Vector3[Most], size = new Vector3[Most];
    private readonly Quaternion[] turn = new Quaternion[Most];
    private int n;

    public bool Any { get { return n > 0; } }
    public Vector3 LastAt { get { return at[n - 1]; } }
    public Vector3 LastSize { get { return size[n - 1]; } }
    public Quaternion LastTurn { get { return turn[n - 1]; } }

    public void Clear() { n = 0; }

    // step: how long between reports, usually. (After a rest there won't have been any, so it's
    // taken to have stayed where it was until just now.)
    public void Add(double time, Vector3 p, Quaternion q, Vector3 s, double step)
    {
        if (n > 0 && time <= when[n - 1]) return;
        if (n > 0 && time - when[n - 1] > step * 2.6) Push(time - step, at[n - 1], turn[n - 1], size[n - 1]);
        Push(time, p, q, s);
    }

    private void Push(double time, Vector3 p, Quaternion q, Vector3 s)
    {
        if (n == Most)
        {
            for (int i = 1; i < Most; i++) { when[i - 1] = when[i]; at[i - 1] = at[i]; turn[i - 1] = turn[i]; size[i - 1] = size[i]; }
            n--;
        }
        when[n] = time;
        at[n] = p;
        turn[n] = q;
        size[n++] = s;
    }

    public const float Leap = 42f; // anything faster than this (m/s) has been put somewhere else, not moved

    // How it looked at this moment. Returns false once it's come to rest.
    public bool Read(double time, out Vector3 p, out Quaternion q, out Vector3 s)
    {
        int b = 0;
        while (b < n && when[b] < time) b++;
        if (b == 0 || b == n)
        {
            int i = b == 0 ? 0 : n - 1;
            p = at[i]; q = turn[i]; s = size[i];
            return b == 0 && n > 1 || b < n;
        }
        int a = b - 1;
        double gap = when[b] - when[a];
        float k = gap > 0.0 ? (float)((time - when[a]) / gap) : 1f;
        if ((at[b] - at[a]).magnitude > Leap * Mathf.Max((float)gap, 0.03f)) k = k < 0.5f ? 0f : 1f;
        p = Vector3.LerpUnclamped(at[a], at[b], k);
        q = Quaternion.Slerp(turn[a], turn[b], k);
        s = Vector3.LerpUnclamped(size[a], size[b], k);
        return true;
    }
}

// ---------------------------------------------------------------------------- the host's side

public class OnlineSender
{
    public const double Step = 1.0 / 15.0;
    public const int FirstCast = 20000;             // scenery is numbered below this, the cast from here up

    // One moving part, and what friends were last told about it.
    private class Bit
    {
        public Transform t;
        public ParticleSystem spray;
        public ushort number;
        public Vector3 at, size;
        public Quaternion turn;
        public bool on, wantsSize = true;
        public float rate;
        public double changed = -99.0;
        public int echoes;                          // told twice more when it stops, in case the last word got lost
        public double poseChanged;                  // the same for its turning, size and so on, while it's still going
        public int poseEchoes;
        public bool everything;                     // somebody's just arrived: say it all, whether it's changed or not
    }

    private class Actor
    {
        public Cast cast;
        public GameObject go;
        public Bit root, second;                    // the whole thing, and one part that moves by itself (a log's roll)
        public bool still;                          // (looks after itself, or doesn't move)
        public LineRenderer line;
        public Vector3 to;                          // (a stripe's far end)
        public double toldTo;
        public ushort number { get { return root.number; } }
    }

    private readonly List<Bit> scenery = new List<Bit>();
    private readonly List<Actor> actors = new List<Actor>();
    private readonly HashSet<ushort> taken = new HashSet<ushort>();
    private int nextNumber = FirstCast, startFrom, again;
    private uint print;
    public int Place { get; private set; }          // goes up every time the scenery changes
    public int Moving { get; private set; }         // (for the play tests)
    public int SceneryCount { get { return scenery.Count; } }
    public Transform Scenery(int i) { return i < scenery.Count ? scenery[i].t : null; }
    public int CastCount { get { return actors.Count; } }

    // ------------------------------------------------------------ the place

    public void NewPlace(Transform root)
    {
        scenery.Clear();
        List<Transform> all = OnlineScenery.List(root, out print);
        for (int i = 0; i < all.Count && i < FirstCast; i++) scenery.Add(Watch(all[i], i));
        Place = (Place + 1) % 250;
    }

    public void DescribePlace(Wire w) { w.U8(Place).U8(Biome.Current).U16(scenery.Count).U32(print); }

    private static Bit Watch(Transform t, int number)
    {
        var b = new Bit { t = t, number = (ushort)number, at = t.localPosition, turn = t.localRotation, size = t.localScale, on = t.gameObject.activeSelf };
        b.spray = t.GetComponent<ParticleSystem>();
        if (b.spray != null) b.rate = b.spray.emission.rateOverTime.constant;
        return b;
    }

    // ------------------------------------------------------------ the cast

    public void Enter(Cast cast, GameObject go)
    {
        if (go == null) return;
        // (Flies get used again: this might be one that was eaten a moment ago, and it might be a different kind now.)
        for (int i = actors.Count - 1; i >= 0; i--) if (actors[i].go == go) Exit(i);
        // (Two numbers each. They go round and round, so a late message is never about the wrong thing.)
        int tries = 0;
        do
        {
            nextNumber += 2;
            if (nextNumber > 64000) nextNumber = FirstCast;
        }
        while (taken.Contains((ushort)nextNumber) && ++tries < 20000);
        taken.Add((ushort)nextNumber);
        var a = new Actor { cast = cast, go = go, root = Watch(go.transform, nextNumber) };
        a.root.wantsSize = false;
        a.still = cast == Cast.PowerUp || cast == Cast.Zone || cast == Cast.Critter;
        if (cast == Cast.Log && go.transform.childCount > 0)
        {
            a.second = Watch(go.transform.GetChild(0), nextNumber + 1);
            a.second.wantsSize = false;
        }
        if (cast == Cast.Stripe)
        {
            a.line = go.GetComponent<LineRenderer>();
            a.to = a.line.GetPosition(1);
        }
        actors.Add(a);
        Online.Tell(Online.Word.Enter, w => Introduce(a, w));
    }

    private void Exit(int i)
    {
        ushort number = actors[i].number;
        Online.Tell(Online.Word.Exit, w => w.U16(number));
        taken.Remove(number);
        actors.RemoveAt(i);
    }

    // What it takes to make one of these.
    private static void Introduce(Actor a, Wire w)
    {
        Transform t = a.go.transform;
        w.U16(a.number).U8((int)a.cast);
        w.Place(t.position).Turn(t.rotation);
        switch (a.cast)
        {
            case Cast.Fly:
                FlyKind k = a.go.GetComponent<FlyKind>();
                w.U8(k != null ? (int)k.Kind : 0);
                break;
            case Cast.PowerUp:
                PowerUpPickup p = a.go.GetComponentInChildren<PowerUpPickup>();
                w.U8(p != null ? (int)p.type : 0).Half(p != null ? p.Age : 0f);
                break;
            case Cast.Hunter:
                w.Text(a.go.name).Half(a.go.GetComponent<GroundHunter>().Size);
                break;
            case Cast.Zone:
                StrikeZone z = a.go.GetComponent<StrikeZone>();
                w.U8((int)z.Type).Half(z.Radius).Half(z.Warning).Half(z.Age);
                break;
            case Cast.Stripe:
                w.Place(a.line.GetPosition(0)).Place(a.line.GetPosition(1)).Half(a.line.widthMultiplier).Hue(a.line.sharedMaterial.GetColor("_Color"));
                break;
            case Cast.Critter:
                w.U8(Scrapbook.NumberOf(a.go));
                break;
        }
    }

    // A friend has just arrived in the middle of things.
    public void IntroduceEveryone(System.Action<System.Action<Wire>> tell)
    {
        foreach (Actor a in actors)
        {
            Actor one = a;
            if (a.go != null && a.go.activeInHierarchy) tell(w => Introduce(one, w));
        }
    }

    // Say where everything is again.
    public void SayItAll()
    {
        foreach (Bit b in scenery) b.everything = true;
        foreach (Actor a in actors) { a.root.everything = true; if (a.second != null) a.second.everything = true; }
    }

    public void Clear()
    {
        actors.Clear();
        scenery.Clear();
        taken.Clear();
    }

    // ------------------------------------------------------------ what's moved

    public void Tick(double now, System.Action<Wire> send)
    {
        // Who's gone?
        for (int i = actors.Count - 1; i >= 0; i--)
        {
            Actor a = actors[i];
            if (a.go == null || !a.go.activeInHierarchy) Exit(i);
        }

        Moving = 0;
        Wire o = null;
        int count = scenery.Count;
        // (Everything that's ever moved gets said again every so often, in case somebody missed it.)
        if (count > 0 && scenery[again = (again + 1) % count].changed > 0) scenery[again].everything = true;
        if (count > 0) startFrom = (startFrom + 97) % count; // (if it's ever too much for one go, everybody gets a turn at being first)
        int packets = 0;
        foreach (Actor a in actors)
        {
            if (a.still) continue;
            if (a.line == null) Check(a.root, now, ref o, ref packets, send);
            if (a.second != null) Check(a.second, now, ref o, ref packets, send);
            if (a.line == null) continue;
            Vector3 from = a.line.GetPosition(0), to = a.line.GetPosition(1);
            if ((from - a.root.at).sqrMagnitude < 0.0004f && (to - a.to).sqrMagnitude < 0.0004f && now - a.toldTo < 0.5) continue;
            a.root.at = from;
            a.to = to;
            a.toldTo = now;
            Room(ref o, now, ref packets, send).U16(a.number).U8(64).Place(from).Place(to);
        }
        for (int i = 0; i < count; i++)
        {
            if (packets >= 3) break;
            Check(scenery[(startFrom + i) % count], now, ref o, ref packets, send);
        }
        if (o != null) send(o);
    }

    private readonly Wire packet = new Wire();

    // A quick message with room for one more line in it.
    private Wire Room(ref Wire o, double now, ref int packets, System.Action<Wire> send)
    {
        if (o != null && o.Length > NetLine.Short - 40) { send(o); o = null; packets++; }
        if (o != null) return o;
        o = packet.Start();
        Online.Begin(o, Online.Quick.Moves).U8(Place).Clock(now);
        return o;
    }

    private void Check(Bit b, double now, ref Wire o, ref int packets, System.Action<Wire> send)
    {
        if (b.t == null) return;
        Vector3 p = b.t.localPosition;
        Quaternion q = b.t.localRotation;
        Vector3 s = b.wantsSize ? b.t.localScale : b.size;
        bool on = b.t.gameObject.activeSelf;
        float rate = b.spray != null ? b.spray.emission.rateOverTime.constant : 0f;
        bool moved = (p - b.at).sqrMagnitude > 0.00003f, turned = Mathf.Abs(Quaternion.Dot(q, b.turn)) < 0.99998f;
        bool grew = b.wantsSize && (s - b.size).sqrMagnitude > 0.00003f * Mathf.Max(0.01f, b.size.sqrMagnitude);
        bool flipped = on != b.on || Mathf.Abs(rate - b.rate) > 0.5f;
        if (b.everything)
        {
            b.everything = false;
            moved = turned = flipped = true;
            grew = b.wantsSize;
        }
        else if (moved || turned || grew || flipped)
        {
            b.changed = now;
            b.echoes = 2;
            // Something that turns once and then keeps going (the lawnmower) only says so once, and
            // quick messages can get lost. So it's said again a couple of times on the way.
            if (turned || grew || flipped) { b.poseChanged = now; b.poseEchoes = 2; }
            else if (b.poseEchoes > 0 && now - b.poseChanged >= (b.poseEchoes == 2 ? 0.2 : 0.8))
            {
                b.poseEchoes--;
                turned = flipped = true;
                grew = b.wantsSize;
            }
        }
        else
        {
            // It's stopped. Say so again a little later (quick messages can get lost).
            if (b.echoes == 0 || now - b.changed < (b.echoes == 2 ? 0.25 : 1.0)) return;
            b.echoes--;
            moved = turned = true;
            grew = b.wantsSize;
            flipped = true;
        }
        Moving++;
        // (Only what's really said. A log that drifts along while it slowly turns has to add its turning up.)
        if (moved) b.at = p;
        if (turned) b.turn = q;
        if (grew) b.size = s;
        if (flipped) { b.on = on; b.rate = rate; }
        Wire w = Room(ref o, now, ref packets, send);
        bool near = Wire.IsNear(p);
        w.U16(b.number).U8((moved ? 1 : 0) | (turned ? 2 : 0) | (grew ? 4 : 0) | (flipped ? 8 : 0) | (near ? 16 : 0));
        if (moved) { if (near) w.Near(p); else w.Place(p); }
        if (turned) w.Turn(q);
        if (grew) w.Size(s);
        if (flipped) w.U8((on ? 1 : 0) | (b.spray != null ? 2 : 0));
        if (flipped && b.spray != null) w.Half(rate);
    }
}

// ---------------------------------------------------------------------------- a friend's side

public class OnlineReceiver
{
    private class Bit
    {
        public Transform t;
        public ParticleSystem spray;
        public OnlineTrack track;
        public bool playing;
        public LineRenderer line;
    }

    private readonly List<Bit> scenery = new List<Bit>();
    private readonly Dictionary<ushort, Bit> cast = new Dictionary<ushort, Bit>();
    private readonly Dictionary<ushort, GameObject> actors = new Dictionary<ushort, GameObject>();
    private readonly List<Bit> playing = new List<Bit>();
    private int place = -1;
    private bool same;                              // is our scenery the same as the host's?
    private List<Transform> built;
    private uint print;

    public OnlineReceiver() { Built(null); }

    public bool Matches { get { return same; } }    // (for the play tests)
    public Transform Scenery(int i) { return i < scenery.Count ? scenery[i].t : null; }
    public int CastCount { get { return actors.Count; } }
    public GameObject Find(ushort number) { GameObject go; actors.TryGetValue(number, out go); return go; }

    // Our own copy of the place has just been built.
    public void Built(Transform root) { built = OnlineScenery.List(root, out print); }

    // The host's description of it.
    public void HearPlace(Wire w)
    {
        place = w.U8();
        int level = w.U8(), count = w.U16();
        uint theirs = w.U32();
        foreach (Bit b in scenery) playing.Remove(b);
        scenery.Clear();
        List<Transform> all = built ?? new List<Transform>();
        same = level == Biome.Current && count == Mathf.Min(all.Count, OnlineSender.FirstCast) && theirs == print;
        if (!same)
        {
            // (Shouldn't happen, but a pond where the scenery stands still beats a jumble.)
            Debug.LogWarning("[Online] The scenery's different: level " + level + "/" + Biome.Current + ", " + count + "/" + all.Count + " bits, " + theirs + "/" + print);
            return;
        }
        foreach (Transform t in all) scenery.Add(new Bit { t = t, spray = t != null ? t.GetComponent<ParticleSystem>() : null });
        Debug.Log("[Online] The scenery matches: level " + level + ", " + count + " bits");
    }

    // ------------------------------------------------------------ the cast

    public void Enter(Wire w)
    {
        ushort number = (ushort)w.U16();
        var kind = (Cast)w.U8();
        Vector3 at = w.Place();
        Quaternion turn = w.Turn();
        if (w.Bad) return;
        Exit(number);
        GameObject go = null;
        LineRenderer line = null;
        switch (kind)
        {
            case Cast.Fly: go = FlySpawner.Copy((FlyKind.Type)w.U8(), at); break;
            case Cast.PowerUp: go = PowerUpSpawner.Copy((PowerUpType)w.U8(), at, w.Half()); break;
            case Cast.Snake:
                SnakeHazard snake = SnakeHazard.Create(at);
                go = snake != null ? snake.gameObject : null;
                break;
            case Cast.Hunter:
                string who = w.Text();
                float size = w.Half();
                go = GroundHunter.Create(at, who == "Scorpion" ? who : "Fox", size).gameObject;
                break;
            case Cast.Log: go = DriftingLog.Create(null).gameObject; break;
            case Cast.Zone:
                var type = (StrikeZone.Kind)w.U8();
                float radius = w.Half(), warn = w.Half(), age = w.Half();
                go = StrikeZone.Create(at - Vector3.up * 0.06f, radius, Mathf.Max(0.05f, warn), type, age).gameObject;
                break;
            case Cast.Owl:
                StoryBird owl = BossOwl.MakeBird();
                go = owl != null ? owl.gameObject : null;
                break;
            case Cast.Stripe:
                Vector3 from = w.Place(), to = w.Place();
                float width = w.Half();
                line = WorldBits.Stripe(World.Active != null ? World.Active.transform : null, from, to, width, w.Hue());
                go = line.gameObject;
                break;
            case Cast.Critter: go = Scrapbook.Copy(w.U8(), at); break;
        }
        if (go == null) return;
        actors[number] = go;
        if (kind != Cast.Stripe) go.transform.SetPositionAndRotation(at, turn);
        cast[number] = new Bit { t = go.transform, line = line };
        if (kind == Cast.Log && go.transform.childCount > 0) cast[(ushort)(number + 1)] = new Bit { t = go.transform.GetChild(0) };
    }

    public void Exit(ushort number)
    {
        for (int i = 0; i < 2; i++)
        {
            Bit b;
            ushort n = (ushort)(number + i);
            if (!cast.TryGetValue(n, out b)) continue;
            playing.Remove(b);
            cast.Remove(n);
        }
        GameObject go;
        if (!actors.TryGetValue(number, out go)) return;
        actors.Remove(number);
        if (go == null) return;
        // (A strike fades away by itself.)
        if (go.GetComponent<StrikeZone>() != null && go.GetComponent<StrikeZone>().Struck) return;
        FlySpawner.ActiveFlies.Remove(go);
        go.SetActive(false);
        Object.Destroy(go);
    }

    public void ExitEveryone()
    {
        foreach (ushort n in new List<ushort>(actors.Keys)) Exit(n);
        cast.Clear();
        playing.Clear();
    }

    // ------------------------------------------------------------ moving

    public void HearMoves(Wire w)
    {
        int which = w.U8();
        double when = w.Clock();
        while (w.More)
        {
            ushort number = (ushort)w.U16();
            int what = w.U8();
            Bit b = null;
            if (number < OnlineSender.FirstCast) { if (which == place && same && number < scenery.Count) b = scenery[number]; }
            else cast.TryGetValue(number, out b);
            if (what == 64)
            {
                Vector3 from = w.Place(), to = w.Place();
                if (!w.Bad && b != null && b.line != null) { b.line.SetPosition(0, from); b.line.SetPosition(1, to); }
                continue;
            }
            Vector3 p = Vector3.zero, s = Vector3.one;
            Quaternion q = Quaternion.identity;
            bool moved = (what & 1) != 0, turned = (what & 2) != 0, grew = (what & 4) != 0, flipped = (what & 8) != 0;
            if (moved) p = (what & 16) != 0 ? w.Near() : w.Place();
            if (turned) q = w.Turn();
            if (grew) s = w.Size();
            int flags = flipped ? w.U8() : 0;
            float rate = (flags & 2) != 0 ? w.Half() : 0f;
            if (w.Bad) return;
            if (b == null || b.t == null) continue;
            if (flipped)
            {
                bool on = (flags & 1) != 0;
                if (b.t.gameObject.activeSelf != on) b.t.gameObject.SetActive(on);
                if ((flags & 2) != 0 && b.spray != null) { var e = b.spray.emission; e.rateOverTime = rate; }
            }
            if (!moved && !turned && !grew) continue;
            if (b.track == null) b.track = new OnlineTrack();
            if (!b.track.Any) b.track.Add(when - OnlineSender.Step, b.t.localPosition, b.t.localRotation, b.t.localScale, OnlineSender.Step);
            b.track.Add(when, moved ? p : b.track.LastAt, turned ? q : b.track.LastTurn, grew ? s : b.track.LastSize, OnlineSender.Step);
            if (b.playing) continue;
            b.playing = true;
            playing.Add(b);
        }
    }

    public void Play(double time)
    {
        for (int i = playing.Count - 1; i >= 0; i--)
        {
            Bit b = playing[i];
            if (b.t != null && Put(b, time)) continue;
            b.playing = false;
            playing.RemoveAt(i);
        }
    }

    private static bool Put(Bit b, double time)
    {
        Vector3 p, s;
        Quaternion q;
        bool more = b.track.Read(time, out p, out q, out s);
        b.t.localPosition = p;
        b.t.localRotation = q;
        if (b.t.localScale != s) b.t.localScale = s;
        return more;
    }
}
