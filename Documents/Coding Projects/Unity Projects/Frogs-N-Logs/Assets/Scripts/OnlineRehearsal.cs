#if UNITY_STANDALONE_LINUX || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;

// Dec 2026: a dress rehearsal for playing online: two real copies of the game on one computer, one
// hosting and one joining, with nobody at the controls. The build machine runs it after a build
// (tools/online_rehearsal.py) and checks that both saw the same thing.
//
//   FROGS_REHEARSAL=host  or  FROGS_REHEARSAL=join   (nothing happens without it)
//
// They're joined up directly instead of through Unity's servers; everything after that is the same
// as the real thing.
public class OnlineRehearsal : MonoBehaviour
{
    private const ushort Port = 7853;
    private bool hosting;
    private double nextNote;
    private float speed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string part = Environment.GetEnvironmentVariable("FROGS_REHEARSAL");
        if (part != "host" && part != "join") return;
        var go = new GameObject("Rehearsal");
        DontDestroyOnLoad(go);
        var r = go.AddComponent<OnlineRehearsal>();
        r.hosting = part == "host";
        r.StartCoroutine(r.hosting ? r.Host() : r.Join());
    }

    private static void Say(string what) { Debug.Log("[Rehearsal] " + what); }

    private static IEnumerator Until(Func<bool> done, float seconds, string what)
    {
        float start = Time.realtimeSinceStartup;
        while (!done() && Time.realtimeSinceStartup - start < seconds) yield return null;
        Say((done() ? "ok: " : "GAVE UP: ") + what + " (" + (Time.realtimeSinceStartup - start).ToString("0.0", CultureInfo.InvariantCulture) + " s)");
    }

    private static bool Playing { get { return GameState.Current != null && GameState.Current.IsPlaying && !World.Arriving && !Biome.Changing; } }

    private IEnumerator Host()
    {
        Calm();
        yield return new WaitForSecondsRealtime(3f);
        Online.Pretend = true;
        World.Quick = true;
        FrogsUI.Instance.OpenPartyHere();
        Party.Join(new PartyPad(PartyPad.Kind.Robot));
        Online.Use(NetLine.Next(true, Port), "REAL42");
        yield return Until(() => Online.Friends.Count > 0 && Party.Seats.Count > 1, 60f, "a friend's here");
        yield return Until(() => Party.Seats.Count > 1 && Party.Seats[1].Ready, 20f, "they're ready");
        yield return Go(PartyMode.TeamUp, WorldStyles.River, 14f);
        // On to the next place in the middle of things, with everybody turning the page.
        LevelManager.Instance.GoToLevel(WorldStyles.Backyard);
        yield return null;
        yield return Until(() => Playing, 40f, "in the backyard");
        yield return new WaitForSecondsRealtime(12f);
        // A pond, and a short versus.
        GameState.Current.FinishRound();
        yield return new WaitForSecondsRealtime(3f);
        Say("round over; again");
        Party.Mode = PartyMode.Versus;
        Party.Place = 5;
        FrogsUI.Instance.GoAgain();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Until(() => Playing, 60f, "round again");
        yield return new WaitForSecondsRealtime(14f);
        Say("friends: " + Online.Friends.Count + ", sent " + Online.Sent + " bytes");
        Online.Leave();
        yield return new WaitForSecondsRealtime(4f);
        Say("done");
        Application.Quit();
    }

    private IEnumerator Go(PartyMode mode, int place, float seconds)
    {
        Party.Mode = mode;
        Party.Place = place;
        FrogsUI.Instance.StartParty();
        yield return null;
        yield return Until(() => Playing, 60f, "playing at " + place);
        yield return new WaitForSecondsRealtime(seconds);
    }

    private IEnumerator Join()
    {
        Calm();
        yield return new WaitForSecondsRealtime(6f);
        Online.Pretend = true;
        World.Quick = true;
        Online.Use(NetLine.Next(false, Port), "REAL42");
        Online.Puppet();
        yield return Until(() => Online.Connected && Online.MySeat >= 0, 60f, "on the line-up, seat " + Online.MySeat);
        Online.AskOutfit(1);
        Online.AskHat("hat.crown");
        yield return new WaitForSecondsRealtime(1f);
        Online.AskReady(true);
        yield return Until(() => Playing, 60f, "playing");
        float jump = 0f;
        while (Online.Connected && Online.Guest)
        {
            // Round and round, with a hop now and then.
            Online.Mine.Steering = new Vector2(Mathf.Cos(Time.time), Mathf.Sin(Time.time)) * 0.9f;
            if ((jump += Time.unscaledDeltaTime) > 2.3f) { jump = 0f; Online.Mine.Press(UnityEngine.Random.value < 0.5f ? KeyBindings.Jump : KeyBindings.Tongue); }
            yield return null;
        }
        yield return new WaitForSecondsRealtime(3f);
        Say("done; " + (GameState.Current != null && !GameState.Current.HasStarted ? "back at the title" : "NOT back at the title"));
        Application.Quit();
    }

    private static void Calm()
    {
        GameSettings.Graphics = GraphicsTier.Low;
        AudioListener.volume = 0f;
        Application.runInBackground = true;
        Say("started, " + SystemInfo.graphicsDeviceName);
    }

    // What it looks like from here, ten times a second.
    void LateUpdate()
    {
        speed = Mathf.Lerp(speed, Time.unscaledDeltaTime, 0.05f);
        if (!Playing || !Online.On || (!hosting && Online.Receiver == null) || Time.unscaledTimeAsDouble < nextNote) return;
        nextNote = Time.unscaledTimeAsDouble + 0.1;
        CultureInfo c = CultureInfo.InvariantCulture;
        var s = new StringBuilder();
        s.Append("at ").Append((hosting ? Online.HostClock : Online.PlayTime).ToString("0.000", c)).Append(" place ").Append(Biome.Current).Append(" score ").Append(ScoreCounter.score);
        s.Append(" flies ").Append(FlySpawner.ActiveFlies.Count).Append(" fps ").Append((1f / Mathf.Max(speed, 0.001f)).ToString("0", c));
        if (!hosting) s.Append(" behind ").Append(Online.Behind.ToString("0.000", c)).Append(" same ").Append(Online.Receiver.Matches);
        foreach (FrogState f in Frogs.All) s.Append(" frog ").Append(f.Position.x.ToString("0.00", c)).Append(",").Append(f.Position.y.ToString("0.00", c)).Append(",").Append(f.Position.z.ToString("0.00", c)).Append(",").Append(f.Bubbled ? 1 : 0);
        Vector3 b = SceneRefs.Bird != null ? SceneRefs.Bird.transform.position : Vector3.zero;
        s.Append(" bird ").Append(b.x.ToString("0.00", c)).Append(",").Append(b.y.ToString("0.00", c)).Append(",").Append(b.z.ToString("0.00", c));
        Say(s.ToString());
    }
}
#endif
