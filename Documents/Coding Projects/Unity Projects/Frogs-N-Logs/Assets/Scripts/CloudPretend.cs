#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// CloudPretend (added Dec 2026): a cloud that's only a dictionary, for the play tests of cloud save
// (CloudSave.cs). It isn't in the finished game. The clouds are lovely today.
public class CloudPretend : ICloudStore
{
    public static readonly Dictionary<string, CloudPage> Pages = new Dictionary<string, CloudPage>();
    private static readonly Dictionary<string, string> asked = new Dictionary<string, string>();   // code: the device's name
    private static readonly Dictionary<string, string> accepted = new Dictionary<string, string>(); // code: whose player
    private static int number;

    public string Player;                                   // who this device is signed in as
    public bool Unplugged;                                  // no internet
    public Action BeforeSave;                               // another device gets there first
    public int Saves;
    private string known, code;

    public bool Ready { get { return true; } }

    private void Reach() { if (Unplugged) throw new Exception("No internet"); }

    public async Task SignIn()
    {
        await Task.Yield();
        Reach();
        if (Player == null) Player = known ?? (known = "player" + ++number);
    }

    public void SignOut() { Player = null; }

    public async Task<CloudPage> Load()
    {
        await Task.Yield();
        Reach();
        CloudPage page;
        return Pages.TryGetValue(Player, out page) ? page : new CloudPage();
    }

    public async Task Save(string text, string mark)
    {
        await Task.Yield();
        Reach();
        Action first = BeforeSave;
        BeforeSave = null;
        if (first != null) first();
        CloudPage page;
        if (Pages.TryGetValue(Player, out page) && mark != null && page.Mark != mark) throw new CloudChanged();
        Pages[Player] = new CloudPage { Text = text, Mark = "mark" + ++number };
        Saves++;
    }

    public async Task Erase()
    {
        await Task.Yield();
        Reach();
        Pages.Remove(Player);
        Player = known = null;
    }

    public async Task<string> AskForCode(string deviceName)
    {
        await Task.Yield();
        Reach();
        code = "FLY" + ++number;
        asked[code] = deviceName;
        return code;
    }

    public async Task<bool> CodeAccepted()
    {
        await Task.Yield();
        Reach();
        string player;
        if (!accepted.TryGetValue(code, out player)) return false;
        Player = known = player;
        return true;
    }

    public async Task<string> WhoAsked(string typed)
    {
        await Task.Yield();
        Reach();
        return asked[typed];
    }

    public async Task Accept(string typed)
    {
        await Task.Yield();
        Reach();
        if (!asked.ContainsKey(typed)) throw new Exception("No such code");
        accepted[typed] = Player;
    }
}
#endif
