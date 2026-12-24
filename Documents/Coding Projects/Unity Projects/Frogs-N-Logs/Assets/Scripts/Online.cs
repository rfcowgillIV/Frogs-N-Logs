using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dec 2026: playing together from different sofas.
//
// ONE DEVICE RUNS THE GAME. Whoever starts it is the host ("Player 1"), and their device does
// everything it does for a party on the couch (Party.cs). Friends join with a six-letter code.
// They send their stick and their buttons; the host sends back what it all looks like, and each
// friend's device draws it, plays the sounds and shows the scores (OnlineMirror.cs copies the
// things, this file copies the frogs and everything else).
//
// Up to four frogs in total, however they're spread about: two on the host's couch and two far
// away is fine. The host can add robots too, and a robot takes over if somebody has to go.
//
// WHAT TRAVELS. Which button was pressed, what each frog looks like (outfit and hat), and where
// things are. No names, no chat, no pictures, and the only way in is the code.
//
// TWO KINDS OF MESSAGE (OnlineLine.cs). Quick ones say where things are right now, over and over;
// if one goes missing the next one will do. Sure ones (Word) always arrive, and in order: a new
// place, a sound, a splash, the final scores. Sure ones that belong to a moment in the game carry
// the time, and friends hold on to them until their picture has got that far.
[DefaultExecutionOrder(-200)] // friends' frogs are put in place before anything looks at them
public class Online : MonoBehaviour
{
    public const int Version = 2;       // both sides have to have the same (goes up when the messages or the places change)

    public static bool Hosting { get; private set; }
    // We're a friend, watching the host's game and playing in it. (Still true for the last moment after
    // hanging up, so that this copy of the pond doesn't come to life before it's gone.)
    public static bool Guest { get { return guest || winding; } private set { guest = value; } }
    private static bool guest, winding;
    public static bool On { get { return Hosting || Guest; } }
    public static string Code { get; private set; }
    public static ILine Line { get; private set; }

    // Is there anywhere to meet? (Unity's servers need the project to be registered: OnlineLine.cs.)
    public static bool Available { get { return Pretend || (!Never && !string.IsNullOrEmpty(Application.cloudProjectId)); } }
    public static bool Pretend, Never;  // (for the play tests)
    public static void Puppet() { Mine = new PartyPad(PartyPad.Kind.Robot) { Robot = null }; } // (nobody at the controls: OnlineRehearsal.cs)
    public static double HostClock { get { return Now; } }

    public enum Quick { Frame = 1, Moves, Stick }
    private const int Sure = 10;

    public enum Word
    {
        Hi, Welcome, Sorry, Bye, Room, Loaded, Scene, There, Place, Enter, Exit, Status, Over, Finished,
        Sound, Note, Music, Puff, Say, Pop, Wash, Shake, Tongue, Crack, World, Met, Rumble, Press, Ask, SayItAll
    }

    public enum Stage { LineUp, Picking, Playing, Over }

    private static Online runner;

    private static void Run()
    {
        if (runner != null) return;
        var go = new GameObject("Online");
        DontDestroyOnLoad(go);
        runner = go.AddComponent<Online>();
    }

    private static double Now { get { return Time.unscaledTimeAsDouble - began; } }
    private static double began;

    // ============================================================ ringing up

    // Open the pond to friends. Returns what went wrong (null: nothing did).
    public static async Task<string> HostUp()
    {
        if (On) return null;
        try
        {
            NetLine line = await NetLine.Host(FrogState.Most);
            if (!Party.Active) { line.Close(); return ""; }  // (changed their mind while we were at it)
            Use(line, line.Code);
            return null;
        }
        catch (Exception e) { return Trouble(e, true); }
    }

    public static async Task<string> Join(string code)
    {
        if (On) return null;
        try
        {
            NetLine line = await NetLine.Join(code);
            Use(line, line.Code);
            return null;
        }
        catch (Exception e) { return Trouble(e, false); }
    }

    private static string Trouble(Exception e, bool hosting)
    {
        Debug.LogWarning("[Online] " + e.GetType().Name + ": " + e.Message);
        if (Application.internetReachability == NetworkReachability.NotReachable) return "You're not connected to the internet.";
        string said = e.Message.ToLowerInvariant();
        if (!hosting && (said.Contains("not found") || said.Contains("code") || said.Contains("404") || said.Contains("invalid"))) return "That code didn't work. Check it with your friend, and try again.";
        if (!hosting && said.Contains("full")) return "That pond's full!";
        return hosting ? "Couldn't open the pond just now. Try again in a minute." : "Couldn't get there just now. Try again in a minute.";
    }

    public static void Use(ILine line, string code)
    {
        Run();
        winding = Mending = false;
        Line = line;
        Code = code;
        Hosting = line.Hosting;
        Guest = !line.Hosting;
        began = Time.unscaledTimeAsDouble;
        nextFrame = nextMoves = nextStatus = nextFlush = nextRoom = 0;
        line.Heard += Heard;
        line.Left += FriendLeft;
        line.Lost += Lost;
        line.Mending += OnMending;
        friends.Clear();
        outbox.Start();
        told = null;
        toldStatus = null;
        sender = Hosting ? new OnlineSender() : null;
        receiver = Guest ? new OnlineReceiver() : null;
        waiting.Clear();
        shots.Clear();
        clockSet = false;
        PlayTime = 0;
        loading = false;
        hello = welcome = false;
        room = null;
        shownStage = -1;
        MySeat = -1;
        me = -1;
        lastHeard = Time.unscaledTime;
        Mine = new PartyPad(PartyPad.Kind.Solo);
        if (Hosting)
        {
            builtStamp = -1;
            load = 1;
            foreach (GameObject fly in FlySpawner.ActiveFlies) sender.Enter(Cast.Fly, fly);
        }
        else FlySpawner.Shoo(); // (only the host's flies from now on)
        Debug.Log("[Online] " + (Hosting ? "Hosting" : "Joining") + ", code " + code);
    }

    // Hang up (and say goodbye first).
    public static void Leave()
    {
        if (Line == null) return;
        if (Hosting) { TellAll(Word.Bye, null); Flush(true); }
        ILine was = Line;
        Drop();
        if (runner != null) runner.StartCoroutine(HangUp(was)); else was.Close();
    }

