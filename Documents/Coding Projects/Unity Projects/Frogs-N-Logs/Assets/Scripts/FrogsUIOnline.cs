using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Dec 2026: the menus for playing online (Online.cs does the work).
//
//   "Play together"  >  On this screen            the line-up, as before
//                       Invite friends online     the line-up, with a code to share
//                       Join with a code          type a friend's code, and you're on their line-up
//
// The code is typed on buttons, so it works with a remote or a controller as well as a finger (a
// keyboard works too). If the game hasn't got anywhere to meet yet (Online.Available), none of
// this shows, and "Play together" goes straight to the line-up.
public partial class FrogsUI
{
    private GameObject togetherPanel, joinPanel, gonePanel, codeBoard;
    private GameObject togetherFirst, joinFirst, joinGo;
    private Text codeText, joinSaid, goneText, notice;
    private readonly Text[] slots = new Text[6];
    private string typed = "";
    private int asking;                     // goes up when they change their mind
    private bool hostPicking;               // (a friend's screen) Player 1 has got as far as "What shall we play?"
    private string hostTrouble;             // why the pond couldn't be opened
    private bool opening;
    private static string goneWhy;          // what to say when the title's back
    private static string lastCode = "";    // the last code that worked

    public bool PickShowing { get { return pickPanel != null && pickPanel.activeSelf; } }
    public string GoalLine { get; private set; } = "";
    public string StatusLine { get; private set; } = "";

    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    private void BuildOnline()
    {
        BuildTogether();
        BuildJoin();
        BuildGone();
        BuildCodeBoard();
        notice = HudText("Online notice", 34, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1000f, 50f), Soft);
        notice.transform.SetParent(root, false);
        notice.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------ where are your friends?

