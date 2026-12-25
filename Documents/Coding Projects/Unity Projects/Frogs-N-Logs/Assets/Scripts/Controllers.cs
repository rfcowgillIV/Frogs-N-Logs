using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
#endif

public enum ControllerKind { None, Xbox, PlayStation, Switch, Generic }

// Controllers (added Nov 2026): game controllers on every version of the game, read through
// Unity's Input System, which knows the Xbox, PlayStation, Switch and Apple (MFi) controller
// layouts on each platform. Buttons are by position, so every controller plays the same:
//
//   bottom button (A / Cross / Switch B)       tongue, start a round, press a menu button
//   right button  (B / Circle / Switch A)      dodge hop, back out of a menu
//   left button   (X / Square / Switch Y)      jump
//   top button and shoulders (Y / Triangle)    laser (from the shop)
//   Start / Menu / Options / +                 pause
//   left stick or D-pad                        hop / move around menus
//
// Players can change which button does what (Settings > Controls), like the keyboard keys;
// moving and pressing / backing out of menus stay fixed so nobody can lock themselves out.
// Controllers with motors rumble when a fly is eaten, the bird swoops close or the frog is
// caught (switch it off in Settings > Controls).
//
// The game works out which kind of controller is in use so the Controls page can show the
// right picture and button names. The Siri Remote isn't a controller here: Apple TV's remote
// still goes through KeyBindings' Apple layout.
//
// Pairing happens in the device's own Bluetooth settings; once paired, the game just sees it.
//
// Xbox, PlayStation and Switch are trademarks of their owners; the game only names them so
// players can tell which buttons to press.
//
// A frog with a controller: finally, the thumbs to match the tongue.
public static class Controllers
{
    public enum Button { South, East, West, North, Start, Select, L1, R1 }

    // (kind, connected) whenever a controller is plugged in, paired, switched off or unplugged.
    public static event Action<ControllerKind, bool> Changed;

    // The controller kind the play tests pretend is connected (None = use the real one).
    public static ControllerKind PretendKind;

    public static bool Connected
    {
        get
        {
            if (PretendKind != ControllerKind.None) return true;
#if ENABLE_INPUT_SYSTEM
            return Gamepad.current != null;
#else
            return false;
#endif
        }
    }

    // The controller played with most recently.
    public static ControllerKind Kind
    {
        get
        {
            if (PretendKind != ControllerKind.None) return PretendKind;
#if ENABLE_INPUT_SYSTEM
            return KindOf(Gamepad.current);
#else
            return ControllerKind.None;
#endif
        }
    }

#if ENABLE_INPUT_SYSTEM
    public static ControllerKind KindOf(InputDevice device)
    {
        if (device == null) return ControllerKind.None;
        if (device is DualShockGamepad) return ControllerKind.PlayStation;
        if (device is XInputController) return ControllerKind.Xbox;

        // Otherwise go by the names the device reports. Web browsers add the USB vendor
        // number: 054c Sony, 057e Nintendo, 045e Microsoft.
        var d = device.description; // (an InputDeviceDescription)
        string text = (device.GetType().Name + " " + device.layout + " " + d.product + " " + d.manufacturer + " " + d.interfaceName)
            .ToLowerInvariant();
        if (text.Contains("dualsense") || text.Contains("dualshock") || text.Contains("playstation") || text.Contains("sony")
            || text.Contains("054c")) return ControllerKind.PlayStation;
        if (text.Contains("switch") || text.Contains("pro controller") || text.Contains("joy-con") || text.Contains("nintendo")
            || text.Contains("057e")) return ControllerKind.Switch;
        if (text.Contains("xbox") || text.Contains("xinput") || text.Contains("microsoft") || text.Contains("045e"))
            return ControllerKind.Xbox;
        return ControllerKind.Generic;
    }

    private static ButtonControl Control(Gamepad pad, Button b)
    {
        switch (b)
        {
            case Button.South: return pad.buttonSouth;
            case Button.East: return pad.buttonEast;
            case Button.West: return pad.buttonWest;
            case Button.North: return pad.buttonNorth;
            case Button.Start: return pad.startButton;
            case Button.Select: return pad.selectButton;
            case Button.L1: return pad.leftShoulder;
            default: return pad.rightShoulder;
        }
    }
#endif

