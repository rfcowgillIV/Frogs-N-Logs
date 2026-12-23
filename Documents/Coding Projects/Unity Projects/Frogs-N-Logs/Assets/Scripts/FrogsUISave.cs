using UnityEngine;
using UnityEngine.UI;

// FrogsUISave (added Nov 2026): Settings > Game > "Move your progress", the buttons for save
// codes (SaveTransfer.cs). Copy a code on one device, enter it on another.
public partial class FrogsUI
{
    private InputField saveCodeShown, saveCodeEntry;
    private Text saveCodeNote;

    private void BuildSaveTransferSection(RectTransform rt)
    {
        Label(rt, "MOVE YOUR PROGRESS TO ANOTHER DEVICE", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);

        RectTransform copyRow = Row("Save Code Copy", rt, 10f);
        saveCodeShown = CodeField(copyRow, "Your code appears here", true);
        MakeButton(copyRow, "Copy save code", 20, ShowSaveCode, 210f, 64f);

        RectTransform loadRow = Row("Save Code Load", rt, 10f);
        saveCodeEntry = CodeField(loadRow, "Enter a save code (FROG-...)", false);
        MakeButton(loadRow, "Load code", 20, LoadSaveCode, 210f, 64f);

        saveCodeNote = Label(rt, "Works between every version: web, Mac, Windows, iPhone, iPad, Android and Apple TV. "
                                 + "Your best of both devices is kept.", 16, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
    }

    // The current save code (for the play tests).
    public string ShownSaveCode { get { return saveCodeShown != null ? saveCodeShown.text : ""; } }

    private void ShowSaveCode()
    {
        string code = SaveTransfer.MakeCode();
        saveCodeShown.text = code;
        bool clipboard = !KeyBindings.IsTV && Application.platform != RuntimePlatform.WebGLPlayer;
        if (clipboard)
        {
            GUIUtility.systemCopyBuffer = code;
            Toast("Save code copied");
            saveCodeNote.text = "Copied! Paste it into \"Enter a save code\" on your other device.";
        }
        else
        {
            // Browsers and Apple TV can't copy for the game: select the code, or write it down.
            Toast("Here's your save code");
            saveCodeNote.text = KeyBindings.IsTV
                ? "Write the code down or take a photo of it, then enter it on your other device."
                : "Select the code and copy it (Ctrl+C or Cmd+C), then enter it on your other device.";
        }
    }

    // Load the code typed in (exposed for the play tests).
    public bool LoadSaveCode(string code)
    {
        string message;
        bool ok = SaveTransfer.TryLoad(code, out message);
        Toast(ok ? "Progress loaded!" : "Check the code");
        if (saveCodeNote != null) saveCodeNote.text = message;
        return ok;
    }

    private void LoadSaveCode() { LoadSaveCode(saveCodeEntry.text); }

    private static bool TypingInField() { return KeyBindings.Typing(); }

    private InputField CodeField(Transform parent, string placeholder, bool readOnly)
    {
        var go = new GameObject("Code Field", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = Recess;
        StoryArt.Rounded(img);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 540f;
        le.preferredHeight = 64f; // a code is about 130 characters: two lines

        Text text = Label(go.transform, "", 15, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
        Text hint = Label(go.transform, placeholder, 16, Muted, FontStyle.Italic, TextAnchor.MiddleLeft);
        foreach (Text t in new[] { text, hint })
        {
            var r = (RectTransform)t.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(12f, 4f);
            r.offsetMax = new Vector2(-12f, -4f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.supportRichText = false;
            t.raycastTarget = false;
        }

        var field = go.AddComponent<InputField>();
        field.targetGraphic = img;
        field.textComponent = text;
        field.placeholder = hint;
        field.readOnly = readOnly;
        field.lineType = InputField.LineType.MultiLineSubmit; // wraps, Enter still finishes
        field.characterLimit = 200;
        field.characterValidation = InputField.CharacterValidation.None;
        return field;
    }
}
