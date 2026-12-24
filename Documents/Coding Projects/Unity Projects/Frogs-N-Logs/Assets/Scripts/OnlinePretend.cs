#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Dec 2026: for the play tests: a friend who isn't there. One computer can't be two people, so it
// takes turns. First it's the host: this stands in for the friend's end of the line, and tapes
// everything the host says. Then the level reloads and it's the friend: the tape's played back
// (late, unevenly, and with the odd quick message lost, like a real line), and what's on the
// screen is held up against what was there the first time.
public class OnlinePretend : ILine
{
    private class Bit { public double when; public byte[] data; public bool sure; }
    private class Note { public double when; public Vector3[] frogs; public bool[] bubbled; public Vector3 bird; public int flies, cast, place, score; public Vector3[] scenery; public Quaternion[] turned; public string kinds; }

    private static readonly List<Bit> tape = new List<Bit>();
    private static readonly List<Note> notes = new List<Note>();
    public static OnlinePretend Now { get; private set; }

    public bool Hosting { get; private set; }
    public bool Open { get; private set; }
    public event Action<int> Joined, Left;
    public event Action<int, byte[], int> Heard;
    public event Action Lost;
    public event Action<bool> Mending;

    private double began;
    private readonly Wire wire = new Wire(), inner = new Wire();
    public static readonly List<string> Said = new List<string>(); // what the friend's side sent
    public static long TapeBytes { get { long n = 0; foreach (Bit b in tape) n += b.data.Length; return n; } }
    public static double TapeSeconds { get { return tape.Count > 0 ? tape[tape.Count - 1].when : 0; } }

    // ------------------------------------------------------------ first: being the host

    // Host a pond, with somebody (who isn't there) already knocking.
    public static void Host()
    {
        tape.Clear();
        notes.Clear();
        Said.Clear();
        Now = new OnlinePretend { Hosting = true, Open = true, began = Time.unscaledTimeAsDouble };
        OnlinePretendClock.Start_();
        Online.Use(Now, "TEST42");
        if (Now.Joined != null) Now.Joined(1);
        Now.FriendSays(Online.Word.Hi, w => w.U8(Online.Version));
    }

    private void FriendSays(Online.Word word, Action<Wire> write)
    {
        inner.Start();
        write(inner);
        wire.Start().U8(10).Clock(0).U8((int)word).Inside(inner);
        if (Heard != null) Heard(1, wire.Copy(), wire.Length);
    }

    public void Stick(float x, float y)
    {
        wire.Start().U8((int)Online.Quick.Stick).U8(1).U8(Mathf.RoundToInt(x * 127f) + 127).U8(Mathf.RoundToInt(y * 127f) + 127);
        if (Heard != null) Heard(1, wire.Copy(), wire.Length);
    }
    public void Press(int button) { FriendSays(Online.Word.Press, w => w.U8(button)); }
    public void Ready(bool ready) { FriendSays(Online.Word.Ask, w => w.U8(2).Flag(ready)); }
    public void Outfit(int step) { FriendSays(Online.Word.Ask, w => w.U8(0).U8(step < 0 ? 0 : 1)); }
    public void Hat(string id) { FriendSays(Online.Word.Ask, w => w.U8(1).Text(id)); }
    public void HangUp() { if (Left != null) Left(1); }
    public void Break() { if (Lost != null) Lost(); }
    public void RingBack(bool still) { Open = !still; if (Mending != null) Mending(still); }

    // The host says goodbye.
    public void SayBye()
    {
        inner.Start();
        wire.Start().U8(10).Clock(0).U8((int)Online.Word.Bye).Inside(inner);
        if (Heard != null) Heard(0, wire.Copy(), wire.Length);
    }

    // Stop the tape (what comes after isn't part of it).
    public void StopTape() { stopped = true; }
    private bool stopped;