    // Pressed this frame on any connected controller (two players can share the pond).
    public static bool Down(Button b)
    {
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            ButtonControl c = Control(pad, b);
            if (c != null && c.wasPressedThisFrame) return true;
        }
#endif
        return false;
    }

    // Dec 2026: menu tabs. The left shoulder button or trigger steps left (-1), the right one
    // steps right (+1); 0 if neither was pressed this frame.
    public static int TabStep()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.leftShoulder.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame) return -1;
            if (pad.rightShoulder.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame) return 1;
        }
#endif
        return 0;
    }

    // Dec 2026, photo mode: just the shoulder buttons, and how hard the triggers are being pulled
    // (right minus left, -1..1).
    public static int ShoulderStep()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.leftShoulder.wasPressedThisFrame) return -1;
            if (pad.rightShoulder.wasPressedThisFrame) return 1;
        }
#endif
        return 0;
    }

    public static float TriggerPull()
    {
        float pull = 0f;
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            float p = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if (Mathf.Abs(p) > Mathf.Abs(pull)) pull = p;
        }
#endif
        return Mathf.Abs(pull) < 0.08f ? 0f : Mathf.Clamp(pull, -1f, 1f);
    }

    // Dec 2026: the right stick (-1..1 each way; y = up), for turning the camera.
    public static Vector2 RightStick()
    {
        Vector2 best = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            Vector2 s = pad.rightStick.ReadValue();
            if (s.magnitude < 0.2f) s = Vector2.zero;
            if (s.sqrMagnitude > best.sqrMagnitude) best = s;
        }
#endif
        return Vector2.ClampMagnitude(best, 1f);
    }

    // Dec 2026: the right stick pressed in (R3), which switches camera view.
    public static bool RightStickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.rightStickButton.wasPressedThisFrame) return true;
        }
#endif
        return false;
    }

    // Left stick or D-pad, whichever is pushed further (-1..1 each way; y = up).
    public static Vector2 Stick()
    {
        Vector2 best = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            Vector2 s = pad.leftStick.ReadValue();
            if (s.magnitude < 0.2f) s = Vector2.zero; // a resting stick drifts a little
            Vector2 d = pad.dpad.ReadValue();
            if (d.sqrMagnitude > s.sqrMagnitude) s = d;
            if (s.sqrMagnitude > best.sqrMagnitude) best = s;
        }
#endif
        return Vector2.ClampMagnitude(best, 1f);
    }

    // ---------------------------------------------------------------- Dec 2026: one each

    // When people are playing together everyone has their own controller (PartyInput.cs), so
    // these ask about just one of them.
    public static void PadIds(List<int> ids)
    {
        ids.Clear();
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all) ids.Add(pad.deviceId);
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private static Gamepad Pad(int id)
    {
        foreach (Gamepad pad in Gamepad.all) if (pad.deviceId == id) return pad;
        return null;
    }