    private static System.Collections.IEnumerator HangUp(ILine line)
    {
        yield return new WaitForSecondsRealtime(0.5f); // (time for the goodbye to get there)
        line.Close();
    }

    private static void Drop()
    {
        if (Line != null) { Line.Heard -= Heard; Line.Left -= FriendLeft; Line.Lost -= Lost; Line.Mending -= OnMending; }
        if (receiver != null) receiver.ExitEveryone();
        if (guest)
        {
            FlySpawner.totalFlies = 0; // (our own flies come back)
            winding = GameState.Current != null && GameState.Current.HasStarted;
        }
        Line = null;
        Hosting = Guest = false;
        Code = null;
        friends.Clear();
        waiting.Clear();
        sender = null;
        receiver = null;
    }

    private static void Lost()
    {
        if (Guest) Gone(welcome ? "Lost the connection to your friend's pond." : "Couldn't get there just now. Try again in a minute.");
        else if (Hosting)
        {
            // The game goes on, for whoever's here.
            Drop();
            foreach (PartySeat s in Party.Seats) if (s.Pad.Type == PartyPad.Kind.Online) s.Pad = new PartyPad(PartyPad.Kind.Robot);
            FrogEffects.Say("You're not online any more.");
            if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
        }
    }

    // (Host) The line's dropped, and it's being put back; or it has been (OnlineLine.cs). The game goes
    // on meanwhile, with robots looking after anybody who was far away.
    public static bool Mending { get; private set; }

    private static void OnMending(bool still)
    {
        Mending = still;
        if (!still)
        {
            NetLine line = Line as NetLine;
            if (line != null) Code = line.Code;
            told = toldStatus = null;
        }
        if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
    }

    // (A friend's side) it's over: back to our own pond.
    private static void Gone(string why)
    {
        ILine was = Line;
        Drop();
        if (was != null) was.Close();
        if (FrogsUI.Instance != null) FrogsUI.Instance.FollowGone(why);
    }

    // ============================================================ every frame

    void Update()
    {
        if (guest) GuestTick();
    }

    void LateUpdate()
    {
        if (Hosting) HostTick();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnLoaded;
        LevelManager.LevelChanged += OnLevel;
        LevelManager.TurtleStarted += OnTurtle;
        LevelManager.Finished += OnFinished;
        GameState.RoundEnded += OnRoundEnded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        LevelManager.LevelChanged -= OnLevel;
        LevelManager.TurtleStarted -= OnTurtle;
        LevelManager.Finished -= OnFinished;
        GameState.RoundEnded -= OnRoundEnded;
    }

    public static Wire Begin(Wire w, Quick kind) { return w.U8((int)kind).U8(load); }

    private static void Heard(int from, byte[] data, int length)
    {
        lastHeard = Time.unscaledTime;
        Wire w = hearing.Take(data, 0, length);
        int kind = w.U8();
        if (kind == Sure)
        {
            double when = w.Clock();
            while (w.More)
            {
                var word = (Word)w.U8();
                Wire what = w.Inside(new Wire(), true);
                if (w.Bad) break;
                if (Hosting) HearFriend(from, word, what);
                else waiting.Enqueue(new Letter { when = when, word = word, what = what });
            }
        }
        else if (Hosting) { if (kind == (int)Quick.Stick) HearStick(from, w); }
        else if (w.U8() == load)
        {
            if (kind == (int)Quick.Frame) HearFrame(w);
            else if (kind == (int)Quick.Moves && !Busy) receiver.HearMoves(w);
        }
        if (w.Bad) Debug.LogWarning("[Online] Couldn't make sense of a message (" + kind + ", " + length + " bytes)");
    }

    private static readonly Wire hearing = new Wire();
    private static float lastHeard;

    // ============================================================ THE HOST'S SIDE

    public class Friend
    {
        public int id;
        public int loaded;              // which load of the pond they're ready for
        public int there;               // which place they've got to
        public float stickAt;
    }

    private static readonly List<Friend> friends = new List<Friend>();
    public static IList<Friend> Friends { get { return friends; } }
    private static readonly Wire outbox = new Wire(), envelope = new Wire(), inner = new Wire();
    private static OnlineSender sender;
    public static OnlineSender Sender { get { return sender; } }
    private static int load = 1;        // goes up every time the host's level reloads
    private static double nextFrame, nextMoves, nextStatus, nextFlush, nextRoom;
    private static byte[] told, toldStatus;
    private static int builtStamp;
    public static long Sent { get; private set; } // bytes to each friend, for the play tests

    // Say something to everybody. (It goes in the next post, a fraction of a second from now.)
    public static void Tell(Word word, Action<Wire> write) { if (Hosting && friends.Count > 0) TellAll(word, write); }

    private static void TellAll(Word word, Action<Wire> write)
    {
        inner.Start();
        if (write != null) write(inner);
        outbox.U8((int)word).Inside(inner);
        if (outbox.Length > 12000) Flush();
    }

    // (After a new load the first thing anybody hears has to be the news of it: HostTick.)
    private static void Flush(bool anyway = false)
    {
        if (outbox.Length == 0 || Line == null || (told == null && !anyway)) return;
        envelope.Start().U8(Sure).Clock(Now);
        envelope.Append(outbox);
        Post(NetLine.Everyone, envelope, true);
        outbox.Start();
    }

    // Say something to one of them, right now.
    private static void TellOne(int id, Word word, Action<Wire> write)
    {
        Flush();
        inner.Start();
        if (write != null) write(inner);
        envelope.Start().U8(Sure).Clock(Now).U8((int)word).Inside(inner);
        Post(id, envelope, true);
    }

    private static void Post(int to, Wire w, bool sure)
    {
        if (Line == null) return;
        Sent += w.Length;
        Line.Send(to, w.Data, w.Length, sure);
    }

    private static Friend FriendCalled(int id) { foreach (Friend f in friends) if (f.id == id) return f; return null; }

