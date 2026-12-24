using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FrogsNLogs.Tests
{
    // Dec 2026: playing online (Online.cs). There's only one of us here, so OnlinePretend.cs plays
    // the friend: we host and it tapes what we say, then we're the friend and it plays the tape back.
    public partial class FrogsPlayTests
    {
        private static object Pal { get { return GetStaticProp("OnlinePretend", "Now"); } }
        private static bool OnlineIs(string prop) { return (bool)GetStaticProp("Online", prop); }
        private static void UiDo(string method, params object[] args)
        {
            MethodInfo m = FrogsUIObject.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(m, "No FrogsUI." + method);
            m.Invoke(FrogsUIObject, args);
        }
        private static void HangUpAll()
        {
            GameType("Online").GetMethod("Leave").Invoke(null, null);
            if (TheParty != null && PartyIs("Active")) Tell(TheParty, "Close");
            SetStaticField("Online", "Pretend", false);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T69_OnlineMenus()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            SetStaticField("Online", "Pretend", true);
            try
            {
                yield return new WaitForSeconds(0.5f);
                // "Play together" asks where everybody is.
                FindButton("Play together").onClick.Invoke();
                yield return null;
                Want(Showing("togetherPanel"), "Play together should ask where your friends are");
                Want(!PartyIs("Active"), "Nobody's lining up yet");
                yield return new WaitForSeconds(0.2f);
                yield return Screenshot("O0-where");
                yield return PhoneShot("O0p-where");

                // Typing a code.
                ClickNamed("Far away: join them");
                yield return null;
                Want(Showing("joinPanel"), "Somewhere to type the code");
                foreach (char c in "K7") ClickNamed("Key " + c);
                foreach (char c in "qp2mz") Tell(FrogsUIObject, "TypeLetter", c);
                yield return null;
                Want((string)GetField(FrogsUIObject, "typed") == "K7QP2M", "Six letters, not " + GetField(FrogsUIObject, "typed"));
                yield return new WaitForSeconds(0.2f);
                yield return Screenshot("O1-code");
                yield return PhoneShot("O1p-code");
                // (There's no server to ring here, so this is what it says when it can't get through.)
                LogAssert.ignoreFailingMessages = true;
                Tell(FrogsUIObject, "TryJoin");
                yield return WaitFor(() => !((Text)GetField(FrogsUIObject, "joinSaid")).text.StartsWith("Looking"), 20f);
                string said = ((Text)GetField(FrogsUIObject, "joinSaid")).text;
                Want(said.Contains("ry again") || said.Contains("internet"), "It should say it couldn't get there: " + said);
                Want(!OnlineIs("On"), "And we're not online");
                FindButton("Back").onClick.Invoke();
                yield return null;
                Want(Showing("titlePanel"), "Back is back to the title");

                // Inviting: the line-up, and then the trouble.
                FindButton("Play together").onClick.Invoke();
                yield return null;
                ClickNamed("Far away: invite them");
                yield return null;
                Want(Showing("lineUp") && Showing("codeBoard"), "Straight to the line-up, with the code on its way");
                yield return WaitFor(() => !((Text)GetField(FrogsUIObject, "codeText")).text.StartsWith("Opening"), 20f);
                said = ((Text)GetField(FrogsUIObject, "codeText")).text;
                Want(said.Contains("Couldn't") || said.Contains("internet"), "It should say why there's no code: " + said);
                yield return Screenshot("O2-no-code");

                // Now with a friend who picks up (and gets there first).
                GameType("OnlinePretend").GetMethod("Host").Invoke(null, null);
                yield return null;
                yield return null;
                Want(((IList)GetStatic("Party", "Seats")).Count == 0 && ((Text)GetField(FrogsUIObject, "lineUpHint")).text.Contains("friend's here"), "The host goes first: " + ((Text)GetField(FrogsUIObject, "lineUpHint")).text);
                Sit("LeftKeys");
                yield return null;
                yield return null;
                Want(OnlineIs("Hosting"), "We're hosting");
                Want(AllFrogs.Count == 2, "The friend has a frog: " + AllFrogs.Count);
                Want(Showing("codeBoard") && ((Text)GetField(FrogsUIObject, "codeText")).text.Contains("TES T42"), "The code's on the board");
                object seat = ((IList)GetStatic("Party", "Seats"))[1];
                int outfit = (int)GetField(seat, "Outfit");
                Tell(Pal, "Outfit", 1);
                Tell(Pal, "Hat", "hat.crown");
                yield return null;
                Want((int)GetField(seat, "Outfit") != outfit, "The friend can change frogs");
                Want((string)GetField(seat, "Hat") == "hat.crown", "...and hats: " + GetField(seat, "Hat"));
                yield return new WaitForSeconds(0.4f);
                yield return Screenshot("O3-lineup-host");
                yield return PhoneShot("O3p-lineup-host");
                Tell(Pal, "Ready", true);
                Want((bool)GetField(seat, "Ready"), "...and say they're ready");
                SetOn(((IList)GetStatic("Party", "Seats"))[0], "Ready", true);
                yield return WaitFor(() => Showing("pickPanel"), 4f);
                Want(Showing("pickPanel"), "Everybody's ready, so it's time to choose");

                // Off we go; the friend's stick moves the friend's frog, and nobody else's.
                ChoosePlay("Versus", 1);
                yield return LetsGo();
                KeepAllSafe();
                Vector3 a = Body(0).position, b = Body(1).position;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime) { Tell(Pal, "Stick", 1f, 0f); yield return null; }
                Want(Body(1).position.x - b.x > 2f, "The friend's frog goes where they steer: " + (Body(1).position - b));
                Want((Body(0).position - a).magnitude < 1.5f, "...and mine doesn't: " + (Body(0).position - a));
                Tell(Pal, "Stick", 0f, 0f);
                float jumped = (float)GetField(Frog(1), "JumpStart");
                Tell(Pal, "Press", 1);
                yield return null;
                yield return null;
                Want((float)GetField(Frog(1), "JumpStart") > jumped, "The friend can jump");
                // If their stick goes quiet, the frog doesn't run off by itself.
                Tell(Pal, "Stick", 0f, 1f);
                yield return new WaitForSeconds(1.6f);
                b = Body(1).position;
                yield return new WaitForSeconds(0.5f);
                Want((Body(1).position - b).magnitude < 0.4f, "It stops when nothing's heard from them");

                UiDo("OpenMenu", true);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Screenshot("O4a-paused");
                UiDo("CloseMenu");
                // They have to go: a robot takes over.
                Tell(Pal, "HangUp");
                yield return null;
                Want(AllFrogs.Count == 2 && PadOf(1).GetType().GetField("Type").GetValue(PadOf(1)).ToString() == "Robot", "A robot takes over their frog");
                yield return new WaitForSeconds(0.3f);
                yield return Screenshot("O4-robot-takes-over");
                Tell(Pal, "Break");
                yield return null;
                Want(!OnlineIs("On") && PartyIs("Active"), "If the line goes dead the game goes on");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                HangUpAll();
            }
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the online menus isn't right");
        }

        // Everything that's planted or put down for good: where it is and how big. (Nobody's told
        // about these, so they have to come out the same all by themselves.)
        private static List<string> StillLife()
        {
            var all = new List<string>();
            var roots = new List<Transform>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsByType(GameType("SceneDressing"), FindObjectsSortMode.None)) roots.Add(((Component)o).transform);
            foreach (object o in (IEnumerable)GetStatic("OnlineScenery", "StillLife")) if (o as Transform != null) roots.Add((Transform)o);
            foreach (Transform root in roots)
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    // (The fair's light bulbs twinkle. And the critters breathe; friends are told about those anyway.)
                    if (r.gameObject.name == "Sphere" && r.transform.parent != null && r.transform.parent.name == "Biome: County Fair") continue;
                    bool critter = false;
                    for (Transform up = r.transform; up != null; up = up.parent) critter |= up.name.StartsWith("Critter: ");
                    if (critter) continue;
                    Vector3 p = r.transform.position;
                    all.Add(r.gameObject.name + " (" + r.transform.parent.name + ") at " + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ", size " + r.transform.lossyScale.x.ToString("0.00"));
                }
            return all;
        }

        // One go at a place: host it with robots and a friend, then watch it as the friend.
        private static IEnumerator ThereAndBack(string name, string mode, int place, string game, float seconds, Action<float> during = null, Action start = null)
        {
            yield return LoadLevel();
            SetStaticField("World", "Quick", true);
            SetStaticField("Scrapbook", "Hiding", true);
            SetStaticField("Online", "Pretend", true);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Low")); // (the more pictures a second, the better the comparison)
            UiDo("OpenPartyHere");
            Sit("Robot");
            Sit("Robot");
            GameType("OnlinePretend").GetMethod("Host").Invoke(null, null);
            yield return null;
            yield return null;
            Want(AllFrogs.Count == 3, name + ": three frogs, not " + AllFrogs.Count);
            ChoosePlay(mode, place, game);
            yield return LetsGo();
            if (start != null) { start(); yield return null; yield return Arrived(); }
            float hop = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (game == null || game == "Targets") Tell(Pal, "Stick", Mathf.Cos(t * 1.3f), Mathf.Sin(t * 1.3f)); // (not off the log)
                hop += Time.deltaTime;
                if (hop > 1.7f) { hop = 0f; Tell(Pal, "Press", UnityEngine.Random.Range(0, 3)); }
                if (during != null) during(t);
                yield return null;
            }
            double then = (double)GetStaticProp("Online", "HostClock");
            yield return Screenshot("P-" + name + "-1host");
            for (float t = 0f; t < 1f; t += Time.deltaTime) { Tell(Pal, "Stick", 0f, 0f); yield return null; }
            bool ended = RoundOver;
            int level = (int)Ask(GetStaticProp("LevelManager", "Instance"), "Level");
            Tell(Pal, "StopTape");
            long bytes = (long)GetStaticProp("OnlinePretend", "TapeBytes");
            double length = (double)GetStaticProp("OnlinePretend", "TapeSeconds");
            int scenery = (int)Ask(GetStaticProp("Online", "Sender"), "SceneryCount");
            List<string> still = StillLife();
            HangUpAll();
            SetStaticField("Online", "Pretend", true);

            // The other end of the line.
            yield return LoadLevel();
            GameType("OnlinePretend").GetMethod("Join").Invoke(null, null);
            bool shot = false;
            float until = Time.realtimeSinceStartup + (float)length + 40f;
            while (Time.realtimeSinceStartup < until && !((bool)Ask(Pal, "TapeDone") && (double)GetStaticProp("Online", "PlayTime") > length - 0.2))
            {
                if (!shot && (bool)GetStaticProp("Online", "Guest") && (double)GetStaticProp("Online", "PlayTime") >= then && (double)GetStaticProp("Online", "PlayTime") < length + 5)
                {
                    shot = true;
                    yield return Screenshot("P-" + name + "-2friend");
                }
                yield return null;
            }
            yield return null;
            Debug.Log("[Playtest] ONLINE " + name + ": " + Tell(Pal, "Report") + "; " + scenery + " bits of scenery; " + (bytes / 1024f / Math.Max(1.0, length)).ToString("0.0") + " KB/s over " + length.ToString("0") + " s");
            Want(OnlineIs("Guest"), name + ": the friend should still be there");
            Want(shot, name + ": the friend never got as far as the picture");
            Want((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") == level, name + ": the friend's at level " + Ask(GetStaticProp("LevelManager", "Instance"), "Level") + ", the host's at " + level);
            object receiver = GetStaticProp("Online", "Receiver");
            if (receiver != null) Want((bool)Ask(receiver, "Matches"), name + ": the scenery came out differently");
            List<string> still2 = StillLife(), odd = still2.Except(still).ToList();
            Debug.Log("[Playtest] ONLINE " + name + ": " + still.Count + " and " + still2.Count + " things standing still, " + odd.Count + " of them in different places" + (odd.Count > 0 ? ": " + string.Join("; ", odd.Take(6).ToArray()) : ""));
            Want(still.Count > 50 && still.Count == still2.Count && odd.Count == 0, name + ": " + odd.Count + " of " + still2.Count + " rocks and plants are somewhere else (the host has " + still.Count + ")");
            Want(RoundOver == ended, name + ": the round should be " + (ended ? "over" : "still going"));
            int looks = (int)Ask(Pal, "Checks");
            Want(looks > seconds * 2f, name + ": only " + looks + " looks");
            Want((float)Ask(Pal, "FrogsOff") < 0.25f, name + ": the frogs are " + Ask(Pal, "FrogsOff") + " m out");
            Want((float)Ask(Pal, "SceneryOff") < 0.03f, name + ": the scenery's " + Ask(Pal, "SceneryOff") + " m out");
            Want((float)Ask(Pal, "SceneryTwist") < 2f, name + ": the scenery's turned " + Ask(Pal, "SceneryTwist") + " degrees the wrong way");
            Want((float)Ask(Pal, "TwistedShare") < 0.004f, name + ": some of it's facing the wrong way: " + Tell(Pal, "Report"));
            Want((float)Ask(Pal, "KindsWrong") < 0.35f, name + ": the wrong kinds of fly");
            // (A few can come or go between one look and the next. It mustn't stay that way.)
            Want((float)Ask(Pal, "CastOff") < 1.5f && (int)Ask(Pal, "CastWorst") <= 8, name + ": " + Ask(Pal, "CastOff") + " flies and things out on average, " + Ask(Pal, "CastWorst") + " at worst");
            HangUpAll();
            yield return new WaitForSecondsRealtime(0.6f);
        }

        private static bool Long { get { return Environment.GetEnvironmentVariable("FROGS_LONG") == "1"; } }

        // Every place, there and back. (Usually just a few of them; "[online]" in the commit message does the lot.)
        [UnityTest, Timeout(1500000)]
        public IEnumerator T70_FriendsSeeTheSamePond()
        {
            wants.Clear();
            foreach (int place in Long ? Enumerable.Range(1, 13).ToArray() : new[] { 5, 7 })
                yield return ThereAndBack("L" + place.ToString("00"), "TeamUp", place, null, 9f);
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Friends don't see the same thing");
        }

        // Versus, the booths, and the two big bosses.
        [UnityTest, Timeout(1200000)]
        public IEnumerator T71_FriendsSeeTheSameGames()
        {
            wants.Clear();
            yield return ThereAndBack("versus", "Versus", 3, null, 7f, null, () => SetStaticProp("Party", "TimeLeft", 6f));
            yield return ThereAndBack("targets", "Fair", 14, "Targets", 9f);
            if (Long)
            {
                yield return ThereAndBack("logroll", "Fair", 14, "LogRoll", 10f);
                yield return ThereAndBack("bounce", "Fair", 14, "MoonBounce", 10f);
                yield return ThereAndBack("owl", "TeamUp", 6, null, 12f, null, () => FillJar());
                yield return ThereAndBack("turtle", "TeamUp", 13, null, 22f, null, () => FillJar());
            }
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Friends don't see the same thing");
        }

        private static void FillJar()
        {
            int goal = (int)Ask(GetStaticProp("LevelManager", "Instance"), "NextGoal");
            GameType("ScoreCounter").GetField("score", BindingFlags.Public | BindingFlags.Static).SetValue(null, goal);
        }

        // What a friend's side says and shows: the line-up, the scores, being told it's over.
        [UnityTest, Timeout(400000)]
        public IEnumerator T72_BeingTheFriend()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticField("World", "Quick", true);
            SetStaticField("Online", "Pretend", true);
            // Tape a short versus, from the line-up to the scores and round again.
            UiDo("OpenPartyHere");
            Sit("LeftKeys");
            GameType("OnlinePretend").GetMethod("Host").Invoke(null, null);
            yield return new WaitForSeconds(1.5f);
            Tell(Pal, "Ready", true);
            yield return new WaitForSeconds(1f);
            ChoosePlay("Versus", 1);
            UiDo("ShowPick");
            yield return new WaitForSeconds(1.5f);
            yield return LetsGo();
            KeepAllSafe();
            SetOn(Frog(1), "Flies", 7);
            SetOn(Frog(0), "Flies", 4);
            SetStaticProp("Party", "TimeLeft", 3.5f);
            yield return WaitFor(() => RoundOver, 15f);
            yield return new WaitForSeconds(2.5f);
            FindButton("Again!").onClick.Invoke();
            yield return new WaitForSeconds(1f);
            yield return WaitFor(() => GetStaticProp("GameState", "Current") != null && (bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), 20f);
            Want((bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), "Again! should start again (once the friend's ready)");
            yield return new WaitForSeconds(2f);
            Tell(Pal, "StopTape");
            HangUpAll();
            SetStaticField("Online", "Pretend", true);

            int wallet = PlayerPrefs.GetInt("FNL.wallet", 0);
            yield return LoadLevel();
            GameType("OnlinePretend").GetMethod("Join").Invoke(null, null);
            yield return WaitFor(() => Showing("lineUp") && AllFrogs.Count == 2, 6f);
            Want(Showing("lineUp"), "The friend's on the line-up");
            Want((int)GetStaticProp("Online", "MySeat") == 1, "Second frog's ours: " + GetStaticProp("Online", "MySeat"));
            yield return new WaitForSeconds(0.3f);
            yield return Screenshot("O5-lineup-friend");
            UiDo("PressReady", 1);
            UiDo("ChangeHat", 1, 1);
            Want(((IList)GetStatic("OnlinePretend", "Said")).Cast<string>().Count(x => x == "Ask") == 2, "Being ready and changing hats go down the line");
            yield return WaitFor(() => ((Text)GetField(FrogsUIObject, "lineUpHint")).text.Contains("choosing"), 8f);
            Want(((Text)GetField(FrogsUIObject, "lineUpHint")).text.Contains("choosing"), "The friend's told what's happening: " + ((Text)GetField(FrogsUIObject, "lineUpHint")).text);
            yield return Screenshot("O6-choosing");
            yield return WaitFor(() => (bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), 12f);
            Want((bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), "The friend's playing");
            // Our buttons go down the line.
            IList said = (IList)GetStatic("OnlinePretend", "Said");
            Tell(GetStaticProp("Online", "Mine"), "Press", GetStatic("KeyBindings", "Jump"));
            yield return null;
            Want(said.Contains("Press"), "The friend's jump is sent");
            yield return null;
            yield return Screenshot("O7-playing");
            yield return WaitFor(() => RoundOver, 15f);
            Want(RoundOver && Showing("partyOver"), "The friend sees the scores");
            yield return new WaitForSeconds(0.8f);
            yield return Screenshot("O8-scores-friend");
            yield return PhoneShot("O8p-scores-friend");
            Want(said.Contains("Stick") && said.Contains("Hi"), "The friend's stick is sent: " + string.Join(",", said.Cast<string>().Distinct().ToArray()));
            Want(PlayerPrefs.GetInt("FNL.wallet", 0) > wallet, "What we caught is ours to keep: " + wallet + " -> " + PlayerPrefs.GetInt("FNL.wallet", 0));
            yield return WaitFor(() => GetStaticProp("GameState", "Current") != null && !RoundOver && (bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), 25f);
            Want(!RoundOver && (bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying"), "Round again, with the host");
            Want(said.Contains("Loaded"), "The friend says when it's ready");
            yield return new WaitForSeconds(0.5f);

            // The host goes home.
            object bye = GameType("OnlinePretend").GetMethod("SayBye");
            ((MethodInfo)bye).Invoke(Pal, null);
            yield return new WaitForSeconds(0.5f);
            yield return WaitFor(() => FrogsUIObject != null && Showing("gonePanel"), 15f);
            Want(Showing("gonePanel"), "The friend's told the host has gone");
            Want(!OnlineIs("On"), "...and isn't online any more");
            yield return new WaitForSeconds(0.4f);
            yield return Screenshot("O9-gone");
            FindButton("Okay").onClick.Invoke();
            yield return null;
            Want(Showing("titlePanel"), "Then it's back to the title");
            HangUpAll();
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about being the friend isn't right");
        }
    }
}
