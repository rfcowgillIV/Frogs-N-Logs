// FrogsPlayTests.cs (added October 2026)
//
// Automated play tests: Unity loads the real level and plays it by itself, checking that
// the frog, bird, flies, score and Game Over all behave. Runs in GitHub Actions on every
// change (.github/workflows/unity-upgrade.yml) and also in the editor:
// Window > General > Test Runner > PlayMode > Run All.
//
// Any error logged while the level runs (missing scripts, broken NavMesh, exceptions)
// automatically fails the test that was running - that's Unity's LogAssert at work.
//
// The game's scripts live in Unity's default assembly, which a test assembly can't
// reference directly, so they're looked up by name. A little reflection never hurt
// anyone - just ask the pond.

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FrogsNLogs.Tests
{
    public partial class FrogsPlayTests
    {
        private const string ScenePath = "Assets/_Scenes.unity";

        // ---------- helpers ----------

        private static Type GameType(string name)
        {
            Type t = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(name, false))
                .FirstOrDefault(x => x != null);
            Assert.IsNotNull(t, "Game script '" + name + "' not found - did it fail to compile?");
            return t;
        }

        private static Component[] FindAll(string typeName)
        {
            return Object.FindObjectsByType(GameType(typeName), FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Cast<Component>().ToArray();
        }

        private static Component FindOne(string typeName)
        {
            Component[] all = FindAll(typeName);
            Assert.IsTrue(all.Length > 0, "No active " + typeName + " found in the level");
            return all[0];
        }

        private static object GetStatic(string typeName, string field)
        {
            // (Dec 2026: things about the frog moved to FrogState, and are properties here now.)
            FieldInfo f = GameType(typeName).GetField(field, BindingFlags.Public | BindingFlags.Static);
            return f != null ? f.GetValue(null) : GameType(typeName).GetProperty(field, BindingFlags.Public | BindingFlags.Static).GetValue(null);
        }

        private static object GetField(object obj, string field)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo f = obj.GetType().GetField(field, any);
            return f != null ? f.GetValue(obj) : obj.GetType().GetProperty(field, any).GetValue(obj);
        }

        private static void Call(object obj, string method)
        {
            obj.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(obj, null);
        }

        private static object GetStaticProp(string typeName, string prop)
        {
            return GameType(typeName).GetProperty(prop, BindingFlags.Public | BindingFlags.Static).GetValue(null);
        }

        private static void SetStaticProp(string typeName, string prop, object value)
        {
            GameType(typeName).GetProperty(prop, BindingFlags.Public | BindingFlags.Static).SetValue(null, value);
        }

        private static void SetStaticField(string typeName, string field, object value)
        {
            FieldInfo f = GameType(typeName).GetField(field, BindingFlags.Public | BindingFlags.Static);
            if (f != null) f.SetValue(null, value);
            else GameType(typeName).GetProperty(field, BindingFlags.Public | BindingFlags.Static).SetValue(null, value);
        }

        private static object Enum(string typeName, string value)
        {
            return System.Enum.Parse(GameType(typeName), value);
        }

        // ---------- virtual game controllers (Nov 2026) ----------

        private static readonly System.Collections.Generic.List<InputDevice> addedPads = new System.Collections.Generic.List<InputDevice>();
        private static InputSettings savedInputSettings;

        // Plug in a pretend controller. Batch mode has no focused window, so controllers are
        // told to work regardless of focus (as they do in the real game window).
        private static T PlugIn<T>() where T : InputDevice
        {
            if (savedInputSettings == null)
            {
                savedInputSettings = InputSystem.settings;
                InputSettings s = Object.Instantiate(savedInputSettings);
                s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                InputSystem.settings = s;
            }
            T pad = InputSystem.AddDevice<T>();
            addedPads.Add(pad);
            return pad;
        }

        private static void Unplug(InputDevice pad)
        {
            InputSystem.RemoveDevice(pad);
            addedPads.Remove(pad);
        }

        // Press (or let go of) a button; the game sees it on the next frame.
        private static void PadButton(Gamepad pad, ButtonControl button, bool down)
        {
            InputEventPtr e;
            using (StateEvent.From(pad, out e))
            {
                button.WriteValueIntoEvent(down ? 1f : 0f, e);
                InputSystem.QueueEvent(e);
            }
        }

        private static IEnumerator Tap(Gamepad pad, ButtonControl button)
        {
            PadButton(pad, button, true);
            yield return null;
            yield return null;
            PadButton(pad, button, false);
            yield return null;
        }

        private static void PadStick(Gamepad pad, Vector2 value)
        {
            InputEventPtr e;
            using (StateEvent.From(pad, out e))
            {
                pad.leftStick.WriteValueIntoEvent(value, e);
                InputSystem.QueueEvent(e);
            }
        }

        private static string ShownControllerKind()
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            return ui.GetType().GetProperty("ShownControllerKind").GetValue(ui).ToString();
        }

        // The button names shown for an action on the Controls page.
        private static string PadLabel(string action)
        {
            GameObject row = GameObject.Find("Pad " + action);
            Assert.IsNotNull(row, "No controller button row for " + action);
            return row.GetComponentInChildren<Text>().text;
        }

        private static bool IsPlaying()
        {
            Component state = FindOne("GameState");
            return (bool)state.GetType().GetProperty("IsPlaying").GetValue(state);
        }

        private static bool MenuOpen()
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            return ((GameObject)GetField(ui, "menuPanel")).activeSelf;
        }

        // Fresh settings for every test, so one test's choices never leak into the next.
        [SetUp]
        public void ResetSettings()
        {
            PlayerPrefs.DeleteAll();
            Time.timeScale = 1f;
            SetStaticField("PlayerMovement", "TestMoveOverride", null);
            SetStaticField("PlayerMovement", "ClassicRootMotion", false);
            SetStaticField("Online", "Never", true); // (no test rings Unity's servers)
            SetStaticField("Scrapbook", "Hiding", false); // (only its own test wants creatures that turn up anywhere)
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (InputDevice pad in addedPads) if (pad.added) InputSystem.RemoveDevice(pad);
            addedPads.Clear();
            if (savedInputSettings != null) { InputSystem.settings = savedInputSettings; savedInputSettings = null; }
            SetStaticField("KeyBindings", "PretendTV", false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetStaticField("PlayerMovement", "TestMoveOverride", null);
            SetStaticField("PlayerMovement", "ClassicRootMotion", false);
            PlayerPrefs.DeleteAll();
        }

        private static Button FindButton(string label)
        {
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Text t = b.GetComponentInChildren<Text>();
                if (t != null && t.text == label) return b;
            }
            Assert.Fail("No button labelled '" + label + "' on screen");
            return null;
        }

        private static string AllVisibleText()
        {
            return string.Join("\n", Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Select(t => t.text));
        }

        private static string ScoreText()
        {
            return FindOne("ScoreCounter").GetComponent<Text>().text;
        }

        private static string GameStateText()
        {
            Text text = (Text)GetField(FindOne("GameState"), "gameStateText");
            return text == null ? "" : text.text;
        }

        private static IEnumerator LoadLevel()
        {
            // Nov 2026 round 4: the helper buddy and daily challenge would change what the older
            // tests expect (the buddy chases the bird away!), so they start off; their own tests
            // turn them on.
            PlayerPrefs.SetInt("FNL.helperOn", 0);
            PlayerPrefs.SetInt("FNL.cheats", 0);
            PlayerPrefs.SetString("FNL.daily.done", DateTime.Now.ToString("yyyyMMdd"));
            SkipTutorialAndTips();
            PlayerPrefs.Save();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("_Scenes");
#endif
            // Give Start() methods and the fly spawner a few frames to run.
            for (int i = 0; i < 10; i++) yield return null;
        }

        private static IEnumerator StartGame()
        {
            // Same as pressing Space on the title text.
            Call(FindOne("GameState"), "StartGame");
            yield return null;
        }

        // Where a part of the screen is, measured inside its parent.
        private static Rect On(RectTransform parent, string child)
        {
            var rt = (RectTransform)parent.Find(child);
            Assert.IsNotNull(rt, child + " is missing");
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, rt);
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        // Nov 2026: a phone held upright (720 x 1558, like an iPhone), menus laid out for portrait.
        private static IEnumerator PortraitScreenshot(string name)
        {
            yield return null;
            Camera cam = Camera.main;
            GameObject uiGo = GameObject.Find("Frogs UI Canvas");
            if (cam == null || uiGo == null) yield break;
            Canvas ui = uiGo.GetComponent<Canvas>();
            var rt = new RenderTexture(720, 1558, 24);
            RenderTexture previous = cam.targetTexture;
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = cam;
            ui.planeDistance = cam.nearClipPlane + 0.5f;
            cam.targetTexture = rt;
            // Let the scaler, layout and fit-to-screen run at the new size.
            yield return null;
            yield return null;
            try
            {
                string dir = Environment.GetEnvironmentVariable("FROGS_SCREENSHOT_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "../PlaytestScreenshots");
                Directory.CreateDirectory(dir);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(720, 1558, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 720, 1558), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                Debug.Log("[Playtest] Saved screenshot " + name);
            }
            catch (Exception e)
            {
                Debug.Log("[Playtest] Screenshot " + name + " skipped: " + e.Message);
            }
            finally
            {
                cam.targetTexture = previous;
                ui.renderMode = RenderMode.ScreenSpaceOverlay;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        private static IEnumerator Screenshot(string name)
        {
            // Note: not WaitForEndOfFrame - in batch mode (no screen) it never fires and the
            // test would hang forever. The camera is rendered manually below instead.
            yield return null;
            try
            {
                string dir = Environment.GetEnvironmentVariable("FROGS_SCREENSHOT_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "../PlaytestScreenshots");
                Directory.CreateDirectory(dir);

                Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
                if (cam == null) { Debug.Log("[Playtest] No camera to screenshot"); yield break; }

                const int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24);
                RenderTexture previous = cam.targetTexture;

                // Nov 2026: the menus draw straight onto the screen, which a manual camera render
                // doesn't include. Briefly attach them to the camera so they show up in the shot.
                Canvas ui = null;
                GameObject uiGo = GameObject.Find("Frogs UI Canvas");
                if (uiGo != null) ui = uiGo.GetComponent<Canvas>();
                if (ui != null)
                {
                    ui.renderMode = RenderMode.ScreenSpaceCamera;
                    ui.worldCamera = cam;
                    ui.planeDistance = cam.nearClipPlane + 0.5f;
                }
                Canvas.ForceUpdateCanvases();
                // Nov 2026 (URP): ask the render pipeline for a frame into our texture.
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request))
                {
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
                }
                else
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = previous;
                }
                if (ui != null) ui.renderMode = RenderMode.ScreenSpaceOverlay;

                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
                Debug.Log("[Playtest] Saved screenshot " + name);
            }
            catch (Exception e)
            {
                // Screenshots are a bonus; never fail a test because the server has no GPU.
                Debug.Log("[Playtest] Screenshot " + name + " skipped: " + e.Message);
            }
        }

        // Dec 2026: share of a camera frame that is "broken sky" (pure black or magenta-purple),
        // which showed up when the camera first looked out across the pond. -1 if it can't render.
        private static float BrokenSkyShare(Camera cam)
        {
            const int w = 320, h = 180;
            var rt = new RenderTexture(w, h, 24);
            try
            {
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request)) return -1f;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                Color[] px = tex.GetPixels();
                Object.Destroy(tex);
                int bad = 0, black = 0;
                foreach (Color c in px)
                {
                    if (c.r < 0.005f && c.g < 0.005f && c.b < 0.005f) black++;
                    if (IsBrokenSkyPixel(c)) bad++;
                }
                if (black == px.Length) return -1f; // no GPU here
                return bad / (float)px.Length;
            }
            catch (Exception e)
            {
                Debug.Log("[Playtest] Sky check skipped: " + e.Message);
                return -1f;
            }
            finally
            {
                RenderTexture.active = null;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        private static bool IsBrokenSkyPixel(Color c)
        {
            bool dark = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 0.08f;
            bool magenta = c.r > 0.2f && c.r > c.g * 1.8f && c.b > c.g * 1.2f;
            return dark || magenta;
        }

        // Dec 2026: finds what draws the blocks: hides each visible thing in turn and logs the
        // ones that make the blocks go away.
        private static void DiagnoseView(Camera cam, string label)
        {
            try
            {
                float baseShare = BrokenSkyShare(cam);
                Debug.Log("[Playtest] VIEW " + label + ": broken " + baseShare.ToString("0.000") + " cam " + cam.transform.position + " rot " + cam.transform.eulerAngles
                    + " near " + cam.nearClipPlane + " far " + cam.farClipPlane + " clear " + cam.clearFlags + " fov " + cam.fieldOfView);
                if (baseShare < 0.03f) return;
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(cam);
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Bounds b = r.bounds;
                    string path = r.name;
                    for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                    string kind = r.GetType().Name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name + "/" + (r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "?") : "no material") + " layer " + r.gameObject.layer;
                    if (b.Contains(cam.transform.position) || b.size.magnitude > 80f)
                        Debug.Log("[Playtest] VIEW big/around camera: " + path + " " + kind + " bounds " + b);
                    if (!GeometryUtility.TestPlanesAABB(planes, b)) continue;
                    r.enabled = false;
                    float share = BrokenSkyShare(cam);
                    r.enabled = true;
                    if (share >= 0f && share < baseShare - 0.02f)
                        Debug.Log("[Playtest] VIEW CULPRIT " + label + ": " + path + " " + kind + " -> broken " + share.ToString("0.000") + " bounds " + b);
                }
                Debug.Log("[Playtest] VIEW " + label + " done");
            }
            catch (Exception e)
            {
                Debug.Log("[Playtest] VIEW diagnose failed: " + e);
            }
        }

        // ---------- tests (run in name order) ----------

        [Test]
        public void T0_LevelIsInTheBuildList()
        {
            // The Game Over restart reloads build-list entry #0, so the level must be first.
            // (Read from disk because the test runner swaps the live list while it runs.)
            string settings = File.ReadAllText(Path.Combine(Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            int first = settings.IndexOf("path: ", StringComparison.Ordinal);
            Assert.GreaterOrEqual(first, 0, "No scenes in the build list");
            StringAssert.StartsWith("path: " + ScenePath, settings.Substring(first),
                "The level must be the first (index 0) scene in File > Build Profiles");
            StringAssert.Contains("enabled: 1", settings.Substring(Math.Max(0, first - 30), 30),
                "The level is in the build list but unchecked");
        }

        // Touch/mouse steering math (PointerInput.ScreenToGroundDirection). Real touches can't
        // be faked on the build server, so this checks the part that turns "where the finger
        // is" into "which way the frog hops".
        private static Vector3 Steer(Vector2 frog, Vector2 finger, Vector3 camRight, Vector3 camForward)
        {
            MethodInfo m = GameType("PointerInput").GetMethod("ScreenToGroundDirection", BindingFlags.Public | BindingFlags.Static);
            return (Vector3)m.Invoke(null, new object[] { frog, finger, 40f, camRight, camForward });
        }

        [Test]
        public void T0_TouchSteeringPointsTheFrogTheRightWay()
        {
            Vector3 right = Vector3.right;
            Vector3 tilted = new Vector3(0f, -0.7f, 0.7f);   // camera looking down at an angle
            Vector2 frog = new Vector2(500, 400);

            Assert.That(Vector3.Distance(Steer(frog, new Vector2(800, 400), right, tilted), Vector3.right), Is.LessThan(0.01f), "Finger to the right -> hop right");
            Assert.That(Vector3.Distance(Steer(frog, new Vector2(200, 400), right, tilted), Vector3.left), Is.LessThan(0.01f), "Finger to the left -> hop left");
            Assert.That(Vector3.Distance(Steer(frog, new Vector2(500, 700), right, tilted), Vector3.forward), Is.LessThan(0.01f), "Finger up the screen -> hop away from camera");
            Assert.That(Vector3.Distance(Steer(frog, new Vector2(500, 100), right, tilted), Vector3.back), Is.LessThan(0.01f), "Finger down the screen -> hop toward camera");
            Assert.AreEqual(Vector3.zero, Steer(frog, new Vector2(510, 410), right, tilted), "Finger on the frog -> stay put");
            Assert.That(Vector3.Distance(Steer(frog, new Vector2(500, 700), right, Vector3.down), Vector3.forward), Is.LessThan(0.01f), "Straight-down camera still works");

            Vector3 diag = Steer(frog, new Vector2(800, 700), right, tilted);
            Assert.That(diag.magnitude, Is.EqualTo(1f).Within(0.01f), "Direction is always full speed");
            Assert.That(diag.y, Is.EqualTo(0f).Within(0.0001f), "Frog never steers into the sky");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T1_LevelLoadsWithEverythingInIt()
        {
            yield return LoadLevel();

            Assert.AreEqual(1, FindAll("PlayerHealth").Length, "Expected exactly one frog");
            Assert.AreEqual(1, FindAll("BirdMovement").Length, "Expected exactly one bird");
            Assert.IsNotNull(GameObject.FindWithTag("Player"), "Frog isn't tagged Player");
            Assert.IsNotNull(GameObject.FindWithTag("Enemy"), "Bird isn't tagged Enemy");

            int flies = FindAll("FlyPickUp").Length;
            Assert.GreaterOrEqual(flies, 12, "Fly spawner should keep at least 12 flies");
            Assert.AreEqual(0, (int)GetStatic("ScoreCounter", "score"));
            StringAssert.Contains("0 Flies", ScoreText());

            // Before Space is pressed, nothing should be moving yet.
            Assert.IsFalse(((Behaviour)FindOne("BirdMovement")).enabled, "Bird should wait for the game to start");
            Assert.IsFalse(((Behaviour)FindOne("PlayerMovement")).enabled, "Frog should wait for the game to start");

            Debug.Log("[Playtest] Level loaded: frog, bird, " + flies + " flies, score '" + ScoreText()
                      + "', title text '" + GameStateText() + "'");
            yield return Screenshot("01-level-loaded");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T2_StartingTheGameWakesFrogAndBird()
        {
            yield return LoadLevel();
            var bird = (Behaviour)FindOne("BirdMovement");
            Vector3 birdStart = bird.transform.position;

            yield return StartGame();

            Assert.IsTrue(((Behaviour)FindOne("PlayerMovement")).enabled, "Frog controls didn't turn on");
            Assert.IsTrue(bird.enabled, "Bird didn't start moving");

            yield return new WaitForSeconds(2f);
            float moved = Vector3.Distance(birdStart, bird.transform.position);
            Debug.Log("[Playtest] Bird moved " + moved.ToString("0.00") + "m in 2s");
            Assert.Greater(moved, 0.5f, "Bird isn't chasing the frog (pathfinding/NavMesh problem?)");

            yield return Screenshot("02-game-running");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T3_EatingAFlyScoresOnePoint()
        {
            yield return LoadLevel();
            yield return StartGame();

            Component fly = FindOne("FlyPickUp");
            Collider frogCollider = GameObject.FindWithTag("Player").GetComponentInChildren<Collider>();
            Assert.IsNotNull(frogCollider, "Frog has no collider");

            // Deliver the "frog touched fly" event directly, the same message Unity physics sends.
            Vector3 flyWasAt = fly.transform.position;
            fly.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            yield return null;

            Assert.AreEqual(1, (int)GetStatic("ScoreCounter", "score"), "Score should be exactly 1 after one fly");
            // Nov 2026: eaten flies are reused - it either hides, or has already popped up
            // somewhere new as the replacement fly.
            bool gone = fly == null || !fly.gameObject.activeInHierarchy
                        || Vector3.Distance(flyWasAt, fly.transform.position) > 0.5f;
            Assert.IsTrue(gone, "Eaten fly should be removed from where it was");
            StringAssert.Contains("1 Flies", ScoreText());
            Assert.GreaterOrEqual(FindAll("FlyPickUp").Length, 12, "A new fly should spawn to replace it");

            yield return Screenshot("03-ate-a-fly");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T4_BirdCatchesFrogThenLevelRestarts()
        {
            yield return LoadLevel();
            yield return StartGame();

            // Pretend we've already eaten 5 flies, so the restart has a score to reset.
            GameType("ScoreCounter").GetField("score", BindingFlags.Public | BindingFlags.Static).SetValue(null, 5);

            Component health = FindOne("PlayerHealth");
            float waited = 0f;
            // Stand still and let the bird come to us (tests the real chase + collision).
            while ((bool)GetField(health, "alive") && waited < 30f)
            {
                yield return new WaitForSeconds(0.25f);
                waited += 0.25f;
            }
            bool caughtNaturally = !(bool)GetField(health, "alive");
            if (!caughtNaturally)
            {
                // Fallback so the rest of the flow still gets tested.
                Debug.LogWarning("[Playtest] Bird didn't reach the frog within 30s; simulating the catch");
                Collider birdCollider = GameObject.FindWithTag("Enemy").GetComponentInChildren<Collider>();
                health.SendMessage("OnTriggerEnter", birdCollider);
            }
            else
            {
                Debug.Log("[Playtest] Bird caught the frog after " + waited.ToString("0.0") + "s");
            }

            yield return null;
            yield return null;
            Assert.AreEqual("Game Over!", GameStateText(), "Game Over text should show");
            int best = (int)GameType("GameSettings").GetMethod("GetBestScore").Invoke(null, new[] { Enum("Difficulty", "Medium") });
            Assert.AreEqual(5, best, "The 5-fly score should be saved as the best on Medium");
            StringAssert.Contains("New best!", AllVisibleText(), "Game over should celebrate a new best");
            yield return Screenshot("04-game-over");

            // Restart happens after 3 seconds. GameState reloads the level by its build-list
            // number. Unity's test runner temporarily swaps out the build list while tests run,
            // so that reload can't work *inside a test* (the real game is fine - see
            // T0_LevelIsInTheBuildList). In that case, tolerate Unity's "Cannot load scene"
            // error and reload the level ourselves to check a fresh round starts cleanly.
            bool reloadPossibleHere = SceneManager.GetActiveScene().buildIndex >= 0;
            if (!reloadPossibleHere)
            {
                LogAssert.ignoreFailingMessages = true;
            }
            yield return new WaitForSeconds(4f);
            if (!reloadPossibleHere)
            {
                Debug.Log("[Playtest] Restart timer fired after Game Over; test runner hides the build list, so reloading the level manually");
                // Stop GameState retrying the reload every frame, let the last attempt's
                // error flush, and only then go back to failing on errors.
                ((Behaviour)FindOne("GameState")).enabled = false;
                yield return null;
                yield return null;
                yield return LoadLevel();
            }
            for (int i = 0; i < 10; i++) yield return null;
            // Flies spawn at random spots, so one can occasionally bump into the frog right
            // after the restart (a free point!). The score just has to have reset from 5.
            int scoreAfter = (int)GetStatic("ScoreCounter", "score");
            Debug.Log("[Playtest] Score after restart: " + scoreAfter);
            Assert.Less(scoreAfter, 5, "Score should reset after restart");
            Assert.IsTrue((bool)GetField(FindOne("PlayerHealth"), "alive"), "New frog should be alive after restart");
            Assert.AreNotEqual("Game Over!", GameStateText(), "Game Over text should clear after restart");

            Assert.IsTrue(caughtNaturally, "Restart works, but the bird never caught the frog on its own within 30s");
        }

        // ---------- Nov 2026: menus, controls feel, pause, difficulty ----------

        [UnityTest, Timeout(60000)]
        public IEnumerator T5_TitleScreenExplainsBothControlStylesAndDifficulty()
        {
            yield return LoadLevel();
            GameObject title = GameObject.Find("Title Screen");
            Assert.IsNotNull(title, "Title screen should be showing when the level loads");

            string text = AllVisibleText();
            StringAssert.Contains("FROGS-N-LOGS", text);
            StringAssert.Contains("KEYBOARD", text, "Title should explain keyboard controls");
            StringAssert.Contains("TOUCH & MOUSE", text, "Title should explain touch/mouse controls");
            yield return Screenshot("05-title-screen");

            // Picking Easy on the title screen saves it.
            FindButton("Easy").onClick.Invoke();
            yield return null;
            Assert.AreEqual(Enum("Difficulty", "Easy"), GetStaticProp("GameSettings", "Difficulty"));

            // Play starts the round and hides the title.
            FindButton("PLAY").onClick.Invoke();
            yield return null;
            Assert.IsTrue(((Behaviour)FindOne("PlayerMovement")).enabled, "Play button should start the game");
            Assert.IsNull(GameObject.Find("Title Screen"), "Title should hide once the game starts");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T6_FrogRespondsInstantlyAndStopsWhenReleased()
        {
            yield return LoadLevel();
            yield return StartGame();
            Component frog = FindOne("PlayerMovement");
            Transform t = frog.transform;

            // Keep the bird out of this one so it can't catch the frog mid-measurement.
            Behaviour birdBrain = (Behaviour)FindOne("BirdMovement");
            birdBrain.enabled = false;
            birdBrain.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;

            // Hold "right" for a quarter of a second.
            Vector3 start = t.position;
            SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)Vector3.right);
            yield return new WaitForSeconds(0.25f);
            float movedWhileHeld = Vector3.Distance(start, t.position);

            // Let go: the frog should stop almost straight away (no finishing the hop).
            SetStaticField("PlayerMovement", "TestMoveOverride", null);
            yield return new WaitForSeconds(0.15f);
            Vector3 released = t.position;
            yield return new WaitForSeconds(0.25f);
            float driftAfterStop = Vector3.Distance(released, t.position);

            Debug.Log("[Playtest] Frog moved " + movedWhileHeld.ToString("0.00") + "m in 0.25s held, then drifted "
                      + driftAfterStop.ToString("0.00") + "m after letting go");
            Assert.Greater(movedWhileHeld, 0.5f, "Frog should get moving within a quarter second");
            Assert.Less(driftAfterStop, 0.1f, "Frog should stop when the key is released");

            // For tuning: how fast was the 2017 hop-driven movement? (logged only)
            SetStaticField("PlayerMovement", "ClassicRootMotion", true);
            SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)Vector3.left);
            Vector3 classicStart = t.position;
            yield return new WaitForSeconds(2f);
            float classicSpeed = Vector3.Distance(classicStart, t.position) / 2f;
            Debug.Log("[Playtest] 2017 hop speed for comparison: " + classicSpeed.ToString("0.00") + " m/s");
            Debug.Log("::notice::2017 hop speed " + classicSpeed.ToString("0.00") + " m/s; new steady speed held 0.25s moved " + movedWhileHeld.ToString("0.00") + " m");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T7_PauseFreezesEverythingAndResumes()
        {
            yield return LoadLevel();
            yield return StartGame();
            yield return new WaitForSeconds(0.5f);

            object ui = GetStaticProp("FrogsUI", "Instance");
            Assert.IsNotNull(ui, "Menus didn't load");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            Assert.AreEqual(0f, Time.timeScale, "Pausing should freeze the game");
            StringAssert.Contains("Paused", AllVisibleText());

            Transform bird = FindOne("BirdMovement").transform;
            Vector3 frozen = bird.position;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Less(Vector3.Distance(frozen, bird.position), 0.01f, "Bird should not move while paused");

            // Every settings tab opens without errors.
            foreach (string tab in new[] { "Sound", "Graphics", "Controls", "Game" })
            {
                FindButton(tab).onClick.Invoke();
                yield return null;
            }
            FindButton("Graphics").onClick.Invoke();
            yield return null;
            yield return Screenshot("06-pause-menu");

            FindButton("Resume").onClick.Invoke();
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "Resume should unfreeze the game");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T8_DifficultyChangesTheBirdAndTheFlies()
        {
            SetStaticProp("GameSettings", "Difficulty", Enum("Difficulty", "Hard"));
            yield return LoadLevel();
            yield return StartGame();
            yield return new WaitForSeconds(0.3f);

            var agent = FindOne("BirdMovement").GetComponent<UnityEngine.AI.NavMeshAgent>();
            float hardSpeed = agent.speed;
            int hardFlies = FindAll("FlyPickUp").Length;

            SetStaticProp("GameSettings", "Difficulty", Enum("Difficulty", "Easy"));
            yield return null;
            yield return null;
            float easySpeed = agent.speed;
            Debug.Log("[Playtest] Bird speed Hard " + hardSpeed.ToString("0.00") + " vs Easy " + easySpeed.ToString("0.00")
                      + "; flies on Hard: " + hardFlies);
            Assert.Greater(hardSpeed, easySpeed * 1.5f, "Hard bird should be much faster than Easy");
            Assert.Less(hardFlies, 12, "Hard should have fewer flies than the classic 12");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T9_SettingsAreRememberedAndApplied()
        {
            yield return LoadLevel();
            SetStaticProp("GameSettings", "MusicOn", false);
            SetStaticProp("GameSettings", "EffectsVolume", 0.5f);
            SetStaticProp("GameSettings", "Filter", Enum("ScreenFilterMode", "Night"));
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Low"));
            yield return null;

            // Saved...
            Assert.AreEqual(false, GetStaticProp("GameSettings", "MusicOn"));
            Assert.AreEqual(0.5f, (float)GetStaticProp("GameSettings", "EffectsVolume"), 0.001f);
            // ...and applied: music sources silent, filter on the camera, Low graphics active.
            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                bool music = (bool)GameType("AudioManager").GetMethod("IsMusic").Invoke(null, new object[] { source });
                if (music) Assert.AreEqual(0f, source.volume, 0.001f, "Music should be muted: " + source.name);
            }
            // Nov 2026 (URP): filters are a renderer feature now, not a camera component.
            object mode = GetStaticProp("GameSettings", "Filter");
            int pass = (int)GameType("ScreenFilter").GetMethod("PassFor").Invoke(null, new[] { mode });
            Assert.AreNotEqual(-1, pass, "Night filter should pick a shader pass");
            Assert.IsNotNull(Resources.Load<Shader>("FrogsFilters"), "Filter shader missing");
            Debug.Log("[Playtest] Filter feature installed: " + GetStaticProp("FrogsFilterFeature", "IsInstalled"));
            Assert.AreEqual(Enum("GraphicsTier", "Low"), GetStaticProp("GraphicsManager", "ActiveTier"));
            yield return Screenshot("07-night-filter-low");

            // Changing a key binding sticks (and arrows still work as a backup).
            GameType("KeyBindings").GetMethod("Set").Invoke(null, new object[] { "up", KeyCode.I });
            Assert.AreEqual(KeyCode.I, GameType("KeyBindings").GetMethod("Get").Invoke(null, new object[] { "up" }));
        }

        // ---------- Nov 2026 round 2: levels, hazards, power-ups ----------

        [UnityTest, Timeout(90000)]
        public IEnumerator T10_FlyGoalsUnlockTheSwampAndNightWithTheirHazards()
        {
            yield return LoadLevel();
            yield return StartGame();
            // Keep the bird still so it can't end the run while we look around.
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;

            object levels = GetStaticProp("LevelManager", "Instance");
            Assert.IsNotNull(levels, "Level manager didn't load");
            Func<int> level = () => (int)levels.GetType().GetProperty("Level").GetValue(levels);
            Assert.AreEqual(1, level(), "Should start on Level 1 (The Pond)");
            StringAssert.Contains("Level 1", AllVisibleText(), "HUD should show the level");

            // Medium: 10 flies opens the Swamp.
            SetStaticField("ScoreCounter", "score", 10);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(2, level(), "10 flies should move us to the Swamp");
            Assert.IsTrue(RenderSettings.fog, "The Swamp should be foggy");
            Assert.IsNotNull(GameObject.Find("Snake"), "A snake should appear in the Swamp");
            Assert.IsNotNull(GameObject.Find("Drifting Log"), "Logs should drift through the Swamp");
            yield return Screenshot("08-the-swamp");

            // 24 flies: Night, and the bird is faster.
            SetStaticField("ScoreCounter", "score", 24);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(3, level(), "24 flies should bring on the Night");
            Assert.GreaterOrEqual((float)GetStatic("BirdMovement", "SpeedMultiplier"), 1.15f, "The bird should be faster at night");
            yield return Screenshot("09-night");
        }

        private static Component SpawnPowerUp(string type)
        {
            Component spawner = FindOne("PowerUpSpawner");
            MethodInfo spawn = spawner.GetType().GetMethod("Spawn");
            var go = (GameObject)spawn.Invoke(spawner, new[] { Enum("PowerUpType", type) });
            Assert.IsNotNull(go, "Couldn't place a " + type);
            Component pickup = go.GetComponentInChildren(GameType("PowerUpPickup"));
            Assert.IsNotNull(pickup, type + " has no pickup");
            return pickup;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T11_PowerUpsGoldenFlySpeedBoostAndShield()
        {
            yield return LoadLevel();
            yield return StartGame();
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;
            Collider frogCollider = GameObject.FindWithTag("Player").GetComponentInChildren<Collider>();

            // Golden fly: +5.
            Component golden = SpawnPowerUp("GoldenFly");
            yield return null;
            yield return Screenshot("10-golden-fly");
            int before = (int)GetStatic("ScoreCounter", "score");
            golden.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            Assert.AreEqual(before + 5, (int)GetStatic("ScoreCounter", "score"), "Golden fly should be worth 5");

            // Speed boost: faster frog for a few seconds.
            Component orb = SpawnPowerUp("SpeedBoost");
            orb.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            yield return null;
            Assert.Greater((float)GetStatic("PlayerMovement", "SpeedMultiplier"), 1.5f, "Speed boost should speed the frog up");

            // Shield: the next catch pops the shield instead of ending the game.
            Component pad = SpawnPowerUp("Shield");
            pad.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            Assert.IsTrue((bool)GetStatic("FrogEffects", "ShieldActive"), "Shield should be up");

            Component health = FindOne("PlayerHealth");
            Collider birdCollider = GameObject.FindWithTag("Enemy").GetComponentInChildren<Collider>();
            health.SendMessage("OnTriggerEnter", birdCollider);
            yield return null;
            Assert.IsTrue((bool)GetField(health, "alive"), "Shield should save the frog");
            Assert.IsFalse((bool)GetStatic("FrogEffects", "ShieldActive"), "Shield should be used up");
            Assert.IsTrue((bool)GetStaticProp("BirdMovement", "IsStunned"), "The bird should be dizzy after hitting the shield");
        }

        // ---------- Nov 2026 round 3: shop, laser, looks, achievements ----------

        private static bool Buy(string id)
        {
            return (bool)GameType("Shop").GetMethod("TryBuy").Invoke(null, new object[] { id });
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T12_ShopUpgradesWork()
        {
            yield return LoadLevel();
            yield return StartGame();
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            Collider frogCollider = GameObject.FindWithTag("Player").GetComponentInChildren<Collider>();

            // Eating flies fills the wallet.
            Component fly = FindOne("FlyPickUp");
            fly.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            yield return null;
            Assert.GreaterOrEqual((int)GetStaticProp("Shop", "Wallet"), 1, "Eating a fly should add to the fly wallet");

            // Can't buy what you can't afford...
            Assert.IsFalse(Buy("double"), "Shouldn't be able to buy Double flies with 1 fly");
            // ...but with a full wallet everything works.
            PlayerPrefs.SetInt("FNL.wallet", 2000);
            Assert.IsTrue(Buy("speed"), "Buy Strong legs");
            Assert.IsTrue(Buy("magnet") && Buy("magnet") && Buy("magnet"), "Buy all 3 magnet levels");
            Assert.IsTrue(Buy("double"), "Buy Double flies");
            Assert.IsTrue(Buy("laser"), "Buy Laser eyes");
            Assert.IsTrue(Buy("skin.gold"), "Buy Golden frog");
            Assert.IsTrue(Buy("hat.crown"), "Buy Crown");
            yield return null;
            yield return null;

            Assert.Greater((float)GetStatic("PlayerMovement", "SpeedMultiplier"), 1.05f, "Strong legs should speed the frog up");
            Assert.IsNotNull(GameObject.Find("Frog Hat"), "The crown should be on the frog");

            // Golden frog really turns gold on the cartoon model (recolour, not just a tint).
            GameObject newFrog = GameObject.Find("Frog (new model)");
            if (newFrog != null)
            {
                var block = new MaterialPropertyBlock();
                newFrog.transform.Find("Rig/Body").GetComponent<Renderer>().GetPropertyBlock(block); // (not the hat)
                Color recolor = block.GetColor("_Recolor");
                Assert.AreEqual(1f, recolor.a, 0.01f, "The golden skin should recolour the frog");
                Assert.Greater(recolor.r, recolor.b + 0.3f, "...in gold");
            }

            // Double flies: next fly is worth 2.
            int before = (int)GetStatic("ScoreCounter", "score");
            Component another = FindOne("FlyPickUp");
            another.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            Assert.AreEqual(before + 2, (int)GetStatic("ScoreCounter", "score"), "Double flies should give 2 per fly");

            // Fly magnet: a fly 5 m away drifts closer.
            Component magnetFly = FindOne("FlyPickUp");
            Transform frog = GameObject.FindWithTag("Player").transform;
            magnetFly.transform.position = frog.position + new Vector3(5f, 0.8f, 0f);
            float startDistance = Vector3.Distance(Flat(magnetFly.transform.position), Flat(frog.position));
            yield return new WaitForSeconds(0.6f);
            float endDistance = magnetFly == null || !magnetFly.gameObject.activeInHierarchy ? 0f
                : Vector3.Distance(Flat(magnetFly.transform.position), Flat(frog.position));
            Assert.Less(endDistance, startDistance - 0.5f, "Fly magnet should pull nearby flies in");

            // Laser eyes: zap the bird when it's in range.
            bird.transform.position = frog.position + new Vector3(0f, 0f, 8f);
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(bird.transform.position);
            object director = GetStaticProp("GameDirector", "Instance");
            bool hit = (bool)director.GetType().GetMethod("FireLaser").Invoke(director, null);
            yield return null;
            Assert.IsTrue(hit, "Laser should hit a bird 8 m away");
            Assert.IsTrue((bool)GetStaticProp("BirdMovement", "IsStunned"), "Zapped bird should be dizzy");
            yield return Screenshot("11-shop-upgrades-zap");

            Assert.IsTrue((bool)GameType("Achievements").GetMethod("Has").Invoke(null, new object[] { "shopper" }), "Buying should unlock Shopper");
            Assert.IsTrue((bool)GameType("Achievements").GetMethod("Has").Invoke(null, new object[] { "first" }), "Eating a fly should unlock First bite");
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        [UnityTest, Timeout(60000)]
        public IEnumerator T13_ShopTabShowsInThePauseMenu()
        {
            PlayerPrefs.SetInt("FNL.wallet", 75);
            yield return LoadLevel();
            yield return StartGame();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            FindButton("Shop").onClick.Invoke();
            yield return null;
            string text = AllVisibleText();
            StringAssert.Contains("Fly wallet: 75", text);
            StringAssert.Contains("Laser eyes", text);
            StringAssert.Contains("Top hat", text);
            yield return Screenshot("12-shop");
            FindButton("Resume").onClick.Invoke();
        }

        // ---------- Nov 2026: real clicks (found in the live test) ----------

        // A pretend mouse that reports "no mouse and no touchscreen", like some browsers do,
        // and clicks wherever we tell it to.
        private class FakeBrowserMouse : BaseInput
        {
            public Vector2 position;
            public bool down, up, held;
            public override bool mousePresent { get { return false; } }
            public override bool touchSupported { get { return false; } }
            public override int touchCount { get { return 0; } }
            public override Vector2 mousePosition { get { return position; } }
            public override Vector2 mouseScrollDelta { get { return Vector2.zero; } }
            public override bool GetMouseButtonDown(int button) { return button == 0 && down; }
            public override bool GetMouseButtonUp(int button) { return button == 0 && up; }
            public override bool GetMouseButton(int button) { return button == 0 && held; }
            public override float GetAxisRaw(string axisName) { return 0f; }
            public override bool GetButtonDown(string buttonName) { return false; }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T14_ClickingPlayReallyWorks()
        {
            yield return LoadLevel();
            Button play = FindButton("PLAY");
            var module = Object.FindFirstObjectByType<StandaloneInputModule>();
            Assert.IsNotNull(module, "No input module for the menus");
            var mouse = module.gameObject.AddComponent<FakeBrowserMouse>();
            module.inputOverride = mouse;

            // Aim at the middle of the Play button (the menus draw straight onto the screen).
            Vector3[] corners = new Vector3[4];
            play.GetComponent<RectTransform>().GetWorldCorners(corners);
            mouse.position = (corners[0] + corners[2]) * 0.5f;
            yield return null;

            mouse.down = true; mouse.held = true;
            yield return null;
            mouse.down = false; mouse.up = true; mouse.held = false;
            yield return null;
            mouse.up = false;
            yield return null;

            module.inputOverride = null;
            Assert.IsTrue(((Behaviour)FindOne("PlayerMovement")).enabled, "A real click on Play should start the game");
        }

        // ---------- Nov 2026 round 3: URP, new models, music, credits ----------

        [UnityTest, Timeout(60000)]
        public IEnumerator T15_NewCartoonModelsReplaceTheOldOnes()
        {
            yield return LoadLevel();
            yield return null;
            GameObject frog = GameObject.Find("Frog (new model)");
            GameObject eagle = GameObject.Find("Eagle (new model)");
            Assert.IsNotNull(frog, "The new cartoon frog should be in the level");
            Assert.IsNotNull(eagle, "The new cartoon eagle should be in the level");
            Assert.IsNotNull(frog.GetComponent(GameType("StorybookFrog")), "The frog should hop and blink (Dec 2026: the storybook frog)");
            Assert.IsNotNull(eagle.GetComponent(GameType("StoryBird")), "The eagle should flap (Dec 2026: the storybook eagle)");
            Assert.IsNotNull(Object.FindFirstObjectByType(GameType("SceneDressing")), "Trees and plants should be added");
            Assert.IsNotNull(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline, "URP should be the active pipeline");
            yield return StartGame();
            yield return new WaitForSeconds(1f);
            yield return Screenshot("13-new-models");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T16_NewSoundsAndMusicAreThere()
        {
            yield return LoadLevel();
            foreach (string name in new[] { "Ribbit1", "Croak", "FlyEat", "PowerUp", "Click", "LevelUp", "GameOver", "Win", "Zap", "ShieldPop", "Crickets",
                "Hop", "Land", "Glide", "Note", "Bark", "Meow", "Awoo", "Hoot", "Snore", "Growl", "Slurp", "Pearl", "Fwump", "Drain", "Sprinkler", "LampOn", "Popcorn", "BalloonPop", "Creak", "Star", "Turn",
                "Rain", "Stream", "Drips", "Underwater", "Birds", "Breeze", "Crowd" })
            {
                Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + name), "Missing sound " + name);
            }
            foreach (string track in new[] { "Title", "Pond", "Swamp", "Night", "Lake", "Autumn", "Winter", "Owl", "River", "Backyard", "Street", "Desert", "Treetops", "Cave", "UnderPond", "Turtle", "Fair", "Credits" })
            {
                Assert.IsTrue(File.Exists(Path.Combine(Application.streamingAssetsPath, "Music/" + track + ".mp3")), "Missing music " + track);
            }
            object director = GetStaticProp("AudioDirector", "Instance");
            Assert.IsNotNull(director, "The music player should start with the game");

            // The title tune plays, and comes round again without a gap.
            Type audio = GameType("AudioDirector");
            for (float until = Time.realtimeSinceStartup + 20f; (string)audio.GetProperty("CurrentTrack").GetValue(director) != "Title" && Time.realtimeSinceStartup < until;) yield return null;
            Assert.AreEqual("Title", (string)audio.GetProperty("CurrentTrack").GetValue(director), "The title tune should be playing");
            audio.GetMethod("SkipToLoop").Invoke(director, null);
            for (float until = Time.realtimeSinceStartup + 12f; (int)audio.GetProperty("LoopsPlayed").GetValue(director) < 1 && Time.realtimeSinceStartup < until;) yield return null;
            Assert.GreaterOrEqual((int)audio.GetProperty("LoopsPlayed").GetValue(director), 1, "The tune should come round again");
            Assert.IsFalse(((Component)director).GetComponents<AudioSource>().Any(s => s.loop && s.isPlaying && s.clip != null && s.clip.name == "Title"), "Only the game brings it round again, or two copies would play at once");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T17_BeatingTheGreatOwlRollsTheCredits()
        {
            yield return LoadLevel();
            yield return StartGame();
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;

            // Nov 2026 round 5: six levels; the last one ends with the Great Owl.
            object levels = GetStaticProp("LevelManager", "Instance");
            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { 6 });
            yield return null;
            int start = (int)levels.GetType().GetProperty("LevelStartScore").GetValue(levels);
            int goal = (int)GameType("LevelManager").GetMethod("FinalGoal").Invoke(null, new[] { GetStaticProp("GameSettings", "Difficulty") });
            SetStaticField("ScoreCounter", "score", start + goal);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue((bool)levels.GetType().GetProperty("BossActive").GetValue(levels), "The Great Owl should arrive");
            object boss = GetStaticProp("BossOwl", "Active");
            Assert.IsNotNull(boss, "The Great Owl should be hunting");
            Assert.IsNotNull(GameObject.Find("The Great Owl"), "...and be in the sky");
            // Keep the frog safe while we watch the first dive.
            SetStaticField("FrogEffects", "InvulnerableUntil", Time.time + 30f);
            float until = Time.time + 5f;
            while (Time.time < until && GameObject.Find("Owl Dive") == null) yield return null;
            Assert.IsNotNull(GameObject.Find("Owl Dive"), "The owl should dive (a red ring warns you)");
            yield return Screenshot("20-great-owl");

            boss.GetType().GetMethod("Survive").Invoke(boss, null);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue((bool)levels.GetType().GetProperty("HasFinished").GetValue(levels), "Surviving the owl should finish the game");
            Component ui = FindOne("FrogsUI");
            Assert.IsTrue((bool)ui.GetType().GetProperty("CreditsShowing").GetValue(ui), "Credits should roll");
            string text = AllVisibleText();
            StringAssert.Contains("Hop Along Home", text, "Music should be credited");
            StringAssert.Contains("Quaternius", text, "Models should be credited");
            yield return Screenshot("14-credits");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T18_FrameRateSettingCapsTheGame()
        {
            yield return LoadLevel();
            SetStaticProp("GameSettings", "FrameRate", Enum("FrameRateCap", "Fps30"));
            yield return null;
            Assert.AreEqual(30, Application.targetFrameRate, "30 should cap the game at 30 FPS");
            SetStaticProp("GameSettings", "FrameRate", Enum("FrameRateCap", "Fps60"));
            yield return null;
            Assert.AreEqual(60, Application.targetFrameRate, "60 should cap the game at 60 FPS");
            SetStaticProp("GameSettings", "FrameRate", Enum("FrameRateCap", "MatchScreen"));
            yield return null;
            Assert.AreNotEqual(30, Application.targetFrameRate, "Match screen should lift the cap");
            Assert.AreNotEqual(60, Application.targetFrameRate, "Match screen should lift the cap");
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, ((Component)FindOne("PlayerMovement")).GetComponent<Rigidbody>().interpolation,
                "The frog should glide smoothly between physics steps");
            Assert.IsNotNull(Object.FindFirstObjectByType(GameType("SafeAreaFitter")), "Menus should stay clear of phone notches");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T19_EverythingFitsOnAPhoneHeldUpright()
        {
            yield return LoadLevel();
            Type layout = GameType("ScreenLayout");
            FieldInfo testAspect = layout.GetField("TestAspect", BindingFlags.Public | BindingFlags.Static);
            float landscapeFov = Camera.main.fieldOfView;
            try
            {
                // An iPhone held upright is about 390 x 844 points.
                testAspect.SetValue(null, (float?)(390f / 844f));
                yield return null;
                yield return null;
                Assert.AreEqual(true, layout.GetProperty("IsPortrait").GetValue(null), "Should know it's portrait");
                var scaler = GameObject.Find("Frogs UI Canvas").GetComponent<CanvasScaler>();
                Assert.AreEqual(new Vector2(720f, 1280f), scaler.referenceResolution, "Menus should use the portrait layout");
                Assert.Greater(Camera.main.fieldOfView, landscapeFov + 5f, "The view should widen so you can see the sides");
                // Every menu card fits inside the screen once fitted (checked before the
                // screenshot, which briefly changes the canvas size).
                yield return null;
                foreach (Component fit in Object.FindObjectsByType(GameType("FitToParent"), FindObjectsInactive.Exclude, FindObjectsSortMode.None).Cast<Component>())
                {
                    var rt = (RectTransform)fit.transform;
                    var parent = (RectTransform)rt.parent;
                    float w = rt.rect.width * rt.localScale.x, h = rt.rect.height * rt.localScale.y;
                    Assert.LessOrEqual(w, parent.rect.width + 1f, fit.name + " is too wide for the screen");
                    Assert.LessOrEqual(h, parent.rect.height + 1f, fit.name + " is too tall for the screen");
                }
                yield return PortraitScreenshot("15-portrait-title");
                yield return null;
                yield return null;

                yield return StartGame();
                yield return new WaitForSeconds(1f);
                // Dec 2026: the level text stays clear of the pause button and the fly sign.
                RectTransform hudRoot = GameObject.Find("HUD").GetComponent<RectTransform>();
                Rect level = On(hudRoot, "Level"), sign = On(hudRoot, "Fly Sign"), status = On(hudRoot, "Status");
                Assert.IsFalse(level.Overlaps(sign), "The level text runs into the fly sign: " + level + " / " + sign);
                Assert.IsFalse(level.Overlaps(status), "The level text runs into the status line: " + level + " / " + status);
                yield return PortraitScreenshot("16-portrait-playing");
            }
            finally
            {
                testAspect.SetValue(null, null);
            }
            yield return null;
            yield return null;
            object[] fovArgs = { layout.GetProperty("Aspect").GetValue(null), 0f };
            Assert.AreEqual((float)layout.GetMethod("CameraFov").Invoke(null, fovArgs), Camera.main.fieldOfView, 0.5f, "Back to the landscape view");
        }

        // ---------- Nov 2026 round 4: bigger pond, mini map, helper, cheats, combos ----------

        [UnityTest, Timeout(90000)]
        public IEnumerator T20_ThePondGrowsEachLevel()
        {
            yield return LoadLevel();
            yield return StartGame();
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;

            Type area = GameType("PlayArea");
            Func<float> half = () => (float)area.GetProperty("HalfSize").GetValue(null);
            Assert.AreEqual(30f, half(), 0.1f, "The Pond is the original 60 x 60 m");
            Assert.IsTrue((bool)area.GetProperty("BuildingDone").GetValue(null), "The bird's walking map should be built");

            object levels = GetStaticProp("LevelManager", "Instance");
            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { 2 });
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(39f, half(), 0.2f, "The Swamp opens up to 78 x 78 m");
            UnityEngine.AI.NavMeshHit hit;
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(new Vector3(35f, 2f, 0f), out hit, 3f, UnityEngine.AI.NavMesh.AllAreas),
                "The bird should be able to walk into the new Swamp ring");
            GameObject wall = GameObject.Find("Wall 3");
            if (wall != null) Assert.AreEqual(39f, Mathf.Abs(wall.transform.position.x), 0.3f, "Walls should move out");
            Assert.Greater((int)GameType("FlySpawner").GetProperty("FlyMinimum").GetValue(FindOne("FlySpawner")), 12, "A bigger pond gets more flies");

            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { 3 });
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(47f, half(), 0.2f, "Night opens up to 94 x 94 m");
            yield return Screenshot("17-big-night-pond");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T21_MiniMapShowsWhatsAroundYou()
        {
            yield return LoadLevel();
            yield return StartGame();
            yield return new WaitForSeconds(1f);
            Component map = FindOne("MiniMap");
            Assert.IsNotNull(map, "There should be a mini map");
            int dots = (int)GameType("MiniMap").GetProperty("VisibleDots").GetValue(null);
            int flies = (int)GameType("FlySpawner").GetField("totalFlies").GetValue(null);
            Assert.GreaterOrEqual(dots, flies, "Every fly (plus you and the bird) should be a dot");
            yield return Screenshot("18-mini-map");

            // Flies off: fewer dots. Map off: none.
            SetStaticProp("GameSettings", "MapFlies", false);
            yield return null; yield return null;
            Assert.Less((int)GameType("MiniMap").GetProperty("VisibleDots").GetValue(null), dots, "Hiding flies should hide their dots");
            SetStaticProp("GameSettings", "MiniMap", false);
            yield return null; yield return null;
            Assert.AreEqual(0, (int)GameType("MiniMap").GetProperty("VisibleDots").GetValue(null), "The map can be turned off");
            SetStaticProp("GameSettings", "MiniMap", true);
            SetStaticProp("GameSettings", "MapFlies", true);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T22_HelperBuddyChasesTheBirdAway()
        {
            PlayerPrefs.SetInt("FNL.helperOn", 1);
            yield return LoadLevelKeepingHelper();
            yield return StartGame();
            yield return new WaitForSeconds(0.5f);
            Component helper = FindOne("HelperBuddy");
            Assert.IsNotNull(helper, "The helper buddy should come along");
            Assert.IsNotNull(helper.GetComponentInChildren(GameType("StorybookDog")), "The buddy should be animated");

            // Put the bird close to the frog: the buddy should dash at it and leave it dizzy.
            GameObject frog = GameObject.FindWithTag("Player");
            Component bird = FindOne("BirdMovement");
            var agent = bird.GetComponent<UnityEngine.AI.NavMeshAgent>();
            // Start it outside the guard zone so it flies in, like in a real round.
            agent.Warp(frog.transform.position + new Vector3(9f, 0f, 0f));
            float until = Time.time + 8f;
            while (Time.time < until && !(bool)GameType("BirdMovement").GetProperty("IsStunned").GetValue(null))
                yield return null;
            Assert.IsTrue((bool)GameType("BirdMovement").GetProperty("IsStunned").GetValue(null), "The buddy should chase the bird off");
            Assert.AreEqual(1, (int)GameType("HelperBuddy").GetProperty("ChasesThisRound").GetValue(null));
            Assert.IsTrue(frog.activeInHierarchy, "The frog should still be safe");
            yield return Screenshot("19-helper-buddy");

            // Turning it off sends the buddy home.
            SetStaticProp("GameSettings", "HelperOn", false);
            yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType(GameType("HelperBuddy"), FindObjectsSortMode.None).Length, "Helper off = no buddy");
            PlayerPrefs.SetInt("FNL.helperOn", 0);
        }

        // Dec 2026: the first-time tutorial and tips would talk over the older tests; T51 turns
        // them back on.
        private static void SkipTutorialAndTips()
        {
            PlayerPrefs.SetInt("FNL.tutorial", 1);
            PlayerPrefs.SetInt("FNL.tips", 0);
        }

        private static IEnumerator LoadLevelKeepingHelper()
        {
            PlayerPrefs.SetInt("FNL.cheats", 0);
            SkipTutorialAndTips();
            PlayerPrefs.SetString("FNL.daily.done", DateTime.Now.ToString("yyyyMMdd"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("_Scenes");
#endif
            for (int i = 0; i < 10; i++) yield return null;
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T23_CheatsUnlockEverythingAndSuperFrogCantBeCaught()
        {
            yield return LoadLevel();
            Type cheats = GameType("Cheats");
            Type shop = GameType("Shop");
            int walletBefore = (int)shop.GetProperty("Wallet").GetValue(null);
            cheats.GetProperty("Enabled").SetValue(null, true);
            cheats.GetMethod("UnlockEverything").Invoke(null, null);
            cheats.GetMethod("AddFlies").Invoke(null, new object[] { 1000 });
            Assert.AreEqual(walletBefore + 1000, (int)shop.GetProperty("Wallet").GetValue(null), "+1000 flies");
            Assert.IsTrue((bool)shop.GetMethod("Owns").Invoke(null, new object[] { "laser" }), "Unlock everything gives the laser");
            Assert.IsTrue((bool)shop.GetMethod("Owns").Invoke(null, new object[] { "helper.wolf" }), "...and every helper");
            cheats.GetMethod("UnlockAllAchievements").Invoke(null, null);
            Type ach = GameType("Achievements");
            Assert.AreEqual(((string[][])ach.GetField("All").GetValue(null)).Length, (int)ach.GetProperty("Count").GetValue(null), "All achievements");

            cheats.GetProperty("SuperFrog").SetValue(null, true);
            yield return StartGame();
            yield return null;
            Assert.GreaterOrEqual((float)GetStatic("PlayerMovement", "SpeedMultiplier"), 1.6f, "Super frog is faster");

            // Let the bird reach the frog: it should bounce off.
            GameObject frog = GameObject.FindWithTag("Player");
            Component bird = FindOne("BirdMovement");
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(frog.transform.position + new Vector3(1.2f, 0f, 0f));
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(frog.activeInHierarchy, "Super frog can't be caught");

            // (Super frog's giant magnet may already have eaten its way to the next level.)
            object levels = GetStaticProp("LevelManager", "Instance");
            int levelBefore = (int)levels.GetType().GetProperty("Level").GetValue(levels);
            Assert.IsTrue((bool)cheats.GetMethod("SkipLevel").Invoke(null, null), "Skip level");
            Assert.AreEqual(levelBefore + 1, (int)levels.GetType().GetProperty("Level").GetValue(levels), "Skip level goes up one");
            Assert.IsTrue((bool)cheats.GetProperty("AffectsScore").GetValue(null), "Best scores pause while Super frog is on");

            cheats.GetProperty("Enabled").SetValue(null, false);
            Assert.IsFalse((bool)cheats.GetProperty("SuperFrog").GetValue(null), "Turning cheats off turns Super frog off");
            // Put the shop back how the other tests expect it.
            foreach (object item in (Array)shop.GetField("Items").GetValue(null))
                PlayerPrefs.DeleteKey("FNL.shop." + item.GetType().GetField("id").GetValue(item));
            PlayerPrefs.DeleteKey("FNL.wallet");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T24_QuickFliesMakeACombo()
        {
            yield return LoadLevel();
            yield return StartGame();
            yield return null;
            // Three flies in quick succession: x3 combo = 1 bonus fly.
            int start = (int)GetStatic("ScoreCounter", "score");
            for (int i = 1; i <= 3; i++)
            {
                SetStaticField("ScoreCounter", "score", (int)GetStatic("ScoreCounter", "score") + 1);
                yield return null;
                yield return new WaitForSeconds(0.3f);
            }
            Assert.AreEqual(start + 4, (int)GetStatic("ScoreCounter", "score"), "x3 combo should add a bonus fly");
            Assert.IsNotNull(GameType("DailyChallenge").GetProperty("Goal").GetValue(null), "There's a daily challenge");
        }

        // ---------- Nov 2026 round 5: three new levels, tongue, dodge, stars, bees, hiding, rain ----------

        private static void KeepFrogSafe(float seconds)
        {
            SetStaticField("FrogEffects", "InvulnerableUntil", Time.time + seconds);
            Behaviour bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            var agent = bird.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = true; // (he's away for some of Chapter 2)
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T25_NewLevelsTransformThePond()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(120f);
            object levels = GetStaticProp("LevelManager", "Instance");
            MethodInfo go = levels.GetType().GetMethod("GoToLevel");
            Type biome = GameType("Biome");
            Terrain terrain = Terrain.activeTerrain;

            go.Invoke(levels, new object[] { 4 });
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(4, (int)biome.GetProperty("Current").GetValue(null), "Lily Pad Lake's world should be in");
            Assert.Greater(Object.FindObjectsByType(GameType("LilyPad"), FindObjectsSortMode.None).Length, 5, "There should be lily pads");
            if (terrain != null) StringAssert.Contains("Ground", terrain.materialTemplate.name, "The lake has its own high-res ground");
            yield return Screenshot("21-lily-pad-lake");

            go.Invoke(levels, new object[] { 5 });
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(5, (int)biome.GetProperty("Current").GetValue(null), "Autumn Woods' world should be in");
            Assert.Greater(Object.FindObjectsByType(GameType("LeafPile"), FindObjectsSortMode.None).Length, 5, "There should be leaf piles");
            Assert.Greater(Object.FindObjectsByType(GameType("BouncePad"), FindObjectsSortMode.None).Length, 2, "There should be giant mushrooms");
            Assert.Less(Object.FindObjectsByType(GameType("LilyPad"), FindObjectsSortMode.None).Length, 1, "The lily pads should be gone");
            float until = Time.time + 3f;
            while (Time.time < until && GetStaticProp("GroundHunter", "Active") == null) yield return null;
            Assert.IsNotNull(GetStaticProp("GroundHunter", "Active"), "A fox should be hunting in the woods");
            yield return Screenshot("22-autumn-woods");

            go.Invoke(levels, new object[] { 6 });
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(6, (int)biome.GetProperty("Current").GetValue(null), "The Winter Freeze should be in");
            Assert.Greater(Object.FindObjectsByType(GameType("ThinIce"), FindObjectsSortMode.None).Length, 3, "There should be thin ice");
            Assert.IsNotNull(GameObject.Find("Snowfall"), "It should be snowing");
            Assert.IsNull(GetStaticProp("GroundHunter", "Active"), "The fox stays in the woods");
            yield return Screenshot("23-winter-freeze");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T26_TongueFlickCatchesAFlyFromAfar()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(60f);
            yield return null;
            GameObject frog = GameObject.FindWithTag("Player");
            // Move one fly 3 m away (out of reach of the frog's body, inside the tongue's reach).
            var flies = (System.Collections.IList)GameType("FlySpawner").GetField("ActiveFlies").GetValue(null);
            Assert.Greater(flies.Count, 0, "There should be flies");
            var fly = (GameObject)flies[0];
            fly.transform.position = frog.transform.position + new Vector3(3f, 1.2f, 0f);
            yield return null;
            int before = (int)GetStatic("ScoreCounter", "score");
            object tongue = GetStaticProp("FrogTongue", "Instance");
            Assert.IsNotNull(tongue, "The frog should have a tongue");
            Assert.IsTrue((bool)tongue.GetType().GetMethod("Flick").Invoke(tongue, null), "A fly 3 m away should be in reach");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater((int)GetStatic("ScoreCounter", "score"), before, "The tongue should catch the fly");
            Assert.IsNotNull(GameObject.Find("Frog Tongue"), "...and you should see the tongue");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T27_DodgeHopLeapsOutOfTheWay()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(0f);
            SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
            yield return new WaitForSeconds(0.5f);
            GameObject frog = GameObject.FindWithTag("Player");
            Vector3 start = frog.transform.position;
            Component move = FindOne("PlayerMovement");
            Assert.IsTrue((bool)move.GetType().GetMethod("Dodge").Invoke(move, null), "Dodge hop should work");
            Assert.Greater((float)GetStatic("FrogEffects", "InvulnerableUntil"), Time.time, "You can't be caught mid-leap");
            yield return new WaitForSeconds(0.35f);
            float moved = Vector3.Distance(Flat(frog.transform.position), Flat(start));
            Assert.Greater(moved, 2.5f, "A dodge hop should leap a few metres (moved " + moved.ToString("0.0") + ")");
            Assert.IsFalse((bool)move.GetType().GetMethod("Dodge").Invoke(move, null), "...and then need to recharge");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T28_LevelSelectStartsAtAReachedLevelAndStarsAreSaved()
        {
            PlayerPrefs.SetInt("FNL.reached.Medium", 4);
            PlayerPrefs.SetInt("FNL.start.Medium", 4);
            yield return LoadLevel();
            PlayerPrefs.SetInt("FNL.reached.Medium", 4);
            PlayerPrefs.SetInt("FNL.start.Medium", 4);
            StringAssert.Contains("Lake", AllVisibleText(), "The title screen should offer the levels you've reached");
            yield return StartGame();
            KeepFrogSafe(30f);
            yield return new WaitForSeconds(0.5f);
            object levels = GetStaticProp("LevelManager", "Instance");
            Assert.AreEqual(4, (int)levels.GetType().GetProperty("Level").GetValue(levels), "The run should start at Lily Pad Lake");

            Type progress = GameType("LevelProgress");
            int stars = (int)progress.GetMethod("Complete").Invoke(null, new object[] { 2, 10f, 10 });
            Assert.AreEqual(2, stars, "A quick finish (under par) earns 2 stars");
            Assert.AreEqual(2, (int)progress.GetMethod("Stars").Invoke(null, new object[] { 2 }), "Stars are saved");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T29_DragonfliesAreWorthMoreAndBeesSting()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(60f);
            yield return null;
            Collider frogCollider = GameObject.FindWithTag("Player").GetComponentInChildren<Collider>();
            Type kindType = GameType("FlyKind");
            Type kinds = kindType.GetNestedType("Type");

            Component fly = FindOne("FlyPickUp");
            Component kind = fly.GetComponentInParent(kindType);
            Assert.IsNotNull(kind, "Every fly should have a kind");
            kindType.GetMethod("Set").Invoke(kind, new[] { System.Enum.Parse(kinds, "Dragonfly") });
            // (Check before eating: an eaten fly is reused straight away as a new fly.)
            Assert.AreEqual(3, (int)kindType.GetProperty("Points").GetValue(kind), "A dragonfly is worth 3");
            int before = (int)GetStatic("ScoreCounter", "score");
            fly.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            // (A real fly can drift into the frog at the same moment, so allow for one extra.)
            Assert.GreaterOrEqual((int)GetStatic("ScoreCounter", "score"), before + 3, "Eating a dragonfly adds 3");

            SetStaticField("ScoreCounter", "score", 5);
            yield return null;
            int beforeBee = (int)GetStatic("ScoreCounter", "score");
            Component bee = FindOne("FlyPickUp");
            kindType.GetMethod("Set").Invoke(bee.GetComponentInParent(kindType), new[] { System.Enum.Parse(kinds, "Bee") });
            bee.SendMessage("OnTriggerEnter", frogCollider);
            yield return null;
            Assert.Less((int)GetStatic("ScoreCounter", "score"), beforeBee, "A bee sting costs flies");
            Assert.Greater((float)GetStatic("FlyKind", "StungUntil"), Time.time, "...and slows you down");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T30_HidingInTheReedsAndRainstorms()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(60f);
            yield return null;
            // The reeds nearest the middle (inside the Pond's walls).
            Component spot = null;
            foreach (Component c in Object.FindObjectsByType(GameType("HidingSpot"), FindObjectsSortMode.None).Cast<Component>())
                if (spot == null || Flat(c.transform.position).magnitude < Flat(spot.transform.position).magnitude) spot = c;
            Assert.IsNotNull(spot, "There should be reeds to hide in");
            GameObject frog = GameObject.FindWithTag("Player");
            Vector3 p = spot.transform.position;
            frog.GetComponent<Rigidbody>().position = new Vector3(p.x, frog.transform.position.y, p.z);
            frog.transform.position = new Vector3(p.x, frog.transform.position.y, p.z);
            float until = Time.time + 2f;
            while (Time.time < until && !(bool)GetStaticProp("HidingSpot", "FrogHidden")) yield return null;
            Assert.IsTrue((bool)GetStaticProp("HidingSpot", "FrogHidden"), "Keeping still in the reeds should hide you");

            object weather = GetStaticProp("Weather", "Instance");
            weather.GetType().GetMethod("StartStorm").Invoke(weather, new object[] { 5f });
            yield return null;
            Assert.IsTrue((bool)GetStaticProp("Weather", "Raining"), "A storm should start");
            Assert.Greater((float)GetStaticProp("Weather", "FlyFactor"), 1f, "Rain brings more flies");
            Assert.Greater((float)GetStaticProp("Weather", "BirdFactor"), 1f, "...and a restless bird");
        }
            // ---------- Nov 2026 round 6: clock mode ----------

        [UnityTest, Timeout(120000)]
        public IEnumerator T31_ClockModePlaysItselfAndShowsTheTime()
        {
            yield return LoadLevel();
            Type clock = GameType("ClockMode");
            FieldInfo testNow = clock.GetField("TestNow", BindingFlags.Public | BindingFlags.Static);
            FieldInfo active = clock.GetField("Active", BindingFlags.Public | BindingFlags.Static);
            try
            {
                // A November afternoon: Autumn Woods.
                testNow.SetValue(null, (DateTime?)new DateTime(2026, 11, 11, 14, 5, 0));
                int wallet = (int)GetStaticProp("Shop", "Wallet");
                FindButton("Clock").onClick.Invoke();
                yield return null;
                yield return null;
                Assert.IsTrue((bool)active.GetValue(null), "Clock mode should be on");
                Assert.IsTrue((bool)FindOne("GameState").GetType().GetProperty("IsPlaying").GetValue(FindOne("GameState")), "The frog should be up and playing");
                string text = AllVisibleText();
                StringAssert.Contains("2:05", text, "The time should show");
                StringAssert.Contains("PM", text, "12-hour clock by default");
                StringAssert.Contains("Wednesday, November 11", text, "The date should show");
                Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Any(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text == "II"), "No game buttons over the clock");
                Assert.IsFalse(Object.FindObjectsByType(GameType("ScoreCounter"), FindObjectsSortMode.None).Cast<Component>()
                    .Any(c => c.GetComponent<Graphic>() != null && c.GetComponent<Graphic>().enabled), "No score over the clock");

                yield return new WaitForSeconds(3f);
                object levels = GetStaticProp("LevelManager", "Instance");
                Assert.AreEqual(5, (int)levels.GetType().GetProperty("Level").GetValue(levels), "November afternoons are Autumn Woods");
                Assert.AreEqual(5, (int)GameType("Biome").GetProperty("Current").GetValue(null), "...with the autumn world in");

                // The frog plays by itself.
                GameObject frog = GameObject.FindWithTag("Player");
                Vector3 start = frog.transform.position;
                yield return new WaitForSeconds(4f);
                Assert.Greater(Flat(frog.transform.position - start).magnitude, 1f, "The frog should hop around on its own");

                // ...and can't lose.
                Component health = frog.GetComponent(GameType("PlayerHealth"));
                health.GetType().GetMethod("Catch").Invoke(health, new object[] { null });
                yield return null;
                Assert.IsTrue((bool)GetField(health, "alive"), "The clock never ends");

                // Nothing in clock mode counts.
                SetStaticField("ScoreCounter", "score", (int)GetStatic("ScoreCounter", "score") + 5);
                yield return null;
                yield return null;
                Assert.AreEqual(wallet, (int)GetStaticProp("Shop", "Wallet"), "Clock mode earns no flies");
                Assert.AreEqual(1, (int)GetStaticProp("LevelProgress", "Highest"), "Clock mode unlocks no levels");
                yield return Screenshot("24-clock-mode");
                yield return PortraitScreenshot("25-clock-portrait");
                yield return null;
                yield return null;

                // Late evening: the pond turns to Night, and the 24-hour setting works.
                testNow.SetValue(null, (DateTime?)new DateTime(2026, 11, 11, 22, 30, 0));
                object pilot = GetStaticProp("ClockPilot", "Instance");
                pilot.GetType().GetMethod("FollowTheRealTime").Invoke(pilot, new object[] { true });
                SetStaticProp("GameSettings", "Clock24h", true);
                yield return new WaitForSeconds(3f);
                Assert.AreEqual(3, (int)levels.GetType().GetProperty("Level").GetValue(levels), "After dark it's Night");
                StringAssert.Contains("22:30", AllVisibleText(), "24-hour time");
                yield return Screenshot("26-clock-night");

                // Tap for the options, then leave.
                GameObject.Find("Clock Tap Area").GetComponent<Button>().onClick.Invoke();
                yield return null;
                FindButton("Size: Medium").onClick.Invoke();
                yield return null;
                Assert.AreEqual(2, (int)GetStaticProp("GameSettings", "ClockSize"), "Size cycles to Large");
                FindButton("Exit clock").onClick.Invoke();
                for (int i = 0; i < 20; i++) yield return null;
                Assert.IsFalse((bool)active.GetValue(null), "Clock mode should be off");
                Assert.IsNotNull(FindButton("PLAY"), "Back at the title screen");
                Assert.AreEqual(1f, AudioListener.volume, 0.01f, "Sound back on");
            }
            finally
            {
                testNow.SetValue(null, null);
                active.SetValue(null, false);
                AudioListener.volume = 1f;
            }
        }

        [Test]
        public void T32_ClockModeFollowsTheTimeOfDayAndSeason()
        {
            MethodInfo levelFor = GameType("ClockMode").GetMethod("LevelFor");
            Func<int, int, int> at = (month, hour) => (int)levelFor.Invoke(null, new object[] { new DateTime(2026, month, 10, hour, 0, 0) });
            Assert.AreEqual(3, at(7, 23), "Night after dark");
            Assert.AreEqual(3, at(1, 4), "Night before dawn");
            Assert.AreEqual(2, at(7, 19), "The Swamp at dusk");
            Assert.AreEqual(6, at(1, 12), "Winter days are snowy");
            Assert.AreEqual(4, at(4, 12), "Spring days are on the lake");
            Assert.AreEqual(1, at(7, 12), "Summer days at the pond");
            Assert.AreEqual(5, at(10, 12), "Autumn days in the woods");
        }
            [UnityTest, Timeout(60000)]
        public IEnumerator T33_EveryLevelHasHighResGround()
        {
            yield return LoadLevel();
            Terrain terrain = Terrain.activeTerrain;
            Assert.IsNotNull(terrain, "The pond should have ground");
            StringAssert.Contains("Ground_Pond", terrain.materialTemplate.name, "The Pond has its high-res grass");
            Texture ground = terrain.materialTemplate.GetTexture("_BaseMap");
            Assert.IsNotNull(ground, "The ground should have a texture");
            Assert.GreaterOrEqual(ground.width, 2048, "The ground should be at least 2K (4K in the desktop apps)");
            Debug.Log("[Playtest] Pond ground is " + ground.width + " px");

            yield return StartGame();
            KeepFrogSafe(60f);
            object levels = GetStaticProp("LevelManager", "Instance");
            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { 2 });
            yield return new WaitForSeconds(2f);
            StringAssert.Contains("Ground_Swamp", terrain.materialTemplate.name, "The Swamp has mossy ground");
            yield return Screenshot("27-hd-swamp");
            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { 3 });
            yield return new WaitForSeconds(2f);
            StringAssert.Contains("Ground_Pond", terrain.materialTemplate.name, "Night is the Pond by moonlight");
        }
        // ---------- Nov 2026: Apple TV ----------

        private static string FocusedLabel()
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            var go = (GameObject)ui.GetType().GetProperty("Focused").GetValue(ui);
            if (go == null) return null;
            Text t = go.GetComponentInChildren<Text>();
            return t != null ? t.text : go.name;
        }

        private static bool TvMove(float x, float y)
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            return (bool)ui.GetType().GetMethod("FocusMove").Invoke(ui, new object[] { new Vector2(x, y) });
        }

        private static void TvClick()
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("FocusSubmit").Invoke(ui, null);
        }

        private static bool TvBack()
        {
            object ui = GetStaticProp("FrogsUI", "Instance");
            return (bool)ui.GetType().GetMethod("FocusBack").Invoke(ui, null);
        }

        private static bool ButtonShowing(string label)
        {
            return Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Any(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text == label);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T34_AppleTVRemoteDrivesEveryMenu()
        {
            SetStaticField("KeyBindings", "PretendTV", true);
            yield return LoadLevel();
            yield return null;

            // The title screen explains the remote, and PLAY is highlighted to start with.
            StringAssert.Contains("SIRI REMOTE", AllVisibleText(), "Title shows the remote's controls");
            StringAssert.DoesNotContain("KEYBOARD", AllVisibleText(), "...not the keyboard's");
            Assert.AreEqual("PLAY", FocusedLabel(), "PLAY is highlighted first");
            Assert.IsTrue(GameObject.Find("Focus Ring").activeInHierarchy, "The gold highlight shows");

            // Swipe right to Settings and back, then up through the level select to difficulty.
            Assert.IsTrue(TvMove(1f, 0f), "Swiping right moves the highlight");
            Assert.AreEqual("Settings", FocusedLabel());
            Assert.IsTrue(TvMove(-1f, 0f), "...and left again");
            Assert.AreEqual("PLAY", FocusedLabel());
            Assert.IsTrue(TvMove(0f, 1f), "Swiping up from PLAY goes up into the level select");
            StringAssert.Contains("Pond", FocusedLabel(), "Up from PLAY reaches level 1");
            Assert.IsTrue(TvMove(0f, 1f), "...up to the two chapters");
            StringAssert.Contains("Chapter", FocusedLabel(), "The chapter tabs");
            Assert.IsTrue(TvMove(0f, 1f), "...and up again to difficulty");
            Assert.IsTrue(new[] { "Easy", "Medium", "Hard" }.Contains(FocusedLabel()), "Difficulty row, got " + FocusedLabel());
            TvMove(1f, 0f); TvMove(1f, 0f); // all the way right: Hard
            Assert.AreEqual("Hard", FocusedLabel());
            TvClick();
            yield return null;
            Assert.AreEqual("Hard", GetStaticProp("GameSettings", "Difficulty").ToString(), "Clicking picks Hard");
            yield return Screenshot("28-apple-tv-title");

            // Back down to the buttons and open Settings.
            for (int i = 0; i < 4 && FocusedLabel() != "Settings" && FocusedLabel() != "PLAY" && FocusedLabel() != "Credits" && FocusedLabel() != "Clock"; i++) TvMove(0f, -1f);
            while (FocusedLabel() != "Settings" && TvMove(-1f, 0f)) { }
            if (FocusedLabel() != "Settings") TvMove(1f, 0f);
            Assert.AreEqual("Settings", FocusedLabel(), "Back on the Settings button");
            TvClick();
            yield return null;
            yield return null;
            Assert.IsTrue(ButtonShowing("Back"), "The settings menu opened");
            Assert.AreEqual("Back", FocusedLabel(), "Back is highlighted in the menu");
            // Controls is there for the controller picture (no keyboard keys on a TV).
            Assert.IsTrue(ButtonShowing("Controls"), "Controls tab (controller picture) on a TV");

            // Up into the tabs and over to Sound; the slider moves with left/right.
            string[] tabNames = { "Shop", "Sound", "Graphics", "Controls", "Extras", "Cheats", "Game", "Help" };
            for (int i = 0; i < 20 && !tabNames.Contains(FocusedLabel()); i++)
            {
                if (!TvMove(0f, 1f)) break;
            }
            Assert.IsTrue(tabNames.Contains(FocusedLabel()), "Up reaches the tabs, got " + FocusedLabel());
            while (TvMove(-1f, 0f)) { }
            Assert.AreEqual("Shop", FocusedLabel(), "Shop is the first tab");
            TvMove(1f, 0f);
            Assert.AreEqual("Sound", FocusedLabel());
            TvClick();
            yield return null;
            yield return null;
            object ui = GetStaticProp("FrogsUI", "Instance");
            Slider slider = null;
            for (int i = 0; i < 3 && slider == null; i++)
            {
                Assert.IsTrue(TvMove(0f, -1f), "Down into the Sound tab");
                var focusedGo = (GameObject)ui.GetType().GetProperty("Focused").GetValue(ui);
                slider = focusedGo.GetComponent<Slider>();
            }
            Assert.IsNotNull(slider, "The first thing in Sound is the volume slider");
            float before = slider.value;
            TvMove(-1f, 0f);
            yield return null;
            Assert.Less(slider.value, before, "Left turns it down");
            yield return Screenshot("29-apple-tv-menu");

            // Menu / Back closes the menu and the highlight goes back to Settings.
            Assert.IsTrue(TvBack(), "Back closes the menu");
            yield return null;
            yield return null;
            Assert.IsFalse(ButtonShowing("Back"), "Menu closed");
            Assert.AreEqual("Settings", FocusedLabel(), "Highlight remembered");
            Assert.IsFalse(TvBack(), "Back on the title screen is left to Apple TV (home screen)");

            // Play: no touch buttons on a TV.
            TvMove(-1f, 0f);
            Assert.AreEqual("PLAY", FocusedLabel());
            TvClick();
            yield return null;
            yield return null;
            Assert.IsTrue((bool)FindOne("GameState").GetType().GetProperty("IsPlaying").GetValue(FindOne("GameState")), "Clicking PLAY starts");
            foreach (string touchButton in new[] { "II", "DODGE", "TONGUE", "ZAP" })
            {
                Assert.IsFalse(ButtonShowing(touchButton), touchButton + " button shouldn't show on a TV");
            }
            Assert.IsNull(FocusedLabel(), "No highlight while playing");

            // The fly counter mustn't hide behind the mini map (it did on the Apple TV simulator).
            yield return new WaitForSecondsRealtime(0.5f);
            GameObject map = GameObject.Find("Mini Map");
            Component counter = FindOne("ScoreCounter");
            if (map != null && map.GetComponent<Image>().enabled && counter != null)
            {
                Rect a = ScreenRectOf((RectTransform)map.transform), b = ScreenRectOf((RectTransform)counter.transform);
                // On a TV the text sits in the box's bottom-right corner; measure just the text.
                Text t = counter.GetComponent<Text>();
                if (t != null)
                {
                    Rect box = ((RectTransform)counter.transform).rect;
                    float sx = b.width / Mathf.Max(1f, box.width), sy = b.height / Mathf.Max(1f, box.height);
                    b = Rect.MinMaxRect(b.xMax - t.preferredWidth * sx, b.yMin, b.xMax, b.yMin + t.preferredHeight * sy);
                }
                Assert.IsFalse(a.Overlaps(b), "Fly counter " + b + " overlaps the mini map " + a);
            }
        }

        private static Rect ScreenRectOf(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 lo = RectTransformUtility.WorldToScreenPoint(cam, c[0]), hi = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator T35_AppleTVLaserZapsByItself()
        {
            SetStaticField("KeyBindings", "PretendTV", true);
            PlayerPrefs.SetInt("FNL.shop.laser", 1);
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(20f);
            yield return new WaitForSeconds(1f);
            Transform frog = GameObject.FindWithTag("Player").transform;
            Component bird = FindOne("BirdMovement");
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(frog.position + new Vector3(0f, 0f, 6f));
            float until = Time.time + 3f;
            while (Time.time < until && !(bool)GetStaticProp("BirdMovement", "IsStunned")) yield return null;
            Assert.IsTrue((bool)GetStaticProp("BirdMovement", "IsStunned"), "Laser eyes zap a close bird by themselves with the remote");

            // In the menus, the Siri Remote's Menu button pauses, and Back resumes.
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            yield return null;
            Assert.AreEqual("Resume", FocusedLabel(), "Paused with Resume highlighted");
            Assert.IsTrue(TvBack(), "Back resumes");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Game running again");
        }

        // Nov 2026: Bluetooth / USB controllers on every version, read through Unity's Input System.
        [UnityTest, Timeout(90000)]
        public IEnumerator T36_ControllerPlaysTheWholeGame()
        {
            yield return LoadLevel();
            Assert.AreEqual("None", ShownControllerKind(), "No controller to begin with");

            var pad = PlugIn<XInputController>();
            yield return null;
            yield return null;
            string text = AllVisibleText();
            StringAssert.Contains("Xbox controller connected", text, "A toast says which controller was found");
            StringAssert.Contains("XBOX CONTROLLER", text, "The title screen explains the controller");
            StringAssert.Contains("Tongue:  A", text);

            // A starts a round.
            yield return Tap(pad, pad.buttonSouth);
            for (int i = 0; i < 5 && !IsPlaying(); i++) yield return null;
            Assert.IsTrue(IsPlaying(), "The bottom button (A) starts a round");

            // The left stick steers.
            PadStick(pad, new Vector2(1f, 0f));
            yield return null;
            yield return null;
            var move = (Vector3)GameType("KeyBindings").GetMethod("KeyboardMove").Invoke(null, null);
            Assert.Greater(move.x, 0.5f, "Stick right hops right");
            PadStick(pad, Vector2.zero);
            yield return null;

            // Menu pauses, B goes back to the game.
            yield return Tap(pad, pad.startButton);
            Assert.IsTrue(MenuOpen(), "Start / Menu pauses");
            Assert.AreEqual(0f, Time.timeScale, 0.01f, "Paused");
            yield return Tap(pad, pad.buttonEast);
            Assert.IsFalse(MenuOpen(), "B closes the pause menu");
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Game running again");

            // Switching the controller off mid-round pauses the game.
            Unplug(pad);
            yield return null;
            yield return null;
            Assert.IsTrue(MenuOpen(), "Losing the controller pauses");
            StringAssert.Contains("Controller disconnected", AllVisibleText());
            Assert.AreEqual("None", ShownControllerKind(), "Back to no controller");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T37_ControlsPageShowsTheConnectedController()
        {
            yield return LoadLevel();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });
            yield return null;
            yield return null;

            StringAssert.Contains("CONTROLLERS", AllVisibleText(), "Heading with no controller");
            StringAssert.Contains("Bluetooth", AllVisibleText(), "How to connect one");
            yield return Screenshot("30-controller-none");

            // Each kind: the right name, the right button names, a picture.
            var kinds = new (Func<InputDevice> plug, string kind, string heading, string tongue, string dodge, string jump, string shot)[]
            {
                (() => PlugIn<XInputController>(), "Xbox", "XBOX CONTROLLER CONNECTED", "A", "B", "X", "31-controller-xbox"),
                (() => PlugIn<DualShock4GamepadHID>(), "PlayStation", "PLAYSTATION CONTROLLER CONNECTED", "Cross", "Circle", "Square", "32-controller-playstation"),
                (() => PlugIn<SwitchProControllerHID>(), "Switch", "SWITCH CONTROLLER CONNECTED", "B", "A", "Y", "33-controller-switch"),
                (() => PlugIn<Gamepad>(), "Generic", "GAME CONTROLLER CONNECTED", "A", "B", "X", "34-controller-other"),
            };
            foreach (var k in kinds)
            {
                InputDevice pad = k.plug();
                yield return null;
                yield return null;
                Assert.AreEqual(k.kind, ShownControllerKind(), "Detected " + pad.GetType().Name);
                string text = AllVisibleText();
                StringAssert.Contains(k.heading, text);
                Assert.AreEqual(k.tongue, PadLabel("tongue"), k.kind + " tongue button");
                Assert.AreEqual(k.dodge, PadLabel("dodge"), k.kind + " dodge button");
                Assert.AreEqual(k.jump, PadLabel("jump"), k.kind + " jump button");
                yield return Screenshot(k.shot);
                Unplug(pad);
                yield return null;
                yield return null;
            }
            Assert.AreEqual("None", ShownControllerKind(), "Unplugged: back to the 'no controller' page");
            Assert.IsTrue(MenuOpen(), "Unplugging outside a round leaves the menu open");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator T38_ControllerDrivesTheMenus()
        {
            yield return LoadLevel();
            var pad = PlugIn<DualShock4GamepadHID>();
            yield return null;

            // Pushing the stick on the title screen brings up the gold highlight on PLAY.
            PadStick(pad, new Vector2(0f, -1f));
            yield return null;
            yield return null;
            PadStick(pad, Vector2.zero);
            yield return null;
            Assert.IsNotNull(FocusedLabel(), "The highlight appears");
            while (FocusedLabel() != "Settings" && TvMove(1f, 0f)) { }
            while (FocusedLabel() != "Settings" && TvMove(-1f, 0f)) { }
            Assert.AreEqual("Settings", FocusedLabel());

            // Cross presses the highlighted button, Circle goes back.
            yield return Tap(pad, pad.buttonSouth);
            Assert.IsTrue(MenuOpen(), "Cross opened Settings");
            Assert.IsFalse(IsPlaying(), "...without starting a round");
            yield return Tap(pad, pad.buttonEast);
            Assert.IsFalse(MenuOpen(), "Circle closed it");
            Assert.AreEqual("Settings", FocusedLabel(), "Highlight back on Settings");
        }

        // Nov 2026: rumble, and changing which controller button does what.
        [UnityTest, Timeout(90000)]
        public IEnumerator T39_ControllerRumbleAndButtonChanges()
        {
            yield return LoadLevel();
            var pad = PlugIn<XInputController>();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });
            yield return null;
            Assert.AreEqual("A", PadLabel("tongue"));
            Assert.AreEqual("Y, LB or RB", PadLabel("laser"));

            // Tongue: press its button, then RB on the controller.
            GameObject.Find("Pad tongue").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual("tongue", ui.GetType().GetProperty("PadCapturingAction").GetValue(ui), "Waiting for a button");
            Assert.AreEqual("Press a button...", PadLabel("tongue"));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(pad, pad.rightShoulder);
            Assert.IsNull(ui.GetType().GetProperty("PadCapturingAction").GetValue(ui), "Done waiting");
            Assert.AreEqual("RB", PadLabel("tongue"), "Tongue is on RB now");
            Assert.AreEqual("Y or LB", PadLabel("laser"), "...so the laser gave RB up");
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(t => t.text.Contains("Tongue:  RB")), "The title's how-to-play follows");
            yield return Screenshot("35-controller-buttons-changed");

            FindButton("Reset buttons").onClick.Invoke();
            yield return null;
            Assert.AreEqual("A", PadLabel("tongue"), "Reset puts A back");
            Assert.AreEqual("Y, LB or RB", PadLabel("laser"));

            // Rumble: eating a fly gives a little buzz, unless it's switched off.
            Call(ui, "CloseMenu");
            yield return StartGame();
            yield return null;
            int before = (int)GetStaticProp("Controllers", "RumbleCount");
            Type score = GameType("ScoreCounter");
            FieldInfo scoreField = score.GetField("score", BindingFlags.Public | BindingFlags.Static);
            scoreField.SetValue(null, (int)scoreField.GetValue(null) + 1);
            yield return null;
            yield return null;
            Assert.Greater((int)GetStaticProp("Controllers", "RumbleCount"), before, "A fly makes the controller buzz");

            SetStaticProp("GameSettings", "Rumble", false);
            before = (int)GetStaticProp("Controllers", "RumbleCount");
            scoreField.SetValue(null, (int)scoreField.GetValue(null) + 1);
            yield return null;
            yield return null;
            Assert.AreEqual(before, (int)GetStaticProp("Controllers", "RumbleCount"), "No buzz with rumble off");
        }

        // Nov 2026: bigger text, high contrast and a calmer screen.
        [UnityTest, Timeout(90000)]
        public IEnumerator T40_AccessibilityOptions()
        {
            yield return LoadLevel();
            Text tagline = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).First(t => t.text.StartsWith("Eat the flies."));
            int normal = tagline.fontSize;

            SetStaticProp("GameSettings", "TextSize", 2);
            yield return null;
            Assert.Greater(tagline.fontSize, normal, "Title text grows");
            Assert.LessOrEqual(tagline.fontSize, Mathf.RoundToInt(normal * 1.1f), "...a little, so the title still fits");
            yield return Screenshot("36-text-largest-title");

            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Graphics" });
            yield return null;
            Text heading = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).First(t => t.text == "ACCESSIBILITY");
            Assert.AreEqual(25, heading.fontSize, "Menu text is 1.4x with Largest");
            yield return null; // labels fit themselves once they're on screen
            foreach (string tab in new[] { "Graphics", "Controls", "Cheats" })
            {
                Text label = FindButton(tab).GetComponentInChildren<Text>();
                Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width, tab + " tab label fits its button");
            }
            yield return Screenshot("37-text-largest-menu");

            SetStaticProp("GameSettings", "TextSize", 0);
            yield return null;
            Assert.AreEqual(normal, tagline.fontSize, "Back to normal");
            Assert.AreEqual(18, heading.fontSize);

            // High contrast: rings around flies and under dangers while playing. A picture just
            // before switching it on, to compare.
            Call(ui, "CloseMenu");
            yield return StartGame();
            yield return new WaitForSeconds(3f); // let the pond finish building before the picture
            yield return Screenshot("38a-before-high-contrast");
            SetStaticProp("GameSettings", "HighContrast", true);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater((int)GetStaticProp("HighContrastMarkers", "FliesMarked"), 0, "Flies get gold rings");
            Assert.Greater((int)GetStaticProp("HighContrastMarkers", "DangersMarked"), 0, "The bird gets a red ring");
            yield return Screenshot("38-high-contrast");

            // Calmer screen: no shake.
            SetStaticProp("GameSettings", "ReduceMotion", true);
            Component director = FindOne("GameDirector");
            director.GetType().GetMethod("Shake").Invoke(director, new object[] { 1f });
            Assert.IsNull(GetField(director, "shakeCamera"), "No camera shake with a calmer screen");
        }

        // Nov 2026: save codes carry progress to another device.
        [UnityTest, Timeout(60000)]
        public IEnumerator T41_SaveCodeMovesProgress()
        {
            yield return LoadLevel();
            // "Device A": some progress.
            PlayerPrefs.SetInt("FNL.wallet", 123);
            PlayerPrefs.SetInt("FNL.best.1", 40);
            PlayerPrefs.SetInt("FNL.reached.Medium", 4);
            PlayerPrefs.SetInt("FNL.stars2.Medium", 3);
            PlayerPrefs.SetInt("FNL.shop.speed", 2);
            PlayerPrefs.SetInt("FNL.shop.skin.gold", 1);
            PlayerPrefs.SetString("FNL.skin", "skin.gold");
            PlayerPrefs.SetInt("FNL.ach.first", 1);
            PlayerPrefs.Save();

            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Game" });
            yield return null;
            FindButton("Copy save code").onClick.Invoke();
            yield return null;
            string code = (string)ui.GetType().GetProperty("ShownSaveCode").GetValue(ui);
            StringAssert.StartsWith("FROG-", code, "A save code shows");
            Assert.Less(code.Length, 160, "Short enough to type");
            yield return Screenshot("39-save-code");

            // "Device B": a fresh game, but with a fuller wallet of its own.
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt("FNL.wallet", 500);
            PlayerPrefs.SetInt("FNL.best.1", 10);
            PlayerPrefs.Save();

            MethodInfo load = ui.GetType().GetMethod("LoadSaveCode", new[] { typeof(string) });
            string typo = code.Substring(0, 12) + (code[12] == 'A' ? 'B' : 'A') + code.Substring(13);
            Assert.IsFalse((bool)load.Invoke(ui, new object[] { typo }), "A typo is caught");
            Assert.AreEqual(10, PlayerPrefs.GetInt("FNL.best.1"), "...and changes nothing");

            Assert.IsTrue((bool)load.Invoke(ui, new object[] { code.ToLowerInvariant() }), "The code loads (any letter case)");
            Assert.AreEqual(500, PlayerPrefs.GetInt("FNL.wallet"), "Keeps the bigger wallet");
            Assert.AreEqual(40, PlayerPrefs.GetInt("FNL.best.1"), "Brings the better best score");
            Assert.AreEqual(4, PlayerPrefs.GetInt("FNL.reached.Medium"), "Levels reached come along");
            Assert.AreEqual(3, PlayerPrefs.GetInt("FNL.stars2.Medium"), "Stars come along");
            Assert.AreEqual(2, PlayerPrefs.GetInt("FNL.shop.speed"), "Shop upgrades come along");
            Assert.AreEqual("skin.gold", PlayerPrefs.GetString("FNL.skin"), "The golden frog is worn");
            Assert.AreEqual(1, PlayerPrefs.GetInt("FNL.ach.first"), "Achievements come along");
        }

        // Nov 2026: the controller picture in your controller's colours, per kind of controller.
        [UnityTest, Timeout(90000)]
        public IEnumerator T42_ControllerColours()
        {
            yield return LoadLevel();
            var ps = PlugIn<DualShock4GamepadHID>();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });
            yield return null;
            Func<Color[]> shown = () => (Color[])ui.GetType().GetProperty("ShownPadColours").GetValue(ui);

            GameObject.Find("Swatch red").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.Greater(shown()[0].r, 0.7f, "Red picked: the sides are red");
            Assert.Less(shown()[0].g, 0.3f);
            Assert.Less(shown()[1].r, 0.2f, "...with a black middle");
            yield return Screenshot("40-controller-colour-red");

            // Custom: a different colour for each side.
            GameObject.Find("Swatch custom").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNotNull(GameObject.Find("Custom Colours"), "The custom palettes show");
            Assert.Greater(shown()[0].r, 0.7f, "Custom starts from the colours you had");
            GameObject.Find("Swatch chip 0 13").GetComponent<Button>().onClick.Invoke(); // left: light blue
            GameObject.Find("Swatch chip 2 9").GetComponent<Button>().onClick.Invoke();  // right: gold
            yield return null;
            Assert.Greater(shown()[0].b, 0.8f, "Left side light blue");
            Assert.Greater(shown()[2].r, 0.75f, "Right side gold");
            Assert.Less(shown()[2].b, 0.4f);
            yield return Screenshot("41-controller-colour-custom");

            // A Switch controller keeps its own colour (the default pond green to start with).
            Unplug(ps);
            var sw = PlugIn<SwitchProControllerHID>();
            yield return null;
            yield return null;
            Assert.AreEqual("Switch", ShownControllerKind());
            Assert.Less(shown()[0].r, 0.4f, "Switch controller: still pond green");
            Assert.Greater(shown()[0].g, shown()[0].r);
            Unplug(sw);
            PlugIn<DualShock4GamepadHID>();
            yield return null;
            yield return null;
            Assert.Greater(shown()[0].b, 0.8f, "The PlayStation controller's custom colours were remembered");
        }

        // Nov 2026: jump, no recharge. Clears ground hunters; the bird can still grab you.
        [UnityTest, Timeout(90000)]
        public IEnumerator T43_JumpHasNoCooldownAndClearsGroundHunters()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(0f);
            yield return new WaitForSeconds(0.5f);
            Component move = FindOne("PlayerMovement");
            MethodInfo jump = move.GetType().GetMethod("Jump");
            Func<bool> airborne = () => (bool)GetStaticProp("PlayerMovement", "Airborne");

            Assert.IsTrue((bool)jump.Invoke(move, null), "The frog jumps");
            Assert.IsTrue(airborne(), "...and is in the air");
            Assert.IsFalse((bool)jump.Invoke(move, null), "No double jump while in the air");
            yield return new WaitForSeconds(0.25f);
            float lift = (float)GetStaticProp("PlayerMovement", "JumpLift");
            Assert.Greater(lift, 1f, "Near the top of the jump the frog is over a metre up (" + lift.ToString("0.00") + ")");
            yield return Screenshot("44-jump");
            yield return new WaitForSeconds(0.45f);
            Assert.IsFalse(airborne(), "Landed");
            Assert.IsTrue((bool)jump.Invoke(move, null), "No cooldown: jump again straight away");
            yield return new WaitForSeconds(0.65f);

            // The controller's left button (X) jumps too.
            var pad = PlugIn<XInputController>();
            yield return null;
            int count = (int)GetStaticProp("PlayerMovement", "JumpCount");
            yield return Tap(pad, pad.buttonWest);
            Assert.Greater((int)GetStaticProp("PlayerMovement", "JumpCount"), count, "X jumps");
            Assert.IsNotNull(GameObject.Find("Jump Button"), "Touch screens get a JUMP button");
            yield return new WaitForSeconds(0.65f);

            // A snake-like ground hunter passes under a jumping frog...
            GameObject frog = GameObject.FindWithTag("Player");
            Component health = frog.GetComponent(GameType("PlayerHealth"));
            var snake = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snake.name = "Test Ground Hunter";
            snake.tag = "Enemy";
            Collider snakeCollider = snake.GetComponent<Collider>();
            snakeCollider.isTrigger = true;
            MethodInfo enter = health.GetType().GetMethod("OnTriggerEnter", BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo stay = health.GetType().GetMethod("OnTriggerStay", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo alive = health.GetType().GetField("alive");
            SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
            Assert.IsTrue((bool)jump.Invoke(move, null));
            enter.Invoke(health, new object[] { snakeCollider });
            Assert.IsTrue((bool)alive.GetValue(health), "Jumping clears a ground hunter");
            Assert.Greater((int)GetStaticProp("PlayerHealth", "JumpedOverCount"), 0);
            stay.Invoke(health, new object[] { snakeCollider });
            Assert.IsTrue((bool)alive.GetValue(health), "...for as long as the frog is in the air");
            yield return new WaitForSeconds(0.7f);
            Assert.IsFalse(airborne());
            // ...but landing on top of it gets the frog caught.
            stay.Invoke(health, new object[] { snakeCollider });
            Assert.IsFalse((bool)alive.GetValue(health), "Landing on a ground hunter gets the frog caught");

            // The bird can grab a frog in mid-air.
            alive.SetValue(health, true);
            Assert.IsTrue((bool)jump.Invoke(move, null));
            Collider bird = ((Component)FindOne("BirdMovement")).GetComponentsInChildren<Collider>(true)
                .FirstOrDefault(x => x.CompareTag("Enemy"));
            Assert.IsNotNull(bird, "The bird has a catching collider");
            enter.Invoke(health, new object[] { bird });
            Assert.IsFalse((bool)alive.GetValue(health), "The bird catches a jumping frog");
            Object.Destroy(snake);
        }

        // Nov 2026: the controller's own name, the real drawing resolution, rumble support.
        [UnityTest, Timeout(90000)]
        public IEnumerator T44_ControllerNamesResolutionAndRumbleSupport()
        {
            MethodInfo clean = GameType("Controllers").GetMethod("CleanName");
            Func<string, string> c = raw => (string)clean.Invoke(null, new object[] { raw });
            Assert.AreEqual("DualSense Wireless Controller", c("DualSense Wireless Controller (STANDARD GAMEPAD Vendor: 054c Product: 0ce6)"), "Chrome's name");
            Assert.AreEqual("DualSense Wireless Controller", c("054c-0ce6-DualSense Wireless Controller"), "Firefox's name");
            Assert.AreEqual("Xbox 360 Controller", c("Xbox 360 Controller (XInput STANDARD GAMEPAD)"), "Windows' name");
            Assert.AreEqual("Cosmic Red DualSense", c("Cosmic Red DualSense"), "A name the player gave it");
            Assert.IsNull(c(""), "Nothing useful");
            Assert.IsNull(c("Standard Gamepad"), "Nothing useful");
            Assert.LessOrEqual(c("A very very long controller name that keeps going and going").Length, 32, "Long names are shortened");

            MethodInfo res = GameType("GraphicsManager").GetMethod("ResolutionName");
            StringAssert.StartsWith("4K", (string)res.Invoke(null, new object[] { 3840, 2160 }));
            Assert.AreEqual("2732 x 2048", (string)res.Invoke(null, new object[] { 2732, 2048 }), "An iPad Pro 12.9 isn't 4K");
            StringAssert.StartsWith("1080p", (string)res.Invoke(null, new object[] { 1920, 1080 }));

            yield return LoadLevel();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Graphics" });
            yield return null;
            string text = AllVisibleText();
            StringAssert.Contains("Now drawing", text, "Graphics says what it's drawing");
            Assert.IsFalse(text.Contains("2017 look"), "No more 'the full 2017 look'");
            yield return Screenshot("45-graphics-resolution");

            Type support = GameType("Controllers+RumbleSupport");
            FieldInfo pretend = GameType("Controllers").GetField("PretendSupport", BindingFlags.Public | BindingFlags.Static);
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });
            yield return null;
            Func<string> note = () => (string)ui.GetType().GetProperty("ShownRumbleNote").GetValue(ui);
            Func<bool> styleShown = () => (bool)ui.GetType().GetProperty("RumbleStyleShown").GetValue(ui);
            StringAssert.Contains("Connect a controller", note(), "No controller yet");
            Assert.IsFalse(styleShown());

            PlugIn<DualShock4GamepadHID>();
            pretend.SetValue(null, System.Enum.Parse(support, "Detailed"));
            Call(ui, "RefreshAll");
            yield return null;
            StringAssert.Contains("detailed haptics", note());
            Assert.IsTrue(styleShown(), "Classic / Detailed appears for controllers with detailed haptics");
            yield return Screenshot("46-rumble-detailed");
            GameObject.Find("Rumble Classic").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, (int)GetStaticProp("GameSettings", "RumbleStyle"), "Classic picked");

            pretend.SetValue(null, System.Enum.Parse(support, "Classic"));
            Call(ui, "RefreshAll");
            yield return null;
            Assert.AreEqual("This controller can rumble.", note());
            Assert.IsFalse(styleShown(), "No style choice for a plain rumble controller");

            pretend.SetValue(null, System.Enum.Parse(support, "None"));
            Call(ui, "RefreshAll");
            yield return null;
            StringAssert.Contains("can't rumble", note());
            pretend.SetValue(null, null);
            SetStaticProp("GameSettings", "RumbleStyle", 1);
        }

        // Nov 2026: the phone itself vibrates, when it can and no controller is connected.
        [UnityTest, Timeout(90000)]
        public IEnumerator T45_PhoneVibration()
        {
            yield return LoadLevel();
            FieldInfo pretend = GameType("PhoneVibration").GetField("PretendSupported", BindingFlags.Public | BindingFlags.Static);
            MethodInfo rumble = GameType("Controllers").GetMethod("Rumble");
            Func<int> count = () => (int)GetStaticProp("PhoneVibration", "Count");
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });

            pretend.SetValue(null, false);
            Call(ui, "RefreshAll");
            yield return null;
            Assert.IsNull(GameObject.Find("Vibrate Row"), "No vibration switch on devices that can't vibrate");
            int before = count();
            rumble.Invoke(null, new object[] { 0.5f, 0.5f, 0.2f });
            Assert.AreEqual(before, count(), "...and no buzz");

            pretend.SetValue(null, true);
            Call(ui, "RefreshAll");
            yield return null;
            Assert.IsNotNull(GameObject.Find("Vibrate Row"), "Phones that can vibrate get the switch");
            yield return Screenshot("47-phone-vibration");
            before = count();
            rumble.Invoke(null, new object[] { 0.5f, 0.5f, 0.2f });
            Assert.AreEqual(before + 1, count(), "A rumble moment buzzes the phone");

            var pad = PlugIn<XInputController>();
            yield return null;
            before = count();
            rumble.Invoke(null, new object[] { 0.5f, 0.5f, 0.2f });
            Assert.AreEqual(before, count(), "With a controller connected, the controller rumbles instead");
            Unplug(pad);
            yield return null;

            SetStaticProp("GameSettings", "PhoneVibrate", false);
            before = count();
            rumble.Invoke(null, new object[] { 0.5f, 0.5f, 0.2f });
            Assert.AreEqual(before, count(), "Switched off: no buzz");
            SetStaticProp("GameSettings", "PhoneVibrate", true);

            // Eating a fly buzzes the phone.
            Call(ui, "CloseMenu");
            yield return StartGame();
            yield return null;
            before = count();
            FieldInfo scoreField = GameType("ScoreCounter").GetField("score", BindingFlags.Public | BindingFlags.Static);
            scoreField.SetValue(null, (int)scoreField.GetValue(null) + 1);
            yield return null;
            yield return null;
            Assert.Greater(count(), before, "A fly buzzes the phone");
            pretend.SetValue(null, null);
        }

        // Dec 2026: shoulder buttons and triggers step through the menu tabs.
        [UnityTest, Timeout(90000)]
        public IEnumerator T46_ShouldersAndTriggersSwitchMenuTabs()
        {
            yield return LoadLevel();
            var pad = PlugIn<DualShock4GamepadHID>();
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Sound" });
            yield return null;
            Func<string> tab = () => (string)ui.GetType().GetProperty("CurrentTab").GetValue(ui);
            yield return Tap(pad, pad.rightShoulder);
            Assert.AreEqual("Graphics", tab(), "R1 steps right");
            yield return Tap(pad, pad.rightTrigger);
            Assert.AreEqual("Controls", tab(), "R2 steps right");
            yield return Tap(pad, pad.leftTrigger);
            Assert.AreEqual("Graphics", tab(), "L2 steps left");
            yield return Tap(pad, pad.leftShoulder);
            yield return Tap(pad, pad.leftShoulder);
            Assert.AreEqual("Shop", tab(), "L1 steps left");
            yield return Tap(pad, pad.leftShoulder);
            Assert.AreNotEqual("Shop", tab(), "Stepping left from the first tab wraps round to the last");
            yield return Screenshot("48-tabs-by-trigger");
            Call(ui, "CloseMenu");
        }

        // Dec 2026: a jumping frog passes over rolling logs; on the ground they still shove it.
        [UnityTest, Timeout(90000)]
        public IEnumerator T47_JumpOverRollingLogs()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(30f);
            yield return new WaitForSeconds(0.3f);
            Type logType = GameType("DriftingLog");
            Component log = (Component)logType.GetMethod("Create").Invoke(null, new object[] { null });
            Collider logCollider = log.GetComponent<CapsuleCollider>();
            GameObject frog = GameObject.FindWithTag("Player");
            Collider frogCollider = frog.GetComponentsInChildren<Collider>().First(c => !c.isTrigger);
            Func<bool> over = () => (bool)logType.GetProperty("LettingFrogOver").GetValue(log);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(over(), "On the ground, logs shove the frog");
            Assert.IsFalse(Physics.GetIgnoreCollision(logCollider, frogCollider));

            Component move = FindOne("PlayerMovement");
            Assert.IsTrue((bool)move.GetType().GetMethod("Jump").Invoke(move, null));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(over(), "In the air, the frog passes over logs");
            Assert.IsTrue(Physics.GetIgnoreCollision(logCollider, frogCollider));
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(over(), "Back on the ground, logs shove the frog again");
            Assert.IsFalse(Physics.GetIgnoreCollision(logCollider, frogCollider));
            Object.Destroy(log.gameObject);
        }

        // Dec 2026: controller colours per controller name, guessed from the name; rumble
        // settings right under the controller picture.
        [UnityTest, Timeout(90000)]
        public IEnumerator T48_ControllerColourByNameAndRumblePlacement()
        {
            Type skins = GameType("ControllerSkins");
            MethodInfo guess = skins.GetMethod("GuessFromName");
            Func<string, string> g = n => (string)guess.Invoke(null, new object[] { n });
            Assert.AreEqual("red", g("Cosmic Red DualSense"));
            Assert.AreEqual("white", g("White DualSense"));
            Assert.AreEqual("black", g("Midnight Black DualSense"));
            Assert.AreEqual("blue", g("God of War Ragnarök DualSense"));
            Assert.AreEqual("grey", g("Last of Us DualSense"));
            Assert.AreEqual("gold", g("Zelda Pro Controller"));
            Assert.AreEqual("purple", g("Galactic Purple"));
            Assert.IsNull(g("Freddie's controller"), "No colour word, no guess");
            Assert.IsNull(g("Bored DualSense"), "'red' inside another word doesn't count");

            yield return LoadLevel();
            Type kindType = GameType("ControllerKind");
            object ps = System.Enum.Parse(kindType, "PlayStation");
            SetStaticField("Controllers", "PretendKind", ps);
            FieldInfo pretendName = skins.GetField("PretendName", BindingFlags.Public | BindingFlags.Static);
            MethodInfo skinId = skins.GetMethod("SkinId");
            MethodInfo choose = skins.GetMethod("Choose");
            PlayerPrefs.DeleteKey("FNL.pad.skin.name.cosmic_red_dualsense");
            PlayerPrefs.DeleteKey("FNL.pad.skin.name.white_dualsense");
            choose.Invoke(null, new object[] { ps, "pond" });

            pretendName.SetValue(null, "DualSense Wireless Controller");
            Assert.AreEqual("pond", (string)skinId.Invoke(null, new object[] { ps }), "A maker's name shares the kind's colour");
            pretendName.SetValue(null, "Cosmic Red DualSense");
            Assert.AreEqual("red", (string)skinId.Invoke(null, new object[] { ps }), "A named controller starts with the colour in its name");
            choose.Invoke(null, new object[] { ps, "gold" });
            Assert.AreEqual("gold", (string)skinId.Invoke(null, new object[] { ps }), "...and keeps the colour picked for it");
            pretendName.SetValue(null, "White DualSense");
            Assert.AreEqual("white", (string)skinId.Invoke(null, new object[] { ps }), "Each named controller has its own colour");
            pretendName.SetValue(null, "DualSense Wireless Controller");
            Assert.AreEqual("pond", (string)skinId.Invoke(null, new object[] { ps }), "Picking for a named controller leaves the kind's colour alone");
            pretendName.SetValue(null, "Cosmic Red DualSense");
            Assert.AreEqual("gold", (string)skinId.Invoke(null, new object[] { ps }), "Remembered");

            // Rumble now sits above the colour choices.
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { false });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Controls" });
            Call(ui, "RefreshAll");
            yield return null;
            Transform rumble = FindTextObject("Rumble");
            GameObject swatch = GameObject.Find("Swatch red");
            Assert.IsNotNull(rumble, "The rumble switch is on the Controls page");
            Assert.IsNotNull(swatch);
            Assert.Greater(rumble.position.y, swatch.transform.position.y, "Rumble is above the colours, not buried under them");
            Canvas.ForceUpdateCanvases();
            Rect page = ScreenRectOf(rumble.GetComponentInParent<ScrollRect>().viewport), sign = ScreenRectOf((RectTransform)rumble);
            Assert.IsTrue(sign.yMin >= page.yMin - 1f && sign.yMax <= page.yMax + 1f, "...and in sight without scrolling: " + sign + " in " + page);
            Assert.IsFalse((bool)GetStaticProp("Controllers", "WebBlocksRumble"), "Only Safari on iPad / iPhone blocks rumble");
            yield return Screenshot("49-controls-rumble-up-top");
            pretendName.SetValue(null, null);
            SetStaticField("Controllers", "PretendKind", System.Enum.Parse(kindType, "None"));
            Call(ui, "CloseMenu");
        }

        private static Transform FindTextObject(string text)
        {
            foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.text == text) return t.transform;
            }
            return null;
        }

        // Dec 2026: camera views - classic, third person, first person; right stick turns,
        // pressing it switches view; hops go the way the camera faces.
        [UnityTest, Timeout(120000)]
        public IEnumerator T49_CameraViews()
        {
            yield return LoadLevel();
            yield return StartGame();
            KeepFrogSafe(90f);
            Type viewType = GameType("CameraView");
            Func<string, object> view = n => System.Enum.Parse(viewType, n);
            Type camType = GameType("FollowCamera");
            Component rig = (Component)camType.GetProperty("Instance").GetValue(null);
            Assert.IsNotNull(rig, "The follow camera is there");
            Func<float> yaw = () => (float)camType.GetProperty("Yaw").GetValue(rig);
            Camera cam = Camera.main;
            GameObject frog = GameObject.FindWithTag("Player");

            SetStaticProp("GameSettings", "CameraView", view("Classic"));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, (float)GetStaticProp("FollowCamera", "ForwardYaw"), 0.001f, "Classic: up is north, as always");
            Assert.Greater(cam.transform.position.y - frog.transform.position.y, 8f, "Classic: high above the pond");

            // Third person: behind and above the frog.
            SetStaticProp("GameSettings", "CameraFollow", false);
            SetStaticProp("GameSettings", "CameraView", view("ThirdPerson"));
            yield return new WaitForSeconds(0.8f);
            float dist = Vector3.Distance(cam.transform.position, frog.transform.position);
            Assert.That(dist, Is.InRange(4f, 9f), "Third person: a few metres from the frog (" + dist.ToString("0.0") + ")");
            Assert.Greater(cam.transform.position.y, frog.transform.position.y + 1f, "...and above it");
            Assert.Greater(Vector3.Dot(cam.transform.forward, (frog.transform.position - cam.transform.position).normalized), 0.8f, "...looking at it");
            Assert.IsTrue((bool)camType.GetProperty("DrawsSky").GetValue(rig), "Third person draws a sky");
            yield return Screenshot("50-camera-third-person");
            DiagnoseView(cam, "third person");
            float broken = BrokenSkyShare(cam);
            if (broken >= 0f) Assert.Less(broken, 0.05f, "Third person: no black / purple blocks where the sky is");

            // The right stick turns the camera.
            float before = yaw();
            camType.GetField("TestLook", BindingFlags.Public | BindingFlags.Static).SetValue(null, (Vector2?)new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.4f);
            camType.GetField("TestLook", BindingFlags.Public | BindingFlags.Static).SetValue(null, null);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(before, yaw())), 25f, "The right stick turns the camera");

            // Up on the stick hops the way the camera faces.
            var pad = PlugIn<XInputController>();
            yield return null;
            float y = yaw();
            Vector3 camForward = new Vector3(Mathf.Sin(y * Mathf.Deg2Rad), 0f, Mathf.Cos(y * Mathf.Deg2Rad));
            Vector3 start = frog.transform.position;
            PadStick(pad, new Vector2(0f, 1f));
            yield return new WaitForSeconds(0.5f);
            PadStick(pad, Vector2.zero);
            Vector3 moved = frog.transform.position - start;
            moved.y = 0f;
            Assert.Greater(Vector3.Dot(moved, camForward), 0.3f, "Up on the stick hops away from the camera");
            Assert.Less(Vector3.Cross(camForward, moved).magnitude, Vector3.Dot(moved, camForward), "...not sideways");

            // First person: through the frog's eyes; the frog is hidden (its shadow stays).
            SetStaticProp("GameSettings", "CameraFollow", true);
            SetStaticProp("GameSettings", "CameraView", view("FirstPerson"));
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.Distance(cam.transform.position, frog.transform.position), 1.5f, "First person: at the frog's eyes");
            Assert.IsTrue((bool)camType.GetProperty("FrogHidden").GetValue(rig), "The frog is hidden in first person");
            Vector3 turned = (Vector3)GameType("PlayerMovement").GetMethod("CameraRelative").Invoke(null, new object[] { Vector3.right });
            Assert.AreEqual(Vector3.zero, turned, "First person, following: right on the stick turns your head instead of hopping sideways");
            Assert.AreEqual(1f, (float)GetStaticProp("PlayerMovement", "SteerInput"), 0.001f);
            yield return Screenshot("51-camera-first-person");
            DiagnoseView(cam, "first person");
            broken = BrokenSkyShare(cam);
            if (broken >= 0f) Assert.Less(broken, 0.05f, "First person: no black / purple blocks where the sky is");

            // Pressing the right stick in switches view: First person -> Classic.
            yield return Tap(pad, pad.rightStickButton);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Classic", GetStaticProp("GameSettings", "CameraView").ToString(), "R3 switches view");
            Assert.IsFalse((bool)camType.GetProperty("FrogHidden").GetValue(rig), "The frog is back");
            Assert.IsFalse((bool)camType.GetProperty("DrawsSky").GetValue(rig), "Classic is exactly as before");
            Assert.Greater(cam.transform.position.y - frog.transform.position.y, 8f, "Back above the pond");

            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Game" });
            yield return null;
            Assert.IsNotNull(GameObject.Find("Camera ThirdPerson"), "Settings > Game has the camera views");
            yield return Screenshot("52-camera-settings");
            Call(ui, "CloseMenu");
            SetStaticProp("GameSettings", "CameraView", view("Classic"));
            SetStaticProp("GameSettings", "CameraFollow", true);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T50_TrophyRewards()
        {
            yield return LoadLevel();
            Type ach = GameType("Achievements");
            Type shop = GameType("Shop");
            Type rewards = GameType("Rewards");
            Func<string, bool> owns = id => (bool)shop.GetMethod("Owns").Invoke(null, new object[] { id });
            Action<string> unlock = id => ach.GetMethod("Unlock").Invoke(null, new object[] { id });
            Func<string, float> value = prop => (float)GetStaticProp("Rewards", prop);
            string[] used = { "first", "tongue", "survivor", "combo", "allstars", "fiend", "buddy", "dizzy" };
            foreach (string id in used) PlayerPrefs.DeleteKey("FNL.ach." + id);
            foreach (string id in new[] { "ability.longtongue", "ability.quickdodge", "ability.lucky", "ability.superjump", "ability.combokeeper", "ability.sticky" })
                PlayerPrefs.DeleteKey("FNL.ability." + id);

            // Every achievement unlocks exactly one reward, all different.
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (string[] a in (string[][])ach.GetField("All").GetValue(null))
            {
                object item = rewards.GetMethod("ForAchievement").Invoke(null, new object[] { a[0] });
                Assert.IsNotNull(item, "Achievement '" + a[1] + "' unlocks a reward");
                string itemId = (string)item.GetType().GetField("id").GetValue(item);
                Assert.IsTrue(seen.Add(itemId), "Each reward is unlocked by one achievement: " + itemId);
            }
            Assert.AreEqual(26, seen.Count, "26 rewards");

            // Locked until earned, and can't be bought.
            Assert.IsFalse(owns("skin.lime"), "Lime frog starts locked");
            Assert.IsFalse((bool)shop.GetMethod("TryBuy").Invoke(null, new object[] { "skin.lime" }), "Rewards can't be bought");
            Assert.AreEqual(5f, value("TongueRange"), 0.001f, "Normal tongue: 5 m");
            Assert.AreEqual(2.5f, value("DodgeCooldown"), 0.001f);
            Assert.AreEqual(2.5f, value("ComboWindow"), 0.001f);
            Assert.AreEqual(1.3f, value("JumpHeight"), 0.001f);
            Assert.AreEqual(0.45f, value("GoldenFlyShare"), 0.001f);

            // Earning achievements unlocks them.
            foreach (string id in used) unlock(id);
            Assert.IsTrue(owns("skin.lime"), "First bite unlocks the Lime frog");
            Assert.IsTrue(owns("hat.beanie"), "Dizzy bird unlocks the Beanie");
            Assert.AreEqual(7.5f, (float)GetStaticProp("FrogTongue", "Range"), 0.001f, "Long tongue: the tongue reaches 7.5 m");
            Assert.AreEqual(1.6f, (float)GetStaticProp("PlayerMovement", "DodgeCooldown"), 0.001f, "Quick dodge: 1.6 s recharge");
            Assert.AreEqual(4f, (float)GetStaticProp("GameDirector", "ComboWindow"), 0.001f, "Combo keeper: 4 s");
            Assert.AreEqual(1.9f, (float)GetStaticProp("PlayerMovement", "JumpHeight"), 0.001f, "Super jump: higher");
            Assert.AreEqual(0.7f, (float)GetStaticProp("PlayerMovement", "JumpSeconds"), 0.001f, "...and longer");
            Assert.AreEqual(0.65f, value("GoldenFlyShare"), 0.001f, "Lucky flies: more golden flies");
            Assert.IsTrue((bool)GetStaticProp("Rewards", "StickyTongueOn"), "Sticky tongue is on");

            // Each ability can be switched off (and back on).
            rewards.GetMethod("SetEnabled").Invoke(null, new object[] { "ability.longtongue", false });
            Assert.AreEqual(5f, (float)GetStaticProp("FrogTongue", "Range"), 0.001f, "Long tongue switched off: back to 5 m");
            rewards.GetMethod("SetEnabled").Invoke(null, new object[] { "ability.longtongue", true });
            Assert.AreEqual(7.5f, (float)GetStaticProp("FrogTongue", "Range"), 0.001f);

            // Trophy ids for the platforms (not switched on yet).
            Type platform = GameType("PlatformAchievements");
            Assert.AreEqual("com.rfcowgilliv.frogsnlogs.first", platform.GetMethod("AppleId").Invoke(null, new object[] { "first" }));
            Assert.AreEqual("ACH_FIRST", platform.GetMethod("SteamId").Invoke(null, new object[] { "first" }));
            Assert.IsFalse((bool)GetStaticProp("PlatformAchievements", "Enabled"), "Nothing sent to a platform until it's set up");

            // Wear the new skin and hat in a round.
            yield return StartGame();
            KeepFrogSafe(30f);
            shop.GetMethod("Equip").Invoke(null, new object[] { "skin.lime" });
            shop.GetMethod("Equip").Invoke(null, new object[] { "hat.beanie" });
            Assert.AreEqual("skin.lime", GetStaticProp("Shop", "EquippedSkin"));
            yield return new WaitForSeconds(0.5f);
            Assert.IsNotNull(GameObject.Find("Frog Hat"), "The Beanie is on the frog");
            foreach (string hat in new[] { "hat.top", "hat.crown", "hat.flowers", "hat.halo", "hat.stars", "hat.lamp", "hat.shell" })
            {
                PlayerPrefs.SetString("FNL.hat", hat); // (wearing them all, earned or not, just to build each one)
                shop.GetMethod("NotifyChanged").Invoke(null, null);
                yield return new WaitForSeconds(0.2f);
                GameObject built = GameObject.Find("Frog Hat");
                Assert.IsNotNull(built, hat + " builds");
                Assert.IsNotEmpty(built.GetComponentsInChildren<Renderer>(), hat + " has a model");
                Assert.Greater(built.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount, 500, hat + " is a proper model");
            }
            PlayerPrefs.SetString("FNL.hat", "hat.beanie");
            shop.GetMethod("NotifyChanged").Invoke(null, null);
            yield return Screenshot("53-reward-skin-and-hat");

            // The shop lists the rewards, with what unlocks the locked ones.
            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Shop" });
            yield return null;
            GameObject title = GameObject.Find("Rewards Title");
            Assert.IsNotNull(title, "Shop has a Rewards section");
            StringAssert.Contains("REWARDS", title.GetComponent<Text>().text);
            Assert.IsNotNull(GameObject.Find("Reward Button ability.sticky"), "Sticky tongue is listed");
            GameObject lily = GameObject.Find("Reward Lily frog");
            Assert.IsNotNull(lily, "Lily frog is listed");
            if (!owns("skin.lily")) StringAssert.Contains("Lily hopper: ", lily.GetComponentInChildren<Text>().text, "Locked rewards say which achievement opens them");
            ScrollRect scroll = title.GetComponentInParent<ScrollRect>();
            if (scroll != null) { Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 0f; }
            yield return null;
            yield return Screenshot("54-shop-rewards");
            Call(ui, "CloseMenu");

            // Tidy up for any later tests.
            shop.GetMethod("Equip").Invoke(null, new object[] { "skin.classic" });
            shop.GetMethod("Equip").Invoke(null, new object[] { "hat.none" });
            foreach (string id in used) PlayerPrefs.DeleteKey("FNL.ach." + id);
            PlayerPrefs.Save();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator T51_FirstTimeTutorial()
        {
            yield return LoadLevel();
            PlayerPrefs.SetInt("FNL.tutorial", 0);
            PlayerPrefs.SetInt("FNL.tutorial.step", 0);
            PlayerPrefs.Save();
            yield return StartGame();
            KeepFrogSafe(60f);
            object ui = GetStaticProp("FrogsUI", "Instance");
            Func<string> banner = () => ((string)ui.GetType().GetProperty("TutorialText").GetValue(ui)).ToLowerInvariant();
            Func<bool> done = () => (bool)GetStaticProp("FrogsUI", "TutorialDone");
            yield return new WaitForSeconds(0.3f);

            // 1. Hop: waits until the frog has actually hopped a few metres.
            StringAssert.Contains("hop", banner(), "Step 1 is hopping");
            yield return new WaitForSeconds(1.5f);
            StringAssert.Contains("hop", banner(), "Steps wait for the player");
            yield return Screenshot("55-tutorial-hop");
            SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)Vector3.forward);
            yield return new WaitForSeconds(1.5f);
            SetStaticField("PlayerMovement", "TestMoveOverride", null);
            yield return new WaitForSeconds(1.2f);

            // 2. Tongue.
            StringAssert.Contains("tongue", banner(), "Step 2 is the tongue");
            object tongue = GetStaticProp("FrogTongue", "Instance");
            tongue.GetType().GetMethod("Flick").Invoke(tongue, null);
            yield return new WaitForSeconds(1.2f);

            // 3. Jump.
            StringAssert.Contains("jump", banner(), "Step 3 is jumping");
            object frog = GetStaticProp("PlayerMovement", "Instance");
            frog.GetType().GetMethod("Jump").Invoke(frog, null);
            yield return new WaitForSeconds(1.2f);

            // 4. Dodge hop.
            StringAssert.Contains("dodge", banner(), "Step 4 is the dodge hop");
            frog.GetType().GetMethod("Dodge").Invoke(frog, null);
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("you're ready", banner(), "The tutorial ends with where to go next");
            yield return Screenshot("56-tutorial-done");
            yield return new WaitForSeconds(5.5f);
            Assert.IsTrue(done(), "Shown once: saved as done");
            Assert.AreEqual("", banner(), "The banner goes away");

            // Play it again, then Skip.
            ui.GetType().GetMethod("RestartTutorial").Invoke(ui, null);
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("hop", banner(), "Play the tutorial again starts from step 1");
            GameObject skip = GameObject.Find("Tutorial Skip");
            Assert.IsNotNull(skip, "A Skip button");
            skip.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(done(), "Skip ends the tutorial");
            Assert.AreEqual("", banner());

            // Help tab.
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Help" });
            yield return null;
            GameObject controls = GameObject.Find("Help Controls");
            Assert.IsNotNull(controls, "Help shows the controls");
            StringAssert.Contains("Hop", controls.GetComponent<Text>().text);
            Assert.IsNotNull(GameObject.Find("Help Tutorial Again"), "Help can replay the tutorial");
            yield return Screenshot("57-help-tab");
            Call(ui, "CloseMenu");

            // A one-time tip the first time logs roll in.
            PlayerPrefs.SetInt("FNL.tips", 1);
            PlayerPrefs.DeleteKey("FNL.tip.logs");
            object log = GameType("DriftingLog").GetMethod("Create").Invoke(null, new object[] { null });
            yield return new WaitForSeconds(5f);
            Assert.AreEqual(1, PlayerPrefs.GetInt("FNL.tip.logs", 0), "The rolling-log tip shows once");
            Object.Destroy(((Component)log).gameObject);

            SkipTutorialAndTips();
            PlayerPrefs.Save();
        }

        // ---------- Dec 2026: web fixes found while putting the game on itch.io ----------

        // The Pond's ground was flat grey in the web version: the graphics settings switched
        // the terrain to instanced drawing, which the cartoon ground shader can't do. And the
        // tutorial told computer players to "hold your finger" (browsers all claim touch).
        [UnityTest]
        public IEnumerator T52_WebGroundAndTouchWords()
        {
            yield return LoadLevel();
            Terrain terrain = Terrain.activeTerrain;
            Assert.IsNotNull(terrain, "The pond has a terrain");
            Assert.IsNotNull(terrain.materialTemplate, "The Pond has its ground material");
            StringAssert.StartsWith("Ground ", terrain.materialTemplate.name, "The Pond uses the high-res cartoon ground");

            // Applying the graphics settings (as the game does at start and when the Auto tier
            // decides) must not turn on instanced drawing for the cartoon ground.
            object graphics = GetStaticProp("GraphicsManager", "Instance");
            Assert.IsNotNull(graphics, "Graphics manager");
            graphics.GetType().GetMethod("Apply").Invoke(graphics, null);
            yield return null;
            Assert.IsFalse(terrain.drawInstanced, "Cartoon ground is drawn without terrain instancing");
            StringAssert.StartsWith("Ground ", terrain.materialTemplate.name, "Still the cartoon ground after Apply");
            yield return Screenshot("58-pond-ground-after-graphics");

            // Tutorial words follow the real device.
            PlayerPrefs.SetInt("FNL.tutorial", 0);
            PlayerPrefs.SetInt("FNL.tutorial.step", 0);
            yield return StartGame();
            KeepFrogSafe(30f);
            object ui = GetStaticProp("FrogsUI", "Instance");
            Func<string> banner = () => ((string)ui.GetType().GetProperty("TutorialText").GetValue(ui)).ToLowerInvariant();
            try
            {
                SetStaticField("TouchScreen", "PretendPresent", (bool?)false);
                ui.GetType().GetMethod("RestartTutorial").Invoke(ui, null);
                yield return new WaitForSeconds(0.3f);
                StringAssert.DoesNotContain("finger", banner(), "No touch screen: keyboard words");
                StringAssert.Contains("arrow keys", banner(), "No touch screen: keyboard words");

                SetStaticField("TouchScreen", "PretendPresent", (bool?)true);
                ui.GetType().GetMethod("RestartTutorial").Invoke(ui, null);
                yield return new WaitForSeconds(0.3f);
                StringAssert.Contains("finger", banner(), "Touch screen: touch words");
            }
            finally
            {
                SetStaticField("TouchScreen", "PretendPresent", null);
            }
            SkipTutorialAndTips();
            PlayerPrefs.Save();
        }

        // ---------- Dec 2026: the Storybook look ----------

        // A picture from any spot, without the menus (for checking models up close).
        private static IEnumerator CloseUp(string name, Vector3 from, Vector3 at, float fov = 35f)
        {
            Camera cam = Camera.main;
            var follow = (Behaviour)cam.GetComponent(GameType("FollowCamera"));
            bool was = follow != null && follow.enabled;
            Vector3 p = cam.transform.position; Quaternion q = cam.transform.rotation; float f = cam.fieldOfView;
            GameObject ui = GameObject.Find("Frogs UI Canvas");
            if (follow != null) follow.enabled = false;
            if (ui != null) ui.SetActive(false);
            cam.transform.position = from;
            cam.transform.LookAt(at);
            cam.fieldOfView = fov;
            yield return Screenshot(name);
            if (ui != null) ui.SetActive(true);
            cam.transform.position = p; cam.transform.rotation = q; cam.fieldOfView = f;
            if (follow != null) follow.enabled = was;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator T53_StorybookLook()
        {
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            PlayerPrefs.SetString("FNL.hat", "hat.acorn");
            SetStaticProp("GameSettings", "HelperOn", true);
            GameType("HelperBuddy").GetMethod("Refresh").Invoke(null, null);
            object grass = GetStaticProp("StoryGrass", "Instance");
            Assert.IsNotNull(grass, "The meadow should be growing");
            Assert.IsTrue((bool)GetStaticProp("TitleScene", "Showing"), "The start screen should show the frog");
            for (int i = 0; i < 60 && !(bool)grass.GetType().GetProperty("Ready").GetValue(grass); i++) yield return null;
            Assert.Greater((int)GetStaticProp("StoryGrass", "BladeCount"), 20000, "The meadow should be full of grass");
            Assert.IsNotNull(GameObject.Find("Eagle Shadow"), "The eagle should have its painted shadow");
            foreach (string model in new[] { "Frog", "AcornCap", "Biscuit", "Log", "SnakeHead", "Fly", "Eagle", "Owl", "Cat", "Wolf", "Fox", "Tree1", "Tree2", "Tree3", "Pine1", "Pine2", "Swamp1", "Swamp2", "Night1", "Night2",
                                               "Rock1", "Rock2", "Rock3", "Bush", "BushFlowers", "Toadstool", "NightShroom", "Reeds", "LilyPad", "Lily", "LeafPile" })
                Assert.IsTrue((bool)GameType("StoryModel").GetMethod("Exists").Invoke(null, new object[] { model }), "Missing model " + model);
            foreach (string shader in new[] { "FrogsToon", "FrogsToonInk", "FrogsGrass", "FrogsToonWater", "FrogsStoryOverlay", "FrogsSky" })
                Assert.IsTrue(Resources.Load<Shader>(shader).isSupported, shader + " should work here");
            SetStaticField("Storybook", "SoftFocus", false); // (it would blur the menus in these pictures)
            yield return null;
            for (int i = 0; i < 20; i++) yield return null;
            yield return Screenshot("59-story-title-first");
            yield return new WaitForSeconds(3f);
            yield return Screenshot("60-story-title");

            yield return StartGame();
            KeepFrogSafe(300f);
            var bird = (Behaviour)FindOne("BirdMovement");
            bird.enabled = false;
            var birdAgent = bird.GetComponent<UnityEngine.AI.NavMeshAgent>();
            birdAgent.enabled = false;
            GameObject frog = GameObject.FindWithTag("Player");
            Transform f = frog.transform;
            bird.transform.position = f.position + new Vector3(7f, 0f, 4f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsNotNull(GameObject.Find("Frog Hat"), "The frog starts with his acorn cap");
            SetStaticField("ScoreCounter", "score", 7);
            yield return null;
            yield return Screenshot("61-story-pond");
            SetStaticField("Storybook", "SoftFocus", true);
            Vector3 p = f.position;
            GameObject dog0 = ((Component)GetStaticProp("HelperBuddy", "Current")).gameObject;
            dog0.SetActive(false);
            yield return CloseUp("62-story-frog", p + f.forward * 3.4f + f.right * 1.8f + Vector3.up * 1.6f, p + Vector3.up * 0.5f);
            dog0.SetActive(true);
            Transform dog = dog0.transform;
            yield return CloseUp("63-story-dog", dog.position + dog.forward * 3f - f.right * 2.6f + Vector3.up * 1.5f, dog.position + Vector3.up * 0.6f);
            // Every hat has to sit properly on the new frog.
            dog0.SetActive(false);
            foreach (string hat in new[] { "top", "crown", "beanie", "flowers", "halo", "stars" })
            {
                PlayerPrefs.SetString("FNL.hat", "hat." + hat);
                object director = GetStaticProp("GameDirector", "Instance");
                director.GetType().GetMethod("ApplyLooks", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(director, null);
                yield return null;
                yield return CloseUp("63-hat-" + hat, p + f.forward * 2.6f + f.right * 1.9f + Vector3.up * 1.5f, p + Vector3.up * 0.75f);
            }
            PlayerPrefs.SetString("FNL.hat", "hat.acorn");
            GameType("GameDirector").GetMethod("ApplyLooks", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(GetStaticProp("GameDirector", "Instance"), null);
            // The other two buddies.
            foreach (string buddy in new[] { "Cat", "Wolf", "Fox" })
            {
                var model = (GameObject)GameType("StorybookDog").GetMethod("Create").Invoke(null, new object[] { null, buddy });
                model.transform.position = p + f.forward * 2f + Vector3.up * 0.03f;
                model.transform.rotation = f.rotation;
                yield return null;
                yield return CloseUp("63-story-" + buddy.ToLowerInvariant(), model.transform.position + f.forward * 3f + f.right * 2.2f + Vector3.up * 1.4f, model.transform.position + Vector3.up * 0.6f);
                Object.Destroy(model);
            }
            dog0.SetActive(true);
            Component fly = FindOne("FlyKind");
            yield return CloseUp("64-story-fly", fly.transform.position + new Vector3(1.2f, 1.6f, -1.8f), fly.transform.position);
            object log = GameType("DriftingLog").GetMethod("Create").Invoke(null, new object[] { null });
            Transform l = ((Component)log).transform;
            yield return new WaitForSeconds(1.5f);
            yield return CloseUp("65-story-log", l.position + new Vector3(4f, 3.2f, -6f), l.position);
            yield return CloseUp("66-story-eagle", bird.transform.position + new Vector3(1f, 5f, -5.5f), bird.transform.position + Vector3.up * 1.5f, 40f);
            yield return CloseUp("66-story-eagle-front", bird.transform.position + bird.transform.forward * 4.5f + Vector3.up * 2.6f + bird.transform.right * 1.5f, bird.transform.position + Vector3.up * 2.2f, 45f);
            object snake = GameType("SnakeHazard").GetMethod("Create").Invoke(null, new object[] { p + new Vector3(-6f, 0f, 3f) });
            if (snake != null)
            {
                Transform s = ((Component)snake).transform;
                yield return new WaitForSeconds(2f);
                yield return CloseUp("67-story-snake", s.position + new Vector3(2.5f, 3.5f, -4.5f), s.position);
                Object.Destroy(((Component)snake).gameObject);
            }
            // Water from close by, wherever the nearest pond is.
            Vector3 best = p; float bestD = 99f;
            for (float x = -24f; x <= 24f; x += 1f)
                for (float z = -24f; z <= 24f; z += 1f)
                {
                    float h = (float)GameType("Storybook").GetMethod("HeightAt").Invoke(null, new object[] { x, z });
                    float d = Vector3.Distance(new Vector3(x, 0f, z), new Vector3(p.x, 0f, p.z));
                    if (h < 0.98f - 0.25f && d < bestD) { bestD = d; best = new Vector3(x, 1f, z); }
                }
            yield return CloseUp("68-story-water", best + new Vector3(0f, 5f, -8f), best, 45f);
            SetStaticField("Storybook", "SoftFocus", false);

            object ui = GetStaticProp("FrogsUI", "Instance");
            ui.GetType().GetMethod("OpenMenu").Invoke(ui, new object[] { true });
            yield return null;
            yield return Screenshot("69-story-shop");
            ui.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, new object[] { "Sound" });
            yield return null;
            yield return Screenshot("70-story-sound");
            Call(ui, "CloseMenu");

            object levels = GetStaticProp("LevelManager", "Instance");
            string[] worlds = { "swamp", "night", "lake", "autumn", "winter" };
            for (int level = 2; level <= 6; level++)
            {
                levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { level });
                yield return new WaitForSeconds(3.2f);
                yield return Screenshot((69 + level) + "-story-" + worlds[level - 2]);
                // ...and from down in the grass, with the sky.
                GameType("FollowCamera").GetMethod("ShowSky").Invoke(GetStaticProp("FollowCamera", "Instance"), new object[] { true });
                yield return CloseUp((69 + level) + "-story-" + worlds[level - 2] + "-low", f.position + new Vector3(2.5f, 2f, -7f), f.position + new Vector3(0f, 1.6f, 4f), 55f);
                GameType("FollowCamera").GetMethod("ShowSky").Invoke(GetStaticProp("FollowCamera", "Instance"), new object[] { false });
            }
            // The Great Owl, all of it on screen.
            SetStaticField("ScoreCounter", "score", 400);
            yield return new WaitForSeconds(7f);
            yield return Screenshot("76-story-owl");
            SetStaticField("Storybook", "SoftFocus", true);
            SetStaticProp("GameSettings", "HelperOn", false);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
            PlayerPrefs.DeleteKey("FNL.hat");
            PlayerPrefs.Save();
        }

        // ---------- Dec 2026: Chapter 2, "The Long Way Home" (World*.cs, BossTurtle.cs) ----------

        private static IEnumerator GoTo(int level)
        {
            SetStaticField("World", "Quick", true); // (don't stop to read the page)
            object levels = GetStaticProp("LevelManager", "Instance");
            levels.GetType().GetMethod("GoToLevel").Invoke(levels, new object[] { level });
            yield return Arrived();
        }

        private static IEnumerator Arrived()
        {
            float until = Time.realtimeSinceStartup + 40f;
            yield return null;
            while ((bool)GetStaticProp("World", "Arriving") && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse((bool)GetStaticProp("World", "Arriving"), "Still turning the page");
            for (int i = 0; i < 4; i++) yield return null;
        }

        private static object Place() { return GetStaticProp("World", "Active"); }
        private static object Ask(object o, string prop) { return o.GetType().GetProperty(prop).GetValue(o); }
        private static object Tell(object o, string method, params object[] args) { return o.GetType().GetMethod(method).Invoke(o, args); }
        private static float FloatOf(string type, string prop) { return (float)GetStaticProp(type, prop); }
        private static int Score() { return (int)GameType("ScoreCounter").GetField("score", BindingFlags.Public | BindingFlags.Static).GetValue(null); }

        private static IEnumerator SkyShot(string name, Vector3 from, Vector3 at, float fov = 50f)
        {
            object cam = GetStaticProp("FollowCamera", "Instance");
            GameType("FollowCamera").GetMethod("ShowSky").Invoke(cam, new object[] { true });
            yield return CloseUp(name, from, at, fov);
            GameType("FollowCamera").GetMethod("ShowSky").Invoke(cam, new object[] { false });
        }

        // A picture without the safety bubble (these become the chapter pages).
        // The frog looks round at us.
        private static IEnumerator PageShot(string name, Vector3 from, Vector3 at, float fov = 50f, bool sky = true)
        {
            Transform f = GameObject.FindWithTag("Player").transform;
            Vector3 us = from - f.position; us.y = 0f;
            Quaternion was = f.rotation;
            for (float until = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < until;)
            {
                f.rotation = Quaternion.LookRotation(us) * Quaternion.Euler(0f, 28f, 0f);
                yield return null;
            }
            SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
            yield return null;
            f.rotation = Quaternion.LookRotation(us) * Quaternion.Euler(0f, 28f, 0f);
            if (sky) yield return SkyShot(name, from, at, fov); else yield return CloseUp(name, from, at, fov);
            f.rotation = was;
            SetStaticField("FrogEffects", "InvulnerableUntil", Time.time + 3000f);
        }

        // Every new place, with pictures: it loads, looks right, and its own trick works.
        [UnityTest, Timeout(900000)]
        public IEnumerator T54_ChapterTwoTour()
        {
            wants.Clear();
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            PlayerPrefs.SetString("FNL.hat", "hat.acorn");
            SetStaticProp("GameSettings", "HelperOn", true);
            GameType("HelperBuddy").GetMethod("Refresh").Invoke(null, null);
            SetStaticField("Storybook", "SoftFocus", false);
            SetStaticField("World", "Quick", true);
            foreach (string picture in new[] { "Ground_Lawn", "Ground_Asphalt", "Ground_Sand", "Ground_Rock", "Paint_Backyard", "Paint_Street", "Paint_Fair" })
            {
                Object found = Resources.Load("Worlds/" + picture);
                Debug.Log("[Playtest] Picture " + picture + ": " + (found == null ? "missing" : found.GetType().Name));
                Assert.IsNotNull(Resources.Load<Texture2D>("Worlds/" + picture), "Missing picture " + picture);
            }
            foreach (string sound in new[] { "PageTurn", "Mower", "BikeBell", "Wind", "Snap", "BatSqueak", "Bubbles", "Crunch", "Firework" })
                Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + sound), "Missing sound " + sound);
            // The title card with the Chapter 2 levels showing.
            object title = GetStaticProp("FrogsUI", "Instance");
            title.GetType().GetField("chapterShown", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(title, 2);
            title.GetType().GetMethod("RefreshAll", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(title, null);
            yield return null;
            yield return Screenshot("8T-title-chapter2");
            yield return StartGame();
            KeepFrogSafe(3000f);
            GameObject frog = GameObject.FindWithTag("Player");
            Transform f = frog.transform;

            // ---- the level buttons, the page that turns, then 7: River Run
            object menu = GetStaticProp("FrogsUI", "Instance");
            menu.GetType().GetMethod("OpenMenu").Invoke(menu, new object[] { true });
            menu.GetType().GetField("chapterShown", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, 2);
            menu.GetType().GetMethod("RefreshAll", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menu, null);
            menu.GetType().GetMethod("ShowTab", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menu, new object[] { "Game" });
            yield return null;
            yield return Screenshot("8M-menu-game");
            Call(menu, "CloseMenu");
            yield return null;
            SetStaticField("World", "Quick", false);
            object goer = GetStaticProp("LevelManager", "Instance");
            goer.GetType().GetMethod("GoToLevel").Invoke(goer, new object[] { 7 });
            float pageUntil = Time.realtimeSinceStartup + 20f;
            while (!(bool)Ask(menu, "PageShowing") && Time.realtimeSinceStartup < pageUntil) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Screenshot("8P-page");
            yield return Arrived();
            SetStaticField("World", "Quick", true);
            KeepFrogSafe(3000f);
            object river = Place();
            Assert.AreEqual("WorldRiver", river.GetType().Name);
            yield return new WaitForSeconds(1.2f);
            yield return Screenshot("80-river-start");
            GameObject log = GameObject.Find("River log");
            Assert.IsNotNull(log, "There should be logs on the river");
            // Hop on the nearest log to the middle, and ride it.
            Component[] floats = Object.FindObjectsByType(GameType("Platform"), FindObjectsSortMode.None).Cast<Component>().Where(c => c.name == "River log" && Mathf.Abs(c.transform.position.x) < 8f).ToArray();
            Want(floats.Length > 0, "Logs should reach the middle of the river" + " (" + floats.Length + ")");
            Tell(river, "PlaceFrog", floats[0].transform.position);
            float rideFrom = f.position.x;
            yield return new WaitForSeconds(1.2f);
            Want(Ask(river, "Standing") != null, "The frog should be standing on the log");
            Want(f.position.x - rideFrom > 0.8f, "The log should carry him downstream" + " (" + (f.position.x - rideFrom) + ")");
            Want(FloatOf("World", "Perch") > 0.3f, "He should be up on top of it" + " (" + FloatOf("World", "Perch") + ")");
            yield return Screenshot("81-river-ride");
            yield return PageShot("P07", f.position + new Vector3(-3.6f, 2.5f, -5f), f.position + new Vector3(1.6f, 0.9f, 4f), 50f);
            yield return SkyShot("82-river-log", f.position + new Vector3(-2.2f, 2.4f, -5f), f.position + Vector3.up * 0.8f, 42f);
            yield return new WaitForSeconds(5.5f);
            Tell(river, "PlaceFrog", new Vector3(33f, 0f, 1f));
            yield return null;
            yield return Screenshot("83-river-falls");
            int before = Score();
            Tell(river, "OverTheFalls");
            yield return null;
            Want(f.position.x < -30f, "Over the falls means back to the start" + " (" + f.position.x + ")");

            // ---- 8: The Backyard
            yield return GoTo(8);
            KeepFrogSafe(3000f);
            object yard = Place();
            Assert.AreEqual("WorldBackyard", yard.GetType().Name);
            yield return new WaitForSeconds(1f);
            yield return Screenshot("84-backyard-start");
            Want((bool)Tell(yard, "TallAt", new Vector3(12f, 0f, 2f)), "The lawn needs mowing");
            Tell(yard, "PlaceFrog", new Vector3(9f, 0f, 3f));
            Tell(yard, "MowNow", 0f);
            yield return new WaitForSeconds(6.6f);
            yield return Screenshot("85-backyard-mower");
            Transform mower = (Transform)Ask(yard, "Mower");
            yield return SkyShot("86-backyard-mower-low", mower.position + new Vector3(4.5f, 2.6f, -5f), mower.position + Vector3.up * 0.8f, 45f);
            Want(!(bool)Tell(yard, "TallAt", new Vector3(-20f, 0f, 0f)), "The mower should leave short grass behind it");
            Tell(yard, "SetPorch", true);
            Tell(yard, "PlaceFrog", new Vector3(0f, 0f, 13f));
            yield return new WaitForSeconds(3f);
            yield return Screenshot("87-backyard-porch");
            yield return PageShot("P08", f.position + new Vector3(-3.4f, 2.4f, -5.2f), f.position + new Vector3(1.8f, 2.0f, 6f), 54f);
            yield return SkyShot("88-backyard-porch-low", new Vector3(-9f, 5f, 6f), new Vector3(3f, 2.4f, 24f), 55f);

            // ---- 9: Rainy Street
            yield return GoTo(9);
            Want((int)GetStaticProp("LevelProgress", "StartLevel") == 9, "Chapter 2 should remember how far you've got");
            KeepFrogSafe(3000f);
            object street = Place();
            Assert.AreEqual("WorldStreet", street.GetType().Name);
            yield return new WaitForSeconds(3.2f);
            Tell(street, "PlaceFrog", new Vector3(-6f, 0f, 0f));
            yield return new WaitForSeconds(0.6f);
            yield return Screenshot("89-street");
            yield return PageShot("P09", f.position + new Vector3(-3.8f, 2.6f, -4.6f), f.position + new Vector3(3f, 1.5f, 5f), 56f);
            yield return SkyShot("90-street-low", new Vector3(-16f, 5.5f, -9f), new Vector3(-2f, 1.4f, 4f), 55f);
            Vector3 drain = (Vector3)Tell(street, "DrainAt", 1);
            Tell(street, "PlaceFrog", drain);
            yield return new WaitForSeconds(0.9f);
            Want((int)GetStaticProp("WorldStreet", "Whooshes") > 0, "Sitting on a drain should take you somewhere else" + " (" + (int)GetStaticProp("WorldStreet", "Whooshes") + ")");
            Want(Vector3.Distance(drain, f.position) > 8f, "...a good way off" + " (" + Vector3.Distance(drain, f.position) + ")");

            // ---- 10: Desert Oasis
            yield return GoTo(10);
            KeepFrogSafe(3000f);
            object desert = Place();
            Assert.AreEqual("WorldDesert", desert.GetType().Name);
            yield return new WaitForSeconds(1.5f);
            yield return Screenshot("91-desert");
            float wet = (float)Ask(desert, "Water");
            Tell(desert, "PlaceFrog", new Vector3(7f, 0f, -11f));
            yield return new WaitForSeconds(2f);
            Want((float)Ask(desert, "Water") < wet - 0.03f, "The sun should dry him out" + " (" + (float)Ask(desert, "Water") + ")");
            Tell(desert, "PlaceFrog", new Vector3(-3f, 0f, 7f));
            desert.GetType().GetProperty("Water").SetValue(desert, 0.2f);
            yield return new WaitForSeconds(1.2f);
            Want((float)Ask(desert, "Water") > 0.6f, "A pool should fill him up" + " (" + (float)Ask(desert, "Water") + ")");
            yield return Screenshot("92-desert-pool");
            yield return PageShot("P10", f.position + new Vector3(-4.6f, 2.6f, -5.4f), f.position + new Vector3(1.6f, 1.6f, 4f), 54f);
            Tell(desert, "StartStorm", 6f);
            Tell(desert, "PlaceFrog", new Vector3(4f, 0f, -4f));
            yield return new WaitForSeconds(2.2f);
            yield return Screenshot("93-desert-storm");
            yield return SkyShot("94-desert-low", new Vector3(-12f, 4.5f, -9f), new Vector3(0f, 1.6f, 8f), 55f);

            // ---- 11: Treetops
            yield return GoTo(11);
            KeepFrogSafe(3000f);
            object trees = Place();
            Assert.AreEqual("WorldTreetops", trees.GetType().Name);
            Want((int)Ask(trees, "LeafCount") > 35, "Plenty of leaves to hop to" + " (" + (int)Ask(trees, "LeafCount") + ")");
            yield return new WaitForSeconds(1f);
            Want(!(bool)Ask(trees, "Falling"), "He should start somewhere solid");
            yield return Screenshot("95-treetops");
            Component[] leafs = Object.FindObjectsByType(GameType("Platform"), FindObjectsSortMode.None).Cast<Component>().Where(c => c.name == "Leaf").OrderBy(c => c.transform.position.sqrMagnitude).ToArray();
            Tell(trees, "PlaceFrog", leafs[0].transform.position);
            yield return new WaitForSeconds(0.8f);
            Want(Ask(trees, "Standing") != null, "A leaf should hold him");
            yield return Screenshot("96-treetops-middle");
            yield return PageShot("P11", f.position + new Vector3(-3.8f, 3.0f, -5.4f), f.position + new Vector3(1.8f, 0.3f, 3.4f), 54f);
            yield return SkyShot("97-treetops-low", f.position + new Vector3(-4f, 3.2f, -7f), f.position + new Vector3(0f, 0.2f, 2f), 52f);
            object frogMove = GetStaticProp("PlayerMovement", "Instance");
            Tell(frogMove, "Jump");
            yield return new WaitForSeconds(0.25f);
            Tell(frogMove, "Jump");
            yield return null;
            Want((bool)GetStaticProp("PlayerMovement", "Gliding"), "Jumping again in the air should glide");
            yield return new WaitForSeconds(1.6f);
            before = Score();
            SetStaticField("ScoreCounter", "score", before + 5);
            Tell(trees, "PlaceFrog", new Vector3(31.5f, 0f, -26.5f));
            // (Watch for the drop itself: he can eat a fly on the way down, which hides it.)
            int was = Score();
            bool dropped = false;
            for (float t = Time.time + 2.2f; Time.time < t;) { int now = Score(); dropped |= now < was; was = now; yield return null; }
            Want(dropped, "Falling should cost flies (" + (before + 5) + " became " + was + ")");
            Want(Platformed(f) != null, "...and puts him back on something solid");

            // ---- 12: Glowworm Cave
            yield return GoTo(12);
            KeepFrogSafe(3000f);
            object cave = Place();
            Assert.AreEqual("WorldCave", cave.GetType().Name);
            yield return new WaitForSeconds(1.2f);
            yield return Screenshot("98-cave");
            cave.GetType().GetProperty("Glow").SetValue(cave, 0.1f);
            yield return new WaitForSeconds(0.2f);
            yield return Screenshot("99-cave-dim");
            cave.GetType().GetProperty("Glow").SetValue(cave, 1f);
            Tell(cave, "PlaceFrog", new Vector3(0f, 0f, -4f));
            int swoops = (int)GetStaticProp("WorldCave", "Swoops");
            Tell(GetStaticProp("PlayerMovement", "Instance"), "Jump");
            yield return new WaitForSeconds(0.9f);
            Want((int)GetStaticProp("WorldCave", "Swoops") > swoops, "The bats should hear a jump" + " (" + (int)GetStaticProp("WorldCave", "Swoops") + ")");
            yield return Screenshot("A0-cave-bats");
            yield return PageShot("P12", f.position + new Vector3(-3.6f, 2.5f, -5.0f), f.position + new Vector3(1.6f, 1.3f, 4f), 54f, false);
            yield return CloseUp("A1-cave-low", f.position + new Vector3(-4f, 3f, -7f), f.position + new Vector3(0f, 1f, 3f), 52f);

            // ---- 13: Under the Pond
            yield return GoTo(13);
            KeepFrogSafe(3000f);
            object under = Place();
            Assert.AreEqual("WorldUnderPond", under.GetType().Name);
            yield return new WaitForSeconds(1.2f);
            yield return Screenshot("A2-under");
            for (int i = 0; i < 4; i++) { Tell(GetStaticProp("PlayerMovement", "Instance"), "Jump"); yield return new WaitForSeconds(0.25f); }
            Want((float)Ask(under, "Depth") > 0.8f, "Kicking should take him up" + " (" + (float)Ask(under, "Depth") + ")");
            yield return PageShot("P13", f.position + new Vector3(-3.8f, 2.6f, -5.6f), f.position + new Vector3(1.4f, 1.7f, 3f), 54f, false);
            yield return CloseUp("A3-under-low", f.position + new Vector3(-4f, 3.4f, -7f), f.position + new Vector3(0f, 1.6f, 2f), 52f);
            float air = (float)Ask(under, "Air");
            yield return new WaitForSeconds(1.5f);
            Want((float)Ask(under, "Air") < air + 0.31f, "Air should run out, unless a bubble comes by" + " (" + (float)Ask(under, "Air") + ")");
            Tell(under, "PlaceFrog", new Vector3(6f, 0f, 2f));
            yield return new WaitForSeconds(1f);
            yield return Screenshot("A4-under-middle");

            // ---- the Snapping Turtle
            object levels = GetStaticProp("LevelManager", "Instance");
            int need = (int)levels.GetType().GetProperty("NextGoal").GetValue(levels);
            SetStaticField("ScoreCounter", "score", need);
            yield return null;
            yield return null;
            yield return Arrived();
            KeepFrogSafe(3000f);
            object turtle = Place();
            Assert.AreEqual("BossTurtle", turtle.GetType().Name, "The fly goal should lead home, to the turtle");
            yield return new WaitForSeconds(1f);
            yield return Screenshot("A5-turtle-asleep");
            yield return PageShot("P15", f.position + new Vector3(-3.8f, 3.2f, -5.4f), f.position + new Vector3(2.0f, 1.0f, 7f), 54f);
            Tell(turtle, "Wake");
            Tell(turtle, "PlaceFrog", new Vector3(3f, 0f, -9f));
            yield return new WaitForSeconds(3.6f);
            yield return Screenshot("A6-turtle-awake");
            yield return SkyShot("A7-turtle-low", new Vector3(-8f, 4.5f, -13f), new Vector3(0f, 1.8f, 1f), 50f);
            float until = Time.time + 12f;
            while (Time.time < until && GameObject.Find("Turtle Strike") == null) yield return null;
            Want(GameObject.Find("Turtle Strike") != null, "It should snap at the frog");
            yield return new WaitForSeconds(0.5f);
            yield return Screenshot("A8-turtle-lunge");
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.3f);
                Tell(turtle, "EatNow");
                yield return new WaitForSeconds(1f);
                if (i == 0) yield return Screenshot("A9-turtle-log");
                yield return new WaitForSeconds(2.7f);
            }
            Want((bool)Ask(turtle, "Leaving"), "Three logs and it gives up");
            yield return new WaitForSeconds(4.5f);
            yield return Arrived();

            // ---- 14: the County Fair
            object fair = Place();
            Assert.AreEqual("WorldFair", fair.GetType().Name, "Then it's party time");
            yield return new WaitForSeconds(2.5f);
            yield return Screenshot("B0-fair");
            yield return PageShot("P14", f.position + new Vector3(-3.6f, 2.4f, -5.0f), f.position + new Vector3(2.4f, 3.4f, 8f), 58f);
            yield return SkyShot("B1-fair-low", new Vector3(-10f, 6f, -14f), new Vector3(1f, 5f, 14f), 60f);
            Tell(fair, "PlaceFrog", new Vector3(-13f, 0f, 6.5f));
            yield return new WaitForSeconds(1.2f);
            yield return Screenshot("B2-fair-teacups");
            fair.GetType().GetProperty("SecondsLeft").SetValue(fair, 0.2f);
            yield return new WaitForSecondsRealtime(1.5f);
            Component ui = FindOne("FrogsUI");
            Want((bool)ui.GetType().GetProperty("CreditsShowing").GetValue(ui), "Credits should roll at the end of the party");
            StringAssert.Contains("You made it home!", AllVisibleText());
            SetStaticField("Storybook", "SoftFocus", true);
            SetStaticField("World", "Quick", false);
            SetStaticProp("GameSettings", "HelperOn", false);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
            PlayerPrefs.DeleteKey("FNL.hat");
            PlayerPrefs.Save();
            SetStaticProp("LevelProgress", "StartLevel", 1); // (Chapter 2 keeps your page)
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something in Chapter 2 isn't right");
        }

        private static readonly System.Collections.Generic.List<string> wants = new System.Collections.Generic.List<string>();
        private static void Want(bool ok, string what)
        {
            if (ok) return;
            wants.Add(what);
            Debug.Log("[Playtest] NOT RIGHT: " + what);
        }

        // A robot plays 40 seconds of every place in Chapter 2 (nearest fly, hopping from log to log
        // and leaf to leaf, running from anything about to strike), to see that flies can really be
        // caught there and that nothing breaks during ordinary play.
        [UnityTest, Timeout(1200000)]
        public IEnumerator T55_ChapterTwoRobot()
        {
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Low"));
            SetStaticProp("GameSettings", "Difficulty", Enum("Difficulty", "Medium"));
            SetStaticField("World", "Quick", true);
            yield return StartGame();
            Transform f = GameObject.FindWithTag("Player").transform;
            object mover = GetStaticProp("PlayerMovement", "Instance");
            Type platform = GameType("Platform"), zoneType = GameType("StrikeZone");
            var platforms = (System.Collections.IList)platform.GetField("All", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var flies = (System.Collections.Generic.List<GameObject>)GameType("FlySpawner").GetField("ActiveFlies", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            wants.Clear();
            int total = 0; // (it isn't a very clever robot, so it's judged on the whole trip)
            for (int level = 7; level <= 13; level++)
            {
                yield return GoTo(level);
                object world = Place();
                bool hops = level == 7 || level == 11;
                int eaten = 0, last = Score(), lost = 0, hits = 0;
                bool wasSafe = false;
                float until = Time.time + 40f, nextJump = 0f, farthest = 0f;
                float checkAt = Time.time + 2f, roundUntil = 0f, side = 1f, nextFlick = 0f, closest = 999f;
                int flicks = 0, stuck = 0;
                bool thirsty = false;
                Vector3 checkedPlace = f.position;
                Vector3 from = f.position;
                KeepFrogSafe(3000f); // (it never looks up: the eagle would have it in seconds)
                Time.timeScale = 1.6f;
                while (Time.time < until && Place() == world)
                {
                    Vector3 p = f.position, want = Vector3.zero;
                    p.y = 0f;
                    farthest = Mathf.Max(farthest, Vector3.Distance(from, f.position));
                    float best = 999f;
                    GameObject fly = null;
                    foreach (GameObject g in flies)
                    {
                        if (g == null) continue;
                        Vector3 d = g.transform.position - p; d.y = 0f;
                        if (d.magnitude < best) { best = d.magnitude; fly = g; }
                    }
                    Vector3 goal = fly != null ? fly.transform.position : Vector3.zero;
                    goal.y = 0f;
                    want = goal - p;
                    if (hops)
                    {
                        // The next platform on the way (or the one he's on).
                        var on = (Component)platform.GetMethod("Under").Invoke(null, new object[] { f.position });
                        Component to = null;
                        float cost = 999f;
                        foreach (Component c in platforms)
                        {
                            if (c == null || c == on || !(bool)platform.GetField("Solid").GetValue(c)) continue;
                            Vector3 d = c.transform.position - p; d.y = 0f;
                            Vector2 half = (Vector2)platform.GetField("Half").GetValue(c);
                            float reach = d.magnitude - Mathf.Min(half.x, half.y);
                            if (reach > 3.4f) continue;
                            Vector3 rest = goal - c.transform.position; rest.y = 0f;
                            if (rest.magnitude + reach * 0.5f < cost) { cost = rest.magnitude + reach * 0.5f; to = c; }
                        }
                        bool here = on != null && best < 1.6f;
                        if (!here && to != null)
                        {
                            want = to.transform.position - p; want.y = 0f;
                            bool edge = on == null || !(bool)platform.GetMethod("Holds").Invoke(on, new object[] { f.position + want.normalized * 0.7f, 0f });
                            if (edge && Time.time > nextJump) { Tell(mover, "Jump"); nextJump = Time.time + 0.8f; }
                        }
                        else if (on == null && level == 7) want = goal - p;
                    }
                    foreach (Object o in Object.FindObjectsByType(zoneType, FindObjectsSortMode.None))
                    {
                        var z = (Component)o;
                        Vector3 away = p - z.transform.position; away.y = 0f;
                        if (away.magnitude < (float)Ask(z, "Radius") + 0.6f && !hops) want = away.sqrMagnitude > 0.01f ? away : Vector3.right;
                    }
                    if (level == 10)
                    {
                        // Off for a drink at the nearest pool (and stay for a good long one).
                        float water = (float)Ask(world, "Water");
                        thirsty = water < 0.3f || (thirsty && water < 0.95f);
                        if (thirsty)
                        {
                            Vector3 pool = Vector3.zero;
                            float near = 999f;
                            foreach (Vector3 v in (Vector3[])world.GetType().GetField("Pools", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))
                            {
                                Vector3 to = new Vector3(v.x, 0f, v.y) - p;
                                if (to.magnitude < near) { near = to.magnitude; pool = to; }
                            }
                            want = near < 1f ? Vector3.zero : pool;
                        }
                    }
                    // A fly in front of his nose: out with the tongue.
                    closest = Mathf.Min(closest, best);
                    if (best < 4.5f && Time.time > nextFlick) { nextFlick = Time.time + 0.8f; if ((bool)Tell(GetStaticProp("FrogTongue", "Instance"), "Flick")) flicks++; }
                    if (level == 13 && Time.time > nextJump && (float)Ask(world, "Depth") < 1.2f) { Tell(mover, "Jump"); nextJump = Time.time + 0.6f; }
                    // Up against a tree or a rock? Go round it.
                    if (Time.time > checkAt)
                    {
                        if (!hops && Vector3.Distance(p, checkedPlace) < 0.7f) { roundUntil = Time.time + 0.9f; side = -side; stuck++; }
                        checkedPlace = p; checkAt = Time.time + 1.1f;
                    }
                    if (Time.time < roundUntil) want = Quaternion.Euler(0f, 95f * side, 0f) * want;
                    SetStaticField("PlayerMovement", "TestMoveOverride", (Vector3?)(want.sqrMagnitude > 0.04f ? want.normalized : Vector3.zero));
                    bool safe = Time.time < (float)GetStatic("FrogEffects", "InvulnerableUntil") - 0.7f;
                    if (safe && !wasSafe) hits++;
                    wasSafe = safe;
                    if (Score() > last) eaten += Score() - last; else if (Score() < last) lost += last - Score();
                    last = Score();
                    if (!(bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying")) break;
                    yield return null;
                }
                Time.timeScale = 1f;
                SetStaticField("PlayerMovement", "TestMoveOverride", null);
                Debug.Log("[Playtest] ROBOT level " + level + ": ate " + eaten + ", lost " + lost + ", knocks " + hits + ", flicks " + flicks + ", closest " + closest.ToString("0.0") + " m, stuck " + stuck + "x, went " + farthest.ToString("0") + " m, " + (Place() == world ? "still there" : "moved on"));
                total += eaten;
                Want(farthest > 5f, "The frog should be able to get about at level " + level);
                yield return Screenshot("R" + level.ToString("00") + "-robot");
                if (!(bool)Ask(GetStaticProp("GameState", "Current"), "IsPlaying")) { yield return LoadLevel(); yield return StartGame(); f = GameObject.FindWithTag("Player").transform; mover = GetStaticProp("PlayerMovement", "Instance"); }
            }
            Want(total >= 25, "Flies should be catchable in Chapter 2 (the robot ate " + total + " on the whole trip)");
            SetStaticField("World", "Quick", false);
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "Auto"));
            SetStaticProp("LevelProgress", "StartLevel", 1); // (Chapter 2 keeps your page)
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something in Chapter 2 isn't right");
        }

        private static object Platformed(Transform frog) { return GameType("Platform").GetMethod("Under").Invoke(null, new object[] { frog.position }); }
    }
}
