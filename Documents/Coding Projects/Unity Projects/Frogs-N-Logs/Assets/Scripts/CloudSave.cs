using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// CloudSave (added Dec 2026): your progress, safe in the cloud and the same on all your devices.
//
// It's off until you turn it on (Settings > Game > Cloud save), and until then nothing ever leaves
// your device. There's no name, email or password: turning it on gives your frog a random number,
// and to add another device you type a short code from its screen into one that's already on.
//
// What's kept is one page: a save code (SaveTransfer.cs), which already knows how to keep the best
// of two devices, and a tally for each device of the things that are counted. The tallies are there
// because "keep the bigger number" is no good for a wallet: buy a hat, and the next save would give
// you your flies back. So every device only ever writes down what it has earned and spent itself, and
// your wallet is all of them added up.
//
// ICloudStore is the shelf the page is kept on: Unity's (CloudShelf.cs), or a pretend one for the
// play tests.
//
// A frog in the cloud: technically a raindrop.
public interface ICloudStore
{
    bool Ready { get; }                                     // is there a shelf at all?
    Task SignIn();                                          // the same player as last time, or a new one
    void SignOut();
    Task<CloudPage> Load();                                 // (Text is null if there's nothing there)
    Task Save(string text, string mark);                    // CloudChanged if another device got there first
    Task Erase();                                           // the page, and the player
    Task<string> AskForCode(string deviceName);             // a new device: the code to show...
    Task<bool> CodeAccepted();                              // ...and whether it's been typed in yet
    Task<string> WhoAsked(string code);                     // the old device: whose code is this...
    Task Accept(string code);                               // ...and yes, let them in
}

public struct CloudPage { public string Text, Mark; }

public class CloudChanged : Exception { }

[Serializable]
public class CloudBook
{
    public const int Newest = 1;

    [Serializable]
    public class Device { public string id; public int[] counts; }

    public int version = Newest;
    public string id;
    public string save;
    public List<Device> devices = new List<Device>();

    public Device Of(string device) { return devices.Find(d => d.id == device); }

    // What everyone but this device has counted.
    public int Others(string device, int count)
    {
        int n = 0;
        foreach (Device d in devices) if (d.id != device && d.counts != null && count < d.counts.Length) n += d.counts[count];
        return n;
    }
}

public class CloudSave : MonoBehaviour
{
    public enum Mood { Off, Busy, Safe, Offline, TooOld, Asking }

    public static CloudSave Instance { get; private set; }
    public static ICloudStore Store = new CloudShelf();

    public static bool Available { get { return Store != null && Store.Ready; } }
    public static bool On { get { return PlayerPrefs.GetInt("FNL.cloud.on", 0) == 1; } private set { PlayerPrefs.SetInt("FNL.cloud.on", value ? 1 : 0); PlayerPrefs.Save(); } }
    public static Mood State { get; private set; }
    public static string Code { get; private set; }         // the one to type in on your other device
    public static float SavedAt { get; private set; } = -1f;

    // Things that are counted, not compared.
    private static readonly string[] Counts = { "wallet", "lifetimeFlies", "stuns", "tongueCatches", "buddyChases" };

    private const float Settle = 3f, WhilePlaying = 60f, AskAgain = 5f, LookAround = 120f;

    private bool busy, wanted;
    private string lastSeen;                                // our progress when it was last safe
    private float lookAt, tryAt, askAt, wait = 30f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Begin()
    {
        if (Instance != null) return;
        var go = new GameObject("Cloud Save");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<CloudSave>();
        State = On ? Mood.Busy : Mood.Off;
    }

    // ---------------------------------------------------------------- when to save

    void Update()
    {
        if (!Available || busy) return;
        float now = Time.unscaledTime;
        if (State == Mood.Asking)
        {
            if (now >= askAt) { askAt = now + AskAgain; Do(Waiting()); }
            return;
        }
        if (!On || State == Mood.TooOld) return;
        if (now >= lookAt)
        {
            // Something new since last time? (While you're playing there's always something, so then
            // it's only once a minute, and as soon as the round is over.)
            bool playing = GameState.Current != null && GameState.Current.IsPlaying && Time.timeScale > 0f;
            lookAt = now + (playing ? WhilePlaying : Settle);
            if (SaveTransfer.MakeCode() != lastSeen) wanted = true;
        }
        if (wanted && now >= tryAt) { wanted = false; Do(Sync()); }
    }

