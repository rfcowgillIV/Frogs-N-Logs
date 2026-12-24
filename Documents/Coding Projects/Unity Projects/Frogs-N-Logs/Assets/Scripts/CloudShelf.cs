using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using UnityEngine;

// CloudShelf (added Dec 2026): keeps the page of cloud save (CloudSave.cs) with Unity's own services.
//
// Unity Authentication gives the player a random number, and Unity Cloud Save keeps one item for it,
// "progress". Nothing here runs until someone turns cloud save on or plays online.
//
// It needs the game's project ID (Project Settings > Services). Without one, cloud save doesn't show.
public class CloudShelf : ICloudStore
{
    private const string Page = "progress";

    public bool Ready { get { return !string.IsNullOrEmpty(Application.cloudProjectId); } }

    private static Task starting;

    // Shared with online play (one player, whichever you use first).
    public static async Task Start()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized) return;
        if (starting == null || starting.IsFaulted || starting.IsCanceled) starting = UnityServices.InitializeAsync();
        await starting;
    }

    public async Task SignIn()
    {
        await Start();
        IAuthenticationService who = AuthenticationService.Instance;
        if (who.IsSignedIn && who.IsAuthorized) return;
        if (who.IsSignedIn) who.SignOut(); // (gone stale: this keeps the player, and signs in again)
        await who.SignInAnonymouslyAsync();
    }

    public void SignOut()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn)
            AuthenticationService.Instance.SignOut();
    }

    public async Task<CloudPage> Load()
    {
        Dictionary<string, Item> found = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { Page });
        Item item;
        if (!found.TryGetValue(Page, out item)) return new CloudPage();
        return new CloudPage { Text = item.Value.GetAs<string>(), Mark = item.WriteLock };
    }

    public async Task Save(string text, string mark)
    {
        try
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { Page, new SaveItem(text, mark) } });
        }
        catch (CloudSaveException e) when (e.Reason == CloudSaveExceptionReason.Conflict) { throw new CloudChanged(); }
    }

    public async Task Erase()
    {
        await CloudSaveService.Instance.Data.Player.DeleteAllAsync();
        await AuthenticationService.Instance.DeleteAccountAsync();
    }

    public async Task<string> AskForCode(string deviceName)
    {
        await Start();
        SignOut();
        return (await AuthenticationService.Instance.GenerateSignInCodeAsync(deviceName)).SignInCode;
    }

    public async Task<bool> CodeAccepted()
    {
        await AuthenticationService.Instance.SignInWithCodeAsync();
        return AuthenticationService.Instance.IsSignedIn;
    }

    public async Task<string> WhoAsked(string code)
    {
        return (await AuthenticationService.Instance.GetSignInCodeInfoAsync(code)).Identifier;
    }

    public Task Accept(string code) { return AuthenticationService.Instance.ConfirmCodeAsync(code); }
}