    private void BuildTogether()
    {
        togetherPanel = Panel("Play together", root, new Color(0f, 0f, 0f, 0.42f));
        Stretch(togetherPanel);
        Backdrop(togetherPanel);
        RectTransform card = CardColumn("Together Card", togetherPanel.transform, 620f, 40f, 14f);
        Label(card, "Where are your friends?", 42, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Button here = Choice(card, "Right here", "Controllers, keys and touch, on this screen", OpenPartyHere);
        togetherFirst = here.gameObject;
        Choice(card, "Far away: invite them", "You get a code to send them", InviteFriends);
        Choice(card, "Far away: join them", "They've sent you a code", ShowJoin);
        Label(card, "Playing online connects you through Unity's servers.\nThere's no chat, and nobody sees your name.", 16, Muted, FontStyle.Italic, TextAnchor.MiddleCenter);
        MakeButton(Row("Together Buttons", card, 12f), "Back", 22, CloseOnlineMenus, 160f, 58f);
        togetherPanel.SetActive(false);
    }

    private Button Choice(Transform card, string what, string about, System.Action press)
    {
        Button b = MakeButton(card, what, 26, press, 540f, 82f);
        b.gameObject.name = what;
        Text t = b.GetComponentInChildren<Text>();
        t.supportRichText = true;
        t.text = what + "\n<size=17><color=#F0DDB4>" + about + "</color></size>";
        return b;
    }

    private void ShowTogether()
    {
        titlePanel.SetActive(false);
        togetherPanel.SetActive(true);
        GameState.MenuOpen = true;
        focusMemory.Remove(togetherPanel.transform);
    }

    private void CloseOnlineMenus()
    {
        asking++;
        if (Online.On && !Online.Connected) Online.Leave(); // (still knocking)
        togetherPanel.SetActive(false);
        joinPanel.SetActive(false);
        gonePanel.SetActive(false);
        ShowTitle(true);
        RefreshAll();
    }

    // ------------------------------------------------------------ inviting

    private async void InviteFriends()
    {
        togetherPanel.SetActive(false);
        hostTrouble = null;
        OpenPartyHere();
        opening = true;
        RefreshLineUp();
        string wrong = await Online.HostUp();
        if (this == null) return;
        opening = false;
        hostTrouble = wrong;
        RefreshLineUp();
    }

    private void BuildCodeBoard()
    {
        codeBoard = Panel("Code", lineUp.transform, new Color(0.17f, 0.10f, 0.05f, 0.90f));
        Image back = codeBoard.GetComponent<Image>();
        back.raycastTarget = false;
        StoryArt.Rounded(back);
        var rt = codeBoard.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(560f, 72f);
        refreshers.Add(() => rt.anchoredPosition = new Vector2(0f, ScreenLayout.IsPortrait ? -238f : -142f));
        codeText = Label(codeBoard.transform, "", 21, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        Slot(codeText.rectTransform, 0.03f, 0.97f, 0.06f, 0.94f);
        codeText.resizeTextForBestFit = true;
        codeText.resizeTextMinSize = 11;
        codeText.resizeTextMaxSize = 21;
        codeText.verticalOverflow = VerticalWrapMode.Truncate;
        codeBoard.SetActive(false);
    }

    private void RefreshCodeBoard()
    {
        string say = opening ? "Opening your pond to friends..."
            : Online.Hosting && Online.Mending ? "The line dropped. Ringing back..."
            : Online.Hosting ? "Your friends' code     <size=36><color=#FFD152>" + Spaced(Online.Code) + "</color></size>"
                + (Online.Friends.Count == 0 && TouchScreen.Present ? "\n<size=15><color=#F0DDB4>Send it to them, then come straight back here</color></size>" : "")
            : Online.Guest ? "You're at a friend's pond     <color=#FFD152>" + Spaced(Online.Code) + "</color>"
            : !string.IsNullOrEmpty(hostTrouble) ? hostTrouble + "\n<size=16>(You can still play on this screen.)</size>" : "";
        codeText.text = say;
        if (codeBoard.activeSelf != (say != "")) codeBoard.SetActive(say != "");
    }

    // "K7QP2M" is easier to read out as "K7Q P2M".
    private static string Spaced(string code) { return code != null && code.Length == 6 ? code.Substring(0, 3) + " " + code.Substring(3) : code; }

    // On the pause screen, for somebody who's dropped out and wants to come back.
    private static string CodeReminder { get { return Online.Hosting && !string.IsNullOrEmpty(Online.Code) ? "     <size=20><color=#F0DDB4>Friends' code: " + Spaced(Online.Code) + "</color></size>" : ""; } }

    // Somebody's come, gone, or changed their hat (Online.cs).
    public void FriendsChanged()
    {
        if (lineUp != null && lineUp.activeSelf) RefreshLineUp();
        else if (pickPanel != null && pickPanel.activeSelf) RefreshAll();
    }

    // Everybody's pond has loaded: off we go again.
    private IEnumerator GoWhenEveryoneLoaded()
    {
        GameState.MenuOpen = true;
        float since = Time.unscaledTime;
        while (Time.unscaledTime - since < 12f && !Online.EveryoneLoaded)
        {
            if (Time.unscaledTime - since > 0.6f) Notice("Waiting for friends...");
            yield return null;
        }
        Notice(null);
        StartParty();
    }

    private void Notice(string say)
    {
        bool show = !string.IsNullOrEmpty(say);
        if (notice.gameObject.activeSelf != show) notice.gameObject.SetActive(show);
        if (show && notice.text != say) notice.text = say;
        if (show) notice.transform.SetAsLastSibling();
    }

    // ------------------------------------------------------------ joining

    private void BuildJoin()
    {
        joinPanel = Panel("Join a friend", root, new Color(0f, 0f, 0f, 0.42f));
        Stretch(joinPanel);
        Backdrop(joinPanel);
        RectTransform card = CardColumn("Join Card", joinPanel.transform, 760f, 34f, 12f);
        Label(card, "What's your friend's code?", 38, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        RectTransform row = Row("Code", card, 8f);
        for (int i = 0; i < slots.Length; i++)
        {
            GameObject tray = Panel("Letter " + (i + 1), row, Recess);
            StoryArt.Rounded(tray.GetComponent<Image>());
            tray.GetComponent<Image>().raycastTarget = false;
            var le = tray.AddComponent<LayoutElement>();
            le.preferredWidth = 58f;
            le.preferredHeight = 68f;
            slots[i] = Label(tray.transform, "", 40, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            Destroy(slots[i].GetComponent<LayoutElement>());
            Stretch(slots[i].gameObject);
        }
        joinSaid = Label(card, "", 19, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);

        var gridGo = new GameObject("Letters", typeof(RectTransform));
        gridGo.transform.SetParent(card, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.spacing = new Vector2(6f, 6f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.childAlignment = TextAnchor.MiddleCenter;
        var gridLayout = gridGo.AddComponent<LayoutElement>();
        refreshers.Add(() =>
        {
            int cols = ScreenLayout.IsPortrait ? 8 : 12, rows = Mathf.CeilToInt(Letters.Length / (float)cols);
            grid.constraintCount = cols;
            grid.cellSize = new Vector2(ScreenLayout.IsPortrait ? 74f : 50f, 50f);
            gridLayout.preferredHeight = rows * 50f + (rows - 1) * 6f;
        });
        foreach (char c in Letters)
        {
            char letter = c;
            Button b = MakeButton(gridGo.transform, c.ToString(), 25, () => TypeLetter(letter), 0f, 0f);
            b.gameObject.name = "Key " + c;
            if (joinFirst == null) joinFirst = b.gameObject;
        }

        RectTransform bottom = Row("Join Buttons", card, 12f);
        Button go = MakeButton(bottom, "Hop over!", 28, TryJoin, 230f, 66f);
        go.GetComponent<Image>().color = Accent;
        go.GetComponentInChildren<Text>().color = Ink;
        joinGo = go.gameObject;
        MakeButton(bottom, "Rub out", 21, RubOut, 140f, 66f);
        MakeButton(bottom, "Back", 21, CloseOnlineMenus, 120f, 66f);
        joinPanel.SetActive(false);
    }

    public void ShowJoin()
    {
        togetherPanel.SetActive(false);
        titlePanel.SetActive(false);
        joinPanel.SetActive(true);
        GameState.MenuOpen = true;
        focusMemory.Remove(joinPanel.transform);
        typed = lastCode; // (hopping back in? It's probably the same one)
        SayOnJoin("");
        ShowTyped();
    }

    // (For the play tests too.)
    public void TypeLetter(char c)
    {
        c = char.ToUpperInvariant(c);
        if (typed.Length >= slots.Length || Letters.IndexOf(c) < 0 || Online.On) return;
        typed += c;
        SayOnJoin("");
        ShowTyped();
        // (Remote or controller: the last letter takes you to the button.)
        if (typed.Length == slots.Length && focusOn) SetFocus(joinGo);
    }

    private void RubOut()
    {
        if (typed.Length > 0 && !Online.On) typed = typed.Substring(0, typed.Length - 1);
        ShowTyped();
    }

    private void ShowTyped()
    {
        for (int i = 0; i < slots.Length; i++) slots[i].text = i < typed.Length ? typed[i].ToString() : i == typed.Length ? "<color=#8A6A42>_</color>" : "";
        joinGo.GetComponent<Button>().interactable = typed.Length == slots.Length;
    }

    private void SayOnJoin(string words)
    {
        joinSaid.text = words == "" ? "Ask whoever's inviting you: it's on their screen." : words;
    }

    public async void TryJoin()
    {
        if (typed.Length < slots.Length || Online.On) return;
        int ticket = ++asking;
        SayOnJoin("Looking for your friend's pond...");
        joinGo.GetComponent<Button>().interactable = false;
        string wrong = await Online.Join(typed);
        if (this == null) return;
        if (ticket != asking) { if (Online.Guest && !Online.Connected) Online.Leave(); return; } // (changed their mind)
        if (wrong == null) { lastCode = typed; SayOnJoin("Found it! Hopping over..."); return; } // (and then FollowLineUp)
        SayOnJoin(wrong);
        ShowTyped();
    }

    private void UpdateOnline()
    {
        if (joinPanel.activeSelf)
        {
            bool paste = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand)) && Input.GetKeyDown(KeyCode.V);
            if (paste)
            {
                typed = "";
                foreach (char c in GUIUtility.systemCopyBuffer ?? "") TypeLetter(c);
            }
            else foreach (char c in Input.inputString)
            {
                if (c == '\b') RubOut();
                else if (c == '\n' || c == '\r') TryJoin();
                else TypeLetter(c);
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape) && (joinPanel.activeSelf || togetherPanel.activeSelf || gonePanel.activeSelf)) CloseOnlineMenus();
        if (!Online.Guest || GameState.Current == null) return;
        bool playing = GameState.Current.IsPlaying && !PageShowing && !menuPanel.activeSelf;
        Notice(Online.Quietly ? "Waiting for Player 1..." : playing && Online.HostPaused ? "Player 1 has pressed pause" : null);
    }

    // ------------------------------------------------------------ on a friend's pond (Online.cs says when)

    // Everybody's lining up, or Player 1 is choosing what to play.
    public void FollowLineUp(bool picking)
    {
        hostPicking = picking;
        partySolo = false;
        togetherPanel.SetActive(false);
        joinPanel.SetActive(false);
        pickPanel.SetActive(false);
        partyOver.SetActive(false);
        titlePanel.SetActive(false);
        if (toastText != null && !lineUp.activeSelf) toastText.gameObject.SetActive(false);
        lineUp.SetActive(true);
        GameState.MenuOpen = true;
        RefreshAll();
        RefreshLineUp();
    }

    public void FollowGo()
    {
        if (menuPanel.activeSelf) CloseMenu();
        StartParty();
        if (Online.MySeat < 0) Toast("You'll hop in when this one's over!");
    }

    // The host's going round again.
    public void FollowReload()
    {
        Party.PlayAgain();
        ReloadLevel(false);
    }

    // They've gone home, or the line's gone dead. Back to our own pond.
    public void FollowGone(string why)
    {
        Notice(null);
        if (joinPanel != null && joinPanel.activeSelf)
        {
            SayOnJoin(why);
            ShowTyped();
            return;
        }
        goneWhy = why;
        if (Party.Instance != null && Party.Active) Party.Instance.Close();
        ReloadLevel(false);
    }

    private void BuildGone()
    {
        gonePanel = Panel("Gone", root, new Color(0f, 0f, 0f, 0.42f));
        Stretch(gonePanel);
        Backdrop(gonePanel);
        RectTransform card = CardColumn("Gone Card", gonePanel.transform, 600f, 40f, 18f);
        goneText = Label(card, "", 28, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        Button ok = MakeButton(Row("Gone Buttons", card, 12f), "Okay", 28, CloseOnlineMenus, 200f, 66f);
        ok.GetComponent<Image>().color = Accent;
        ok.GetComponentInChildren<Text>().color = Ink;
        gonePanel.SetActive(false);
    }

    private void SayWhyTheyreBack()
    {
        if (goneWhy == null) return;
        goneText.text = goneWhy;
        goneWhy = null;
        titlePanel.SetActive(false);
        gonePanel.SetActive(true);
        GameState.MenuOpen = true;
    }

    // Behind the turning page, while the others get there.
    public void PageWaiting()
    {
        if (pageGo != null) pageGo.text = Online.Guest ? "Waiting for Player 1..." : "Waiting for your friends...";
    }

    // ------------------------------------------------------------ the line-up, on both sides

    // "Player 2", "Robot", or "You".
    private string Who(int i, bool brief)
    {
        if (i < Party.Seats.Count && Party.Seats[i].Robot) return "Robot";
        if (partySolo || (Online.Guest && i == Online.MySeat)) return "You";
        return (brief ? "P" : "Player ") + (i + 1);
    }

    // Is this card ours to change?
    private static bool Ours(int i) { return i < Party.Seats.Count && (Online.Guest ? i == Online.MySeat : Party.Seats[i].Pad.Type != PartyPad.Kind.Online); }

    private void ChangeOutfit(int i, int step)
    {
        if (!Ours(i)) return;
        if (Online.Guest) { Online.AskOutfit(step); return; }
        Party.NextOutfit(Party.Seats[i], step);
        RefreshLineUp();
    }

    private void ChangeHat(int i, int step)
    {
        if (!Ours(i)) return;
        if (Online.Guest) { Online.AskHat(Party.HatAfter(Party.Seats[i].Hat, step)); return; } // (one of our own hats)
        Party.NextHat(Party.Seats[i], step);
        RefreshLineUp();
    }

    private void PressReady(int i)
    {
        if (!Ours(i)) return;
        PartySeat s = Party.Seats[i];
        if (Online.Guest) { Online.AskReady(!s.Ready); return; }
        if (s.Robot) Party.Leave(s); else s.Ready = !s.Ready;
        RefreshLineUp();
    }

    private void UpdateFriendLineUp()
    {
        UpdateOnline();
        if (Input.GetKeyDown(KeyCode.Escape) || (KeyBindings.IsTV && KeyBindings.BackPressed())) { ClosePartyMenus(); return; }
        int me = Online.MySeat;
        if (me < 0 || me >= Party.Seats.Count || hostPicking) return;
        PartySeat s = Party.Seats[me];
        if (!s.Ready)
        {
            Vector2 step = Online.Mine.Step();
            if (step.x != 0f) ChangeOutfit(me, (int)step.x);
            else if (step.y != 0f) ChangeHat(me, step.y > 0f ? 1 : -1);
        }
        if (Online.Mine.Yes && !s.Ready) Online.AskReady(true);
        else if (Online.Mine.No && s.Ready) Online.AskReady(false);
    }

    private string FriendHint()
    {
        if (Online.MySeat < 0) return hostPicking ? "They've just finished a game. You'll hop in for the next one!" : "You're here! Now your friend has to hop in...";
        if (!hostPicking)
            return Party.Seats[Online.MySeat].Ready ? "Waiting for the others..." : KeyBindings.IsTV || TouchScreen.Present ? "Pick a look and a hat, then say when you're ready"
                : "Left / right: change your look     Up / down: hats\n" + KeyBindings.KeyName(KeyBindings.Get(KeyBindings.Tongue)) + " when you're ready";
        string what = Party.Mode == PartyMode.Fair ? FairGame.Titles[(int)Party.Game] : (Party.Mode == PartyMode.Versus ? "Versus, " : "Team up, ") + LevelManager.Names[Mathf.Clamp(Party.Place - 1, 0, LevelManager.Names.Length - 1)];
        return "Player 1 is choosing what to play...\n" + what + "?";
    }
}