    void OnApplicationPause(bool paused) { Glance(paused); }
    void OnApplicationFocus(bool focused) { Glance(!focused); }

    // Leaving: save what's new. Coming back: see what your other devices have been up to.
    private void Glance(bool leaving)
    {
        if (!On || !Available) return;
        lookAt = 0f;
        if (!leaving && Time.unscaledTime - SavedAt > LookAround) wanted = true;
    }

    // ---------------------------------------------------------------- the buttons

    public static void TurnOn()
    {
        if (!Available || Instance == null) return;
        On = true;
        Instance.Now();
    }

    public static void SaveNow() { if (On && Instance != null) Instance.Now(); }

    // What's in the cloud stays there, and this device keeps what it's got.
    public static void TurnOff()
    {
        On = false;
        Code = null;
        State = Mood.Off;
        Store.SignOut();
        GameSettings.NotifyChanged();
    }

    // Off, and gone from the cloud. This device still keeps its own progress.
    public static async Task<bool> Erase()
    {
        if (Instance == null || Instance.busy) return false;
        Instance.busy = true;
        try
        {
            await Store.SignIn();
            await Store.Erase();
            foreach (string c in Counts) PlayerPrefs.DeleteKey("FNL.cloud.others." + c);
            PlayerPrefs.DeleteKey("FNL.cloud.book");
            On = false;
            State = Mood.Off;
            SavedAt = -1f;
            return true;
        }
        catch (Exception e) { Grumble(e); return false; }
        finally { Instance.busy = false; GameSettings.NotifyChanged(); }
    }

    private void Now()
    {
        wanted = true;
        tryAt = 0f;
        lastSeen = null;
        State = Mood.Busy;
        GameSettings.NotifyChanged();
    }

    // ---- a new device ----

    // Shows a code, to type in on a device that has cloud save on already.
    public static void Join() { if (Instance != null && !Instance.busy && Available) Instance.Do(Instance.GetCode()); }

    public static void StopJoining()
    {
        if (State != Mood.Asking) return;
        Code = null;
        State = On ? Mood.Busy : Mood.Off;
        GameSettings.NotifyChanged();
    }

    private async Task GetCode()
    {
        State = Mood.Busy;
        GameSettings.NotifyChanged();
        Store.SignOut();
        Code = await Store.AskForCode(DeviceName);
        State = Mood.Asking;
        askAt = Time.unscaledTime + AskAgain;
    }

    private async Task Waiting()
    {
        bool yes;
        try { yes = await Store.CodeAccepted(); }
        catch (Exception e)
        {
            Grumble(e);
            Code = null; // (codes don't last for ever)
            State = On ? Mood.Busy : Mood.Off;
            if (FrogsUI.Instance != null) FrogsUI.Instance.Toast("That code ran out. Ask for a new one.");
            return;
        }
        if (!yes || State != Mood.Asking) return;
        Code = null;
        On = true;
        Now();
        if (FrogsUI.Instance != null) FrogsUI.Instance.Toast("Found your frog!");
    }

    // ---- the device that's on already ----

    // Whose code is this? (null if it isn't one)
    public static async Task<string> WhoAsked(string code)
    {
        try { await Store.SignIn(); return await Store.WhoAsked(Tidy(code)) ?? "another device"; }
        catch (Exception e) { Grumble(e); return null; }
    }

    public static async Task<bool> Accept(string code)
    {
        try
        {
            await Store.SignIn();
            await Store.Accept(Tidy(code));
            if (Instance != null) Instance.wanted = true;
            return true;
        }
        catch (Exception e) { Grumble(e); return false; }
    }

    private static string Tidy(string code) { return (code ?? "").Trim().Replace(" ", "").Replace("-", ""); }

    public static string DeviceName
    {
        get
        {
            switch (Application.platform)
            {
                case RuntimePlatform.WebGLPlayer: return "a web browser";
                case RuntimePlatform.tvOS: return "an Apple TV";
                case RuntimePlatform.IPhonePlayer: return SystemInfo.deviceModel.StartsWith("iPad") ? "an iPad" : "an iPhone";
                case RuntimePlatform.Android: return "an Android device";
                case RuntimePlatform.OSXPlayer: return "a Mac";
                case RuntimePlatform.WindowsPlayer: return "a Windows PC";
                default: return "a computer";
            }
        }
    }