    private static void HearFriend(int from, Word word, Wire w)
    {
        Friend f = FriendCalled(from);
        if (word == Word.Hi)
        {
            int version = w.U8();
            if (f != null) return;
            if (version != Version) { TellOne(from, Word.Sorry, o => o.Text("You two have different versions of the game.\nGet the newest one on both, and try again.")); return; }
            int people = 0;
            foreach (PartySeat s in Party.Seats) if (!s.Robot) people++;
            if (people >= FrogState.Most || friends.Count >= FrogState.Most - 1) { TellOne(from, Word.Sorry, o => o.Text("That pond's full!")); return; }
            f = new Friend { id = from };
            friends.Add(f);
            TellOne(from, Word.Welcome, o => o.U8(from).Text(Code));
            told = null; // (everybody gets the news again)
            toldStatus = null;
            Catch(f);
            Debug.Log("[Online] Friend " + from + " is here");
            FrogEffects.Say("A friend's here!");
            AudioDirector.Play("LevelUp", 0.6f);
            if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
            return;
        }
        if (f == null) return;
        PartySeat seat = SeatOf(from);
        switch (word)
        {
            case Word.Loaded: f.loaded = w.U8(); break;
            case Word.There: f.there = w.U8(); break;
            case Word.SayItAll: sender.SayItAll(); break;
            case Word.Press:
                int button = w.U8();
                if (seat != null && button < Buttons.Length) seat.Pad.Press(Buttons[button]);
                break;
            case Word.Ask:
                if (seat == null || !Party.Staging) break;
                switch (w.U8())
                {
                    case 0: Party.NextOutfit(seat, w.U8() == 0 ? -1 : 1); break;
                    case 1:
                        Shop.Item hat = Shop.Find(w.Text());
                        if (hat == null || hat.group != "hat") break;
                        seat.Hat = hat.id;
                        Party.Instance.DressAll();
                        break;
                    case 2:
                        seat.Ready = w.Flag();
                        if (seat.Ready) AudioDirector.PlayRandom(0.6f, "Ribbit1", "Ribbit2", "Ribbit3");
                        break;
                }
                if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
                break;
        }
    }

    public static readonly string[] Buttons = { KeyBindings.Tongue, KeyBindings.Jump, KeyBindings.DodgeHop };

    private static void HearStick(int from, Wire w)
    {
        w.U8();
        PartySeat seat = SeatOf(from);
        Friend f = FriendCalled(from);
        var v = new Vector2(w.U8() - 127, w.U8() - 127) / 127f;
        if (seat == null || f == null || w.Bad) return;
        seat.Pad.Steering = Vector2.ClampMagnitude(v, 1f);
        f.stickAt = Time.unscaledTime;
    }

    private static PartySeat SeatOf(int id)
    {
        foreach (PartySeat s in Party.Seats) if (s.Pad.Type == PartyPad.Kind.Online && s.Pad.Id == id) return s;
        return null;
    }

    private static void FriendLeft(int id)
    {
        Friend f = FriendCalled(id);
        if (f == null) return;
        friends.Remove(f);
        PartySeat seat = SeatOf(id);
        if (seat != null)
        {
            int i = Party.Seats.IndexOf(seat);
            if (Party.Staging) Party.Leave(seat);
            else
            {
                // Somebody has to look after his frog.
                seat.Pad = new PartyPad(PartyPad.Kind.Robot);
                if (GameState.Current != null && GameState.Current.IsPlaying) FrogEffects.Say((i < Frogs.All.Count ? Party.NameOf(Frogs.All[i]) : "Your friend") + " had to go. A robot's taking over!");
            }
        }
        Debug.Log("[Online] Friend " + id + " has gone");
        if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
    }

    // Everybody who's here gets a frog, as long as nobody's started yet.
    private static void SeatFriends()
    {
        if (!Party.Staging || Party.Seats.Count == 0) return; // (whoever's at home goes first: they're Player 1)
        foreach (Friend f in friends)
        {
            if (SeatOf(f.id) != null) continue;
            if (Party.Seats.Count >= FrogState.Most)
            {
                PartySeat robot = Party.Seats.FindLast(s => s.Robot);
                if (robot == null) continue;
                Party.Leave(robot); // (the robots don't mind)
            }
            PartySeat seat = Party.Join(new PartyPad(PartyPad.Kind.Online, f.id));
            if (seat == null) continue;
            seat.Ready = StageNow() == Stage.Picking;
            if (FrogsUI.Instance != null) FrogsUI.Instance.FriendsChanged();
        }
    }

    // Has everybody's pond finished loading?
    public static bool EveryoneLoaded { get { foreach (Friend f in friends) if (f.loaded != load) return false; return true; } }
    // ...and has everybody turned the page?
    public static bool EveryoneThere(int place) { foreach (Friend f in friends) if (f.there != place) return false; return true; }

    private static Stage StageNow()
    {
        if (Party.Staging) return FrogsUI.Instance != null && FrogsUI.Instance.PickShowing ? Stage.Picking : Stage.LineUp;
        return GameState.Current != null && GameState.Current.IsOver ? Stage.Over : Stage.Playing;
    }

    private static readonly Wire roomWire = new Wire(), statusWire = new Wire(), frame = new Wire(), worldBits = new Wire();

    private static void HostTick()
    {
        if (!Party.Active || Party.Resuming || GameState.Current == null) return; // (in between: the level's loading)
        foreach (Friend f in friends)
            if (Time.unscaledTime - f.stickAt > 1f && SeatOf(f.id) != null) SeatOf(f.id).Pad.Steering = Vector2.zero;
        SeatFriends();
        double now = Now;
        bool playing = !Party.Staging;

        // The place has been built, or built again?
        if (playing && Biome.Built != builtStamp && !Biome.Changing)
        {
            builtStamp = Biome.Built;
            sender.NewPlace(Biome.Root);
            Tell(Word.Place, sender.DescribePlace);
        }
        if (friends.Count == 0) { outbox.Start(); return; }

        if (told == null || now >= nextRoom)
        {
            nextRoom = now + 0.1;
            TellRoom();
        }

        if (now >= nextFrame)
        {
            nextFrame = now + (playing ? 1.0 / 20.0 : 0.5);
            WriteFrame(Begin(frame.Start(), Quick.Frame), now);
            Post(NetLine.Everyone, frame, false);
        }
        if (playing && now >= nextMoves)
        {
            nextMoves = now + OnlineSender.Step;
            sender.Tick(now, w => Post(NetLine.Everyone, w, false));
        }
        if (playing && now >= nextStatus)
        {
            nextStatus = now + 0.2;
            WriteStatus(statusWire.Start());
            if (toldStatus == null || !Same(toldStatus, statusWire)) { toldStatus = statusWire.Copy(); TellAll(Word.Status, w => w.Append(statusWire)); }
        }
        if (now >= nextFlush) { nextFlush = now + 1.0 / 25.0; Flush(); }
    }

