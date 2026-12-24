using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

// OnlineLine (added Dec 2026): the telephone line between friends' devices, for playing together
// online (Online.cs). It only knows how to pass bytes along; what they mean is somebody else's job.
//
// One device hosts and gets a short code. Friends type it in. Everything goes through Unity's relay
// over a secure web socket, so nobody sees anyone's address, and a browser, a phone and an Apple TV
// can all be in the same game. There's no list of games to browse and no way to meet strangers: no
// code, no entry.
//
// Hello? Is it flies you're looking for?
public interface ILine
{
    bool Hosting { get; }
    bool Open { get; }
    // sure: it will get there, and in order. Otherwise it's quick, and if one gets lost there'll be
    // another along in a moment (these have to be short: see Short).
    void Send(int to, byte[] data, int length, bool sure);
    void Close();

    event Action<int> Joined;                       // (host) someone's here...
    event Action<int> Left;                         // ...and gone
    event Action<int, byte[], int> Heard;           // from whom, what, how long
    event Action Lost;                              // the line's gone dead
    event Action<bool> Mending;                     // (host) it's gone dead, but we're ringing back (false: and we're through)
}

public class NetLine : ILine
{
    public const int Everyone = -1, TheHost = 0;
    public const int Short = 1100;                  // the longest quick message
    private const string Topic = "frogs";

    public bool Hosting { get; private set; }
    public bool Open { get; private set; }
    public string Code { get; private set; }

    public event Action<int> Joined, Left;
    public event Action<int, byte[], int> Heard;
    public event Action Lost;
    public event Action<bool> Mending;

    private bool closed;
    private int most;
    private NetworkManager net;
    private ISession session;
    private byte[] inbox = new byte[4096];
    private readonly List<ulong> others = new List<ulong>();

    // ---------------------------------------------------------------- ringing up

    // Opens a game for friends and returns the line, with its code.
    public static async Task<NetLine> Host(int most)
    {
        await new CloudShelf().SignIn(); // (one player for everything: CloudShelf.cs)
        var line = new NetLine { Hosting = true, most = most };
        line.PlugIn(true);
        try
        {
            await line.OpenGame();
            return line;
        }
        catch { line.Unplug(); throw; }
    }

    private async Task OpenGame()
    {
        var options = new SessionOptions { MaxPlayers = most, IsPrivate = true, Name = "Frogs-N-Logs" }
            .WithRelayNetwork().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
        IHostSession game = await MultiplayerService.Instance.CreateSessionAsync(options);
        session = game;
        Code = game.Code;
        Ready();
    }

    // The host's gone off to send somebody the code, and the phone (or the browser) put the game to
    // sleep. When it wakes up the line's dead, but the game's usually still in the book under the
    // same code, so ring back. If it's been too long, open another one (with a new code).
    private async void Mend()
    {
        foreach (ulong who in others.ToArray())
        {
            others.Remove(who);
            if (Left != null) Left((int)who);
        }
        if (Mending != null) Mending(true);
        for (int go = 0; go < 5 && !closed; go++)
        {
            try
            {
                if (go < 3)
                {
                    await session.ReconnectAsync();
                    IHostSession game = session.AsHost();
                    if (game.Network.State != NetworkState.Started) await game.Network.StartRelayNetworkAsync(RelayNetworkOptions.Default);
                    Code = game.Code;
                    Ready();
                }
                else await OpenGame();
                if (closed) { Hangup(); return; }
                Debug.Log("[Online] Back on the line, code " + Code);
                if (Mending != null) Mending(false);
                return;
            }
            catch (Exception e) { Debug.Log("[Online] Ringing back: " + e.GetType().Name + ": " + e.Message); }
            float until = Time.unscaledTime + 1.5f;
            while (Time.unscaledTime < until) await Awaitable.NextFrameAsync();
        }
        if (!closed && Lost != null) Lost();
    }