    // ---------------------------------------------------------------- saving

    private async void Do(Task work)
    {
        busy = true;
        try { await work; wait = 30f; }
        catch (Exception e)
        {
            // No internet, most likely. Everything's still saved here, so just try again in a while.
            Grumble(e);
            if (State == Mood.Asking || !On)
            {
                State = On ? Mood.Offline : Mood.Off;
                Code = null;
                if (FrogsUI.Instance != null) FrogsUI.Instance.Toast("Couldn't reach the cloud. Try again later.");
            }
            else { State = Mood.Offline; wanted = true; }
            tryAt = Time.unscaledTime + wait;
            wait = Mathf.Min(wait * 2f, 300f);
        }
        finally { busy = false; }
        GameSettings.NotifyChanged();
    }

    private static void Grumble(Exception e) { Debug.Log("[Cloud] " + e.GetType().Name + ": " + e.Message); }

    private async Task Sync()
    {
        await Store.SignIn();
        for (int go = 0; go < 5; go++)
        {
            CloudPage page = await Store.Load();
            if (!On) return; // turned off while we waited
            CloudBook book = null;
            if (!string.IsNullOrEmpty(page.Text)) book = JsonUtility.FromJson<CloudBook>(page.Text);
            string said;
            if (book != null && book.version > CloudBook.Newest || !Combine(ref book, out said))
            {
                State = Mood.TooOld; // saved by a newer version of the game: hands off
                return;
            }
            string mine = book.save, text = JsonUtility.ToJson(book);
            if (text != page.Text)
            {
                try { await Store.Save(text, page.Mark); }
                catch (CloudChanged) { continue; } // another device was quicker: have another look
            }
            lastSeen = mine;
            SavedAt = Time.unscaledTime;
            State = Mood.Safe;
            return;
        }
        throw new Exception("The page kept changing");
    }

    // Puts this device's progress and the cloud's together, here and in the book. (It's fine to do
    // this and then not manage to save: next time comes out the same.)
    public static bool Combine(ref CloudBook book, out string said)
    {
        said = "";
        string me = PlayerPrefs.GetString("FNL.cloud.device", "");
        if (me == "") PlayerPrefs.SetString("FNL.cloud.device", me = Guid.NewGuid().ToString("N").Substring(0, 12));
        if (book == null) book = new CloudBook { id = Guid.NewGuid().ToString("N").Substring(0, 12) };
        bool metBefore = PlayerPrefs.GetString("FNL.cloud.book", "") == book.id;

        var here = new int[Counts.Length];
        for (int i = 0; i < Counts.Length; i++) here[i] = PlayerPrefs.GetInt("FNL." + Counts[i], 0);

        string before = SaveTransfer.MakeCode();
        if (!string.IsNullOrEmpty(book.save) && !(metBefore && book.save == PlayerPrefs.GetString("FNL.cloud.seen", ""))
            && !SaveTransfer.Merge(book.save, !metBefore, out said)) return false;

        var counts = new int[Counts.Length];
        for (int i = 0; i < Counts.Length; i++)
        {
            string key = "FNL.cloud.others." + Counts[i];
            int others = book.Others(me, i);
            // What this device has added (or spent) itself. The first time, it keeps the best of both.
            int mine = metBefore ? here[i] - PlayerPrefs.GetInt(key, 0) : Mathf.Max(0, here[i] - others);
            int total = Mathf.Max(0, mine + others);
            counts[i] = total - others;
            PlayerPrefs.SetInt("FNL." + Counts[i], total);
            PlayerPrefs.SetInt(key, others);
        }
        PlayerPrefs.SetString("FNL.cloud.book", book.id);

        CloudBook.Device device = book.Of(me);
        if (device == null) book.devices.Add(device = new CloudBook.Device { id = me });
        device.counts = counts;
        book.save = SaveTransfer.MakeCode();
        PlayerPrefs.SetString("FNL.cloud.seen", book.save);
        PlayerPrefs.Save();
        if (book.save != before) Shop.NotifyChanged();
        return true;
    }
}