    // Who's playing and what, if any of that's changed.
    private static void TellRoom()
    {
        if (friends.Count == 0) return;
        WriteRoom(roomWire.Start());
        if (told == null)
        {
            envelope.Start().U8(Sure).Clock(Now).U8((int)Word.Room).Inside(roomWire);
            Post(NetLine.Everyone, envelope, true);
            told = roomWire.Copy();
        }
        else if (!Same(told, roomWire)) { told = roomWire.Copy(); TellAll(Word.Room, w => w.Append(roomWire)); }
    }

    private static bool Same(byte[] a, Wire b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b.Data[i]) return false;
        return true;
    }

    // Somebody's turned up in the middle of a round: this is where we've got to.
    private static void Catch(Friend f)
    {
        WriteRoom(roomWire.Start());
        TellOne(f.id, Word.Room, w => w.Append(roomWire));
        if (StageNow() == Stage.Playing)
        {
            LevelManager levels = LevelManager.Instance;
            TellOne(f.id, Word.Scene, w => WriteScene(w, levels.Level, World.Active is BossTurtle));
            if (sender.Place > 0) TellOne(f.id, Word.Place, sender.DescribePlace);
        }
        sender.IntroduceEveryone(write => TellOne(f.id, Word.Enter, write));
    }

    private static Wire WriteRoom(Wire w)
    {
        w.U8(load).U8((int)StageNow()).U8((int)Party.Mode).U8(Party.Place).U8((int)Party.Game).U8((int)GameSettings.Difficulty);
        w.U8(Party.Seats.Count);
        foreach (PartySeat s in Party.Seats)
            w.U8(s.Robot ? 254 : s.Pad.Type == PartyPad.Kind.Online ? s.Pad.Id : 0).U8(s.Outfit).Text(s.Hat).Flag(s.Ready);
        return w;
    }

    private static void WriteScene(Wire w, int level, bool turtle) { w.U8(level).Flag(turtle).Place(Spot); }

    // Where the frogs were when the place began to change. (Leaf piles and thin ice keep clear of it.)
    public static Vector3 Spot { get; private set; }

    private static void OnLevel(int level, string name)
    {
        if (!Hosting) return;
        Spot = Frogs.Middle;
        TellRoom(); // (what they're playing first, because it decides what the place looks like)
        Tell(Word.Scene, w => WriteScene(w, level, false));
    }

    private static void OnTurtle()
    {
        if (!Hosting) return;
        Spot = Frogs.Middle;
        Tell(Word.Scene, w => WriteScene(w, LevelManager.Instance.Level, true));
    }

    private static void OnFinished() { Tell(Word.Finished, null); }

    private static void OnRoundEnded(int score, bool best)
    {
        if (!Hosting || !Party.Active) return;
        TellAll(Word.Over, w =>
        {
            w.U16(score).U8(Frogs.All.Count);
            foreach (FrogState f in Frogs.All)
                w.U16(f.Flies).U8(f.Rescues).U8(f.Yoinks).Half(FairGame.Active != null ? FairGame.Active.Score[f.Index] : 0f);
        });
    }

    private void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        winding = false;
        if (!Hosting) return;
        foreach (Friend f in friends) f.there = 0;
        load = load % 250 + 1;
        sender.Clear();
        builtStamp = -1;
        told = toldStatus = null;
        outbox.Start();
    }

    // ------------------------------------------------------------ what it looks like right now

    [Flags]
    private enum Is { Bubbled = 1, Ferried = 2, Shielded = 4, Safe = 8, Boosted = 16, Hidden = 32, Afloat = 64, Up = 128, Leaping = 256, Riding = 512, Stuck = 1024, Falling = 2048, Stung = 4096 }

    private static void WriteFrame(Wire w, double now)
    {
        w.Clock(now);
        GameState game = GameState.Current;
        w.U8((World.Arriving ? 1 : 0) | (Time.timeScale == 0f && !World.Arriving ? 2 : 0) | (BirdMovement.IsStunned ? 4 : 0) | (BirdMovement.Resting ? 8 : 0) | (Weather.Raining ? 16 : 0));
        w.U8(Biome.Current);
        if (Party.Staging) { w.U8(0); return; }
        w.U8(Frogs.All.Count);
        w.U16(ScoreCounter.score);
        BirdMovement bird = SceneRefs.Bird;
        w.Place(bird != null ? bird.transform.position : Vector3.zero).Yaw(bird != null ? bird.transform.eulerAngles.y : 0f);
        foreach (FrogState f in Frogs.All)
            using (Frogs.TurnOf(f))
            {
                Is i = 0;
                if (f.Bubbled) i |= Is.Bubbled;
                if (Party.Ferried(f)) i |= Is.Ferried;
                if (f.ShieldActive) i |= Is.Shielded;
                if (Time.time < f.InvulnerableUntil) i |= Is.Safe;
                if (f.Boosted) i |= Is.Boosted;
                if (f.Hidden) i |= Is.Hidden;
                if (f.Afloat) i |= Is.Afloat;
                if (PlayerMovement.Airborne) i |= Is.Up;
                if (PlayerMovement.Dodging) i |= Is.Leaping;
                if (f.Standing != null) i |= Is.Riding;
                if (PlayerMovement.Stuck) i |= Is.Stuck;
                if (f.Falling) i |= Is.Falling;
                if (Time.time < f.StungUntil) i |= Is.Stung;
                w.U16((int)i).Place(f.Position).Yaw(f.Object != null ? f.Object.transform.eulerAngles.y : 0f);
                w.U8(Mathf.RoundToInt((f.Body != null ? f.Body.CurrentSpeed : 0f) * 10f));
                w.Half(f.Perch).Half(PlayerMovement.JumpLift).Half(f.Tilt);
                w.U16(f.Flies).U8(f.Meter < 0f ? 255 : Mathf.RoundToInt(Mathf.Clamp01(f.Meter) * 250f));
            }
    }

    // The words and numbers around the edge of the screen.
    private static Wire WriteStatus(Wire w)
    {
        FrogsUI ui = FrogsUI.Instance;
        w.U8(Mathf.CeilToInt(Party.TimeLeft)).Text(ui != null ? ui.GoalLine : "").Text(ui != null ? ui.StatusLine : "");
        w.Text(World.MeterName).Hue(World.MeterColor);
        FairGame fair = FairGame.Active;
        w.U8(fair != null ? Frogs.All.Count : 0);
        if (fair != null) for (int i = 0; i < Frogs.All.Count; i++) w.Text(fair.ScoreText(i));
        worldBits.Start();
        if (World.Active != null && !World.Arriving) World.Active.Describe(worldBits);
        return w.Inside(worldBits);
    }

    // ------------------------------------------------------------ sounds and splashes, passed along

    private static int hushed;
    public struct Quiet : IDisposable { public void Dispose() { hushed--; } }
    // using (Online.Hush()) ...: friends' games do this bit by themselves.
    public static Quiet Hush() { hushed++; return new Quiet(); }

    // Is what's happening right now something friends should hear and see too?
    public static bool Sharing
    {
        get
        {
            return Hosting && friends.Count > 0 && hushed == 0 && !World.Arriving && !GameState.MenuOpen
                   && GameState.Current != null && GameState.Current.IsPlaying;
        }
    }

    public static void Sound(string name, float volume) { if (Sharing) Tell(Word.Sound, w => w.Text(name).Part(volume)); }
    public static void Note(float volume) { if (Sharing) Tell(Word.Note, w => w.Part(volume)); }
    public static void Music(string track) { if (Sharing) Tell(Word.Music, w => w.Text(track)); }
    public static void Say(string words) { if (Sharing) Tell(Word.Say, w => w.Text(words)); }
    public static void Pop(FrogState f, string text, Color c) { if (Sharing && f != null) Tell(Word.Pop, w => w.U8(f.Index).Text(text).Hue(c)); }
    public static void Wash(Color c) { if (Sharing) Tell(Word.Wash, w => w.Hue(c)); }
    public static void Shake(float seconds) { if (Sharing) Tell(Word.Shake, w => w.Half(seconds)); }
    public static void Tongue(FrogState f, Vector3 to) { if (Hosting) Tell(Word.Tongue, w => w.U8(f.Index).Place(to)); }
    public static void Crack(Vector3 at) { if (Hosting) Tell(Word.Crack, w => w.Place(at)); }
    public static void Met(int critter, FrogState by) { if (Hosting) Tell(Word.Met, w => w.U8(critter).U8(by.Index)); }
    // Something only this place does (World.Hear).
    public static void Odd(int what, Action<Wire> write) { if (Hosting && !World.Arriving) Tell(Word.World, w => { w.U8(what); if (write != null) write(w); }); }

    public enum Puff { Land, Dust, Ring, Twinkle, Hearts, Confetti, Leaves }
    public static void Puffed(Puff kind, Vector3 at, float a = 0f, float b = 0f, Color c = default(Color))
    {
        if (Sharing) Tell(Word.Puff, w => { w.U8((int)kind).Place(at).Half(a).Half(b); if (kind == Puff.Ring) w.Hue(c); });
    }

    public static void Rumble(int id, float low, float high, float seconds)
    {
        if (Hosting && FriendCalled(id) != null) TellOne(id, Word.Rumble, w => w.Part(low).Part(high).Half(seconds));
    }

    // Something's turned up in the game (OnlineMirror.cs).
    public static void Enter(Cast cast, GameObject go) { if (Hosting && sender != null) sender.Enter(cast, go); }

    // ============================================================ A FRIEND'S SIDE

    private class Letter { public double when; public Word word; public Wire what; }
    private static readonly Queue<Letter> waiting = new Queue<Letter>();
    private static OnlineReceiver receiver;
    public static OnlineReceiver Receiver { get { return receiver; } }
    private static bool hello, welcome, loading, clockSet;
    private static int me = -1, shownStage = -1;
    private static float saidHello;
    private static Wire room;
    public static int MySeat { get; private set; } = -1;    // which frog's ours (-1: just watching, for now)
    public static PartyPad Mine { get; private set; }       // our own controls
    public static Difficulty HostDifficulty { get; private set; } = Difficulty.Medium;
    public static string GoalLine { get; private set; } = "";
    public static string StatusLine { get; private set; } = "";
    private static readonly string[] cards = { "", "", "", "" };
    public static string Card(int i) { return cards[i]; }
    public static bool Connected { get { return welcome; } }
    public static bool HostPaused { get; private set; }
    // Nothing's come down the line for a while.
    public static bool Quietly { get { return Guest && welcome && Time.unscaledTime - lastHeard > 2.5f; } }

    // Can't do anything new until this is done.
    private static bool Busy { get { return loading || GameState.Current == null || Biome.Changing || Biome.Instance == null; } }

    private static void GuestTick()
    {
        if (Line == null) return;
        if (!hello)
        {
            if (Line.Open)
            {
                hello = true;
                saidHello = Time.unscaledTime;
                TellHost(Word.Hi, w => w.U8(Version));
            }
            else if (Time.unscaledTime - lastHeard > 20f) { Gone("Couldn't get there just now. Try again in a minute."); return; }
        }
        else if (!welcome && Time.unscaledTime - saidHello > 12f && waiting.Count == 0) { Gone("Nobody answered. Is your friend still there?"); return; }
        if (welcome && Time.unscaledTime - lastHeard > 25f) { Gone("Lost the connection to your friend's pond."); return; }

        RunClock();
        double time = PlayTime;
        int most = 400;
        while (waiting.Count > 0 && !Busy && --most > 0)
        {
            Letter next = waiting.Peek();
            if (clockSet && GameState.Current.HasStarted && next.when > time && next.word != Word.Welcome) break;
            waiting.Dequeue();
            Read(next.word, next.what);
            if (!guest) return; // (that was goodbye)
        }
        if (Busy) return;
        if (GameState.Current.HasStarted)
        {
            Follow(time);
            receiver.Play(time - 0.02);
        }
        SendStick();
    }

    private static void TellHost(Word word, Action<Wire> write)
    {
        if (Line == null) return;
        inner.Start();
        if (write != null) write(inner);
        envelope.Start().U8(Sure).Clock(Now).U8((int)word).Inside(inner);
        Post(NetLine.TheHost, envelope, true);
    }

    // ------------------------------------------------------------ our own controls

    private static Vector2 toldStick;
    private static float nextStick;

    private static void SendStick()
    {
        GameState game = GameState.Current;
        bool playing = MySeat >= 0 && MySeat < Frogs.All.Count && game.IsPlaying && !GameState.MenuOpen && !World.Arriving;
        Vector2 v = playing ? Vector2.ClampMagnitude(Mine.Move(Frogs.All[MySeat]), 1f) : Vector2.zero;
        if (playing)
            for (int i = 0; i < Buttons.Length; i++)
            {
                if (!Mine.Down(Buttons[i])) continue;
                int button = i;
                TellHost(Word.Press, w => w.U8(button));
            }
        float now = Time.unscaledTime;
        bool changed = (v - toldStick).sqrMagnitude > 0.0025f || (v == Vector2.zero) != (toldStick == Vector2.zero);
        if (now < nextStick && !(changed && now > nextStick - 0.2f)) return;
        nextStick = now + 0.25f; // (every 0.05 s while it's changing, and now and then anyway)
        toldStick = v;
        frame.Start();
        Begin(frame, Quick.Stick).U8(Mathf.RoundToInt(v.x * 127f) + 127).U8(Mathf.RoundToInt(v.y * 127f) + 127);
        Post(NetLine.TheHost, frame, false);
    }

    // On the line-up: a different look, a hat, ready.
    public static void AskOutfit(int step) { TellHost(Word.Ask, w => w.U8(0).U8(step < 0 ? 0 : 1)); }
    public static void AskHat(string id) { TellHost(Word.Ask, w => w.U8(1).Text(id)); }
    public static void AskReady(bool ready) { TellHost(Word.Ask, w => w.U8(2).Flag(ready)); }

    // ------------------------------------------------------------ what the host says

    private static void Read(Word word, Wire w)
    {
        FrogsUI ui = FrogsUI.Instance;
        FrogState f;
        switch (word)
        {
            case Word.Welcome:
                me = w.U8();
                Code = w.Text();
                welcome = true;
                Debug.Log("[Online] We're in (friend " + me + ")");
                break;
            case Word.Sorry: Gone(w.Text()); break;
            case Word.Bye: Gone("Player 1 has gone home. Thanks for playing!"); break;
            case Word.Room: ReadRoom(w); break;
            case Word.Scene:
                int level = w.U8();
                bool turtle = w.Flag();
                Spot = w.Place();
                if (w.Bad || LevelManager.Instance == null) break;
                if (ui != null && ui.CreditsShowing) ui.CloseCredits();
                LevelManager.Instance.Follow(level, turtle);
                break;
            case Word.Place:
                receiver.HearPlace(w);
                TellHost(Word.SayItAll, null); // (things will have moved on while we were getting here)
                break;
            case Word.Enter: receiver.Enter(w); break;
            case Word.Exit: receiver.Exit((ushort)w.U16()); break;
            case Word.Status: ReadStatus(w); break;
            case Word.Over: ReadOver(w); break;
            case Word.Finished: if (LevelManager.Instance != null) LevelManager.Instance.FollowEnd(); break;
            case Word.Sound: AudioDirector.Play(w.Text(), w.Part()); break;
            case Word.Note: AudioDirector.PlayNextNote(w.Part()); break;
            case Word.Music: if (AudioDirector.Instance != null) AudioDirector.Instance.PlayMusic(w.Text()); break;
            case Word.Say: FrogEffects.Say(w.Text()); break;
            case Word.Pop: f = FrogNumber(w.U8()); FrogsUI.Pop(f, w.Text(), w.Hue()); break;
            case Word.Wash: if (ui != null) ui.WashOver(w.Hue()); break;
            case Word.Shake: if (GameDirector.Instance != null) GameDirector.Instance.Shake(w.Half()); break;
            case Word.Tongue: f = FrogNumber(w.U8()); if (f != null && f.Tongue != null) f.Tongue.Show(w.Place()); break;
            case Word.Crack: ThinIce.CrackAt(w.Place()); break;
            case Word.World: if (World.Active != null) World.Active.Hear(w.U8(), w); break;
            case Word.Met: if (Scrapbook.Instance != null) Scrapbook.Instance.Follow(w.U8(), FrogNumber(w.U8())); break;
            case Word.Rumble: Mine.Rumble(w.Part(), w.Part(), w.Half()); break;
            case Word.Puff: ReadPuff(w); break;
        }
        if (w.Bad) Debug.LogWarning("[Online] Couldn't make sense of: " + word);
    }

    private static FrogState FrogNumber(int i) { return i < Frogs.All.Count ? Frogs.All[i] : null; }

    private static void ReadPuff(Wire w)
    {
        var kind = (Puff)w.U8();
        Vector3 at = w.Place();
        float a = w.Half(), b = w.Half();
        switch (kind)
        {
            case Puff.Land: StoryPuffs.Land(at, a, b); break;
            case Puff.Dust: StoryPuffs.Dust(at, Mathf.Min(40, Mathf.RoundToInt(a)), b); break;
            case Puff.Ring: StoryPuffs.Ring(at, a, w.Hue()); break;
            case Puff.Twinkle: StoryPuffs.Twinkle(at, Mathf.Min(40, Mathf.RoundToInt(a))); break;
            case Puff.Hearts: StoryPuffs.Hearts(at, Mathf.Min(40, Mathf.RoundToInt(a))); break;
            case Puff.Confetti: StoryPuffs.Confetti(at, Mathf.Min(60, Mathf.RoundToInt(a)), b); break;
            case Puff.Leaves: StoryPuffs.Leaves(at); break;
        }
    }

    // Who's playing, and what everybody's up to.
    private static void ReadRoom(Wire w)
    {
        int theirLoad = w.U8(), stage = w.U8();
        if (room != null && theirLoad != load)
        {
            // The host has gone round again: so do we, and carry on from here when we're back.
            load = theirLoad;
            loading = true;
            clockSet = false;
            shots.Clear();
            receiver.ExitEveryone();
            shownStage = -1;
            w.At = 0;
            room = w;
            FrogsUI.Instance.FollowReload();
            return;
        }
        load = theirLoad;
        Party.Mode = (PartyMode)Mathf.Min(w.U8(), 2);
        Party.Place = Mathf.Clamp(w.U8(), 1, WorldStyles.Count);
        Party.Game = (FairGame.Kind)Mathf.Min(w.U8(), 2);
        HostDifficulty = (Difficulty)Mathf.Min(w.U8(), 2);
        var seats = new List<PartySeat>();
        int n = Mathf.Min(w.U8(), FrogState.Most);
        MySeat = -1;
        for (int i = 0; i < n; i++)
        {
            int who = w.U8();
            if (who == me && me > 0) MySeat = i;
            var seat = new PartySeat { Pad = MySeat == i ? Mine : new PartyPad(who == 254 ? PartyPad.Kind.Robot : PartyPad.Kind.Online, who) };
            seat.Pad.Robot = null;
            seat.Outfit = Mathf.Min(w.U8(), Party.Outfits.Length - 1);
            seat.Hat = w.Text();
            seat.Ready = w.Flag();
            seats.Add(seat);
        }
        if (w.Bad || Party.Instance == null) return;
        room = w;
        if (!Party.Active) Party.Instance.Open();
        Party.Instance.Follow(seats);
        FrogsUI ui = FrogsUI.Instance;
        if (stage != shownStage || stage <= (int)Stage.Picking)
        {
            shownStage = stage;
            if (stage <= (int)Stage.Picking) ui.FollowLineUp(stage == (int)Stage.Picking);
            else if (stage == (int)Stage.Playing && !GameState.Current.HasStarted) ui.FollowGo();
            else if (stage == (int)Stage.Over && !GameState.Current.HasStarted) ui.FollowLineUp(true); // (we turned up at the very end)
        }
        ui.FriendsChanged();
    }

    // Our level has loaded, and everybody's standing about in it (FrogsUI.ResumeParty).
    public static void Loaded()
    {
        if (!Guest) return;
        loading = false;
        receiver.Built(null);
        TellHost(Word.Loaded, w => w.U8(load));
        if (room != null) { room.At = 0; ReadRoom(room); }
    }

    // We've turned the page to this place.
    public static void There(int place) { if (Guest) TellHost(Word.There, w => w.U8(place)); }
    // Has the host?
    public static bool HostThere(int place) { return hostPlace == place && !hostArriving; }
    private static int hostPlace;
    private static bool hostArriving;

    // Our copy of the place has just been built (Biome.Apply).
    public static void Built(Transform root) { if (receiver != null) receiver.Built(root); }

    private static void ReadStatus(Wire w)
    {
        Party.FollowClock(w.U8());
        GoalLine = w.Text();
        StatusLine = w.Text();
        World.FollowMeter(w.Text(), w.Hue());
        int n = Mathf.Min(w.U8(), cards.Length);
        for (int i = 0; i < n; i++) cards[i] = w.Text();
        Wire bits = w.Inside(worldBits, true);
        if (!w.Bad && World.Active != null && bits.Length > 0) World.Active.Follow(bits);
    }

    private static void ReadOver(Wire w)
    {
        ScoreCounter.score = w.U16();
        int n = w.U8();
        FairGame fair = FairGame.Active;
        for (int i = 0; i < n; i++)
        {
            int flies = w.U16(), rescues = w.U8(), yoinks = w.U8();
            float score = w.Half();
            if (i >= Frogs.All.Count) continue;
            FrogState f = Frogs.All[i];
            f.Flies = flies;
            f.Rescues = rescues;
            f.Yoinks = yoinks;
            if (fair != null) fair.Score[i] = score;
        }
        if (w.Bad || GameState.Current == null) return;
        // What we caught goes in our own jar at home.
        if (MySeat >= 0 && MySeat < Frogs.All.Count)
        {
            if (fair != null) fair.FollowEnd(MySeat);
            else if (Frogs.All[MySeat].Flies > 0) Shop.Earn(Frogs.All[MySeat].Flies);
        }
        GameState.Current.FinishRound();
    }

    // ------------------------------------------------------------ where everybody is

    private class FrogShot
    {
        public Is what;
        public Vector3 at;
        public float yaw, speed, perch, lift, tilt, meter;
        public int flies;
    }

    private class Shot
    {
        public double when;
        public int flags, frogs, score;
        public Vector3 bird;
        public float birdYaw;
        public readonly FrogShot[] frog = { new FrogShot(), new FrogShot(), new FrogShot(), new FrogShot() };
    }

    private static readonly List<Shot> shots = new List<Shot>();
    private static readonly Stack<Shot> spare = new Stack<Shot>();
    // The moment in the host's game that we're looking at. It's always a little while ago, so that
    // there's another report to glide towards by the time we've got to the last one; how long ago
    // depends on how evenly they're arriving. The clock never jumps, it just runs a bit fast or slow.
    public static double PlayTime { get; private set; }
    public static float Behind { get { return behind; } }
    private static double skew;                 // the host's clock, compared with ours (going by the quickest post)
    private static float behind = 0.1f;

    private static void KeepTime(double when)
    {
        double now = Now, off = when - now;
        if (!clockSet || Math.Abs(off - skew) > 2.0)
        {
            skew = off;
            behind = 0.12f;
            PlayTime = now + skew - behind;
            clockSet = true;
            return;
        }
        skew = off > skew ? skew + (off - skew) * 0.5 : skew + (off - skew) * 0.002;
        // How old was the newest report we had, just before this one came?
        float need = shots.Count > 0 ? Mathf.Clamp((float)(now + skew - shots[shots.Count - 1].when), 0.05f, 0.9f) : 0.1f;
        behind = need > behind ? Mathf.Lerp(behind, need, 0.5f) : Mathf.Lerp(behind, need, 0.02f);
    }

    private static void RunClock()
    {
        if (!clockSet) return;
        double want = Now + skew - behind - 0.012, off = want - PlayTime;
        if (Math.Abs(off) > 0.7) PlayTime = want;
        else PlayTime += Time.unscaledDeltaTime * (1f + Mathf.Clamp((float)off * 2f, -0.3f, 0.3f));
    }

    private static void HearFrame(Wire w)
    {
        double when = w.Clock();
        int flags = w.U8();
        hostPlace = w.U8();
        hostArriving = (flags & 1) != 0;
        HostPaused = (flags & 2) != 0;
        int n = Mathf.Min(w.U8(), FrogState.Most);
        if (w.Bad) return;
        KeepTime(when);
        if (n == 0) return;
        if (shots.Count > 0 && when <= shots[shots.Count - 1].when) return; // (an old one, come the long way round)
        Shot s = spare.Count > 0 ? spare.Pop() : new Shot();
        s.when = when;
        s.flags = flags;
        s.frogs = n;
        s.score = w.U16();
        s.bird = w.Place();
        s.birdYaw = w.Yaw();
        for (int i = 0; i < n; i++)
        {
            FrogShot f = s.frog[i];
            f.what = (Is)w.U16();
            f.at = w.Place();
            f.yaw = w.Yaw();
            f.speed = w.U8() / 10f;
            f.perch = w.Half();
            f.lift = w.Half();
            f.tilt = w.Half();
            f.flies = w.U16();
            int meter = w.U8();
            f.meter = meter == 255 ? -1f : meter / 250f;
        }
        if (w.Bad) { spare.Push(s); return; }
        shots.Add(s);
        if (shots.Count > 40) { spare.Push(shots[0]); shots.RemoveAt(0); }
    }

    // Put everybody where they were at this moment.
    private static void Follow(double time)
    {
        while (shots.Count > 2 && shots[1].when <= time) { spare.Push(shots[0]); shots.RemoveAt(0); }
        if (shots.Count == 0) return;
        Shot a = shots[0], b = shots.Count > 1 && shots[0].when < time ? shots[1] : a;
        float k = b.when > a.when ? Mathf.Clamp01((float)((time - a.when) / (b.when - a.when))) : 1f;
        float gap = Mathf.Max((float)(b.when - a.when), 0.03f);
        Shot near = k < 0.5f ? a : b;
        ScoreCounter.score = near.score;
        BirdMovement.Follow((near.flags & 4) != 0, (near.flags & 8) != 0);
        if (Weather.Instance != null) Weather.Instance.Follow((near.flags & 16) != 0);
        BirdMovement bird = SceneRefs.Bird;
        if (bird != null) bird.Copied(Between(a.bird, b.bird, k, gap), Mathf.LerpAngle(a.birdYaw, b.birdYaw, k));
        for (int i = 0; i < near.frogs && i < Frogs.All.Count; i++)
        {
            FrogShot p = a.frog[i], q = b.frog[i], n = near.frog[i];
            FrogState f = Frogs.All[i];
            f.Bubbled = (n.what & Is.Bubbled) != 0;
            f.CopyFerried = (n.what & Is.Ferried) != 0;
            f.ShieldActive = (n.what & Is.Shielded) != 0;
            f.InvulnerableUntil = (n.what & Is.Safe) != 0 ? Time.time + 0.2f : 0f;
            f.BoostUntil = (n.what & Is.Boosted) != 0 ? Time.time + 0.2f : 0f;
            f.StungUntil = (n.what & Is.Stung) != 0 ? Time.time + 0.2f : 0f;
            f.StuckUntil = (n.what & Is.Stuck) != 0 ? Time.time + 0.2f : 0f;
            f.Hidden = (n.what & Is.Hidden) != 0;
            f.Afloat = (n.what & Is.Afloat) != 0;
            f.Falling = (n.what & Is.Falling) != 0;
            f.CopyUp = (n.what & Is.Up) != 0;
            f.CopyLeaping = (n.what & Is.Leaping) != 0;
            f.CopyRiding = (n.what & Is.Riding) != 0;
            f.Flies = n.flies;
            f.Meter = n.meter;
            bool leapt = (q.at - p.at).magnitude > OnlineTrack.Leap * gap;
            float t = leapt ? (k < 0.5f ? 0f : 1f) : k;
            f.Perch = Mathf.Lerp(p.perch, q.perch, t);
            f.CopyLift = Mathf.Lerp(p.lift, q.lift, t);
            f.Tilt = Mathf.Lerp(p.tilt, q.tilt, t);
            float yaw = Mathf.LerpAngle(p.yaw, q.yaw, t), speed = Mathf.Lerp(p.speed, q.speed, t);
            if (i == MySeat) Eager(f, ref yaw, ref speed);
            if (f.Body != null) f.Body.Copied(Vector3.Lerp(p.at, q.at, t), yaw, speed);
        }
    }

    // It takes a moment for our stick to get there and the frog's hop to get back. Until it does, our
    // own frog turns and starts hopping on the spot, so that he feels quick off the mark.
    private static float eagerness, eagerYaw, ignored;

    private static void Eager(FrogState f, ref float yaw, ref float speed)
    {
        float dt = Time.unscaledDeltaTime;
        bool pushing = toldStick.magnitude > 0.25f && !f.Bubbled && !f.Falling && Time.time >= f.StuckUntil && GameState.Current.IsPlaying && !(FairGame.Active is MoonBounceGame);
        // (Nothing's happening over there? Then he's not allowed to move just now.)
        ignored = pushing && speed < 0.3f ? ignored + dt : 0f;
        if (ignored > 0.45f) pushing = false;
        eagerness = Mathf.MoveTowards(eagerness, pushing ? 1f : 0f, dt * (pushing ? 12f : 5f));
        if (pushing) eagerYaw = Mathf.LerpAngle(eagerYaw, Mathf.Atan2(toldStick.x, toldStick.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-20f * dt));
        else if (eagerness <= 0f) eagerYaw = yaw;
        yaw = Mathf.LerpAngle(yaw, eagerYaw, eagerness);
        if (pushing) speed = Mathf.Max(speed, 3.5f * toldStick.magnitude * eagerness);
    }

    private static Vector3 Between(Vector3 a, Vector3 b, float k, float gap)
    {
        return (b - a).magnitude > OnlineTrack.Leap * gap ? (k < 0.5f ? a : b) : Vector3.Lerp(a, b, k);
    }
}
