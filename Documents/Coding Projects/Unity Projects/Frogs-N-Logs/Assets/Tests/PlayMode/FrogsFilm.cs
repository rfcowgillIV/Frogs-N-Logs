using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrogsNLogs.Tests
{
    // Dec 2026: a little film of the game, for the website. Robot frogs in patterned coats play in a
    // few places, and every frame is drawn and saved however long it takes, so it comes out smooth
    // even on a build machine with no graphics card. "[film]" in a commit message makes one; the
    // scenes end up on the branch party-film.
    public partial class FrogsPlayTests
    {
        // Draws the finished picture, after everything (the camera too) has moved.
        [DefaultExecutionOrder(32000)]
        private class FilmCamera : MonoBehaviour
        {
            public string Folder;
            public bool Rolling;
            private int frame;
            private RenderTexture target;
            private Texture2D copy;

            void LateUpdate()
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                cam.aspect = 16f / 9f;
                if (!Rolling) return;
                if (target == null) { target = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 }; copy = new Texture2D(1920, 1080, TextureFormat.RGB24, false); }
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                copy.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Folder, frame.ToString("0000") + ".jpg"), copy.EncodeToJPG(95));
                frame++;
            }

            public void Cut(string folder) { Folder = folder; frame = 0; Directory.CreateDirectory(folder); }
        }

        private static FilmCamera film;

        private static IEnumerator Roll(string scene, float before, float seconds)
        {
            for (float t = 0f; t < before; t += Time.deltaTime) yield return null;
            string dir = Environment.GetEnvironmentVariable("FROGS_SCREENSHOT_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "../PlaytestScreenshots");
            film.Cut(Path.Combine(dir, "film", scene));
            film.Rolling = true;
            float began = Time.realtimeSinceStartup;
            int frames = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < frames; i++) yield return null;
            film.Rolling = false;
            Debug.Log("[Playtest] FILM " + scene + ": " + frames + " frames in " + (Time.realtimeSinceStartup - began).ToString("0") + " s");
        }

        // Who's in this one: four robots, dressed up.
        private static void Cast4(params string[] coats)
        {
            for (int i = 0; i < coats.Length; i++) Sit("Robot");
            var outfits = (Array)GetStatic("Party", "Outfits");
            var seats = (IList)GetStatic("Party", "Seats");
            for (int i = 0; i < coats.Length; i++)
                for (int o = 0; o < outfits.Length; o++)
                    if ((string)GetField(outfits.GetValue(o), "coat") == coats[i]) seats[i].GetType().GetField("Outfit").SetValue(seats[i], o);
            Tell(TheParty, "DressAll");
        }

        private static void HideWords(bool hide)
        {
            var ui = GameObject.Find("Frogs UI Canvas");
            if (ui != null) ui.GetComponent<Canvas>().enabled = !hide;
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator T74_Film()
        {
            if (Environment.GetEnvironmentVariable("FROGS_FILM") != "1") yield break; // (only when it's asked for)
            film = new GameObject("Film camera").AddComponent<FilmCamera>();
            UnityEngine.Object.DontDestroyOnLoad(film.gameObject);
            SetStaticField("ScreenLayout", "TestAspect", (float?)(16f / 9f));
            SetStaticField("Scrapbook", "Hiding", false);
            SetStaticField("World", "Quick", true);
            string[] one = { "Strawberry", "Bumblebee", "Moo", "Galaxy" }, two = { "Koi", "Watermelon", "Gingerbread", "Patchwork" };

            // Everybody hops on to the start screen's meadow.
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            Time.captureFramerate = 30;
            UiDo("OpenPartyHere");
            HideWords(true);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) yield return null;
            Cast4(one);
            yield return Roll("01-meadow", 0.05f, 2.6f);
            HideWords(false);

            // One long adventure, in pieces.
            ChoosePlay("TeamUp", 1);
            yield return LetsGo();
            int n = 2;
            foreach (int level in new[] { 1, 7, 9, 5, 12, 11, 6, 10 })
            {
                if (level != 1) yield return GoTo(level);
                HideWords(true);
                for (int i = 0; i < 4; i++) SetOn(Frog(i), "InvulnerableUntil", Time.time + 3f);
                yield return Roll(n.ToString("00") + "-level" + level, level == 1 ? 2.5f : 3.5f, 3.4f);
                HideWords(false);
                n++;
            }
            Tell(TheParty, "Close");

            // The fair, and the turtle.
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            UiDo("OpenPartyHere");
            Cast4(two);
            ChoosePlay("Fair", 14, "MoonBounce");
            yield return LetsGo();
            HideWords(true);
            yield return Roll("10-moonbounce", 6f, 3.4f);
            HideWords(false);
            Tell(TheParty, "Close");

            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            UiDo("OpenPartyHere");
            Cast4(two);
            ChoosePlay("TeamUp", 13);
            yield return LetsGo();
            KeepAllSafe();
            SetStaticField("ScoreCounter", "score", (int)Ask(GetStaticProp("LevelManager", "Instance"), "NextGoal"));
            yield return null; yield return null;
            yield return Arrived();
            object turtle = Place();
            Assert.AreEqual("BossTurtle", turtle.GetType().Name, "Home at last?");
            Tell(turtle, "Wake");
            HideWords(true);
            yield return Roll("11-turtle", 5f, 4f);
            HideWords(false);
            Tell(TheParty, "Close");

            Time.captureFramerate = 0;
            SetStaticField("ScreenLayout", "TestAspect", null);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
            yield return Screenshot("film-done");
            UnityEngine.Object.Destroy(film.gameObject);
        }
    }
}