#endif

    public static bool PadThere(int id)
    {
#if ENABLE_INPUT_SYSTEM
        return Pad(id) != null;
#else
        return false;
#endif
    }

    public static string PadName(int id)
    {
#if ENABLE_INPUT_SYSTEM
        return NameOf(Pad(id));
#else
        return Name(ControllerKind.None);
#endif
    }

    public static ControllerKind PadKind(int id)
    {
#if ENABLE_INPUT_SYSTEM
        return KindOf(Pad(id));
#else
        return ControllerKind.None;
#endif
    }

    public static bool PadDown(int id, Button b)
    {
#if ENABLE_INPUT_SYSTEM
        Gamepad pad = Pad(id);
        ButtonControl c = pad != null ? Control(pad, b) : null;
        return c != null && c.wasPressedThisFrame;
#else
        return false;
#endif
    }

    public static bool PadActionDown(int id, string action)
    {
        int m = Mask(action);
        for (int b = 0; b <= (int)Button.R1; b++)
        {
            if ((m & (1 << b)) != 0 && PadDown(id, (Button)b)) return true;
        }
        return false;
    }

    public static Vector2 PadStick(int id)
    {
#if ENABLE_INPUT_SYSTEM
        Gamepad pad = Pad(id);
        if (pad == null) return Vector2.zero;
        Vector2 s = pad.leftStick.ReadValue();
        if (s.magnitude < 0.2f) s = Vector2.zero;
        Vector2 d = pad.dpad.ReadValue();
        return Vector2.ClampMagnitude(d.sqrMagnitude > s.sqrMagnitude ? d : s, 1f);
#else
        return Vector2.zero;
#endif
    }

    // Just this player's controller buzzes. (In a browser and on Apple devices the game can't
    // choose which one, so nobody's does there.)
    public static void RumblePad(int id, float low, float high, float seconds)
    {
        if (!GameSettings.Rumble) return;
        RumbleCount++;
#if ENABLE_INPUT_SYSTEM && !((UNITY_WEBGL || UNITY_IOS || UNITY_TVOS) && !UNITY_EDITOR)
        Gamepad pad = Pad(id);
        if (pad == null) return;
        pad.SetMotorSpeeds(Mathf.Clamp01(low), Mathf.Clamp01(high));
        rumbleUntil = Mathf.Max(rumbleUntil, Time.unscaledTime + seconds);
        rumbling = true;
        RumbleStopper.Ensure();
#endif
    }

    // ---------------------------------------------------------------- names

    public static string Name(ControllerKind kind)
    {
        switch (kind)
        {
            case ControllerKind.Xbox: return "Xbox controller";
            case ControllerKind.PlayStation: return "PlayStation controller";
            case ControllerKind.Switch: return "Switch controller";
            default: return "Game controller";
        }
    }

    // Nov 2026: the controller's own name, as the device reports it, so a player sees
    // "DualSense Wireless Controller" rather than just "PlayStation controller". On Apple
    // devices (iPhone, iPad, Apple TV, Mac, and Safari on them) this can be the name the
    // player gave it in Bluetooth settings, e.g. "Cosmic Red DualSense". Falls back to the
    // kind's name when the device reports nothing useful.
    public static string CurrentName
    {
        get
        {
            if (PretendKind != ControllerKind.None) return Name(PretendKind);
#if ENABLE_INPUT_SYSTEM
            return NameOf(Gamepad.current);
#else
            return Name(ControllerKind.None);
#endif
        }
    }

    // The name in the last "connected" / "disconnected" change.
    public static string LastChangedName { get; private set; }

#if ENABLE_INPUT_SYSTEM
    public static string NameOf(InputDevice device)
    {
        if (device == null) return Name(ControllerKind.None);
        return CleanName(device.description.product) ?? Name(KindOf(device));
    }
