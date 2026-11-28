using UnityEngine;

// KeyBindings (added Nov 2026): keyboard controls players can change in Pause > Controls.
//
// Each action has one changeable key (WASD + P by default). The arrow keys always work
// as well, so nobody can lock themselves out by remapping. Start is always Space/Enter
// and Escape always pauses for the same reason.
//
// Gamepads work too (Nov 2026): left stick moves, A starts (and dodge-hops while playing),
// B flicks the tongue, X fires the laser, Start pauses.
//
// Apple TV, iPhone and iPad (Nov 2026): Apple numbers controller buttons differently, so
// those use Apple's layout (see AppleButton below):
//   Siri Remote:  swipe and hold on the touch surface to hop, click to flick the tongue,
//                 Play/Pause to dodge-hop, Menu (or Back) to pause. Laser eyes zap by
//                 themselves when the bird swoops close, since the remote has no spare button.
//   Controllers:  left stick moves, A tongue, B or X dodge-hop, Y or a shoulder button fires
//                 the laser, Menu pauses.
//
// Have it your way: frogs don't judge your keyboard layout.
public static class KeyBindings
{
    public const string Up = "up";
    public const string Down = "down";
    public const string Left = "left";
    public const string Right = "right";
    public const string Pause = "pause";
    public const string Laser = "laser";
    public const string Tongue = "tongue";
    public const string DodgeHop = "dodge";

    public static readonly string[] Actions = { Up, Down, Left, Right, Pause, Laser, Tongue, DodgeHop };

    public static KeyCode DefaultFor(string action)
    {
        switch (action)
        {
            case Up: return KeyCode.W;
            case Down: return KeyCode.S;
            case Left: return KeyCode.A;
            case Right: return KeyCode.D;
            case Laser: return KeyCode.L;
            case Tongue: return KeyCode.E;
            case DodgeHop: return KeyCode.LeftShift;
            default: return KeyCode.P;
        }
    }

    public static string Label(string action)
    {
        switch (action)
        {
            case Up: return "Move up";
            case Down: return "Move down";
            case Left: return "Move left";
            case Right: return "Move right";
            case Laser: return "Fire laser (shop)";
            case Tongue: return "Tongue flick";
            case DodgeHop: return "Dodge hop";
            default: return "Pause";
        }
    }

    public static KeyCode Get(string action)
    {
        return GameSettings.GetKey(action, DefaultFor(action));
    }

    // Keys that can't be used for a custom binding (they already have fixed jobs).
    public static bool IsReserved(KeyCode key)
    {
        return key == KeyCode.Escape || key == KeyCode.Space || key == KeyCode.Return || key == KeyCode.KeypadEnter
            || key == KeyCode.UpArrow || key == KeyCode.DownArrow || key == KeyCode.LeftArrow || key == KeyCode.RightArrow
            || (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6) || key == KeyCode.None
            || key >= KeyCode.JoystickButton0;
    }

    // Assign a key; if another action already used it, that action swaps to our old key.
    public static void Set(string action, KeyCode key)
    {
        KeyCode previous = Get(action);
        foreach (string other in Actions)
        {
            if (other != action && Get(other) == key)
            {
                GameSettings.SetKey(other, previous);
            }
        }
        GameSettings.SetKey(action, key);
    }

    public static void ResetAll()
    {
        foreach (string action in Actions)
        {
            GameSettings.ClearKey(action);
        }
    }

