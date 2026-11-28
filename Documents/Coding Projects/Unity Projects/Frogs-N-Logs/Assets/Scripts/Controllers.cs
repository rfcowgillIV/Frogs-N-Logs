using System;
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
//   left button   (X / Square / Switch Y)      dodge hop
//   top button and shoulders (Y / Triangle)    laser (from the shop)
//   Start / Menu / Options / +                 pause
//   left stick or D-pad                        hop / move around menus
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
        Func<Button, string> n = b => ButtonName(b, kind);
        return "Hop:  left stick\nTongue:  " + n(Button.South) + "     Dodge:  " + n(Button.East) + " or " + n(Button.West)
               + "\nLaser:  " + n(Button.North) + "     Pause:  " + n(Button.Start);
    }

    // ---------------------------------------------------------------- plugging in and out

#if ENABLE_INPUT_SYSTEM
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Changed = null;
        PretendKind = ControllerKind.None;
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
        Action<ControllerKind, bool> handler = Changed;
        if (handler != null) handler(KindOf(device), on);
    }
#endif
}
