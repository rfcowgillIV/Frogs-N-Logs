using System;
using System.Collections.Generic;
using UnityEngine;

// FrogState (added Dec 2026): everything that belongs to one frog - his jump, his dodge hop, his
// shield, what he's standing on, how many flies he's had.
//
// Until now there was only ever one frog, so all of that lived in static fields all over the game.
// For couch multiplayer (Party.cs) there can be four. The old names still work
// (PlayerMovement.Airborne, FrogEffects.ShieldActive, World.Perch...), but now they mean "the frog
// whose turn it is": Frogs.Now. With one frog it's always his turn, so nothing has changed there.
//
//   foreach (FrogState f in Frogs.All) using (Frogs.TurnOf(f)) { ...as if f were the only frog... }
//
// One small step for a frog, one giant hop for frogkind.
public class FrogState
{
    public const int Most = 4;

    public readonly int Index;              // 0 is the frog who has always been there
    public GameObject Object;
    public PlayerMovement Body;
    public FrogTongue Tongue;
    public Hero Hero = Hero.Frog;           // who he is (Heroes.cs)
    public FrogState(int index) { Index = index; }

    public bool Alive { get { return Object != null && Object.activeInHierarchy && !Bubbled; } }
    public bool Boosted { get { return Time.time < BoostUntil; } }
    public Vector3 Position { get { return Object != null ? Object.transform.position : Vector3.zero; } }

    // ---- moving (PlayerMovement.cs) ----
    public float SpeedMultiplier = 1f, Grip = 1f;
    public float DodgeReadyAt, DodgeUntil, StuckUntil;
    public Vector3 DodgeDirection;
    public float DodgePace = 1f;
    public float JumpStart = -10f, JumpQueuedUntil, JumpReadyAt;
    public float GlideStart = -10f, GlideFrom;
    public bool Afloat;

    // ---- power-ups and stings (PowerUps.cs, FlyKind.cs) ----
    public float BoostUntil, InvulnerableUntil, StungUntil;
    public bool ShieldActive;

    // ---- hiding (HidingSpot.cs) and wading (Biome.cs) ----
    public bool Hidden;
    public float LastInside = -10f, HiddenFor, LastOnPad = -10f;
    public HidingSpot Spot;
    public bool InWater;
    public float WadeFactor = 1f;

    // ---- where he stands in Chapter 2's places (World.cs) ----
    public Vector3 Push, Shove, LastSafe, Steady, RideFrom, Ridden;
    public float Perch, Tilt, GroundSpeed = 1f, Meter = -1f;
    public float ShoveUntil, OffSince = -1f, FallStart;
    public Platform Standing;
    public bool Falling;

    // ---- playing together (Party.cs) ----
    public int Flies, Rescues, Yoinks, Caught;
    public bool Bubbled;                    // waiting in a bubble to be let out
    public Vector3 Nudge;                   // keeps him on the shared screen
    public GameObject Hat;
    public string HatOn;

    // ---- playing online: what the host says he's doing (Online.cs) ----
    public bool CopyUp, CopyLeaping, CopyRiding, CopyFerried;
    public float CopyLift;

    // A new level has loaded: he starts afresh.
    public void Reset()
    {
        SpeedMultiplier = Grip = DodgePace = 1f;
        DodgeReadyAt = DodgeUntil = StuckUntil = 0f;
        JumpStart = GlideStart = -10f;
        JumpQueuedUntil = JumpReadyAt = 0f;
        Afloat = false;
        ClearEffects();
        Hidden = false;
        LastInside = LastOnPad = -10f;
        HiddenFor = 0f;
        Spot = null;
        InWater = false;
        WadeFactor = 1f;
        ClearFooting();
        Flies = Rescues = Yoinks = Caught = 0;
        Bubbled = false;
        Nudge = Vector3.zero;
        CopyUp = CopyLeaping = CopyRiding = CopyFerried = false;
        CopyLift = 0f;
    }

    public void ClearEffects()
    {
        BoostUntil = InvulnerableUntil = StungUntil = 0f;
        ShieldActive = false;
    }

