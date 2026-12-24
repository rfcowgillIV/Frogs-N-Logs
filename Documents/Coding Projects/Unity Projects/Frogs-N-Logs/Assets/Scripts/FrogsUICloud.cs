using UnityEngine;
using UnityEngine.UI;

// FrogsUICloud (added Dec 2026): Settings > Game > "Cloud save" (CloudSave.cs). Only shows if the
// game has somewhere to save to.
public partial class FrogsUI
{
    private GameObject cloudOff, cloudAsking, cloudOn, cloudAdd, cloudAddSure;
    private Text cloudNote, cloudCode, cloudWho;
    private InputField cloudEntry;
    private bool cloudAdding, cloudSure;
    private string cloudVisitor;                            // the device waiting to be let in

    private void BuildCloudSection(RectTransform rt)
    {
        var section = new GameObject("Cloud Save", typeof(RectTransform));
        section.transform.SetParent(rt, false);
        Column(section, 10f);
        Transform all = section.transform;

        Label(all, "CLOUD SAVE", 18, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
        cloudNote = Label(all, "", 18, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);

        RectTransform off = Row("Cloud Off", all, 10f);
        MakeButton(off, "Turn on cloud save", 20, () => { CloudSave.TurnOn(); RefreshAll(); }, 270f, 56f);
        MakeButton(off, "It's on another device", 20, () => { CloudSave.Join(); RefreshAll(); }, 290f, 56f);
        cloudOff = off.gameObject;

        // This is the new device: here's the code for the other one.
        RectTransform asking = Row("Cloud Code", all, 20f);
        cloudCode = Label(asking, "", 40, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        cloudCode.GetComponent<LayoutElement>().preferredWidth = 380f;
        cloudCode.horizontalOverflow = HorizontalWrapMode.Overflow;
        MakeButton(asking, "Never mind", 20, () => { CloudSave.StopJoining(); RefreshAll(); }, 170f, 56f);
        cloudAsking = asking.gameObject;

        RectTransform on = Row("Cloud On", all, 8f);
        MakeButton(on, "Add a device", 18, () => { cloudAdding = !cloudAdding; cloudVisitor = null; RefreshAll(); }, 170f, 52f);
        MakeButton(on, "Save now", 18, () => { CloudSave.SaveNow(); RefreshAll(); }, 140f, 52f);
        MakeButton(on, "Turn off", 18, () => { cloudAdding = cloudSure = false; CloudSave.TurnOff(); RefreshAll(); }, 130f, 52f);
        Text erase = null;
        erase = MakeButton(on, "Delete from cloud", 18, EraseCloud, 230f, 52f).GetComponentInChildren<Text>();
        cloudOn = on.gameObject;

        // This one's on already: type in the new device's code.
        RectTransform add = Row("Cloud Add", all, 10f);
        cloudEntry = CodeField(add, "The code on your other device", false);
        cloudEntry.GetComponent<LayoutElement>().preferredWidth = 400f;
        cloudEntry.characterLimit = 40;
        MakeButton(add, "Next", 20, () => CheckCloudCode(cloudEntry.text), 130f, 64f);
        cloudAdd = add.gameObject;

        RectTransform sure = Row("Cloud Add Sure", all, 10f);
        cloudWho = Label(sure, "", 20, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
        cloudWho.GetComponent<LayoutElement>().preferredWidth = 400f;
        MakeButton(sure, "Yes, let it in", 20, LetDeviceIn, 170f, 56f);
        MakeButton(sure, "No", 20, () => { cloudVisitor = null; RefreshAll(); }, 90f, 56f);
        cloudAddSure = sure.gameObject;

        refreshers.Add(() =>
        {
            section.SetActive(CloudSave.Available);
            if (!CloudSave.Available) return;
            CloudSave.Mood mood = CloudSave.State;
            bool isOn = CloudSave.On && mood != CloudSave.Mood.Asking;
            if (!isOn) cloudAdding = cloudSure = false;
            cloudOff.SetActive(!isOn && mood == CloudSave.Mood.Off);
            cloudAsking.SetActive(mood == CloudSave.Mood.Asking);
            cloudOn.SetActive(isOn);
            cloudAdd.SetActive(isOn && cloudAdding && cloudVisitor == null);
            cloudAddSure.SetActive(isOn && cloudAdding && cloudVisitor != null);
            cloudCode.text = CloudSave.Code ?? "";
            cloudWho.text = "Let " + cloudVisitor + " share your progress?";
            erase.text = cloudSure ? "Really delete it?" : "Delete from cloud";
            cloudNote.text = CloudWords(mood, isOn);
        });
    }

    private string CloudWords(CloudSave.Mood mood, bool isOn)
    {
        if (mood == CloudSave.Mood.Asking)
            return "On your other device, go to Settings > Game > Cloud save, press \"Add a device\" and type this in:";
        if (!isOn)
            return mood == CloudSave.Mood.Busy ? "Just a moment..."
                : "Keeps your progress safe and the same on all your devices. No name, email or password: "
                  + "just your frog's progress and a random number, kept by Unity's online service.";
        if (cloudAdding && cloudVisitor == null)
            return "On the new device, go to Settings > Game > Cloud save, press \"It's on another device\" and type its code in here. "
                   + "Only add devices of your own.";
        switch (mood)
        {
            case CloudSave.Mood.Safe:
                int minutes = Mathf.FloorToInt((Time.unscaledTime - CloudSave.SavedAt) / 60f);
                return "<color=#B6DB5E><b>On.</b></color> Your progress is safe. Last saved "
                       + (minutes < 1 ? "just now." : minutes == 1 ? "a minute ago." : minutes + " minutes ago.");
            case CloudSave.Mood.Offline:
                return "<color=#FFD152><b>On,</b></color> but the cloud can't be reached. Your progress is still saved here, and it'll keep trying.";
            case CloudSave.Mood.TooOld:
                return "<color=#FFD152><b>On,</b></color> but your cloud save is from a newer version of the game. Update this one to use it.";
            default:
                return "<color=#B6DB5E><b>On.</b></color> Saving...";
        }
    }

    // Exposed for the play tests, like the save codes.
    public async void CheckCloudCode(string code)
    {
        if (string.IsNullOrEmpty(code)) return;
        cloudVisitor = await CloudSave.WhoAsked(code);
        if (cloudVisitor == null) Toast("That code didn't work");
        RefreshAll();
    }

    public async void LetDeviceIn()
    {
        bool ok = await CloudSave.Accept(cloudEntry.text);
        Toast(ok ? "Your other device is in!" : "That didn't work. Try a new code.");
        cloudVisitor = null;
        cloudAdding = !ok;
        cloudEntry.text = "";
        RefreshAll();
    }

    private async void EraseCloud()
    {
        if (!cloudSure) { cloudSure = true; RefreshAll(); return; }
        cloudSure = false;
        Toast(await CloudSave.Erase() ? "Deleted. Turn it off on your other devices too." : "Couldn't reach the cloud. Try again later.");
        RefreshAll();
    }

    private static void Column(GameObject go, float spacing)
    {
        var v = go.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
    }
}
