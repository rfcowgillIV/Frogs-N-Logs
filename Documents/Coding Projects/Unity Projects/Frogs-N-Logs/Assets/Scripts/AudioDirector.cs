using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

// AudioDirector (added Nov 2026): the new music and sound effects.
//
// Dec 2026: an original soundtrack, written for this game (tools/storybook/music/songs.py). One little
// hopping tune runs through all of it:
//   Title "Hop Along Home"          The Pond "Lily Pad Hop"        The Swamp "Mudpuddle Strut"
//   Night "Firefly Lullaby"         Lily Pad Lake "Skipping Stones" Autumn Woods "Acorn Parade"
//   Winter Freeze "Snowflake Waltz" The Great Owl "The Great Owl"  River Run "River Run"
//   The Backyard "Porch Light Swing" Rainy Street "Umbrella Cafe"  Desert Oasis "Melon Siesta"
//   Treetops "Leaf to Leaf"         Glowworm Cave "Glowworm Music Box" Under the Pond "Bubble Waltz"
//   The Snapping Turtle "Snap!"     County Fair "Carousel Day"     Credits "Home Again"
// (The music before this, by Kevin MacLeod, is on the classic-look branch.)
// The tracks live in StreamingAssets/Music and load after the game has started, so they don't add
// anything to the first download. They follow the Music volume slider. Each file is one loop plus
// the last notes ringing out; the next time round starts underneath that ringing (LoopAt).
//
// SOUND EFFECTS: most are made for this game too (tools/storybook/music/sfx.py and sounds.py);
// the ribbits, croak, splash, strike, ice, rustle, shield pop and zap are CC0 (see CREDITS.md).
// They follow the Sound effects slider.
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance { get; private set; }

    public const string TitleTrack = "Title", CreditsTrack = "Credits";
    public static readonly string[] LevelTracks = { "Pond", "Swamp", "Night", "Lake", "Autumn", "Winter" };
    // Where each tune comes round again, in seconds.
    public static readonly Dictionary<string, float> LoopAt = new Dictionary<string, float>
    {
        { "Title", 81.356f }, { "Pond", 80.000f }, { "Swamp", 86.400f }, { "Night", 73.333f }, { "Lake", 82.759f },
        { "Autumn", 84.211f }, { "Winter", 70.000f }, { "Owl", 73.333f }, { "River", 78.806f }, { "Backyard", 91.915f },
        { "Street", 63.529f }, { "Desert", 81.509f }, { "Treetops", 60.000f }, { "Cave", 84.324f }, { "UnderPond", 79.200f },
        { "Turtle", 69.677f }, { "Fair", 69.677f }, { "Credits", 91.429f }
    };
    // The key each tune is in (semitones above C, for the notes the fly combo plays).
    private static readonly Dictionary<string, int> Keys = new Dictionary<string, int>
    {
        { "Pond", -5 }, { "Night", -2 }, { "Lake", 2 }, { "Autumn", 5 }, { "Owl", 5 }, { "River", -5 }, { "Backyard", 5 }, { "Street", 5 },
        { "Treetops", 2 }, { "Cave", -3 }, { "UnderPond", -5 }, { "Turtle", 3 }, { "Fair", 5 }, { "Credits", -5 },
    };
    // The track for a level (Chapter 2's are in WorldStyles.cs).
    public static string TrackFor(int level)
    {
        WorldStyle w = WorldStyles.For(level);
        return w != null ? w.music : LevelTracks[Mathf.Clamp(level - 1, 0, LevelTracks.Length - 1)];
    }

    public const string OwlTrack = "Owl", BossTrack = "Turtle";

    private AudioSource musicA;
    private AudioSource musicB;
    private AudioSource effects;
    private AudioSource ambience;
    private AudioSource swamp;                 // the 2017 swamp sounds (only around the pond)
    private readonly AudioSource[] notes = new AudioSource[4];
    private int nextNote, noteStep;
    private float lastNote = -10f;
    private Coroutine fetching;
    private readonly Dictionary<string, AudioClip> tracks = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
    private string wanted;
    private string current;
    private float fade = 1f;

    public string CurrentTrack { get { return current; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("Audio Director");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AudioDirector>();
    }

    void Awake()
    {
        Instance = this;
        musicA = MakeSource(true);
        musicB = MakeSource(true);
        effects = MakeSource(false);
        ambience = MakeSource(true);
        // Menu clicks and music carry on while the game is paused.
        for (int i = 0; i < notes.Length; i++) notes[i] = MakeSource(false);
        effects.ignoreListenerPause = true;
        musicA.ignoreListenerPause = true;
        musicB.ignoreListenerPause = true;
        GameSettings.Changed += ApplyVolumes;
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameState.RoundStarted += OnRoundStarted;
        LevelManager.LevelChanged += OnLevelChanged;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameState.RoundStarted -= OnRoundStarted;
        LevelManager.LevelChanged -= OnLevelChanged;
        GameSettings.Changed -= ApplyVolumes;
    }

    // Music (and the night crickets) follow the "Music & swamp sounds" slider.
    private static float MusicScale { get { return GameSettings.MusicOn ? GameSettings.MusicVolume : 0f; } }
    private const float MusicLevel = 0.7f;
    private float ambienceLevel = 0.35f;
    private AudioSource activeMusic;
    private Coroutine crossfade;

    private void ApplyVolumes()
    {
        if (activeMusic != null && crossfade == null) activeMusic.volume = MusicLevel * MusicScale;
        // Muting takes effect straight away, even in the middle of a crossfade.
        if (MusicScale <= 0f) { musicA.volume = 0f; musicB.volume = 0f; }
        ambience.volume = ambienceLevel * MusicScale;
    }

    private AudioSource MakeSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        s.volume = 1f;
        return s;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // The 2017 swamp music is replaced by the new tracks; route ours through its mixer
        // group so the Music slider still controls it. (The swamp ambience stays.)
        foreach (AudioSource old in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (old.gameObject == gameObject) continue;
            var group = old.outputAudioMixerGroup;
            if (group != null && group.name == "Music")
            {
                musicA.outputAudioMixerGroup = group;
                musicB.outputAudioMixerGroup = group;
                old.Stop();
                old.enabled = false;
            }
            if (group != null && group.name == "Background") { ambience.outputAudioMixerGroup = group; swamp = old; }
        }
        PlayAmbience("Birds", 0.22f);
        PlayMusic(TitleTrack);
    }

    private void OnRoundStarted()
    {
        int level = LevelManager.Instance != null ? LevelManager.Instance.Level : 1;
        PlayMusic(TrackFor(level));
        Surround(level);
    }

    private void OnLevelChanged(int level, string name)
    {
        PlayMusic(TrackFor(level));
        Play("LevelUp", 0.8f);
        Surround(level);
    }

    // Have the next place's tune ready before you get there.
    private IEnumerator FetchNext(int level)
    {
        yield return new WaitForSecondsRealtime(15f);
        if (level + 1 <= WorldStyles.Count && !ClockMode.Active) yield return Load(TrackFor(level + 1));
    }

    // What you hear all round you in each place.
    public void Surround(int level)
    {
        if (fetching != null) StopCoroutine(fetching);
        fetching = StartCoroutine(FetchNext(level));
        if (swamp != null) swamp.mute = WorldStyles.IsChapterTwo(level);
        switch (level)
        {
            case 1: PlayAmbience("Birds", 0.22f); break;
            case 3: PlayAmbience("Crickets", 0.45f); break;
            case 4: PlayAmbience("Stream", 0.22f); break;
            case 5: PlayAmbience("Birds", 0.30f); break;
            case 6: PlayAmbience("Wind", 0.12f); break;
            case WorldStyles.River: PlayAmbience("Stream", 0.55f); break;
            case WorldStyles.Backyard: PlayAmbience("Crickets", 0.32f); break;
            case WorldStyles.Street: PlayAmbience("Rain", 0.55f); break;
            case WorldStyles.Desert: PlayAmbience("Breeze", 0.45f); break;
            case WorldStyles.Treetops: PlayAmbience("Birds", 0.50f); break;
            case WorldStyles.Cave: PlayAmbience("Drips", 0.60f); break;
            case WorldStyles.UnderPond: PlayAmbience("Underwater", 0.65f); break;
            case WorldStyles.Fair: PlayAmbience("Crowd", 0.40f); break;
            case WorldStyles.TurtlePond: PlayAmbience("Birds", 0.30f); break;
            default: ambience.Stop(); break;
        }
    }

    // ------------------------------------------------------------ music

    public void PlayMusic(string track)
    {
        wanted = track;
        if (current == track) return;
        AudioClip clip;
        if (tracks.TryGetValue(track, out clip))
        {
            SwapTo(clip, track);
        }
        else
        {
            StartCoroutine(Load(track));
        }
    }

    private IEnumerator Load(string track)
    {
        if (tracks.ContainsKey(track)) yield break;
        tracks[track] = null; // loading
        string path = Application.streamingAssetsPath + "/Music/" + track + ".mp3";
        if (!path.Contains("://")) path = "file://" + path;
        using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG))
        {
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true; // (small in memory, and two copies can overlap)
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Music] Couldn't load " + track + ": " + request.error);
                tracks.Remove(track);
                yield break;
            }
            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            clip.name = track;
            tracks[track] = clip;
            if (wanted == track) SwapTo(clip, track);
        }
    }

    private void SwapTo(AudioClip clip, string track)
    {
        if (clip == null) return;
        current = track;
        AudioSource from = activeMusic != null ? activeMusic : musicB;
        AudioSource to = from == musicA ? musicB : musicA;
        from.loop = false;
        to.Stop(); // (perhaps still ringing out)
        to.clip = clip;
        to.time = 0f;
        to.volume = 0f;
        to.loop = !LoopAt.ContainsKey(track); // (ours go round again by themselves: see Update)
        to.Play();
        startedAt = Time.realtimeSinceStartup;
        heard = false;
        if (crossfade != null) StopCoroutine(crossfade);
        crossfade = StartCoroutine(Crossfade(from, to));
    }

    // Round again: the next time through starts while the last notes of this one are still ringing.
    void Update()
    {
        if (activeMusic == null || current == null || activeMusic.clip == null) return;
        float at;
        if (!LoopAt.TryGetValue(current, out at)) return;
        float position = Position;
        // (Just after going round, a browser may still be telling us about the old copy.)
        if (position >= 0f && position < at * 0.5f) heard = true;
        // (Before the first tap or key, a browser holds the music back: that's not the end of the tune.)
        bool over = !activeMusic.isPlaying && crossfade == null
            && (!Browser || (heard ? position < 0f : Time.realtimeSinceStartup - startedAt > activeMusic.clip.length + 3f));
        if (!over && (!heard || position + Time.unscaledDeltaTime * 0.5f < at)) return;
        if (crossfade != null) { StopCoroutine(crossfade); crossfade = null; }
        float late = over || Browser ? 0f : Mathf.Clamp(activeMusic.time - at, 0f, 0.5f);
        AudioSource next = activeMusic == musicA ? musicB : musicA;
        next.Stop();
        next.loop = false;
        next.clip = activeMusic.clip;
        next.volume = MusicLevel * MusicScale;
        if (late > 0f) next.time = late;
        next.Play();
        startedAt = Time.realtimeSinceStartup;
        heard = false;
        activeMusic = next;
        LoopsPlayed++;
    }

    private float startedAt;
    private bool heard;

    // How far into the tune we are, in seconds. (-1: a browser that isn't playing it.)
