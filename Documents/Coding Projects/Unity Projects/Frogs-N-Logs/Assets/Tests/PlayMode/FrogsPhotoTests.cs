using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FrogsNLogs.Tests
{
    // Dec 2026: photo mode (PhotoMode.cs, FrogsUIPhoto.cs, PhotoFrames.cs, PhotoAlbum.cs).
    public partial class FrogsPlayTests
    {
        // The build machine's "screen" isn't the shape of anybody's, so photo mode gets a pretend one:
        // the menus are laid out on a spare camera of the right size.
        private static Camera easel;
        private static RenderTexture easelPaper;

        private static IEnumerator PretendScreen(int w, int h)
        {
            Canvas ui = GameObject.Find("Frogs UI Canvas").GetComponent<Canvas>();
            if (easel == null)
            {
                easel = new GameObject("Easel").AddComponent<Camera>();
                easel.enabled = false;
                easel.cullingMask = 0;
                easel.transform.position = new Vector3(0f, -2000f, 0f);
            }
            if (easelPaper != null) easelPaper.Release();
            easelPaper = new RenderTexture(w, h, 24);
            easel.targetTexture = easelPaper;
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = easel;
            ui.planeDistance = 1f;
            SetStaticField("ScreenLayout", "TestAspect", (float?)(w / (float)h));
            for (int i = 0; i < 6; i++) yield return null;
        }

        private static IEnumerator RealScreen()
        {
            Canvas ui = GameObject.Find("Frogs UI Canvas").GetComponent<Canvas>();
            ui.renderMode = RenderMode.ScreenSpaceOverlay;
            SetStaticField("ScreenLayout", "TestAspect", null);
            if (easel != null) UnityEngine.Object.Destroy(easel.gameObject);
            easel = null;
            for (int i = 0; i < 4; i++) yield return null;
        }

        // What you'd see: the view with the buttons over it.
        private static IEnumerator PhotoScreen(string name)
        {
            Camera cam = Camera.main;
            Canvas ui = GameObject.Find("Frogs UI Canvas").GetComponent<Canvas>();
            var rt = new RenderTexture(easelPaper.width, easelPaper.height, 24);
            cam.targetTexture = rt;
            ui.worldCamera = cam;
            ui.planeDistance = cam.nearClipPlane + 0.25f;
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(PictureAt(name + ".png"), tex.EncodeToPNG());
            Debug.Log("[Playtest] Saved screenshot " + name);
            cam.targetTexture = null;
            ui.worldCamera = easel;
            ui.planeDistance = 1f;
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            yield return null;
        }

        private static string PictureAt(string file)
        {
            string dir = Environment.GetEnvironmentVariable("FROGS_SCREENSHOT_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "../PlaytestScreenshots");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, file);
        }

        private static object Photo { get { return GetStaticProp("PhotoMode", "Current"); } }
        private static bool PhotoOn { get { return (bool)GetStaticProp("PhotoMode", "Active"); } }
        private static void PoseAs(string pose) { SetStaticField("PhotoMode", "Pose", Enum("PhotoPose", pose)); }
        private static List<string> Album() { return (List<string>)GameType("PhotoAlbum").GetMethod("All").Invoke(null, null); }

        // Takes one without the buttons, and keeps it with the test pictures. Returns a tiny copy to compare.
        private static Color32[] Snap(string name)
        {
            Type t = GameType("PhotoMode");
            var rt = (RenderTexture)t.GetMethod("Take").Invoke(Photo, null);
            var full = (Texture2D)t.GetMethod("Read").Invoke(null, new object[] { rt, new Rect(0f, 0f, 1f, 1f) });
            if (name != null)
            {
                File.WriteAllBytes(PictureAt(name + ".jpg"), full.EncodeToJPG(93));
                Debug.Log("[Playtest] Photo " + name + ": " + full.width + " x " + full.height);
            }
            Color32[] all = full.GetPixels32();
            var few = new List<Color32>();
            for (int i = 0; i < all.Length; i += 997) few.Add(all[i]);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(full);
            return few.ToArray();
        }

        private static float Apart(Color32[] a, Color32[] b)
        {
            float sum = 0f;
            for (int i = 0; i < Mathf.Min(a.Length, b.Length); i++) sum += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            return sum / (3f * Mathf.Max(a.Length, 1));
        }

        private static void PointAt(float side, float height, float away) { Tell(Photo, "Aim", side, height, away); }

        [UnityTest, Timeout(900000)]
        public IEnumerator T75_PhotoMode()
        {
            wants.Clear();
            string album = "photos-test-" + DateTime.Now.Ticks, pictures = Path.Combine(Application.temporaryCachePath, album);
            SetStaticField("PhotoAlbum", "TestFolder", album);
            SetStaticField("PhotoAlbum", "PicturesFolder", pictures);
            SetStaticField("PhotoMode", "Look", 0);
            SetStaticField("PhotoMode", "LookHere", false);
            SetStaticField("PhotoMode", "BirdAway", false);
            PoseAs("AsYouWere");
            string hat = PlayerPrefs.GetString("FNL.hat", "hat.none"), skin = PlayerPrefs.GetString("FNL.skin", "skin.classic");
            PlayerPrefs.SetString("FNL.hat", "hat.acorn");
            PlayerPrefs.SetString("FNL.skin", "skin.classic");

            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            SetStaticProp("GameSettings", "HelperOn", true);
            GameType("HelperBuddy").GetMethod("Refresh").Invoke(null, null);
            Want(!(bool)GetStaticProp("PhotoMode", "Possible"), "No photos on the start screen");
            yield return StartGame();
            KeepFrogSafe(3000f);
            yield return new WaitForSeconds(3.2f);
            SetStaticField("FrogEffects", "InvulnerableUntil", 0f);
            yield return null;

            // ---- in through the pause menu ----
            Camera cam = Camera.main;
            Call(FrogsUIObject, "TakePhoto"); // (nothing should happen)
            FrogsUIObject.GetType().GetMethod("OpenMenu").Invoke(FrogsUIObject, new object[] { true });
            yield return PretendScreen(1280, 720);
            Vector3 stood = cam.transform.position;
            Quaternion faced = cam.transform.rotation;
            float fov = cam.fieldOfView, near = cam.nearClipPlane;
            yield return PhotoScreen("R0-paused");
            FindButton("Photo").onClick.Invoke();
            Want(PhotoOn && Time.timeScale == 0f, "Photo should open photo mode, with everything standing still");
            Want(!Showing("menuPanel") && Showing("photoBoard"), "The menu goes away and the photo board comes up");
            for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until;) yield return null;
            yield return PhotoScreen("R1-photo-mode");

            Transform frog = Body(0);
            float score = Score(), clock = Time.time;
            Vector3 frogAt = frog.position;

            // ---- poses ----
            Color32[] still = null;
            foreach (string pose in new[] { "AsYouWere", "Sit", "Wave", "Cheer", "Hop", "Jump", "Tongue", "Wink", "Sleepy" })
            {
                PoseAs(pose);
                PointAt(-28f, 9f, 5.4f);
                yield return null; yield return null;
                Color32[] now = Snap("R2-pose-" + pose.ToLowerInvariant());
                if (still == null) still = now;
                else Want(Apart(still, now) > 0.35f, pose + " looks the same as standing there (" + Apart(still, now).ToString("0.00") + ")");
            }
            PoseAs("AsYouWere");
            PointAt(-28f, 9f, 5.4f);
            yield return null; yield return null;
            Want(Apart(still, Snap(null)) < 0.35f, "As you were should be exactly as he was");

            // ---- looks ----
            PoseAs("Wave");
            PointAt(-24f, 8f, 5.4f);
            yield return null; yield return null;
            Color32[] plain = Snap(null);
            var looks = (string[])GetStatic("PhotoMode", "LookNames");
            for (int i = 1; i < looks.Length; i++)
            {
                SetStaticField("PhotoMode", "Look", i);
                yield return null;
                Color32[] now = Snap("R3-look-" + i);
                Want(Apart(plain, now) > 1.5f, looks[i] + " doesn't change anything");
            }
            SetStaticField("PhotoMode", "Look", 0);

            // ---- moving about ----
            Tell(Photo, "Turn", 90f, 0f);
            Tell(Photo, "Zoom", 1.3f);
            Tell(Photo, "Shift", new Vector2(0.05f, 0.02f));
            Tell(Photo, "Settle");
            Want(Vector3.Distance(cam.transform.position, stood) > 1f, "The camera should have moved");
            Tell(Photo, "Turn", 0f, -200f);
            Tell(Photo, "Zoom", 0.001f);
            Tell(Photo, "Settle");
            Want(cam.transform.position.y > (float)GameType("PowerUpSpawner").GetMethod("GroundHeight").Invoke(null, new object[] { cam.transform.position }) + 0.1f, "Never under the grass");
            Want((float)Ask(Photo, "Distance") <= 18.01f, "Not too far away");
            PointAt(140f, 14f, 5f);
            yield return null;
            FindButton("Look here!").onClick.Invoke();
            yield return null; yield return null;
            Transform picture = frog.GetComponentInChildren(GameType("StorybookFrog")).transform;
            Vector3 to = cam.transform.position - picture.position; to.y = 0f;
            Want(Vector3.Angle(picture.forward, to) < 3f, "Look here! should turn him to the camera, not " + Vector3.Angle(picture.forward, to).ToString("0"));
            Snap("R4-look-here");
            FindButton("Looking here").onClick.Invoke();
            yield return null; yield return null;
            Want(Vector3.Angle(picture.forward, frog.forward) < 1f, "...and back again");
            FindButton("Bird: in").onClick.Invoke();
            yield return null; yield return null;
            Component bird = FindOne("BirdMovement");
            foreach (Renderer r in bird.GetComponentsInChildren<Renderer>()) if (r.enabled) Want(r.forceRenderingOff, "The bird's " + r.name + " is still in the picture");
            FindButton("Bird: away").onClick.Invoke();
            yield return null; yield return null;

            // A controller can do it all.
            Gamepad pad = PlugIn<Gamepad>();
            yield return null;
            float yaw = (float)Ask(Photo, "Yaw");
            InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState { rightStick = Vector2.right, rightTrigger = 1f });
            for (float until = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < until;) yield return null;
            InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
            yield return null;
            Want(Mathf.Abs((float)Ask(Photo, "Yaw") - yaw) > 5f, "The right stick should walk the camera round");
            object poseWas = GetStatic("PhotoMode", "Pose");
            yield return Tap(pad, pad.rightShoulder);
            yield return null;
            Want(!GetStatic("PhotoMode", "Pose").Equals(poseWas), "The shoulder buttons should change the pose");
            Unplug(pad);
            yield return null;

            // ---- click! with every border ----
            PoseAs("Wave");
            SetOn(Photo, "Room", Vector2.one);
            PointAt(-26f, 10f, 6.2f);
            string[] frames = (string[])GetStatic("PhotoFrames", "Names");
            for (int i = 0; i < frames.Length; i++)
            {
                SetOn(FrogsUIObject, "photoFrame", i);
                UiDo("RefreshPhoto");
                yield return null; yield return null;
                Tell(Photo, "Settle");
                if (i == 1 || i == 2) yield return PhotoScreen("R5-lining-up-" + frames[i].ToLowerInvariant());
                Tell(Photo, "Settle");
                int had = Album().Count;
                FindButton("Take photo").onClick.Invoke();
                yield return WaitFor(() => Showing("photoPrint"), 20f);
                Want(Showing("photoPrint") && Album().Count == had + 1, frames[i] + ": the print should come out and go in the album");
                if (Album().Count == 0) break;
                string file = Album()[0];
                File.Copy(file, PictureAt("R6-print-" + frames[i].ToLowerInvariant() + ".jpg"), true);
                var print = (Texture2D)GetField(FrogsUIObject, "printTexture");
                float shape = print.width / (float)print.height, wanted = i == 1 ? 0.86f : i == 2 ? 1.5f : 16f / 9f;
                Want(Mathf.Abs(shape - wanted) < 0.02f, frames[i] + " came out the wrong shape: " + shape.ToString("0.00"));
                Want(print.height > 850, frames[i] + " should be bigger than the screen: " + print.width + " x " + print.height);
                if (i < 2)
                {
                    for (float until = Time.realtimeSinceStartup + 0.7f; Time.realtimeSinceStartup < until;) yield return null;
                    yield return PhotoScreen("R7-print-" + frames[i].ToLowerInvariant());
                }
                if (i == 2)
                {
                    FindButton("Save a copy").onClick.Invoke();
                    string saved = (string)GetStatic("PhotoAlbum", "LastSaved");
                    Want(saved != null && File.Exists(saved), "Save should put a copy in the pictures folder");
                }
                FindButton("Take another").onClick.Invoke();
                yield return null;
                yield return new WaitForSecondsRealtime(1.1f); // (names go by the second)
            }

            // ---- the photo pages ----
            UiDo("OpenAlbum");
            yield return null; yield return null;
            yield return PhotoScreen("R8-album");
            ClickNamed("Photo Spot 1");
            yield return null;
            Want(Showing("photoPrint"), "A photo in the album should open");
            int before = Album().Count;
            FindButton("Throw away").onClick.Invoke();
            Want(Album().Count == before, "Throwing one away asks first");
            FindButton("Really?").onClick.Invoke();
            yield return null;
            Want(Album().Count == before - 1 && !Showing("photoPrint"), "...and then does it");
            Call(FrogsUIObject, "CloseAlbum");
            yield return null;

            // On a phone held upright.
            SetOn(FrogsUIObject, "photoFrame", 1);
            UiDo("RefreshPhoto");
            yield return PretendScreen(720, 1558);
            Tell(Photo, "Settle");
            yield return PhotoScreen("R9p-photo-mode");
            UiDo("OpenAlbum");
            yield return null; yield return null;
            yield return PhotoScreen("R9p-album");
            Call(FrogsUIObject, "CloseAlbum");
            yield return PretendScreen(1280, 720);

            // Full up?
            SetOn(FrogsUIObject, "photoFrame", 0);
            string any = Album()[0];
            for (int i = 0; Album().Count < 24 && i < 40; i++) File.Copy(any, Path.Combine(Path.GetDirectoryName(any), "Frogs-N-Logs 2025-01-01 10.00." + i.ToString("00") + ".jpg"));
            FindButton("Take photo").onClick.Invoke();
            yield return WaitFor(() => Showing("photoPrint"), 20f);
            Want(Album().Count == 24 && AllVisibleText().Contains("full"), "A full album should say so, and lose nothing");
            FindButton("Take another").onClick.Invoke();
            yield return null;

            // ---- and out again, exactly as it was ----
            Want(Score() == score && Mathf.Approximately(Time.time, clock) && frog.position == frogAt, "Nothing should have moved or counted");
            FindButton("Done").onClick.Invoke();
            yield return null; yield return null;
            Want(!PhotoOn && Showing("menuPanel") && Time.timeScale == 0f, "Done goes back to the pause menu");
            Want(Vector3.Distance(cam.transform.position, stood) < 0.05f && Quaternion.Angle(cam.transform.rotation, faced) < 0.5f && Mathf.Abs(cam.fieldOfView - fov) < 0.1f && cam.nearClipPlane == near,
                "The game's camera should be back where it was");
            Want(((Behaviour)cam.GetComponent(GameType("FollowCamera"))).enabled, "...and following him again");
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.forceRenderingOff) Want(false, r.name + " is still hidden");
            foreach (Transform child in GameObject.Find("Safe Area").transform)
            {
                CanvasGroup g = child.GetComponent<CanvasGroup>();
                if (g != null && child.gameObject.activeInHierarchy) Want(g.alpha > 0.99f, child.name + " is still invisible");
            }
            FindButton("Resume").onClick.Invoke();
            yield return new WaitForSeconds(0.5f);
            Want(IsPlaying() && Time.timeScale == 1f, "Back to the game");
            yield return RealScreen();

            // ---- pictures for the website: what the tutorial teaches, and the log from the play test ----
            PoseAs("Hop");
            yield return Studio(() => PointAt(-58f, 9f, 6.2f), "F1-hop");
            PoseAs("Tongue");
            yield return Studio(() => PointAt(-66f, 8f, 6.4f), "F2-tongue");
            PoseAs("Jump");
            yield return Studio(() => PointAt(-40f, 3f, 6.6f), "F3-jump");
            PoseAs("Hop");
            bird.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(frog.position - frog.forward * 2.3f + frog.right * 1.3f);
            bird.transform.rotation = frog.rotation;
            yield return null;
            yield return Studio(() => PointAt(34f, 14f, 6.4f), "F4-dodge");

            KeepFrogSafe(3000f);
            yield return GoTo(2);
            KeepFrogSafe(3000f);
            Component log = (Component)GameType("DriftingLog").GetMethod("Create").Invoke(null, new object[] { null });
            yield return new WaitForSeconds(0.2f);
            PoseAs("Jump");
            yield return Studio(() =>
            {
                Rigidbody rolling = log.GetComponent<Rigidbody>();
                rolling.interpolation = RigidbodyInterpolation.None;
                Vector3 under = frog.position + frog.forward * 0.45f;
                log.transform.SetPositionAndRotation(new Vector3(under.x, log.transform.position.y, under.z), frog.rotation);
                Physics.SyncTransforms();
                PointAt(-52f, 8f, 7.4f);
            }, "F5-over-the-log");
            UnityEngine.Object.Destroy(log.gameObject);

            // Everybody cheers, in the snow.
            yield return LoadLevel();
            SetStaticProp("GameSettings", "Graphics", Enum("GraphicsTier", "High"));
            UiDo("OpenPartyHere");
            Cast4("Strawberry", "Bumblebee", "Moo", "Galaxy");
            ChoosePlay("TeamUp", 6);
            yield return LetsGo();
            KeepAllSafe();
            yield return new WaitForSeconds(1.5f);
            for (int i = 0; i < 4; i++) PutFrog(i, Vector3.zero + new Vector3(-2.7f + i * 1.8f, 0f, i % 3 == 0 ? 0f : 0.7f));
            yield return null;
            SetStaticField("PhotoMode", "LookHere", true);
            PoseAs("Cheer");
            yield return Studio(() => Tell(Photo, "Settle"), "F6-everybody"); // (photo mode finds the best spot by itself)
            Tell(TheParty, "Close");

            SetStaticField("PhotoMode", "LookHere", false);
            PoseAs("AsYouWere");
            PlayerPrefs.SetString("FNL.hat", hat);
            PlayerPrefs.SetString("FNL.skin", skin);
            PlayerPrefs.Save();
            try { Directory.Delete(Path.Combine(Application.persistentDataPath, album), true); Directory.Delete(pictures, true); } catch (Exception) { }
            SetStaticField("PhotoAlbum", "TestFolder", null);
            SetStaticField("PhotoAlbum", "PicturesFolder", null);
            Assert.IsEmpty(string.Join("\n", wants.ToArray()), "Something about photo mode isn't right");
        }

        // Pause, photo, resume.
        private static IEnumerator Studio(Action aim, string name)
        {
            SetStaticField("ScreenLayout", "TestAspect", (float?)(16f / 9f));
            FrogsUIObject.GetType().GetMethod("OpenMenu").Invoke(FrogsUIObject, new object[] { true });
            Call(FrogsUIObject, "OpenPhotoMode");
            foreach (object f in AllFrogs) SetOn(f, "InvulnerableUntil", 0f); // (no bubble in the picture)
            yield return null;
            if (PhotoOn)
            {
                SetOn(Photo, "Centre", new Vector2(0.5f, 0.5f));
                aim();
                yield return null; yield return null;
                aim();
                Snap(name);
                Call(FrogsUIObject, "ClosePhotoMode");
            }
            else Want(false, "No photo mode for " + name);
            KeepAllSafe();
            Call(FrogsUIObject, "CloseMenu");
            SetStaticField("ScreenLayout", "TestAspect", null);
            yield return null;
        }
    }
}