#endif

    public const int MaxNameLength = 32;

    // Tidies the name a device or browser reports, or returns null if there's nothing useful:
    //   Chrome:   "DualSense Wireless Controller (STANDARD GAMEPAD Vendor: 054c Product: 0ce6)"
    //   Firefox:  "054c-0ce6-DualSense Wireless Controller"
    //   Windows:  "Xbox 360 Controller (XInput STANDARD GAMEPAD)"
    public static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        string n = raw.Trim();
        n = System.Text.RegularExpressions.Regex.Replace(n, @"^[0-9a-fA-F]{1,4}-[0-9a-fA-F]{1,4}-", "");
        int paren = n.IndexOf('(');
        if (paren > 0)
        {
            string inside = n.Substring(paren).ToLowerInvariant();
            if (inside.Contains("vendor") || inside.Contains("standard gamepad") || inside.Contains("xinput")) n = n.Substring(0, paren);
        }
        n = n.Replace('_', ' ').Trim();
        string lower = n.ToLowerInvariant();
        if (n.Length < 2 || lower == "gamepad" || lower == "standard gamepad" || lower == "controller" || lower == "joystick"
            || lower == "game controller" || lower == "unknown") return null;
        if (n.Length > MaxNameLength) n = n.Substring(0, MaxNameLength - 1).TrimEnd() + "…";
        return n;
    }

    // What's printed on the button in that position.
    public static string ButtonName(Button b, ControllerKind kind)
    {
        switch (kind)
        {
            case ControllerKind.PlayStation:
                switch (b)
                {
                    case Button.South: return "Cross";
                    case Button.East: return "Circle";
                    case Button.West: return "Square";
                    case Button.North: return "Triangle";
                    case Button.Start: return "Options";
                    case Button.Select: return "Share";
                    case Button.L1: return "L1";
                    default: return "R1";
                }
            case ControllerKind.Switch:
                switch (b)
                {
                    case Button.South: return "B";
                    case Button.East: return "A";
                    case Button.West: return "Y";
                    case Button.North: return "X";
                    case Button.Start: return "+";
                    case Button.Select: return "−"; // minus sign
                    case Button.L1: return "L";
                    default: return "R";
                }
            case ControllerKind.Xbox:
                switch (b)
                {
                    case Button.South: return "A";
                    case Button.East: return "B";
                    case Button.West: return "X";
                    case Button.North: return "Y";
                    case Button.Start: return "Menu";
                    case Button.Select: return "View";
                    case Button.L1: return "LB";
                    default: return "RB";
                }
            default:
                switch (b)
                {
                    case Button.South: return "A";
                    case Button.East: return "B";
                    case Button.West: return "X";
                    case Button.North: return "Y";
                    // Apple's controllers call it Menu; most others say Start.
                    case Button.Start: return KeyBindings.AppleLayout ? "Menu" : "Start";
                    case Button.Select: return KeyBindings.AppleLayout ? "Options" : "Select";
                    case Button.L1: return "L1";
                    default: return "R1";
                }
        }
    }

    // The short "how to play" for the title screen.
    public static string HowToPlay(ControllerKind kind)
    {
        return "Hop:  left stick     Jump:  " + ActionButtonNames(KeyBindings.Jump, kind, 1)
               + "\nTongue:  " + ActionButtonNames(KeyBindings.Tongue, kind, 1)
               + "     Dodge:  " + ActionButtonNames(KeyBindings.DodgeHop, kind, 1)
               + "\nLaser:  " + ActionButtonNames(KeyBindings.Laser, kind, 1)
               + "     Pause:  " + ActionButtonNames(KeyBindings.Pause, kind, 1)
               + "\nCamera:  right stick (press it in to switch view)";
    }

    // ---------------------------------------------------------------- which button does what

    // The actions a controller button can be changed for (moving is always the stick / D-pad).
    public static readonly string[] Actions = { KeyBindings.Tongue, KeyBindings.Jump, KeyBindings.DodgeHop, KeyBindings.Laser, KeyBindings.Pause };

    private static int Bit(Button b) { return 1 << (int)b; }

    public static int DefaultMask(string action)
    {
        switch (action)
        {
            case KeyBindings.Tongue: return Bit(Button.South);
            case KeyBindings.DodgeHop: return Bit(Button.East);
            case KeyBindings.Jump: return Bit(Button.West);
            case KeyBindings.Laser: return Bit(Button.North) | Bit(Button.L1) | Bit(Button.R1);
            case KeyBindings.Pause: return Bit(Button.Start) | Bit(Button.Select);
            default: return 0;
        }
    }

    public static int Mask(string action)
    {
        int m = GameSettings.GetPadButtons(action);
        if (m > 0) return m;
        // Not changed: the default, minus any button the player has since given to another
        // action (e.g. someone who set the left button to dodge before Jump existed).
        int d = DefaultMask(action);
        foreach (string other in Actions)
        {
            int saved = other == action ? 0 : GameSettings.GetPadButtons(other);
            if (saved > 0) d &= ~saved;
        }
        return d != 0 ? d : DefaultMask(action);
    }

    public static List<Button> ButtonsFor(string action)
    {
        var list = new List<Button>();
        int m = Mask(action);
        foreach (Button b in (Button[])Enum.GetValues(typeof(Button)))
        {
            if ((m & Bit(b)) != 0) list.Add(b);
        }
        return list;
    }

    // "B or X", "Y, LB or RB" (at most `max` names; 0 = all).
    public static string ActionButtonNames(string action, ControllerKind kind, int max = 0)
    {
        List<Button> buttons = ButtonsFor(action);
        if (max > 0 && buttons.Count > max) buttons = buttons.GetRange(0, max);
        var names = new List<string>();
        foreach (Button b in buttons) names.Add(ButtonName(b, kind));
        if (names.Count <= 1) return names.Count == 1 ? names[0] : "-";
        return string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " or " + names[names.Count - 1];
    }

    public static bool ActionDown(string action)
    {
        int m = Mask(action);
        foreach (Button b in (Button[])Enum.GetValues(typeof(Button)))
        {
            if ((m & Bit(b)) != 0 && Down(b)) return true;
        }
        return false;
    }

    // Give an action one button. Another action that used it gives it up (and if that leaves it
    // with none, it takes this action's old buttons, like swapping keys).
    public static void Assign(string action, Button button)
    {
        int old = Mask(action);
        int bit = Bit(button);
        foreach (string other in Actions)
        {
            if (other == action) continue;
            int m = Mask(other);
            if ((m & bit) == 0) continue;
            m &= ~bit;
            if (m == 0) m = old & ~bit;
            if (m != 0) GameSettings.SetPadButtons(other, m);
        }
        GameSettings.SetPadButtons(action, bit);
    }

    public static void ResetButtons()
    {
        foreach (string action in Actions) GameSettings.ClearPadButtons(action);
    }

    // Whichever controller button was just pressed (for changing a button), if any.
    public static bool AnyButtonDown(out Button pressed)
    {
        foreach (Button b in (Button[])Enum.GetValues(typeof(Button)))
        {
            if (Down(b)) { pressed = b; return true; }
        }
        pressed = Button.South;
        return false;
    }

    // ---------------------------------------------------------------- rumble

    // For the play tests: how many rumbles were asked for, and the strongest recent one.
    public static int RumbleCount { get; private set; }
    public static float LastRumble { get; private set; }
    private static float rumbleUntil;
    private static bool rumbling;

    // Nov 2026: what the connected controller can do.
    //   None      can't rumble here (or no controller)
    //   Classic   two motors, a plain buzz (most controllers, and every web browser)
    //   Detailed  fine-grained haptics: crisp taps of different sharpness (a DualSense, and
    //             other controllers Apple's haptics support, in the iPhone, iPad and Apple TV
    //             apps). Settings > Controls then offers Classic or Detailed.
    // How it's sent:
    //   Web       the browser's own gamepad rumble (Plugins/WebGL/FrogsPadRumble.jslib):
    //             Unity's Input System can't rumble in a browser.
    //   Apple     Apple's Game Controller haptics (Plugins/Apple/FrogsHaptics.mm): Unity's
    //             Input System can't rumble on iPhone, iPad or Apple TV.
    //   Others    Unity's Input System (Xbox on Windows; PlayStation on Windows, Mac and Linux).
    // DualSense trigger effects and Switch HD Rumble's sound-like buzzing need Sony's and
    // Nintendo's own console tools, so they aren't here.
    public enum RumbleSupport { None, Classic, Detailed }

    // The play tests pretend a controller's rumble kind.
    public static RumbleSupport? PretendSupport;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsPadCanRumble();
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FrogsPadRumble(float strong, float weak, int milliseconds);
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsIsAppleMobileWeb();
#endif