    public static async Task<NetLine> Join(string code)
    {
        await new CloudShelf().SignIn();
        var line = new NetLine();
        line.PlugIn(true);
        try
        {
            var options = new JoinSessionOptions().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
            line.session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant(), options);
            line.Code = line.session.Code;
            line.Ready();
            return line;
        }
        catch { line.Unplug(); throw; }
    }

    // Straight from one to the other on this very computer, for the play tests.
    public static NetLine Next(bool host, ushort port)
    {
        var line = new NetLine { Hosting = host };
        line.PlugIn(false);
        line.net.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port);
        if (host) line.net.StartHost(); else line.net.StartClient();
        line.Ready();
        return line;
    }

    // ---------------------------------------------------------------- plumbing

    private void PlugIn(bool only)
    {
        var go = new GameObject("Online line");
        go.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(go);
        var transport = go.AddComponent<UnityTransport>();
        transport.UseWebSockets = only;             // (the relay's web socket)
        transport.MaxPacketQueueSize = 512;
        transport.MaxPayloadSize = 64 * 1024;
        net = go.AddComponent<NetworkManager>();
        net.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transport,
            EnableSceneManagement = false,          // (both build the pond themselves)
            ForceSamePrefabs = false,
            TickRate = 30,
        };
        net.RunInBackground = true;
        go.SetActive(true);
        if (only) net.SetSingleton();
        net.OnClientConnectedCallback += OnJoined;
        net.OnClientDisconnectCallback += OnLeft;
        net.OnTransportFailure += OnDead;
    }

    private void Ready()
    {
        net.CustomMessagingManager.RegisterNamedMessageHandler(Topic, OnHeard);
        if (Hosting) Open = true;
        else if (net.IsConnectedClient) Open = true;
    }

    private void OnJoined(ulong who)
    {
        if (!Hosting) { Open = true; return; }
        if (who == net.LocalClientId) return;
        others.Add(who);
        if (Joined != null) Joined((int)who);
    }

    private void OnLeft(ulong who)
    {
        if (!Hosting) { OnDead(); return; }
        if (others.Remove(who) && Left != null) Left((int)who);
    }

    private void OnDead()
    {
        if (!Open) return;
        Open = false;
        if (Hosting && session != null && !closed) { Mend(); return; }
        if (Lost != null) Lost();
    }

    private void OnHeard(ulong from, FastBufferReader message)
    {
        int length = message.Length - message.Position;
        if (length <= 0) return;
        if (inbox.Length < length) inbox = new byte[Mathf.NextPowerOfTwo(length)];
        message.ReadBytesSafe(ref inbox, length);
        if (Heard != null) Heard((int)from, inbox, length);
    }

    public void Send(int to, byte[] data, int length, bool sure)
    {
        if (!Open || net == null || !net.IsListening) return;
        if (!sure && length > Short) { Debug.LogWarning("[Online] Too long to be quick: " + length); sure = true; }
        using (var message = new FastBufferWriter(length, Allocator.Temp))
        {
            message.WriteBytesSafe(data, length);
            NetworkDelivery how = sure ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.UnreliableSequenced;
            if (!Hosting) net.CustomMessagingManager.SendNamedMessage(Topic, NetworkManager.ServerClientId, message, how);
            else if (to != Everyone) net.CustomMessagingManager.SendNamedMessage(Topic, (ulong)to, message, how);
            else if (others.Count > 0) net.CustomMessagingManager.SendNamedMessage(Topic, others, message, how);
        }
    }

    public void Close()
    {
        closed = true;
        Hangup();
    }

    private async void Hangup()
    {
        Open = false;
        ISession was = session;
        session = null;
        if (was != null)
        {
            try { await was.LeaveAsync(); }
            catch (Exception e) { Debug.Log("[Online] Leaving: " + e.Message); }
        }
        Unplug();
    }

    private void Unplug()
    {
        Open = false;
        if (net == null) return;
        net.OnClientConnectedCallback -= OnJoined;
        net.OnClientDisconnectCallback -= OnLeft;
        net.OnTransportFailure -= OnDead;
        if (net.IsListening) net.Shutdown();
        UnityEngine.Object.Destroy(net.gameObject, 0.5f);
        net = null;
    }
}