    public void Send(int to, byte[] data, int length, bool sure)
    {
        if (stopped) return;
        var copy = new byte[length];
        Buffer.BlockCopy(data, 0, copy, 0, length);
        if (!Hosting) { Hear(copy, length); return; }
        if (!sure && length > NetLine.Short) Debug.LogError("[Online] A quick message of " + length + " bytes");
        tape.Add(new Bit { when = Time.unscaledTimeAsDouble - began, data = copy, sure = sure });
        if (!sure) return;
        // A friend's always quick to load, and quick to turn the page.
        var w = new Wire().Take(copy, 0, length);
        w.U8(); w.Clock();
        while (w.More)
        {
            var word = (Online.Word)w.U8();
            Wire what = w.Inside(new Wire(), true);
            if (word == Online.Word.Room) { int load = what.U8(); answers.Enqueue(() => FriendSays(Online.Word.Loaded, o => o.U8(load))); }
            if (word == Online.Word.Place) sayItAllAt = Time.unscaledTime + 2.5f; // (about when a real friend has got there)
            if (word == Online.Word.Scene) { int level = what.U8(); if (what.Flag()) level = WorldStyles.TurtlePond; answers.Enqueue(() => FriendSays(Online.Word.There, o => o.U8(level))); }
        }
    }

    private readonly Queue<Action> answers = new Queue<Action>();
    private float sayItAllAt;
    private static double saidItAll;                // (when the host last said where everything is)

    // Once a frame, while it's the host.
    public void Listen()
    {
        while (answers.Count > 0) answers.Dequeue()();
        if (sayItAllAt > 0f && Time.unscaledTime > sayItAllAt) { sayItAllAt = 0f; saidItAll = Time.unscaledTimeAsDouble - began; FriendSays(Online.Word.SayItAll, o => { }); }
        if (!Hosting || stopped || Party.Staging || GameState.Current == null || !GameState.Current.IsPlaying || World.Arriving || Biome.Changing) return;
        if (Online.Sender == null || Online.Sender.Place == 0) return;
        double t = Time.unscaledTimeAsDouble - began;
        if (notes.Count > 0 && t - notes[notes.Count - 1].when < 0.2) return;
        var n = new Note { when = t, frogs = new Vector3[Frogs.All.Count], bubbled = new bool[Frogs.All.Count], flies = FlySpawner.ActiveFlies.Count, cast = Online.Sender.CastCount, place = Biome.Current, score = ScoreCounter.score };
        for (int i = 0; i < n.frogs.Length; i++) { n.frogs[i] = Frogs.All[i].Position; n.bubbled[i] = Frogs.All[i].Bubbled; }
        n.bird = SceneRefs.Bird != null ? SceneRefs.Bird.transform.position : Vector3.zero;
        n.scenery = new Vector3[Online.Sender.SceneryCount];
        n.turned = new Quaternion[n.scenery.Length];
        for (int i = 0; i < n.scenery.Length; i++) { Transform s = Online.Sender.Scenery(i); if (s != null) { n.scenery[i] = s.position; n.turned[i] = s.rotation; } }
        n.kinds = Kinds();
        notes.Add(n);
    }