#if (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
    // Apple's Game Controller haptics (Plugins/Apple/FrogsHaptics.mm): built into the app on
    // iPhone, iPad and Apple TV; a FrogsHaptics.bundle in the Mac app (Plugins/macOS, built by
    // .github/workflows/native-plugins.yml). Dec 2026: the Mac app uses it too, because the
    // Input System can't rumble PlayStation controllers over Bluetooth (a known Unity bug).
#if UNITY_STANDALONE_OSX
    private const string HapticsLib = "FrogsHaptics";
#else
    private const string HapticsLib = "__Internal";
#endif
    [System.Runtime.InteropServices.DllImport(HapticsLib)] private static extern int FrogsHapticsSupport();
    [System.Runtime.InteropServices.DllImport(HapticsLib)] private static extern void FrogsHapticsPlay(float intensity, float sharpness, float seconds, int detailed);
    [System.Runtime.InteropServices.DllImport(HapticsLib)] private static extern void FrogsHapticsStop();
    private static bool appleHapticsMissing; // the Mac bundle didn't load: use the Input System

    private static bool AppleHapticsSupport()
    {
        if (appleHapticsMissing) return false;
        try { return FrogsHapticsSupport() != 0; }
        catch (System.Exception) { appleHapticsMissing = true; return false; }
    }

    private static bool AppleHapticsPlay(float low, float high, float seconds)
    {
        if (appleHapticsMissing) return false;
        bool detailed = GameSettings.RumbleStyle == 1;
        float ratio = high / Mathf.Max(low + high, 0.001f);
        float sharpness = detailed ? 0.35f + 0.6f * ratio : 0.15f + 0.3f * ratio;
        try { FrogsHapticsPlay(Mathf.Max(low, high), sharpness, Mathf.Max(seconds, 0.05f), detailed ? 1 : 0); return true; }
        catch (System.Exception) { appleHapticsMissing = true; return false; }
    }

    private static void AppleHapticsStop()
    {
        if (appleHapticsMissing) return;
        try { FrogsHapticsStop(); }
        catch (System.Exception) { appleHapticsMissing = true; }
    }
#endif

    // On the web, why a controller can't rumble (Safari on iPad / iPhone doesn't allow it).
    public static bool WebBlocksRumble
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return FrogsIsAppleMobileWeb() != 0;
#else
            return false;
