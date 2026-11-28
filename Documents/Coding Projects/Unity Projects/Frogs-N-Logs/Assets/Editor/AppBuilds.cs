// AppBuilds.cs (added Nov 2026): builds the game as a real app for each platform.
//
// Used by .github/workflows/apps.yml, one Unity session per platform:
//   -executeMethod FrogsNLogs.EditorTools.AppBuilds.Build
//   FROGS_APP_TARGET = android | windows | mac | linux | ios | tvos | tvos-sim
//   FROGS_APP_PATH   = output folder
//   FROGS_VERSION    = version shown to players, e.g. 1.0.0 (optional)
//   FROGS_BUILD_NUMBER = whole number that goes up every build (optional, Android needs it)
//
// Android: a 64-bit APK you can install straight onto a phone or tablet (no Play Store).
// Windows / Linux: a folder with the game in it. Mac: one app that runs on Apple silicon
// (M-series) and Intel Macs. iOS: an Xcode project (signing happens on a Mac later).
// Apple TV (Nov 2026): an Xcode project for a real Apple TV (tvos), or one for the Apple TV
// simulator on a Mac (tvos-sim), which the app tests run. Built on a Mac (apps.yml).
// Apps ask for the screen's own frame rate (120 Hz on ProMotion, etc.); see GraphicsManager.
//
// Hop on any platform.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FrogsNLogs.EditorTools
{
    public static class AppBuilds
    {
        public const string AppId = "com.freddietindlecowgill.frogsnlogs";
        public const string Company = "Freddie Tindle-Cowgill";
        public const string Product = "Frogs-N-Logs";
        private const string IconPath = "Assets/Art/Icon/AppIcon.png";

        [MenuItem("Tools/Frogs-N-Logs/Build App/Android")] public static void MenuAndroid() { Run("android", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/Windows")] public static void MenuWindows() { Run("windows", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/Mac")] public static void MenuMac() { Run("mac", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/Linux")] public static void MenuLinux() { Run("linux", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/iOS (Xcode project)")] public static void MenuIOS() { Run("ios", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/Apple TV (Xcode project)")] public static void MenuTvOS() { Run("tvos", false); }
        [MenuItem("Tools/Frogs-N-Logs/Build App/Apple TV simulator (Xcode project)")] public static void MenuTvOSSim() { Run("tvos-sim", false); }
        private const string TvArtFolder = "Assets/Art/Icon/TV/";

        // Batch mode entry point.
        public static void Build()
        {
            Run(Environment.GetEnvironmentVariable("FROGS_APP_TARGET") ?? "linux", true);
        }

        private static void Run(string target, bool exitWhenDone)
        {
            int exitCode;
            try
            {
                exitCode = BuildFor(target.Trim().ToLowerInvariant()) ? 0 : 2;
            }
            catch (Exception e)
            {
                Debug.LogError("[FrogsApp] Build failed: " + e);
                exitCode = 3;
            }
            if (exitWhenDone) EditorApplication.Exit(exitCode);
        }

        private static bool BuildFor(string target)
        {
            string root = Environment.GetEnvironmentVariable("FROGS_APP_PATH");
            if (string.IsNullOrEmpty(root)) root = "Build/Apps/" + target;
            Directory.CreateDirectory(root);

            ApplyCommonSettings();

            BuildTarget buildTarget;
            BuildTargetGroup group;
            string location;
            switch (target)
            {
                case "android":
                    buildTarget = BuildTarget.Android; group = BuildTargetGroup.Android;
                    SetupAndroid();
                    location = Path.Combine(root, "Frogs-N-Logs.apk");
                    break;
                case "windows":
                    buildTarget = BuildTarget.StandaloneWindows64; group = BuildTargetGroup.Standalone;
                    location = Path.Combine(root, "Frogs-N-Logs.exe");
                    break;
                case "mac":
                    buildTarget = BuildTarget.StandaloneOSX; group = BuildTargetGroup.Standalone;
                    SetupMac();
                    location = Path.Combine(root, "Frogs-N-Logs.app");
                    break;
                case "ios":
                    buildTarget = BuildTarget.iOS; group = BuildTargetGroup.iOS;
                    SetupIOS();
                    location = root;
                    break;
                case "tvos":
                case "tvos-sim":
                    buildTarget = BuildTarget.tvOS; group = BuildTargetGroup.tvOS;
                    SetupTvOS(target == "tvos-sim");
                    location = root;
                    break;
                default:
                    buildTarget = BuildTarget.StandaloneLinux64; group = BuildTargetGroup.Standalone;
                    location = Path.Combine(root, "Frogs-N-Logs.x86_64");
                    break;
            }

            if (EditorUserBuildSettings.activeBuildTarget != buildTarget)
            {
                Debug.Log("[FrogsApp] Switching to " + buildTarget);
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, buildTarget);
            }
            // Apple TV icons are set once the editor is on Apple TV, so every icon slot is known.
            if (buildTarget == BuildTarget.tvOS) SetTvIcons();

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { "Assets/_Scenes.unity" };

            Debug.Log("[FrogsApp] Building " + target + " " + PlayerSettings.bundleVersion + " -> " + location);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = location,
                target = buildTarget,
                options = BuildOptions.None
            });
            BuildSummary s2 = report.summary;
            Debug.Log("[FrogsApp] Build result: " + s2.result + " | errors: " + s2.totalErrors
                      + " | size: " + (s2.totalSize / (1024 * 1024)) + " MB");
            return s2.result == BuildResult.Succeeded;
        }

        private static void ApplyCommonSettings()
        {
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = Product;
            string version = Environment.GetEnvironmentVariable("FROGS_VERSION");
            PlayerSettings.bundleVersion = string.IsNullOrEmpty(version) ? "1.0.0" : version.TrimStart('v');

            foreach (NamedBuildTarget t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.tvOS })
            {
                PlayerSettings.SetApplicationIdentifier(t, AppId);
            }

            // Any way up: the menus and camera adapt to landscape and portrait (ScreenLayout.cs).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;

            // Desktop: full screen window, resizable if the player leaves full screen.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                Debug.Log("[FrogsApp] App icon set");
            }
            else
            {
                Debug.LogWarning("[FrogsApp] App icon not found at " + IconPath);
            }
        }

        private static void SetupAndroid()
        {
            int number;
            if (!int.TryParse(Environment.GetEnvironmentVariable("FROGS_BUILD_NUMBER"), out number) || number < 1) number = 1;
            PlayerSettings.Android.bundleVersionCode = number;
            // 64-bit (required by Android phones and Google Play), compiled to native code.
            // ARM64 for phones and tablets, plus x86-64 for Chromebooks, Intel tablets and
            // Android emulators (the app tests run on one).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            EditorUserBuildSettings.buildAppBundle = false; // APK: installs straight onto a device
            // Smooth frame pacing on 90/120 Hz Android screens.
            PlayerSettings.Android.optimizedFramePacing = true;
            // Signed with Unity's debug key for now (fine for installing yourself; the Play Store
            // needs a real upload key later).
        }

        private static void SetupMac()
        {
            // One app for both Apple silicon (M-series) and Intel Macs. The setting lives in the Mac
            // build module, so set it by reflection (this file also compiles without that module).
            try
            {
                Type ubs = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("UnityEditor.OSXStandalone.UserBuildSettings", false))
                    .FirstOrDefault(t => t != null);
                PropertyInfo arch = ubs != null ? ubs.GetProperty("architecture", BindingFlags.Public | BindingFlags.Static) : null;
                if (arch != null)
                {
                    object universal = Enum.Parse(arch.PropertyType, "x64ARM64");
                    arch.SetValue(null, universal);
                    Debug.Log("[FrogsApp] Mac build: Apple silicon + Intel (universal)");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FrogsApp] Couldn't set the Mac architecture: " + e.Message);
            }
            PlayerSettings.macRetinaSupport = true;
        }

        private static void SetupIOS()
        {
            PlayerSettings.iOS.buildNumber = Environment.GetEnvironmentVariable("FROGS_BUILD_NUMBER") ?? "1";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = false;
            // TODO (with the Apple Developer account): add CADisableMinimumFrameDurationOnPhone to
            // Info.plist so iPhone Pro models can run at 120 Hz too (iPads allow it already).
        }

        // ---- Apple TV (Nov 2026) ----
        // The Apple TV settings live in the Apple TV build module, so they're set by name (this
        // file also has to compile on the build machines that don't have that module).
        private static void SetupTvOS(bool simulator)
        {
            Type tv = typeof(PlayerSettings).GetNestedType("tvOS", BindingFlags.Public | BindingFlags.Static);
            SetByName(tv, "sdkVersion", simulator ? "Simulator" : "Device");
            // Plays with just the Siri Remote; game controllers are a bonus.
            SetByName(tv, "requireExtendedGameController", false);
            SetByName(tv, "targetOSVersionString", "17.0");
            // Apple silicon and Intel Macs can both run the simulator build.
            SetByName(tv, "simulatorSdkArchitecture", "Universal");
            SetTvBuildNumber(Environment.GetEnvironmentVariable("FROGS_BUILD_NUMBER") ?? "1");
            Debug.Log("[FrogsApp] Apple TV build for the " + (simulator ? "simulator" : "real Apple TV"));
        }

        private static void SetByName(Type type, string property, object value)
        {
            PropertyInfo p = type != null ? type.GetProperty(property, BindingFlags.Public | BindingFlags.Static) : null;
            if (p == null) { Debug.LogWarning("[FrogsApp] Apple TV setting not found: " + property); return; }
            try
            {
                object v = value is string && p.PropertyType.IsEnum ? Enum.Parse(p.PropertyType, (string)value) : value;
                p.SetValue(null, v);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FrogsApp] Couldn't set " + property + ": " + e.Message);
            }
        }

        private static void SetTvBuildNumber(string number)
        {
            Type tv = typeof(PlayerSettings).GetNestedType("tvOS", BindingFlags.Public | BindingFlags.Static);
            PropertyInfo prop = tv != null ? tv.GetProperty("buildNumber", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static) : null;
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, number);
                Debug.Log("[FrogsApp] Apple TV build number " + number);
                return;
            }
            foreach (MethodInfo m in typeof(PlayerSettings).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (m.Name != "SetBuildNumber") continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != 2 || ps[1].ParameterType != typeof(string)) continue;
                object targetArg = null;
                if (ps[0].ParameterType == typeof(NamedBuildTarget)) targetArg = NamedBuildTarget.tvOS;
                else if (ps[0].ParameterType == typeof(BuildTargetGroup)) targetArg = BuildTargetGroup.tvOS;
                else if (ps[0].ParameterType == typeof(string)) targetArg = "tvOS";
                if (targetArg == null) continue;
                m.Invoke(null, new[] { targetArg, number });
                Debug.Log("[FrogsApp] Apple TV build number " + number + " (" + ps[0].ParameterType.Name + ")");
                return;
            }
            Debug.LogWarning("[FrogsApp] Couldn't set the Apple TV build number");
        }

        // Layered app icons (the frog floats over the pond) and the Top Shelf banners, from
        // Assets/Art/Icon/TV (made by tools/make_tv_art.py). Matched to each size Apple asks for.
        private static void SetTvIcons()
        {
            AssetDatabase.Refresh();
            NamedBuildTarget tv = NamedBuildTarget.tvOS;
            PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(tv);
            int set = 0;
            foreach (PlatformIconKind kind in kinds)
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(tv, kind);
                foreach (PlatformIcon icon in icons)
                {
                    string name = TvArtName(icon.width, icon.height);
                    string about = kind + " " + icon.width + "x" + icon.height + " (layers " + icon.minLayerCount + "-" + icon.maxLayerCount + ")";
                    if (name == null)
                    {
                        Debug.LogWarning("[FrogsApp] No Apple TV art for " + about);
                        continue;
                    }
                    Texture2D front = LoadTvArt(name + "-Front.png");
                    Texture2D back = LoadTvArt(name + "-Back.png");
                    Texture2D single = LoadTvArt(name + ".png");
                    Texture2D[] layers;
                    if (front != null && back != null && icon.maxLayerCount >= 2)
                    {
                        // Front to back: the frog, then the pond.
                        layers = new Texture2D[icon.maxLayerCount];
                        layers[0] = front;
                        layers[1] = back;
                    }
                    else
                    {
                        Texture2D only = single ?? back ?? front;
                        if (only == null)
                        {
                            Debug.LogWarning("[FrogsApp] Missing Apple TV art " + name + " for " + about);
                            continue;
                        }
                        layers = new Texture2D[Mathf.Max(1, icon.maxLayerCount)];
                        for (int i = 0; i < layers.Length && i < Mathf.Max(1, icon.minLayerCount); i++) layers[i] = only;
                    }
                    icon.SetTextures(layers);
                    set++;
                    Debug.Log("[FrogsApp] Apple TV art " + name + " -> " + about);
                }
                PlayerSettings.SetPlatformIcons(tv, kind, icons);
            }
            Debug.Log("[FrogsApp] Apple TV icons set: " + set);
        }

        private static Texture2D LoadTvArt(string file)
        {
            string path = TvArtFolder + file;
            if (!File.Exists(path)) return null;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            if (tex == null)
            {
                Debug.LogWarning("[FrogsApp] " + path + " exists but didn't load as a texture (" + AssetDatabase.GetMainAssetTypeAtPath(path) + ")");
            }
            return tex;
        }

        private static string TvArtName(int w, int h)
        {
            if (w == 400 && h == 240) return "TVIcon-Small";
            if (w == 800 && h == 480) return "TVIcon-Small@2x";
            if (w == 1280 && h == 768) return "TVIcon-Large";
            if (w == 1920 && h == 720) return "TVTopShelf";
            if (w == 3840 && h == 1440) return "TVTopShelf@2x";
            if (w == 2320 && h == 720) return "TVTopShelfWide";
            if (w == 4640 && h == 1440) return "TVTopShelfWide@2x";
            return null;
        }
    }
}