    // How many of each kind of fly.
    private static string Kinds()
    {
        var many = new int[4];
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            FlyKind k = fly != null ? fly.GetComponent<FlyKind>() : null;
            if (k != null) many[(int)k.Kind]++;
        }
        return many[0] + "/" + many[1] + "/" + many[2] + "/" + many[3];
    }

    // ------------------------------------------------------------ then: being the friend

    private int next;
    private readonly List<Bit> onTheirWay = new List<Bit>();
    private double playing = -1;
    public float Late = 0.05f, Uneven = 0.04f, Losing = 0.03f;
    private double lastSure;

    public static void Join()
    {
        Now = new OnlinePretend { Open = true };
        OnlinePretendClock.Start_();
        Online.Use(Now, "TEST42");
    }

    private void Hear(byte[] data, int length)
    {
        var w = new Wire().Take(data, 0, length);
        int kind = w.U8();
        if (kind != 10) { Said.Add("Stick"); return; }
        w.Clock();
        var word = (Online.Word)w.U8();
        Said.Add(word.ToString());
        if (word == Online.Word.Hi) playing = Time.unscaledTimeAsDouble; // roll the tape
    }

    public bool TapeDone { get { return playing >= 0 && next >= tape.Count && onTheirWay.Count == 0; } }

    // Once a frame, while it's the friend.
    public void Play()
    {
        if (playing < 0) return;
        double t = Time.unscaledTimeAsDouble - playing;
        while (next < tape.Count && tape[next].when <= t)
        {
            Bit b = tape[next++];
            if (!b.sure && UnityEngine.Random.value < Losing) continue;
            double there = b.when + Late + UnityEngine.Random.value * Uneven;
            if (b.sure) there = lastSure = Math.Max(there, lastSure); // (these keep their order)
            onTheirWay.Add(new Bit { when = there, data = b.data, sure = b.sure });
        }
        for (int i = 0; i < onTheirWay.Count; i++)
        {
            Bit b = onTheirWay[i];
            if (b.when > t) continue;
            onTheirWay.RemoveAt(i--);
            if (Heard != null) Heard(0, b.data, b.data.Length);
            if (Now != this) return;
        }
    }

    // ---- is it the same? ----
    private int checks, noted;
    private float frogOff, frogWorst, birdWorst, sceneryWorst;
    private double sceneryOff, sceneryTwist;
    private int twisted, kindsWrong, castWrong;
    private string mostTwisted = "", kindsSeen = "";
    private long sceneryChecks, sceneryWrong;
    private int bubblesWrong, castWorst, fliesWorst, scoreWorst;
    private string worstScenery = "";

    // Hold the picture up against the notes.
    public void Compare()
    {
        if (!Online.Guest || Online.Receiver == null || Frogs.All.Count == 0 || GameState.Current == null || !GameState.Current.IsPlaying || World.Arriving || Biome.Changing) return;
        double t = Online.PlayTime;
        while (noted < notes.Count && notes[noted].when < t - 0.05) noted++;
        if (noted >= notes.Count || notes[noted].when > t + 0.05) return;
        Note n = notes[noted++];
        if (n.place != Biome.Current || n.frogs.Length != Frogs.All.Count || !Online.Receiver.Matches) return;
        if (++checks <= 2) return; // (still settling in)
        float slack = Mathf.Abs((float)(n.when - t)) * 9f; // (a moment out of step)
        for (int i = 0; i < n.frogs.Length; i++)
        {
            float d = Mathf.Max(0f, (Frogs.All[i].Position - n.frogs[i]).magnitude - slack);
            frogOff += d / n.frogs.Length;
            frogWorst = Mathf.Max(frogWorst, d);
            if (Frogs.All[i].Bubbled != n.bubbled[i]) bubblesWrong++;
        }
        if (SceneRefs.Bird != null) birdWorst = Mathf.Max(birdWorst, (SceneRefs.Bird.transform.position - n.bird).magnitude - slack);
        castWorst = Mathf.Max(castWorst, Mathf.Abs(Online.Receiver.CastCount - n.cast));
        castWrong += Mathf.Abs(Online.Receiver.CastCount - n.cast);
        fliesWorst = Mathf.Max(fliesWorst, Mathf.Abs(FlySpawner.ActiveFlies.Count - n.flies));
        string kinds = Kinds();
        if (kinds != n.kinds) { kindsWrong++; kindsSeen = n.kinds + " looks like " + kinds; }
        scoreWorst = Mathf.Max(scoreWorst, Mathf.Abs(ScoreCounter.score - n.score));
        for (int i = 0; i < n.scenery.Length; i++)
        {
            Transform s = Online.Receiver.Scenery(i);
            if (s == null || n.scenery[i].magnitude > 60f) continue; // (off in the wings)
            float d = Mathf.Max(0f, (s.position - n.scenery[i]).magnitude - slack * 1.6f);
            sceneryOff += Mathf.Min(d, 0.5f); // (things that go off one side and come back on the other can be a moment out)
            sceneryChecks++;
            if (d > 0.5f) sceneryWrong++;
            else
            {
                // (A real friend asks where everything is as soon as their place is built. The tape gets round to it a bit later.)
                float a = n.when > saidItAll + 0.5 ? Quaternion.Angle(s.rotation, n.turned[i]) : 0f;
                sceneryTwist += Mathf.Min(a, 45f);
                // (Not wheels: they go round so fast that a blink makes all the difference.)
                if (a > 25f && d < 0.05f && !s.name.StartsWith("Wheel") && s.GetComponentInParent<StoryBird>() == null) { twisted++; mostTwisted = (s.parent != null ? s.parent.name + "/" : "") + s.name; }
            }
            if (d > sceneryWorst) { sceneryWorst = d; worstScenery = i + " " + (s.parent != null ? s.parent.name + "/" : "") + s.name; }
        }
    }

    public int Checks { get { return checks; } }
    public float FrogsOff { get { return checks > 2 ? frogOff / (checks - 2) : 99f; } }
    public float FrogsWorst { get { return frogWorst; } }
    public float BirdWorst { get { return birdWorst; } }
    public float SceneryOff { get { return sceneryChecks > 0 ? (float)(sceneryOff / sceneryChecks) : 0f; } }
    public int CastWorst { get { return castWorst; } }
    public float CastOff { get { return checks > 2 ? castWrong / (float)(checks - 2) : 99f; } }
    public float SceneryTwist { get { return sceneryChecks > 0 ? (float)(sceneryTwist / sceneryChecks) : 0f; } }
    public float TwistedShare { get { return sceneryChecks > 0 ? twisted / (float)sceneryChecks : 0f; } } // (facing quite the wrong way)
    public float KindsWrong { get { return checks > 2 ? kindsWrong / (float)(checks - 2) : 1f; } }

    public string Report()
    {
        var s = new StringBuilder();
        s.Append(checks).Append(" looks: frogs ").Append(FrogsOff.ToString("0.000")).Append(" m out on average, ").Append(frogWorst.ToString("0.00")).Append(" at worst; eagle ").Append(birdWorst.ToString("0.00"));
        s.Append("; scenery ").Append(SceneryOff.ToString("0.0000")).Append(", ").Append(sceneryWorst.ToString("0.00")).Append(" at worst (").Append(worstScenery).Append("), ").Append(sceneryWrong).Append(" of ").Append(sceneryChecks).Append(" more than half a metre");
        s.Append(", turned ").Append(SceneryTwist.ToString("0.00")).Append(" degrees out on average (").Append(twisted).Append(" a lot: ").Append(mostTwisted).Append("); kinds of fly wrong ").Append(kindsWrong).Append(" times (").Append(kindsSeen).Append(")");
        s.Append("; cast ").Append(CastOff.ToString("0.0")).Append(" out on average, ").Append(castWorst).Append(" at worst, flies ").Append(fliesWorst).Append(", score ").Append(scoreWorst).Append(", bubbles ").Append(bubblesWrong).Append(" wrong");
        return s.ToString();
    }

    public void Close() { Open = false; }
}

// Keeps it going, every frame: the tape rolls before anybody looks at it, and it's compared after.
[DefaultExecutionOrder(-250)]
public class OnlinePretendClock : MonoBehaviour
{
    private static OnlinePretendClock one;
    public static void Start_()
    {
        if (one != null) return;
        var go = new GameObject("Online pretend");
        DontDestroyOnLoad(go);
        one = go.AddComponent<OnlinePretendClock>();
    }
    void Update() { if (OnlinePretend.Now != null && !OnlinePretend.Now.Hosting) OnlinePretend.Now.Play(); }
    void LateUpdate()
    {
        if (OnlinePretend.Now == null) return;
        if (OnlinePretend.Now.Hosting) OnlinePretend.Now.Listen(); else OnlinePretend.Now.Compare();
    }
}
#endif