#endif
        }
    }

    public static RumbleSupport Support
    {
        get
        {
            if (PretendSupport.HasValue) return PretendSupport.Value;
            if (!Connected) return RumbleSupport.None;
#if UNITY_WEBGL && !UNITY_EDITOR
            return FrogsPadCanRumble() != 0 ? RumbleSupport.Classic : RumbleSupport.None;
#elif (UNITY_IOS || UNITY_TVOS) && !UNITY_EDITOR
            return AppleHapticsSupport() ? RumbleSupport.Detailed : RumbleSupport.None;
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (AppleHapticsSupport()) return RumbleSupport.Detailed;
            return appleHapticsMissing && InputSystemCanRumble(Gamepad.current) ? RumbleSupport.Classic : RumbleSupport.None;
#elif ENABLE_INPUT_SYSTEM
            return InputSystemCanRumble(Gamepad.current) ? RumbleSupport.Classic : RumbleSupport.None;
#else
            return RumbleSupport.None;
#endif
        }
    }

#if ENABLE_INPUT_SYSTEM
    // Xbox (XInput) and PlayStation controllers have rumble in the Input System on Windows,
    // Mac and Linux; for other controllers there it doesn't (e.g. Switch controllers).
    private static bool InputSystemCanRumble(Gamepad pad)
    {
        return pad is XInputController || pad is DualShockGamepad;
    }
#endif

    // Buzz every connected controller: low = the big heavy motor, high = the small quick one.
    // With detailed haptics, the same call becomes a crisp tap that fades (sharper when
    // "high" is the bigger number).
    public static void Rumble(float low, float high, float seconds)
    {
        // Playing on a phone with no controller: the phone itself buzzes (PhoneVibration.cs).
        if (!Connected) PhoneVibration.Play(Mathf.Max(low, high), seconds);
        if (!GameSettings.Rumble) return;
        RumbleCount++;
        LastRumble = Mathf.Max(low, high);
        low = Mathf.Clamp01(low);
        high = Mathf.Clamp01(high);
#if UNITY_WEBGL && !UNITY_EDITOR
        FrogsPadRumble(low, high, Mathf.RoundToInt(seconds * 1000f));
        return;
#elif (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
        if (AppleHapticsPlay(low, high, seconds)) return;
#endif
#if ENABLE_INPUT_SYSTEM && !(UNITY_WEBGL && !UNITY_EDITOR)
        if (Gamepad.all.Count == 0) return;
        foreach (Gamepad pad in Gamepad.all) pad.SetMotorSpeeds(low, high);
        rumbleUntil = Mathf.Max(rumbleUntil, Time.unscaledTime + seconds);
        rumbling = true;
        RumbleStopper.Ensure();
#endif
    }

    public static void StopRumble()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FrogsPadRumble(0f, 0f, 0);
#elif (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
        AppleHapticsStop();
#endif
#if ENABLE_INPUT_SYSTEM && !(UNITY_WEBGL && !UNITY_EDITOR)
        if (!rumbling) return;
        rumbling = false;
        rumbleUntil = 0f;
        foreach (Gamepad pad in Gamepad.all) pad.ResetHaptics();
#endif
    }

    // Stops the motors when the buzz is over, when the game pauses and when the app is hidden.
    private class RumbleStopper : MonoBehaviour
    {
        private static RumbleStopper instance;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("Rumble") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RumbleStopper>();
        }

        void Update()
        {
            if (rumbling && (Time.unscaledTime >= rumbleUntil || Time.timeScale == 0f || !GameSettings.Rumble)) StopRumble();
        }

        void OnApplicationPause(bool paused) { if (paused) StopRumble(); }
        void OnApplicationFocus(bool focused) { if (!focused) StopRumble(); }
        void OnDestroy() { StopRumble(); if (instance == this) instance = null; }
    }

    // ---------------------------------------------------------------- plugging in and out

#if ENABLE_INPUT_SYSTEM
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Changed = null;
        PretendKind = ControllerKind.None;
        ControllerSkins.PretendName = null;
        RumbleCount = 0;
        rumbling = false;
        PretendSupport = null;
        InputSystem.onDeviceChange -= OnDeviceChange;
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (!(device is Gamepad)) return;
        bool on;
        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) on = true;
        else if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected) on = false;
        else return;
        LastChangedName = NameOf(device);
        Action<ControllerKind, bool> handler = Changed;
        if (handler != null) handler(KindOf(device), on);
    }
#endif
}