#if UNITY_WEBGL && !UNITY_EDITOR
    private const bool Browser = true;
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern float FrogsMusicPosition(float seconds);
    private float Position { get { return FrogsMusicPosition(activeMusic.clip.length); } }
#else
    private const bool Browser = false;
    private float Position { get { return activeMusic.time; } }
#endif

    public int LoopsPlayed { get; private set; }
    // For the play tests: skip to just before the tune comes round again.
    public void SkipToLoop() { float at; if (current != null && activeMusic != null && LoopAt.TryGetValue(current, out at)) { heard = true; activeMusic.time = at - 0.3f; } }

    private IEnumerator Crossfade(AudioSource from, AudioSource to)
    {
        activeMusic = to;
        fade = 0f;
        float startFrom = MusicScale > 0f ? from.volume / MusicScale : 0f;
        while (fade < 1f)
        {
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / 1.2f);
            to.volume = fade * MusicLevel * MusicScale;
            if (from != to) from.volume = (1f - fade) * startFrom * MusicScale;
            yield return null;
        }
        if (from != to) from.Stop();
        crossfade = null;
        ApplyVolumes();
    }

    // ------------------------------------------------------------ sounds

    private AudioClip Sound(string name)
    {
        AudioClip clip;
        if (!sounds.TryGetValue(name, out clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + name);
            sounds[name] = clip;
        }
        return clip;
    }

    // Play a sound effect (respects the Sound effects slider and on/off switch).
    public static void Play(string name, float volume = 1f)
    {
        Online.Sound(name, volume); // (friends hear it too)
        if (Instance == null || !GameSettings.EffectsOn) return;
        AudioClip clip = Instance.Sound(name);
        if (clip == null) return;
        Instance.effects.PlayOneShot(clip, volume * GameSettings.EffectsVolume);
    }

    public static void PlayRandom(float volume, params string[] names)
    {
        if (names.Length == 0) return;
        Play(names[Random.Range(0, names.Length)], volume);
    }

    // Every fly in a row plays the next note up, in tune with the music. Wait a moment and it
    // starts from the bottom again.
    private static readonly int[] Scale = { 0, 2, 4, 7, 9 };

    public static void PlayNextNote(float volume = 0.5f)
    {
        Online.Note(volume);
        AudioDirector a = Instance;
        if (a == null || !GameSettings.EffectsOn) return;
        AudioClip clip = a.Sound("Note");
        if (clip == null) return;
        a.noteStep = Time.time - a.lastNote < 3.2f ? a.noteStep + 1 : 0;
        a.lastNote = Time.time;
        int step = a.noteStep <= 10 ? a.noteStep : 7 + (a.noteStep - 7) % 4; // (then it dances about at the top)
        int key;
        if (a.current == null || !Keys.TryGetValue(a.current, out key)) key = 0;
        AudioSource s = a.notes[a.nextNote++ % a.notes.Length];
        s.clip = clip;
        s.pitch = Mathf.Pow(2f, (key + Scale[step % 5] + 12 * (step / 5) - (key > 3 ? 12 : 0)) / 12f);
        s.volume = volume * GameSettings.EffectsVolume;
        s.Play();
    }

    public void PlayAmbience(string name, float volume)
    {
        AudioClip clip = Sound(name);
        if (clip == null) return;
        if (ambience.isPlaying && ambience.clip == clip) { ambienceLevel = volume; ambience.volume = volume * MusicScale; return; }
        ambience.clip = clip;
        ambienceLevel = volume;
        ambience.volume = volume * MusicScale;
        ambience.Play();
    }
}
