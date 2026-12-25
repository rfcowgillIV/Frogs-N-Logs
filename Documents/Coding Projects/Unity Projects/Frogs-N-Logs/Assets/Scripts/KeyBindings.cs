using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// KeyBindings (added Nov 2026): keyboard controls players can change in Pause > Controls.
//
// Each action has one changeable key (WASD + P by default). The arrow keys always work
// as well, so nobody can lock themselves out by remapping. Start is always Space/Enter
// and Escape always pauses for the same reason.
//
// Game controllers (Nov 2026): read through Unity's Input System, the same buttons on every
// version of the game and every kind of controller, and changeable in Settings > Controls
// (see Controllers.cs): left stick or D-pad
// hops, the bottom button (A / Cross) flicks the tongue, the right button dodge-hops, the
// left button jumps, the top button or a shoulder fires the laser, Start / Menu / Options
// pauses. On the keyboard Space jumps during a round (as well as the changeable Jump key).
//
// Apple TV's Siri Remote isn't a controller to the Input System, so it still uses Apple's
// joystick numbering here (see AppleButton below): swipe and hold on the touch surface to
// hop, click to flick the tongue, Play/Pause to dodge-hop, Menu (or Back) to pause. Laser
// eyes zap by themselves when the bird swoops close, since the remote has no spare button.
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
    public const string Jump = "jump";

    public static readonly string[] Actions = { Up, Down, Left, Right, Pause, Laser, Tongue, DodgeHop, Jump };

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
            case Jump: return KeyCode.J;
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
            case Jump: return "Jump";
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
        if (Typing()) return Vector3.zero;
        float x = 0f;
        float z = 0f;
        if (Input.GetKey(Get(Right)) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(Get(Left)) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(Get(Up)) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
        if (Input.GetKey(Get(Down)) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        Vector3 keys = new Vector3(x, 0f, z);

        // Controller stick / D-pad (analog, so a gentle push means a gentle hop), or the
        // Siri Remote's touch surface.
        Vector2 pad = PadMove();
        Vector3 stick = new Vector3(pad.x, 0f, pad.y);
        if (stick.sqrMagnitude > keys.sqrMagnitude) return Vector3.ClampMagnitude(stick, 1f);
        return keys;
    }

    // Controllers through the Input System; on Apple devices also the remote's touch surface
    // (an old-style joystick axis).
    private static Vector2 PadMove()
    {
        Vector2 pad = Controllers.Stick();
        if (AppleLayout)
        {
            Vector2 remote = new Vector2(SafeAxis("Gamepad X"), SafeAxis("Gamepad Y"));
            if (remote.sqrMagnitude > pad.sqrMagnitude) pad = remote;
        }
        return pad;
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

    // iPhone, iPad and Apple TV report the Siri Remote (and controllers, the old way) with
    // Apple's joystick numbers.
    public static bool AppleLayout
    {
        get
        {
            return PretendTV || Application.platform == RuntimePlatform.tvOS
                || Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }

    // Apple's numbering (Unity's iOS / tvOS game controller table), for the Siri Remote only:
    // its touch-surface click is A, Play/Pause is X, and Menu / Back is Menu. (Real
    // controllers' other buttons come through the Input System, Controllers.cs.)
    public static class AppleButton
    {
        public const KeyCode Menu = KeyCode.JoystickButton0;
        public const KeyCode DpadUp = KeyCode.JoystickButton4;
        public const KeyCode DpadRight = KeyCode.JoystickButton5;
        public const KeyCode DpadDown = KeyCode.JoystickButton6;
        public const KeyCode DpadLeft = KeyCode.JoystickButton7;
        public const KeyCode A = KeyCode.JoystickButton14;
        public const KeyCode X = KeyCode.JoystickButton15;
    }

    // Presses the highlighted menu button (Siri Remote click / controller bottom button).
    public static bool SubmitPressed()
    {
        bool remote = AppleLayout && Input.GetKeyDown(AppleButton.A);
        return Controllers.Down(Controllers.Button.South) || remote;
    }

    // Goes back / closes a menu (Siri Remote Menu / controller right button).
    // (Esc is handled by each menu itself, as before.)
    public static bool BackPressed()
    {
        bool remote = AppleLayout && Input.GetKeyDown(AppleButton.Menu);
        return Controllers.Down(Controllers.Button.East) || remote;
    }

    // A real controller is connected, not just the Siri Remote: then the laser waits for a
    // button instead of zapping by itself.
    public static bool FullControllerSeen { get { return Controllers.Connected; } }

    private static bool Pressed(KeyCode key)
    {
        return Input.GetKeyDown(key);
    }

    // Set while a menu is being driven with the remote / a gamepad (FrogsUIFocus.cs): then the
    // click presses the highlighted button instead of also starting a round.
    public static bool MenuFocusActive;

    public static bool StartPressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return true;
        if (MenuFocusActive) return false;
        return SubmitPressed();
    }

    public static bool PausePressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Get(Pause))) return true;
        if (Controllers.ActionDown(Pause)) return true;
        return AppleLayout && Pressed(AppleButton.Menu);
    }

    public static bool LaserPressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(Get(Laser))) return true;
        return Controllers.ActionDown(Laser); // (the Siri Remote has no spare button: the laser zaps by itself)
    }

    // Nov 2026: tongue flick (E, controller bottom button, remote click) and dodge hop
    // (Shift, controller right or left button, remote Play/Pause).
    public static bool TonguePressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(Get(Tongue))) return true;
        if (Controllers.ActionDown(Tongue)) return true;
        return AppleLayout && !Controllers.Connected && Pressed(AppleButton.A);
    }

    public static bool DodgePressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(Get(DodgeHop)) || Input.GetKeyDown(KeyCode.RightShift)) return true;
        if (Controllers.ActionDown(DodgeHop)) return true;
        return AppleLayout && !Controllers.Connected && Pressed(AppleButton.X); // remote Play/Pause
    }

    // Nov 2026: jump (Space or J, controller left button). No recharge, so no remote button
    // is spent on it: the Siri Remote keeps click = tongue and Play/Pause = dodge.
    public static bool JumpPressed()
    {
        if (Typing()) return false;
        if (Input.GetKeyDown(Get(Jump)) || Input.GetKeyDown(KeyCode.Space)) return true;
        return Controllers.ActionDown(Jump);
    }

    // Dec 2026: switch camera view (FollowCamera.cs): the right stick pressed in, or V.
    public static bool CameraViewPressed()
    {
        if (Typing()) return false;
        if (Controllers.RightStickPressed()) return true;
        if (!Input.GetKeyDown(KeyCode.V)) return false;
        foreach (string a in Actions)
        {
            if (Get(a) == KeyCode.V) return false; // V was given to something else
        }
        return true;
    }

    // Dec 2026: straight into photo mode (PhotoMode.cs). C for camera, or cheese.
    public static bool PhotoPressed()
    {
        if (Typing() || !Input.GetKeyDown(KeyCode.C)) return false;
        foreach (string a in Actions)
        {
            if (Get(a) == KeyCode.C) return false; // C was given to something else
        }
        return true;
    }

    // Menu navigation from the remote's touch surface, a stick or a D-pad: -1, 0 or +1 on
    // each axis, repeating while held (FrogsUIFocus.cs).
    public static Vector2 NavigationHeld()
    {
        Vector2 pad = PadMove();
        float x = pad.x, y = pad.y;
        if (AppleLayout)
        {
            if (Input.GetKey(AppleButton.DpadRight)) x = 1f;
            if (Input.GetKey(AppleButton.DpadLeft)) x = -1f;
            if (Input.GetKey(AppleButton.DpadUp)) y = 1f;
            if (Input.GetKey(AppleButton.DpadDown)) y = -1f;
        }
        return new Vector2(x, y);
    }

    // True while a text box has the keyboard (e.g. typing a save code), so letters don't also
    // hop, pause or fire the laser.
    public static bool Typing()
    {
        EventSystem es = EventSystem.current;
        GameObject selected = es != null ? es.currentSelectedGameObject : null;
        if (selected == null) return false;
        InputField field = selected.GetComponent<InputField>();
        return field != null && field.isFocused;
    }

    public static string KeyName(KeyCode key)
    {
        string name = key.ToString();
        if (name.StartsWith("Alpha")) return name.Substring(5);
        if (name.StartsWith("Keypad")) return "Num " + name.Substring(6);
        // "LeftShift" is how Unity says it; people say "Left Shift".
        for (int i = name.Length - 1; i > 0; i--) if (char.IsUpper(name[i]) && char.IsLower(name[i - 1])) name = name.Insert(i, " ");
        return name;
    }
}