    public void ClearFooting()
    {
        Push = Shove = Steady = Ridden = Vector3.zero;
        Perch = Tilt = 0f;
        GroundSpeed = 1f;
        Meter = -1f;
        ShoveUntil = 0f;
        OffSince = -1f;
        Standing = null;
        Falling = false;
    }
}

public static class Frogs
{
    // The frog who has always been there.
    public static readonly FrogState One = new FrogState(0);

    // Everyone who's playing, in order (just him, unless it's a party).
    public static readonly List<FrogState> All = new List<FrogState> { One };
    public static bool Several { get { return All.Count > 1; } }

    // Whose turn it is.
    public static FrogState Now { get; private set; } = One;

    public struct Turn : IDisposable
    {
        private readonly FrogState before;
        public Turn(FrogState frog) { before = Now; Now = frog; }
        public void Dispose() { Now = before; }
    }

    public static Turn TurnOf(FrogState frog) { return new Turn(frog ?? One); }

    // Did a frog walk into this? Which one?
    public static bool Is(Collider other, out FrogState frog)
    {
        frog = null;
        if (other == null || !other.CompareTag("Player")) return false;
        PlayerMovement body = All.Count > 1 ? other.GetComponentInParent<PlayerMovement>() : null;
        frog = body != null ? body.State : One;
        return !frog.Bubbled;
    }

    public static void JustOne()
    {
        All.Clear();
        All.Add(One);
        Now = One;
        One.Bubbled = false;
        One.Nudge = Vector3.zero;
    }

    // The nearest frog who's up and about (null if they're all out).
    public static FrogState Nearest(Vector3 at, bool seen = false)
    {
        FrogState best = null;
        float near = float.MaxValue;
        foreach (FrogState f in All)
        {
            if (!f.Alive || (seen && f.Hidden)) continue;
            Vector3 d = f.Position - at;
            d.y = 0f;
            if (d.sqrMagnitude < near) { near = d.sqrMagnitude; best = f; }
        }
        return best;
    }

    // Something that hunts has picked a frog; it only changes its mind if another is a lot closer.
    public static FrogState Quarry(FrogState current, Vector3 at)
    {
        if (!Several) return One;
        FrogState near = Nearest(at, true) ?? Nearest(at);
        if (near == null) return current ?? One;
        if (current == null || !current.Alive || current.Hidden) return near;
        return (near.Position - at).magnitude < (current.Position - at).magnitude * 0.7f ? near : current;
    }

    // Anyone, as long as they're up.
    public static FrogState Any()
    {
        if (!Several) return One;
        int n = 0;
        foreach (FrogState f in All) if (f.Alive) n++;
        if (n == 0) return All[0];
        int pick = UnityEngine.Random.Range(0, n);
        foreach (FrogState f in All) if (f.Alive && pick-- == 0) return f;
        return All[0];
    }

    // The middle of the group (the frog himself, if there's only one).
    public static Vector3 Middle
    {
        get
        {
            if (!Several) return One.Position;
            Vector3 low = Vector3.one * 9999f, high = -low;
            bool any = false;
            foreach (FrogState f in All)
            {
                if (f.Object == null || !f.Object.activeInHierarchy) continue;
                low = Vector3.Min(low, f.Position);
                high = Vector3.Max(high, f.Position);
                any = true;
            }
            return any ? (low + high) * 0.5f : One.Position;
        }
    }

    // ---- flies ----

    // The frog whose turn it is gets some flies: they go in the shared jar and on his own count.
    public static void Eat(int flies)
    {
        if (Party.LastSeconds) flies *= 2;
        ScoreCounter.score += flies;
        Now.Flies += flies;
    }

    // ...or loses some (the jar never goes below floor).
    public static void Lose(int flies, int floor)
    {
        int before = ScoreCounter.score;
        ScoreCounter.score = Mathf.Max(Mathf.Min(floor, before), before - flies);
        Now.Flies = Mathf.Max(0, Now.Flies - flies);
    }
}
