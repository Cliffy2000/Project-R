// Sound effects. The WAVs in Assets/Audio (the web project's tools/sfx.mjs made most; Tools~/
// sword-sfx.mjs the sword ones), listed by name in Data/audio.json, play through a pool of 2D
// audio sources. A sound with several variants picks one at random each time, and each sound
// has a cap on how many copies may ring at once (the oldest fades out to make room), so a burst
// of hits stays readable instead of stacking into mush. The volume follows a square law
// (loudness is heard roughly logarithmically). One sits in the scene; the rest of the game calls
// the static Play.
// The game's loudness choices are in the clips themselves: draws are very faint, discards quiet,
// rune casts sit well under the hits; the map and End turn make no sound.

using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // set again each session: Awake sets the player in use (OnDestroy clears it), the settings menu the volume; Voices never changes
public sealed class Sfx : MonoBehaviour
{
    [Tooltip("Data/audio.json: each sound's name and its variants' files.")]
    [SerializeField] TextAsset list;
    [Tooltip("Every clip in Assets/Audio (matched to the list by file name).")]
    [SerializeField] AudioClip[] clips;

    const int DefaultVoices = 3;
    // Sounds that fire in quick bursts get fewer (or more) voices.
    static readonly Dictionary<string, int> Voices = new()
    {
        ["hp_chunk"] = 2, ["card_draw"] = 3, ["card_toss"] = 3, ["denied"] = 1,
        ["arrow_volley"] = 4, ["thunder"] = 2, ["rune_cast"] = 2, ["coins"] = 2,
        ["blade_hit"] = 4, ["sword_slash"] = 4,
    };
    const float StealFade = 0.03f; // a cut voice fades this fast, so it doesn't click
    const float StartVolume = 0.7f;

    sealed class Voice
    {
        public AudioSource Src;
        public float Gain;
        public float FadeStart = -1f;
    }

    static Sfx _on;
    static float _volume = StartVolume;

    readonly Dictionary<string, AudioClip[]> _clips = new();
    readonly Dictionary<string, List<Voice>> _playing = new();
    readonly List<Voice> _fading = new();
    readonly List<AudioSource> _idle = new();
    readonly List<(float at, string name, float pitch, float volume, float vary)> _queue = new();

    void Awake()
    {
        _on = this;
        var byFile = new Dictionary<string, AudioClip>();
        foreach (var c in clips) if (c != null) byFile[c.name] = c;
        foreach (var p in JObject.Parse(list.text).Properties())
        {
            var found = new List<AudioClip>();
            foreach (var f in p.Value)
                if (byFile.TryGetValue(System.IO.Path.GetFileNameWithoutExtension((string)f), out var c)) found.Add(c);
            if (found.Count > 0) _clips[p.Name] = found.ToArray();
        }
    }

    void OnDestroy()
    {
        if (_on == this) _on = null;
    }

    static float Curve(float v) => v * v;

    public static float Volume => _volume;

    public static void SetVolume(float v)
    {
        _volume = Mathf.Clamp01(v);
        if (_on == null) return;
        foreach (var playing in _on._playing.Values)
            foreach (var voice in playing) voice.Src.volume = voice.Gain * Curve(_volume);
    }

    // Play a sound. pitch is a playback-rate factor (it also shifts the length), volume scales
    // this one play, delay (seconds of game time) starts it later, vary adds a random pitch
    // spread (0.04 = ±4%) so repeats don't sound identical.
    public static void Play(string name, float pitch = 1f, float volume = 1f, float delay = 0f, float vary = 0f)
    {
        if (_on == null || string.IsNullOrEmpty(name)) return;
        _on.Begin(name, pitch, volume, delay, vary);
    }

    void Begin(string name, float pitch, float volume, float delay, float vary)
    {
        // A timer rather than the audio clock: the voice cap must count a sound when it really
        // starts, or a staggered burst would cut its own first notes.
        if (delay > 0f) { _queue.Add((Time.time + delay, name, pitch, volume, vary)); return; }
        if (!_clips.TryGetValue(name, out var variants) || _volume <= 0f) return;
        if (!_playing.TryGetValue(name, out var playing)) _playing[name] = playing = new List<Voice>();
        int cap = Voices.TryGetValue(name, out var c) ? c : DefaultVoices;
        while (playing.Count >= cap) { Cut(playing[0]); playing.RemoveAt(0); }

        var src = Take();
        src.clip = variants[Random.Range(0, variants.Length)];
        src.pitch = pitch * (1f + Random.Range(-1f, 1f) * vary);
        src.volume = volume * Curve(_volume);
        src.Play();
        playing.Add(new Voice { Src = src, Gain = volume });
    }

    // Start queued sounds, finish fades, free sources.
    void Update()
    {
        float now = Time.time;
        for (int i = 0; i < _queue.Count; i++)
        {
            var q = _queue[i];
            if (q.at > now) continue;
            _queue.RemoveAt(i--);
            Begin(q.name, q.pitch, q.volume, 0f, q.vary);
        }
        float real = Time.unscaledTime;
        for (int i = _fading.Count - 1; i >= 0; i--)
        {
            var v = _fading[i];
            float k = (real - v.FadeStart) / StealFade;
            if (k >= 1f) { v.Src.Stop(); _idle.Add(v.Src); _fading.RemoveAt(i); }
            else v.Src.volume = v.Gain * Curve(_volume) * (1f - k);
        }
        foreach (var playing in _playing.Values)
            for (int i = playing.Count - 1; i >= 0; i--)
                if (!playing[i].Src.isPlaying) { _idle.Add(playing[i].Src); playing.RemoveAt(i); }
    }

    void Cut(Voice v)
    {
        v.FadeStart = Time.unscaledTime;
        _fading.Add(v);
    }

    AudioSource Take()
    {
        if (_idle.Count > 0)
        {
            var s = _idle[^1];
            _idle.RemoveAt(_idle.Count - 1);
            return s;
        }
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = false;
        return src;
    }

    // A card's sound (cards.json sfx, else by kind). "play": as it's played, only for cards
    // that don't hit and have no cast of their own (a rune's cast, a plain skill's landing);
    // "hit": with each of its hits, by its damage keyword.
    public static string CardSound(CardDef def, string kind, string keyword = null)
    {
        if (def != null && def.Sfx.TryGetValue(kind, out var own)) return own;
        if (kind == "play")
        {
            if (def == null || def.Cast != null || def.Tags.Contains("damage")) return null;
            return def.Tags.Contains("rune") ? "rune_cast" : "card_land";
        }
        return keyword switch
        {
            "lightning" => "zap",
            "arrow" => "arrow_impact",
            "sword" => "sword_slash",
            _ => "impact",
        };
    }
}
