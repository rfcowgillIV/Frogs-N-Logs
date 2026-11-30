using UnityEngine;

// PhoneVibration (added Nov 2026): the phone itself buzzes along with the game (a tick for a
// fly, a thump when the bird swoops close, a big buzz when the frog is caught), using the same
// moments as controller rumble (Controllers.Rumble). Only while no controller is connected,
// since then the player is holding the phone. Switch it off in Settings > Controls; the
// switch only appears on devices that can vibrate.
//
//   Android app   the phone's vibrator, with strength on Android 8 and newer
//   iPhone app    the Taptic Engine through Core Haptics (Plugins/Apple/FrogsHaptics.mm);
//                 iPads have no vibration motor, so it stays hidden there
//   Web           the browser's vibrate() on phones that have it (Chrome / Firefox on
//                 Android; Safari on iPhone doesn't offer it to web pages)
//
// Good vibrations, pond edition.
public static class PhoneVibration
{
    // The play tests pretend the device can (or can't) vibrate.
    public static bool? PretendSupported;

    // How many buzzes were sent (for the play tests).
    public static int Count { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        PretendSupported = null;
        Count = 0;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsCanVibrate();
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FrogsVibrate(int milliseconds);
#elif UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsPhoneHapticsSupport();
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FrogsPhoneHapticsPlay(float intensity, float sharpness, float seconds);
#elif UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int sdk = -1;
    private static bool? hasAmplitude;

    private static AndroidJavaObject Vibrator
    {
        get
        {
            if (sdk >= 0) return vibrator;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            catch (System.Exception) { sdk = 0; vibrator = null; }
            return vibrator;
        }
    }
#endif

    private static bool? supported;

    public static bool Supported
    {
        get
        {
            if (PretendSupported.HasValue) return PretendSupported.Value;
            if (supported.HasValue) return supported.Value;
#if UNITY_WEBGL && !UNITY_EDITOR
            supported = FrogsCanVibrate() != 0;
#elif UNITY_IOS && !UNITY_EDITOR
            supported = FrogsPhoneHapticsSupport() != 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { supported = Vibrator != null && Vibrator.Call<bool>("hasVibrator"); }
            catch (System.Exception) { supported = false; }
#else
            supported = false;
#endif
            return supported.Value;
        }
    }

    // strength 0..1. Short and light for small things, so it never gets tiring.
    public static void Play(float strength, float seconds)
    {
        if (!Supported || !GameSettings.PhoneVibrate) return;
        strength = Mathf.Clamp01(strength);
        seconds = Mathf.Clamp(seconds, 0.02f, 0.4f);
        Count++;
        if (PretendSupported.HasValue) return;
        int ms = Mathf.Max(10, Mathf.RoundToInt(seconds * 1000f * (0.4f + 0.6f * strength)));
#if UNITY_WEBGL && !UNITY_EDITOR
        FrogsVibrate(ms);
#elif UNITY_IOS && !UNITY_EDITOR
        FrogsPhoneHapticsPlay(0.35f + 0.65f * strength, 0.5f, seconds);
#elif UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            AndroidJavaObject v = Vibrator;
            if (v == null)
            {
                Handheld.Vibrate(); // (also tells Unity the app needs the VIBRATE permission)
                return;
            }
            if (sdk >= 26)
            {
                if (!hasAmplitude.HasValue) hasAmplitude = v.Call<bool>("hasAmplitudeControl");
                int amplitude = hasAmplitude.Value ? Mathf.Clamp(Mathf.RoundToInt(strength * 255f), 30, 255) : -1;
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amplitude))
                {
                    v.Call("vibrate", effect);
                }
            }
            else
            {
                v.Call("vibrate", (long)ms);
            }
        }
        catch (System.Exception) { }
#endif
    }
}
