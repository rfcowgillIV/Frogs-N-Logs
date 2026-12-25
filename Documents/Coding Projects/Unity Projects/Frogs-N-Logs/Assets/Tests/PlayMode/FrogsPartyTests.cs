// FrogsPartyTests.cs (added Dec 2026): play tests for the party update - playing together (Party.cs),
// the fair games (FairGames.cs), Endless Hop (Endless.cs), playing as the buddies (Heroes.cs) and the
// critter scrapbook (Scrapbook.cs). Pretend controllers and robot frogs stand in for the friends.

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FrogsNLogs.Tests
{
    public partial class FrogsPlayTests
    {
        private static IList AllFrogs { get { return (IList)GetStatic("Frogs", "All"); } }
        private static object Frog(int i) { return AllFrogs[i]; }
        private static Transform Body(int i) { return ((GameObject)GetField(Frog(i), "Object")).transform; }
        private static object FrogsUIObject { get { return GetStaticProp("FrogsUI", "Instance"); } }
        private static object TheParty { get { return GetStaticProp("Party", "Instance"); } }
        private static bool PartyIs(string prop) { return (bool)GetStatic("Party", prop); }

        private static void SetOn(object o, string field, object value)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo f = o.GetType().GetField(field, any);
            if (f != null) f.SetValue(o, value); else o.GetType().GetProperty(field, any).SetValue(o, value);
        }

        // Somebody takes a seat. A puppet is a robot with nobody inside: the test moves it.
        private static object Sit(string kind, bool puppet = false)
        {
            Type padType = GameType("PartyPad");
            object pad = Activator.CreateInstance(padType, Enum2("PartyPad", "Kind", kind), 0);
            if (puppet) SetOn(pad, "Robot", null);
            object seat = GameType("Party").GetMethod("Join").Invoke(null, new[] { pad });
            Assert.IsNotNull(seat, "No room for " + kind);
            return seat;
        }

        private static object Enum2(string type, string nested, string value)
        {
            return System.Enum.Parse(GameType(type).GetNestedType(nested), value);
        }

        private static object PadOf(int seat) { return GetField(((IList)GetStatic("Party", "Seats"))[seat], "Pad"); }
        private static void Steer(int seat, Vector2 way) { SetOn(PadOf(seat), "Steering", way); }
        private static void Press(int seat, string action) { PadOf(seat).GetType().GetMethod("Press").Invoke(PadOf(seat), new object[] { action }); }

        private static void PutFrog(int i, Vector3 at)
        {
            Transform t = Body(i);
            at.y = (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { at }) + t.position.y - (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { t.position });
            t.position = at;
            var rb = t.GetComponent<Rigidbody>();
            if (rb != null) rb.position = at;
        }

        private static void ChoosePlay(string mode, int place, string game = null)
        {
            SetStaticField("Party", "Mode", System.Enum.Parse(GameType("PartyMode"), mode));
            SetStaticField("Party", "Place", place);
            if (game != null) SetStaticField("Party", "Game", Enum2("FairGame", "Kind", game));
        }

        private static IEnumerator LetsGo()
        {
            FrogsUIObject.GetType().GetMethod("StartParty").Invoke(FrogsUIObject, null);
            yield return null;
            yield return Arrived();
        }

        private static void KeepAllSafe()
        {
            foreach (object f in AllFrogs) SetOn(f, "InvulnerableUntil", Time.time + 3000f);
        }

        // Click a button by the name of its object, on a panel that's showing.
        private static void ClickNamed(string name)
        {
            Button b = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(x => x.gameObject.name == name);
            Assert.IsNotNull(b, "No button named " + name);
            b.onClick.Invoke();
        }

        private static bool Showing(string field) { return ((GameObject)GetField(FrogsUIObject, field)).activeInHierarchy; }

        private static IEnumerator WaitFor(Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
        }

        // The same moment on a phone held upright.
        private static IEnumerator PhoneShot(string name)
        {
            SetStaticField("ScreenLayout", "TestAspect", (float?)(720f / 1558f));
            for (float until = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < until;) yield return null;
            yield return PortraitScreenshot(name);
            SetStaticField("ScreenLayout", "TestAspect", null);
            yield return null;
            yield return null;
            yield return null;
        }

        private static bool RoundOver { get { return (bool)Ask(GetStaticProp("GameState", "Current"), "IsOver"); } }

        // ---------- who's playing? ----------

        [UnityTest, Timeout(400000)]
        public IEnumerator T56_PartyLineUp()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            yield return new WaitForSeconds(0.6f);
            yield return Screenshot("C0-title");
            yield return PhoneShot("C0p-title");

            Gamepad one = PlugIn<UnityEngine.InputSystem.DualShock.DualShock4GamepadHID>();
            Gamepad two = PlugIn<Gamepad>();
            yield return null;
            FindButton("Play together").onClick.Invoke();
            yield return null;
            Want(PartyIs("Active") && PartyIs("Staging"), "Play together should open the line-up");
            yield return new WaitForSeconds(0.4f);
            yield return Screenshot("C1-lineup-empty");
            yield return Tap(one, one.buttonSouth);
            yield return Tap(two, two.buttonSouth);
            yield return null;
            Want(AllFrogs.Count == 2, "Two controllers should make two frogs, not " + AllFrogs.Count);
            FindButton("Add a robot").onClick.Invoke();
            yield return null;
            Sit("LeftKeys");
            FrogsUIObject.GetType().GetMethod("RefreshLineUp", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(FrogsUIObject, null);
            yield return null;
            Want(AllFrogs.Count == 4, "Four in the pond, not " + AllFrogs.Count);
            // Player 2 has a look through the outfits, and picks a hat.
            string was = (string)GetField(GameType("Party").GetMethod("OutfitOf").Invoke(null, new object[] { 1 }), "name");
            PadStick(two, Vector2.right);
            yield return null; yield return null;
            PadStick(two, Vector2.zero);
            yield return null;
            Want(was != (string)GetField(GameType("Party").GetMethod("OutfitOf").Invoke(null, new object[] { 1 }), "name"), "Left and right should change your look");
            yield return new WaitForSeconds(0.8f);
            yield return Screenshot("C2-lineup");
            yield return PhoneShot("C2p-lineup");
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++) Want(Vector3.Distance(Body(i).position, Body(j).position) > 0.8f, "Frogs " + i + " and " + j + " are standing in each other");
            // Everybody ready!
            yield return Tap(one, one.buttonSouth);
            yield return Tap(two, two.buttonSouth);
            Want(!Showing("pickPanel"), "Not everyone's ready yet");
            foreach (object s in (IList)GetStatic("Party", "Seats")) SetOn(s, "Ready", true);
            yield return WaitFor(() => Showing("pickPanel"), 5f);
            Want(Showing("pickPanel"), "When everyone's ready, pick a game");
            yield return new WaitForSeconds(0.3f);
            yield return Screenshot("C3-pick-team");
            ClickNamed("Mode Fair");
            yield return null;
            yield return Screenshot("C4-pick-fair");
            yield return PhoneShot("C4p-pick-fair");
            ClickNamed("Mode Versus");
            ClickNamed("Place 5");
            yield return null;
            yield return Screenshot("C5-pick-versus");
            yield return PhoneShot("C5p-pick-versus");
            FindButton("GO!").onClick.Invoke();
            yield return null;
            yield return Arrived();
            yield return new WaitForSeconds(0.6f);
            Want(IsPlaying(), "Off they go");
            Want((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") == 5, "Versus should be in the place that was picked");
            KeepAllSafe();

            // Each controller moves its own frog and nobody else's. (The robot sits this one out.)
            SetOn(PadOf(2), "Robot", null);
            Steer(2, Vector2.zero);
            Vector3 a = Body(0).position, b = Body(1).position, d = Body(3).position;
            PadStick(two, Vector2.right); // (away from the others: two frogs in one spot budge up)
            yield return new WaitForSeconds(0.8f);
            PadStick(two, Vector2.zero);
            Want(Body(1).position.x > b.x + 1f, "Player 2's stick should move player 2 (" + (Body(1).position - b) + ")");
            Want(Vector3.Distance(Body(0).position, a) < 0.6f, "...and not player 1");
            b = Body(1).position;
            PadStick(one, Vector2.right);
            yield return new WaitForSeconds(0.45f);
            PadStick(one, Vector2.zero);
            Want(Body(0).position.x > a.x + 0.8f, "Player 1's stick should move player 1 (" + (Body(0).position - a) + ")");
            Want(Vector3.Distance(Body(1).position, b) < 0.6f, "...and not player 2");
            Want(Vector3.Distance(Body(3).position, d) < 0.6f, "...or player 4");
            float jump = (float)GetField(Frog(1), "JumpStart");
            yield return Tap(two, KeyFor(two, "Jump"));
            Want((float)GetField(Frog(1), "JumpStart") > jump, "Player 2's jump button should make player 2 jump");
            Want((float)GetField(Frog(0), "JumpStart") < 0f || Time.time - (float)GetField(Frog(0), "JumpStart") > 1f, "...and not player 1");
            yield return new WaitForSeconds(0.5f);
            yield return Screenshot("C6-versus-autumn");
            yield return PhoneShot("C6p-versus-autumn");

            // Never mind: back to the title, and everything's as it was.
            Tell(TheParty, "Close");
            yield return LoadLevel();
            Want(AllFrogs.Count == 1 && !PartyIs("Active"), "Just the one frog again");
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the line-up isn't right");
        }

        private static UnityEngine.InputSystem.Controls.ButtonControl KeyFor(Gamepad pad, string action)
        {
            return action == "Jump" ? pad.buttonWest : pad.buttonSouth; // (the usual buttons)
        }

        // ---------- team up: bubbles, rescues, turning the page together ----------

        [UnityTest, Timeout(400000)]
        public IEnumerator T57_TeamUp()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            Call(FrogsUIObject, "OpenParty");
            Sit("Touch");
            Sit("Robot", true);
            Sit("Robot", true);
            ChoosePlay("TeamUp", 1);
            yield return LetsGo();
            yield return new WaitForSeconds(0.5f);
            Want(IsPlaying(), "The team should be playing");
            KeepFrogSafe(3000f);
            KeepAllSafe();
            int goal = (int)Ask(GetStaticProp("LevelManager", "Instance"), "NextGoal");
            int alone = (int)Ask(GetStaticProp("LevelManager", "Instance"), "NextGoal");
            Debug.Log("[Playtest] Three frogs need " + goal + " flies on level 1");

            // They can hop about on their own.
            Steer(1, new Vector2(-1f, 0.3f)); Steer(2, new Vector2(0.6f, 1f));
            Vector3 p1 = Body(1).position, p2 = Body(2).position;
            yield return new WaitForSeconds(1f);
            Want(Body(1).position.x < p1.x - 1f && Body(2).position.z > p2.z + 1f, "Frogs should go where they're steered: " + (Body(1).position - p1) + " " + (Body(2).position - p2));
            Steer(1, Vector2.zero); Steer(2, Vector2.zero);
            yield return null;
            foreach (object f in AllFrogs) SetOn(f, "InvulnerableUntil", 0f); // (no safety bubble in the picture)
            yield return null;
            yield return Screenshot("D0-team-pond");
            KeepAllSafe();

            // Caught! Into a bubble.
            SetOn(Frog(1), "InvulnerableUntil", 0f);
            GameType("Party").GetMethod("CaughtOne").Invoke(null, new[] { Frog(1) });
            yield return new WaitForSeconds(1.2f);
            Want((bool)GetField(Frog(1), "Bubbled"), "A frog who's caught should be in a bubble");
            Want(IsPlaying(), "The others play on");
            PutFrog(0, Body(1).position + new Vector3(4f, 0f, 0f));
            PutFrog(2, Body(1).position + new Vector3(3.4f, 0f, 2.6f));
            foreach (object f in AllFrogs) SetOn(f, "InvulnerableUntil", 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Screenshot("D1-team-bubble");
            // A friend hops over and pops it.
            PutFrog(0, Body(1).position + new Vector3(0.6f, 0f, 0f));
            yield return new WaitForSeconds(0.4f);
            Want(!(bool)GetField(Frog(1), "Bubbled"), "Touching the bubble should pop it");
            Want((int)GetField(Frog(0), "Rescues") == 1, "That's a rescue");
            Want((bool)GameType("Achievements").GetMethod("Has").Invoke(null, new object[] { "friend" }), "A first rescue should be an achievement");
            yield return Screenshot("D2-team-rescue");

            KeepAllSafe();
            // Eat together, and the page turns for everyone.
            Assert.GreaterOrEqual(goal, alone);
            SetStaticField("ScoreCounter", "score", goal);
            yield return null; yield return null;
            yield return Arrived();
            yield return new WaitForSeconds(2.5f);
            Want((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") == 2, "A full jar should turn the page");
            KeepAllSafe();
            yield return Screenshot("D3-team-swamp");

            // Into Chapter 2, three on a log.
            yield return GoTo(7);
            KeepAllSafe();
            yield return new WaitForSeconds(1.2f);
            // A robot carries on being a robot: up on the first log.
            yield return Screenshot("D4-team-river");
            yield return GoTo(11);
            KeepAllSafe();
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 3; i++) Want(GetField(Frog(i), "Standing") != null, "Frog " + i + " should start the Treetops on something");
            yield return Screenshot("D5-team-treetops");
            yield return GoTo(13);
            KeepAllSafe();
            for (int i = 1; i < 3; i++) Press(i, "Jump");
            yield return new WaitForSeconds(0.6f);
            yield return Screenshot("D6-team-underpond");

            // Everybody caught: that's that.
            yield return GoTo(9);
            foreach (object f in AllFrogs) { SetOn(f, "InvulnerableUntil", 0f); GameType("Party").GetMethod("CaughtOne").Invoke(null, new[] { f }); }
            yield return new WaitForSeconds(0.6f);
            yield return WaitFor(() => RoundOver, 8f);
            Want(RoundOver, "When everyone's in a bubble, it's over");
            yield return new WaitForSeconds(1.6f);
            Want(Showing("partyOver"), "How did everyone do?");
            StringAssert.Contains("What a team!", AllVisibleText());
            yield return Screenshot("D7-team-over");
            yield return PhoneShot("D7p-team-over");
            // Again!
            FindButton("Again!").onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            for (int i = 0; i < 20; i++) yield return null;
            yield return Arrived();
            Want((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") == 9, "...from the place they'd got to");
            Want(IsPlaying() && AllFrogs.Count == 3 && PartyIs("Active"), "Again should be the same three, straight in (" + AllFrogs.Count + ")");
            Tell(TheParty, "Close");
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about teaming up isn't right");
        }

        // ---------- versus: robots, yoinks and the clock ----------

        [UnityTest, Timeout(600000)]
        public IEnumerator T58_Versus()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            Call(FrogsUIObject, "OpenParty");
            Sit("Robot", true);
            for (int i = 0; i < 3; i++) Sit("Robot");
            ChoosePlay("Versus", 1);
            yield return LetsGo();
            Want(IsPlaying(), "Versus should start");

            // Lick a rival: yoink!
            Time.timeScale = 1f;
            object me = Frog(0), rival = Frog(1);
            string early = GetField(me, "Flies") + " and " + GetField(rival, "Flies") + (((bool)GetField(rival, "Bubbled")) ? ", rival caught" : "");
            SetOn(me, "Flies", 0); // (they're all robots: a quick one may have had a fly already)
            SetOn(rival, "Flies", 5);
            GameType("Party").GetMethod("Licked").Invoke(null, new[] { me, rival });
            Want((int)GetField(me, "Flies") == 1 && (int)GetField(rival, "Flies") == 4,
                "A yoink should move a fly (0 and 5 became " + GetField(me, "Flies") + " and " + GetField(rival, "Flies") + "; before that they had " + early + ")");
            yield return new WaitForSeconds(0.3f);

            Time.timeScale = 2f;
            float apart = 0f;
            yield return new WaitForSeconds(22f);
            yield return Screenshot("E0-versus-robots");
            for (int i = 0; i < 44; i++)
            {
                yield return new WaitForSeconds(1f);
                for (int j = 1; j < 4; j++) apart = Mathf.Max(apart, Vector3.Distance(Body(j).position, (Vector3)GetStatic("Party", "Heart")));
            }
            yield return Screenshot("E1-versus-robots");
            int[] eaten = Enumerable.Range(0, 4).Select(i => (int)GetField(Frog(i), "Flies")).ToArray();
            Debug.Log("[Playtest] VERSUS after 66 s: " + string.Join(", ", eaten.Select(e => e.ToString()).ToArray()) + "; caught " + string.Join(", ", Enumerable.Range(0, 4).Select(i => GetField(Frog(i), "Caught").ToString()).ToArray())
                + "; yoinks " + GetStatic("Party", "Yoinks") + "; furthest from the middle " + apart.ToString("0.0") + " m; zoom " + GetStatic("Party", "Zoom"));
            Want(eaten[1] + eaten[2] + eaten[3] >= 9, "Robot frogs should catch some flies");
            SetOn2("Party", "TimeLeft", 14f);
            yield return new WaitForSeconds(0.5f);
            Want(PartyIs("LastSeconds"), "The last fifteen seconds count double");
            Time.timeScale = 1f;
            yield return Screenshot("E2-versus-last");
            Time.timeScale = 2f;
            yield return WaitFor(() => RoundOver, 30f);
            Time.timeScale = 1f;
            Want(RoundOver, "Time should run out");
            yield return new WaitForSeconds(2f);
            Want(Showing("partyOver"), "Who won?");
            yield return Screenshot("E3-versus-over");
            yield return PhoneShot("E3p-versus-over");
            Tell(TheParty, "Close");
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about versus isn't right");
        }

        private static void SetOn2(string type, string prop, object value)
        {
            GameType(type).GetProperty(prop, BindingFlags.Public | BindingFlags.Static).GetSetMethod(true).Invoke(null, new[] { value });
        }

        // ---------- the fair games ----------

        [UnityTest, Timeout(900000)]
        public IEnumerator T59_FairGames()
        {
            wants.Clear();
            foreach (string game in new[] { "Targets", "LogRoll", "MoonBounce" })
            {
                yield return LoadLevel();
                SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
                SetStaticField("World", "Quick", true);
                if (game == "Targets")
                {
                    FindButton("Fair games").onClick.Invoke();
                    yield return null;
                    Want(Showing("pickPanel"), "Fair games should go straight to the booths");
                    yield return new WaitForSeconds(0.3f);
                    yield return Screenshot("F0-booths");
                    Call(FrogsUIObject, "ClosePartyMenus");
                    yield return null;
                }
                Call(FrogsUIObject, "OpenParty");
                for (int i = 0; i < 4; i++) Sit("Robot");
                ChoosePlay("Fair", 14, game);
                yield return LetsGo();
                object fair = Place();
                Want(fair != null && fair.GetType().Name.StartsWith(game == "Targets" ? "Targets" : game), "The " + game + " booth should open, not " + fair);
                yield return new WaitForSeconds(1.2f);
                yield return Screenshot("F1-" + game + "-ready");
                yield return WaitFor(() => (bool)Ask(fair, "Going"), 10f);
                Want((bool)Ask(fair, "Going"), game + " should start by itself");
                yield return new WaitForSeconds(game == "MoonBounce" ? 9f : 6f);
                yield return Screenshot("F2-" + game);
                if (game != "LogRoll") { yield return PhoneShot("F2p-" + game); Time.timeScale = 1.6f; yield return new WaitForSeconds(12f); Time.timeScale = 1f; yield return Screenshot("F3-" + game); }
                Time.timeScale = 1.6f;
                yield return WaitFor(() => RoundOver, 80f);
                Time.timeScale = 1f;
                var score = (float[])GetField(fair, "Score");
                Debug.Log("[Playtest] FAIR " + game + ": " + string.Join(", ", score.Select(s => s.ToString("0.0")).ToArray()));
                Want(RoundOver, game + " should finish");
                Want(score.Max() > (game == "Targets" ? 4f : game == "LogRoll" ? 4f : 2.5f), "Robots should get somewhere at " + game);
                yield return new WaitForSeconds(1.8f);
                Want(Showing("partyOver"), "Prizes!");
                yield return Screenshot("F4-" + game + "-over");
                Tell(TheParty, "Close");
            }
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the fair games isn't right");
        }

        // ---------- playing as the buddies, and the new hats ----------

        [UnityTest, Timeout(400000)]
        public IEnumerator T60_PlayAsTheBuddies()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            PlayerPrefs.SetInt("FNL.shop.helper.cat", 1);
            PlayerPrefs.SetInt("FNL.shop.helper.wolf", 1);
            yield return StartGame();
            KeepFrogSafe(3000f);
            yield return new WaitForSeconds(0.6f);
            Transform f = Body(0);
            Vector3 home = f.position;
            Type hero = GameType("Hero");
            foreach (string who in new[] { "Biscuit", "Marmalade", "Shadow", "Frog2017", "Frog" })
            {
                SetStaticProp("Heroes", "Picked", System.Enum.Parse(hero, who));
                yield return new WaitForSeconds(0.3f);
                Want(GetField(Frog(0), "Hero").ToString() == who, "He should be " + who);
                SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
                yield return new WaitForSeconds(0.1f);
                yield return CloseUp("G0-as-" + who, f.position + f.forward * 3.2f + f.right * 2.3f + Vector3.up * 1.7f, f.position + Vector3.up * 0.55f);
                int tricks = (int)GetStatic("Heroes", "Tricks");
                yield return new WaitForSeconds(2.8f);
                SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)Vector3.right);
                yield return new WaitForSeconds(0.2f);
                Vector3 from = f.position;
                Want((bool)Tell(GetStaticProp("PlayerMovement", "Instance"), "Dodge"), who + " should be able to dodge");
                yield return new WaitForSeconds(0.45f);
                SetStaticField("PlayerMovement", "TestMoveOverride", null);
                float leap = Vector3.Distance(from, f.position);
                Debug.Log("[Playtest] HERO " + who + ": leapt " + leap.ToString("0.0") + " m, tricks " + ((int)GetStatic("Heroes", "Tricks") - tricks));
                if (who == "Biscuit" || who == "Marmalade" || who == "Shadow") Want((int)GetStatic("Heroes", "Tricks") > tricks, who + " should do a trick");
                if (who == "Shadow") yield return CloseUp("G1-shadow-sneak", f.position + new Vector3(3.2f, 2.4f, -3.2f), f.position + Vector3.up * 0.5f);
                // Back to the middle, facing us.
                f.position = home;
                f.GetComponent<Rigidbody>().position = home;
                yield return new WaitForSeconds(0.2f);
            }
            // The hats, on the frog and on Biscuit.
            foreach (string hat in new[] { "party", "ringmaster", "captain", "propeller", "explorer" })
            {
                PlayerPrefs.SetString("FNL.hat", "hat." + hat);
                foreach (string who in new[] { "Frog", "Biscuit" })
                {
                    SetStaticProp("Heroes", "Picked", System.Enum.Parse(hero, who));
                    GameType("GameDirector").GetMethod("ApplyLooks", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(GetStaticProp("GameDirector", "Instance"), null);
                    SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
                    yield return null; yield return null;
                    yield return CloseUp("G2-hat-" + hat + "-" + who, f.position + f.forward * 2.7f + f.right * 1.9f + Vector3.up * 1.6f, f.position + Vector3.up * 0.75f);
                }
            }
            PlayerPrefs.DeleteKey("FNL.hat");
            // The Extras tab, with the picker.
            FrogsUIObject.GetType().GetMethod("OpenMenu").Invoke(FrogsUIObject, new object[] { true });
            FrogsUIObject.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(FrogsUIObject, new object[] { "Extras" });
            yield return null;
            yield return Screenshot("G3-extras");
            yield return PhoneShot("G3p-extras");
            ClickNamed("Play as Marmalade");
            yield return null;
            Want(GetStatic("Heroes", "Picked").ToString() == "Marmalade", "The picker should pick");
            SetStaticProp("Heroes", "Picked", System.Enum.Parse(hero, "Frog"));
            Call(FrogsUIObject, "CloseMenu");
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the buddies isn't right");
        }

        // ---------- Endless Hop ----------

        [UnityTest, Timeout(600000)]
        public IEnumerator T61_EndlessHop()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            FindButton("Endless Hop").onClick.Invoke();
            yield return null;
            KeepFrogSafe(3000f);
            yield return WaitFor(() => (bool)Ask(FrogsUIObject, "PageShowing"), 6f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Screenshot("H0-endless-page");
            SetStaticField("World", "Quick", true);
            yield return Arrived();
            Want((bool)GetStatic("Endless", "Running"), "It should be running");
            // A set order, so both kinds of place are covered: pond, river, winter, treetops, pond.
            var order = (IList)GameType("Endless").GetField("order", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            int[] plan = { 7, 6, 11, 1, 13, 4 };
            for (int i = 0; i < plan.Length; i++) order[i + 1] = plan[i];
            Transform f = Body(0);
            for (int i = 0; i < plan.Length; i++)
            {
                KeepFrogSafe(3000f);
                yield return new WaitForSeconds(0.8f);
                int goal = (int)GetStatic("Endless", "Goal");
                if (i == 0) yield return Screenshot("H1-endless");
                int pages = (int)GetStatic("Endless", "Pages");
                SetStaticField("ScoreCounter", "score", Score() + goal);
                yield return null; yield return null; yield return null;
                yield return Arrived();
                yield return new WaitForSeconds(1.2f);
                Want((int)GetStatic("Endless", "Pages") == pages + 1, "A full jar should turn one page (" + pages + " > " + GetStatic("Endless", "Pages") + ")");
                Want((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") == plan[i], "Page " + (i + 1) + " should be level " + plan[i]);
                if (plan[i] <= 6)
                {
                    Want(Place() == null, "Level " + plan[i] + " is at the pond");
                    float ground = (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { f.position });
                    Want(f.position.y - ground > -0.1f && f.position.y - ground < 1.1f, "He should be sitting on the ground at level " + plan[i] + " (" + (f.position.y - ground) + ")");
                }
                else Want(Place() != null, "Level " + plan[i] + " is somewhere else");
                yield return Screenshot("H2-endless-" + (i + 1) + "-level" + plan[i]);
            }
            int turned = (int)GetStatic("Endless", "Pages");
            GetStaticProp("GameState", "Current").GetType().GetMethod("FinishRound").Invoke(GetStaticProp("GameState", "Current"), null);
            yield return new WaitForSeconds(1.5f);
            Want((int)GetStatic("Endless", "Best") == turned, "The best run should be kept: " + GetStatic("Endless", "Best") + " of " + turned);
            yield return Screenshot("H3-endless-over");
            yield return PhoneShot("H3p-endless-over");
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about Endless Hop isn't right");
        }

        // ---------- the critter scrapbook ----------

        [UnityTest, Timeout(900000)]
        public IEnumerator T62_Scrapbook()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            SetStaticField("Scrapbook", "Hiding", true);
            var all = (Array)GetStatic("Scrapbook", "All");
            Assert.AreEqual(42, all.Length, "Three for every place");
            foreach (object find in all)
            {
                string id = (string)GetField(find, "id"), model = (string)GetField(find, "model");
                Assert.IsNotNull(Resources.Load<Texture2D>("Storybook/Stickers/" + id), "No sticker for " + id);
                Assert.IsTrue((bool)GameType("StoryModel").GetMethod("Exists").Invoke(null, new object[] { model }), "No model for " + id);
            }
            yield return StartGame();
            Transform f = Body(0);
            for (int level = 1; level <= 14; level++)
            {
                if (level > 1) yield return GoTo(level);
                KeepFrogSafe(3000f);
                yield return new WaitForSeconds(2f);
                var here = (IList)Ask(GetStatic("Scrapbook", "Instance"), "Here");
                Want(here.Count == 3, "Level " + level + " should hide three things, not " + here.Count);
                object world = Place();
                for (int i = 0; i < here.Count; i++)
                {
                    Vector3 at = (Vector3)GetField(here[i], "home");
                    string name = (string)GetField(GetField(here[i], "what"), "name");
                    float ground = (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { at });
                    Debug.Log("[Playtest] CRITTER level " + level + " " + name + " at " + at + ", ground " + ground.ToString("0.00") + ", " + Vector3.Distance(at, f.position).ToString("0") + " m away");
                    if (i == 0 || i == 2) yield return CloseUp("J" + level.ToString("00") + "-" + (string)GetField(GetField(here[i], "what"), "id"), at + new Vector3(1.6f, 1.7f, -2.6f), at + Vector3.up * 0.35f);
                    if (level > 1 && i > 0) continue;
                    int found = (int)GetStatic("Scrapbook", "Count");
                    if (world != null) Tell(world, "PlaceFrog", at + new Vector3(0.3f, 0f, 0.2f)); else PutFrog(0, at + new Vector3(0.3f, 0f, 0.2f));
                    yield return WaitFor(() => (int)GetStatic("Scrapbook", "Count") > found, 3f);
                    Want((int)GetStatic("Scrapbook", "Count") == found + 1, "Meeting " + name + " should put it in the book");
                    if (i == 0 && (level == 1 || level == 4)) { yield return new WaitForSeconds(0.7f); yield return Screenshot("K" + level + "-sticker"); }
                }
            }
            Want((int)GetStatic("Scrapbook", "Count") >= 14, "Sixteen or so found by now");
            Want((bool)GameType("Achievements").GetMethod("Has").Invoke(null, new object[] { "scrapbook" }), "Fourteen should win the scrapbook achievement");
            // A save code carries it all to another device.
            string code = (string)GameType("SaveTransfer").GetMethod("MakeCode").Invoke(null, null);
            int had = (int)GetStatic("Scrapbook", "Count");
            foreach (object find in all) PlayerPrefs.DeleteKey("FNL.scrap." + GetField(find, "id"));
            Want((int)GetStatic("Scrapbook", "Count") == 0, "Forgotten");
            object[] args = { code, null };
            Want((bool)GameType("SaveTransfer").GetMethod("TryLoad").Invoke(null, args), "The save code should load: " + args[1]);
            Want((int)GetStatic("Scrapbook", "Count") == had, "...and bring the scrapbook back");

            yield return LoadLevel();
            FindButton("Scrapbook").onClick.Invoke();
            yield return null; yield return null;
            yield return Screenshot("K0-scrapbook");
            yield return PhoneShot("K0p-scrapbook");
            FindButton(">").onClick.Invoke();
            yield return null; yield return null;
            yield return Screenshot("K1-scrapbook-2");
            foreach (object find in all) PlayerPrefs.SetInt("FNL.scrap." + GetField(find, "id"), 1);
            for (int i = 0; i < 4; i++) { FindButton(">").onClick.Invoke(); yield return null; }
            yield return null;
            yield return Screenshot("K2-scrapbook-full");
            Call(FrogsUIObject, "CloseScrapbook");
            yield return null;
            Want(Showing("titlePanel"), "Closing the book goes back to the title");
            SetStaticProp("LevelProgress", "StartLevel", 1);
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the scrapbook isn't right");
        }

        // ---------- four robots see the world ----------

        [UnityTest, Timeout(1200000)]
        public IEnumerator T63_PartyRobotTour()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Low"));
            SetStaticField("World", "Quick", true);
            Call(FrogsUIObject, "OpenParty");
            for (int i = 0; i < 4; i++) Sit("Robot");
            ChoosePlay("TeamUp", 1);
            yield return LetsGo();
            int total = 0;
            for (int level = 2; level <= 13; level++)
            {
                yield return GoTo(level);
                Want(IsPlaying(), "Still playing at level " + level);
                if (!IsPlaying()) break;
                int before = Score(), caught = Enumerable.Range(0, 4).Sum(i => (int)GetField(Frog(i), "Caught")), rescues = Enumerable.Range(0, 4).Sum(i => (int)GetField(Frog(i), "Rescues"));
                Time.timeScale = 1.6f;
                float until = Time.time + 24f, least = 99f;
                var went = new float[4];
                Vector3[] was = Enumerable.Range(0, 4).Select(i => Body(i).position).ToArray();
                float nextLook = Time.time + 1f;
                while (Time.time < until && IsPlaying())
                {
                    // (If everyone's in a bubble it's over, and there'd be nothing left to see.)
                    int up = 0;
                    foreach (object f in AllFrogs) if (!(bool)GetField(f, "Bubbled")) up++;
                    least = Mathf.Min(least, up);
                    if (up <= 1) foreach (object f in AllFrogs) if (!(bool)GetField(f, "Bubbled")) SetOn(f, "InvulnerableUntil", Time.time + 3f);
                    if (Time.time > nextLook)
                    {
                        nextLook = Time.time + 1f;
                        for (int i = 0; i < 4; i++) { went[i] += Vector3.Distance(was[i], Body(i).position); was[i] = Body(i).position; }
                    }
                    // Don't let the page turn just yet.
                    if ((int)Ask(GetStaticProp("LevelManager", "Instance"), "Level") != level) break;
                    yield return null;
                }
                Time.timeScale = 1f;
                if (level <= 6) FliesInReach(level);
                int ate = Enumerable.Range(0, 4).Sum(i => (int)GetField(Frog(i), "Flies"));
                Debug.Log("[Playtest] PARTY level " + level + ": jar " + before + " > " + Score() + ", each " + string.Join(", ", Enumerable.Range(0, 4).Select(i => GetField(Frog(i), "Flies").ToString()).ToArray())
                    + "; caught " + (Enumerable.Range(0, 4).Sum(i => (int)GetField(Frog(i), "Caught")) - caught) + ", rescues " + (Enumerable.Range(0, 4).Sum(i => (int)GetField(Frog(i), "Rescues")) - rescues) + ", fewest up " + least + "; went " + string.Join(", ", went.Select(w => w.ToString("0")).ToArray()) + " m; at " + string.Join(" ", Enumerable.Range(0, 4).Select(i => Body(i).position.ToString("0")).ToArray()));
                if (IsPlaying() && level != 13) Want(Score() > before, "The robots should eat something at level " + level);
                if (level == 6) yield return CloseUp("L06-near", Body(1).position + new Vector3(2f, 6f, -7f), Body(1).position);
                total = ate;
                yield return Screenshot("L" + level.ToString("00") + "-party");
            }
            Want(total >= 40, "Four robots should find plenty to eat in twelve places (" + total + ")");
            Tell(TheParty, "Close");
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
            SetStaticProp("LevelProgress", "StartLevel", 1);
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the party's trip isn't right");
        }

        // How far out can he really hop, once the pond has grown? (Walks straight out, 24 ways.)
        [UnityTest, Timeout(400000)]
        public IEnumerator T66_HowFarOut()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Low"));
            SetStaticField("World", "Quick", true);
            yield return StartGame();
            yield return GoTo(4);
            KeepFrogSafe(3000f);
            yield return new WaitForSeconds(2f);
            FliesInReach(4);
            Time.timeScale = 3f;
            string far = "";
            int outside = 0;
            for (int i = 0; i < 24; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                PutFrog(0, way * 21f);
                yield return null;
                float best = 0f, until = Time.time + 7f;
                while (Time.time < until)
                {
                    SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)way);
                    Vector3 p = Body(0).position;
                    best = Mathf.Max(best, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)));
                    yield return null;
                }
                if (best > 33f) outside++;
                far += (i * 15) + ":" + best.ToString("0") + "(y" + Body(0).position.y.ToString("0.0") + ") ";
            }
            SetStaticField("PlayerMovement", "TestMoveOverride", null);
            Time.timeScale = 1f;
            // The outer ring is scenery: he can't get out there, so nothing worth having should be there.
            var flies = (IList)GetStatic("FlySpawner", "ActiveFlies");
            int lost = 0;
            foreach (object o in flies) if (o != null && !(bool)GameType("PlayArea").GetMethod("CanReach").Invoke(null, new object[] { ((GameObject)o).transform.position })) lost++;
            Assert.LessOrEqual(lost, 3, "Flies should be somewhere a frog can get to");
            // ...and that doesn't depend on where he happens to be: out past the wall, the pond's still there.
            PutFrog(0, new Vector3(0f, 0f, 60f));
            yield return null;
            var spawner = Object.FindFirstObjectByType(GameType("FlySpawner"));
            int bad = 0;
            for (int i = 0; i < 40; i++)
            {
                object spot = spawner.GetType().GetMethod("RandomPosition").Invoke(spawner, null);
                if (!(bool)GameType("PlayArea").GetMethod("CanReach").Invoke(null, new[] { spot })) bad++;
            }
            Assert.LessOrEqual(bad, 2, "New flies land in reach, even with the frog in an awkward spot");
            Debug.Log("[Playtest] OUTWARD level 4: " + outside + " of 24 ways lead out of the old pond; " + far);
            yield return Screenshot("N0-outward");
        }

        // Which flies can be got to at all?
        private static void FliesInReach(int level)
        {
            var flies = (IList)GetStatic("FlySpawner", "ActiveFlies");
            UnityEngine.AI.NavMeshHit from, to;
            UnityEngine.AI.NavMesh.SamplePosition(Body(0).position, out from, 4f, UnityEngine.AI.NavMesh.AllAreas);
            var path = new UnityEngine.AI.NavMeshPath();
            int all = 0, far = 0, near = 0, farOk = 0;
            float closest = 999f;
            string kinds = "";
            foreach (object o in flies)
            {
                var fly = (GameObject)o;
                if (fly == null || !fly.activeInHierarchy) continue;
                all++;
                Vector3 p = fly.transform.position;
                bool outer = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 28f;
                if (outer) far++;
                p.y = (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { p });
                bool ok = UnityEngine.AI.NavMesh.SamplePosition(p, out to, 3.4f, UnityEngine.AI.NavMesh.AllAreas) && UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                if (!ok) continue;
                if (outer) farOk++; else near++;
                closest = Mathf.Min(closest, Vector3.Distance(p, Body(0).position));
                kinds += GetField(fly.GetComponent(GameType("FlyKind")), "Kind") + " ";
            }
            Debug.Log("[Playtest] FLIES level " + level + ": " + all + " about, " + far + " in the outer ring (" + farOk + " of those can be reached), " + near + " reachable inside; closest " + closest.ToString("0") + " m; " + kinds);
        }

        // ---------- both bosses and both endings, with friends ----------

        [UnityTest, Timeout(600000)]
        public IEnumerator T65_TeamBossesAndEndings()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("World", "Quick", true);
            Call(FrogsUIObject, "OpenParty");
            Sit("Robot", true);
            Sit("Robot");
            Sit("Robot");
            ChoosePlay("TeamUp", 1);
            yield return LetsGo();
            object levels = GetStaticProp("LevelManager", "Instance");

            // The Great Owl.
            yield return GoTo(6);
            KeepAllSafe();
            SetStaticField("ScoreCounter", "score", (int)Ask(levels, "NextGoal"));
            yield return WaitFor(() => GetStaticProp("BossOwl", "Active") != null, 10f);
            object owl = GetStaticProp("BossOwl", "Active");
            Want(owl != null, "The Great Owl should come for a team, too");
            if (owl != null)
            {
                foreach (object f in AllFrogs) SetOn(f, "InvulnerableUntil", 0f);
                yield return new WaitForSeconds(7f);
                yield return Screenshot("M0-team-owl");
                // The first frog's out of it: the others play on, and so does the owl.
                foreach (object f in AllFrogs) Tell(TheParty, "Pop", f);
                if (!(bool)GetField(Frog(0), "Bubbled")) GameType("Party").GetMethod("CaughtOne").Invoke(null, new[] { Frog(0) });
                for (int i = 1; i < 3; i++) SetOn(Frog(i), "InvulnerableUntil", Time.time + 60f);
                int dives = (int)Ask(owl, "Dives");
                yield return new WaitForSeconds(6f);
                Want((int)Ask(owl, "Dives") > dives, "The owl should go for whoever's still up");
                Want(IsPlaying(), "...and the round goes on");
                yield return Screenshot("M1-team-owl-bubble");
                Tell(owl, "Survive");
                yield return new WaitForSecondsRealtime(1.5f);
                Want((bool)Ask(FrogsUIObject, "CreditsShowing"), "Beating the owl should roll the credits");
                yield return Screenshot("M2-team-credits");
                FindButton("On to Chapter 2").onClick.Invoke();
                yield return null;
                yield return Arrived();
                yield return new WaitForSeconds(0.8f);
                Want((int)Ask(levels, "Level") == 7 && IsPlaying(), "On to River Run");
                Want(AllFrogs.Count == 3 && PartyIs("Active"), "...all three of them");
                for (int i = 0; i < 3; i++) Want(Body(i).gameObject.activeInHierarchy && !(bool)GetField(Frog(i), "Bubbled"), "Frog " + i + " should be up and about on the river");
            }

            // The Snapping Turtle.
            yield return GoTo(13);
            KeepAllSafe();
            SetStaticField("ScoreCounter", "score", (int)Ask(levels, "NextGoal"));
            yield return null; yield return null;
            yield return Arrived();
            object turtle = Place();
            Want(turtle != null && turtle.GetType().Name == "BossTurtle", "Home at last? (" + turtle + ")");
            if (turtle != null && turtle.GetType().Name == "BossTurtle")
            {
                KeepAllSafe();
                Tell(turtle, "Wake");
                yield return new WaitForSeconds(5f);
                yield return Screenshot("M3-team-turtle");
                GameType("Party").GetMethod("CaughtOne").Invoke(null, new[] { Frog(0) });
                yield return new WaitForSeconds(3f);
                Want(IsPlaying(), "Two up, one in a bubble: still playing");
                for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.3f); Tell(turtle, "EatNow"); yield return new WaitForSeconds(3.7f); }
                Want((bool)Ask(turtle, "Leaving"), "Three logs and it gives up");
                yield return new WaitForSeconds(4.5f);
                yield return Arrived();
            }

            // The fair, for everybody.
            object fair = Place();
            Want(fair != null && fair.GetType().Name == "WorldFair", "Then it's party time for all three (" + fair + ")");
            if (fair != null && fair.GetType().Name == "WorldFair")
            {
                for (int i = 0; i < 3; i++) Want(!(bool)GetField(Frog(i), "Bubbled"), "Nobody misses the fair in a bubble (" + i + ")");
                yield return new WaitForSeconds(8f);
                yield return Screenshot("M4-team-fair");
                fair.GetType().GetProperty("SecondsLeft").SetValue(fair, 0.2f);
                yield return new WaitForSecondsRealtime(1.5f);
                Want((bool)Ask(FrogsUIObject, "CreditsShowing"), "The credits should roll at the end");
                Want(AllVisibleText().Contains("You made it home!"), "They made it home");
                FindButton("Back to title").onClick.Invoke();
                yield return new WaitForSecondsRealtime(1.5f);
                for (int i = 0; i < 20; i++) yield return null;
                Want(Showing("titlePanel") && AllFrogs.Count == 1 && !PartyIs("Active"), "Back to the title, and just the one frog");
            }
            SetStaticProp("LevelProgress", "StartLevel", 1);
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about the endings isn't right");
        }

        // ---------- pictures for the first six pages ----------

        [UnityTest, Timeout(400000)]
        public IEnumerator T64_FirstPages()
        {
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticField("Storybook", "SoftFocus", false);
            SetStaticField("World", "Quick", true);
            yield return StartGame();
            Transform f = Body(0);
            for (int level = 1; level <= 6; level++)
            {
                if (level > 1) yield return GoTo(level);
                KeepFrogSafe(3000f);
                yield return new WaitForSeconds(1.5f);
                yield return PageShot("P0" + level, f.position + new Vector3(-3.4f, 2.6f, -5.0f), f.position + new Vector3(1.8f, 0.9f, 4f), 54f);
            }
            SetStaticField("Storybook", "SoftFocus", true);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
        }
    }
}