    // Movement on the ground plane from the keyboard: x = right, z = up the screen.
    public static Vector3 KeyboardMove()
    {
        float x = 0f;
        float z = 0f;
        if (Input.GetKey(Get(Right)) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(Get(Left)) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(Get(Up)) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
        if (Input.GetKey(Get(Down)) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        Vector3 keys = new Vector3(x, 0f, z);

        // Gamepad left stick (analog, so a gentle push means a gentle hop).
        Vector3 stick = new Vector3(SafeAxis("Gamepad X"), 0f, SafeAxis("Gamepad Y"));
        if (stick.sqrMagnitude > keys.sqrMagnitude) return Vector3.ClampMagnitude(stick, 1f);
        return keys;
    }

    private static bool axesMissing;

    private static float SafeAxis(string axis)
    {
        if (axesMissing) return 0f;
        try { return Input.GetAxisRaw(axis); }
        catch (System.ArgumentException) { axesMissing = true; return 0f; }
    }

    // ---- Nov 2026: Apple TV and Apple's controller layout ----

    // True on Apple TV (and in the editor's "pretend to be a TV" test mode).
    public static bool PretendTV;
    public static bool IsTV { get { return PretendTV || Application.platform == RuntimePlatform.tvOS; } }

    // iPhone, iPad and Apple TV report controller buttons with Apple's numbers.
    public static bool AppleLayout
    {
        get
        {
            return PretendTV || Application.platform == RuntimePlatform.tvOS
                || Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }

    // Apple's numbering (Unity's iOS / tvOS game controller table). The Siri Remote's
    // touch-surface click is A, Play/Pause is X, and Menu / Back is Menu.
    public static class AppleButton
    {
        public const KeyCode Menu = KeyCode.JoystickButton0;
        public const KeyCode DpadUp = KeyCode.JoystickButton4;
        public const KeyCode DpadRight = KeyCode.JoystickButton5;
        public const KeyCode DpadDown = KeyCode.JoystickButton6;
        public const KeyCode DpadLeft = KeyCode.JoystickButton7;
        public const KeyCode L1 = KeyCode.JoystickButton8;
        public const KeyCode R1 = KeyCode.JoystickButton9;
        public const KeyCode Y = KeyCode.JoystickButton12;
        public const KeyCode B = KeyCode.JoystickButton13;
        public const KeyCode A = KeyCode.JoystickButton14;
        public const KeyCode X = KeyCode.JoystickButton15;
    }

    // The button that presses the highlighted menu button (Siri Remote click / gamepad A).
    public static KeyCode SubmitButton { get { return AppleLayout ? AppleButton.A : KeyCode.JoystickButton0; } }
    // The controller button that goes back / closes a menu (Siri Remote Menu / gamepad B).
    // (Esc is handled by each menu itself, as before.)
    public static bool BackPressed()
    {
        if (AppleLayout) return Input.GetKeyDown(AppleButton.Menu) || Input.GetKeyDown(AppleButton.B);
        return Input.GetKeyDown(KeyCode.JoystickButton1);
    }

    // A Y / shoulder button was pressed at some point, so this is a full controller, not just
    // the Siri Remote (the remote doesn't have them). Used to switch off the automatic laser.
    public static bool FullControllerSeen { get; private set; }

    private static bool Pressed(KeyCode key)
    {
        if (!Input.GetKeyDown(key)) return false;
        if (AppleLayout && (key == AppleButton.Y || key == AppleButton.L1 || key == AppleButton.R1)) FullControllerSeen = true;
        return true;
    }

    // Set while a menu is being driven with the remote / a gamepad (FrogsUIFocus.cs): then the
    // click presses the highlighted button instead of also starting a round.
    public static bool MenuFocusActive;

    public static bool StartPressed()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return true;
        if (MenuFocusActive) return false;
        return Pressed(SubmitButton);
    }

    public static bool PausePressed()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Get(Pause))) return true;
        if (AppleLayout) return Pressed(AppleButton.Menu);
        return Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton9);
    }

    public static bool LaserPressed()
    {
        if (Input.GetKeyDown(Get(Laser))) return true;
        if (AppleLayout) return Pressed(AppleButton.Y) || Pressed(AppleButton.L1) || Pressed(AppleButton.R1);
        return Input.GetKeyDown(KeyCode.JoystickButton2);
    }

    // Nov 2026: tongue flick (E, gamepad B) and dodge hop (Shift, gamepad A while playing).
    // Apple: remote click / A flicks the tongue; Play/Pause, X or B dodge-hops.
    public static bool TonguePressed()
    {
        if (Input.GetKeyDown(Get(Tongue))) return true;
        if (AppleLayout) return Pressed(AppleButton.A);
        return Input.GetKeyDown(KeyCode.JoystickButton1);
    }

    public static bool DodgePressed()
    {
        if (Input.GetKeyDown(Get(DodgeHop)) || Input.GetKeyDown(KeyCode.RightShift)) return true;
        if (AppleLayout) return Pressed(AppleButton.X) || Pressed(AppleButton.B);
        return Input.GetKeyDown(KeyCode.JoystickButton0);
    }

    // Menu navigation from the remote's touch surface, a stick or a D-pad: -1, 0 or +1 on
    // each axis, repeating while held (FrogsUIFocus.cs).
    public static Vector2 NavigationHeld()
    {
        float x = SafeAxis("Gamepad X"), y = SafeAxis("Gamepad Y");
        if (AppleLayout)
        {
            if (Input.GetKey(AppleButton.DpadRight)) x = 1f;
            if (Input.GetKey(AppleButton.DpadLeft)) x = -1f;
            if (Input.GetKey(AppleButton.DpadUp)) y = 1f;
            if (Input.GetKey(AppleButton.DpadDown)) y = -1f;
        }
        return new Vector2(x, y);
    }

    public static string KeyName(KeyCode key)
    {
        string name = key.ToString();
        if (name.StartsWith("Alpha")) return name.Substring(5);
        if (name.StartsWith("Keypad")) return "Num " + name.Substring(6);
        return name;
    }
}
