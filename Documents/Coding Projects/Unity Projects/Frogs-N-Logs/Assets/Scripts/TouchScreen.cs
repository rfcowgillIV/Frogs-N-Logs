using UnityEngine;

// TouchScreen (added Dec 2026): is the player on a touch screen?
//
// Unity says "touch supported" in every web browser, even on a desktop computer with no touch
// screen, so the first-time tutorial told iMac players to "hold your finger". In the web
// version this asks the browser itself (Plugins/WebGL/FrogsPadRumble.jslib); in the apps it
// keeps Unity's answer. A real touch at any point also counts, so a touch-screen laptop that
// gets tapped switches to the touch words.
public static class TouchScreen
{
    // The play tests pretend either way.
    public static bool? PretendPresent;

    private static bool touched;
    private static int checkedAt = -1;
    private static bool present;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsHasTouchScreen();
#endif

    public static bool Present
    {
        get
        {
            if (PretendPresent.HasValue) return PretendPresent.Value;
            if (Input.touchCount > 0) touched = true;
            if (touched) return true;
            if (checkedAt < 0 || Time.frameCount - checkedAt > 300)
            {
                checkedAt = Time.frameCount;
#if UNITY_WEBGL && !UNITY_EDITOR
                try { present = FrogsHasTouchScreen() == 1; } catch (System.Exception) { present = Application.isMobilePlatform; }
#else
                present = Application.isMobilePlatform || Input.touchSupported;
#endif
            }
            return present;
        }
    }
}
