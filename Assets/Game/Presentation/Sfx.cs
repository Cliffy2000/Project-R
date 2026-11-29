// Sound effects (audio.js). The WAVs in Resources/Audio (made by the web project's
// tools/sfx.mjs, listed in Resources/Data/audio.json) play through a pool of 2D audio
// sources. A sound with several variants picks one at random each time, and each sound has
// a cap on how many copies may ring at once (the oldest is faded out to make room), so a
// burst of hits stays readable instead of stacking into mush.
//
// Sound is a dev-mode feature for now: SettingsMenu enables it with dev mode, and turning it
// off silences everything at once. The volume follows a square law (loudness is heard
// roughly logarithmically).

using System.Collections.Generic;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace AdvDeck.Presentation
{
    [NoAutoStaticsCleanup] // Init rebuilds everything at the start of each play session
    public static class Sfx
    {
        const int DefaultVoices = 3;
        // Sounds that fire in quick bursts get fewer voices (audio.js VOICES).
        static readonly Dictionary<string, int> Voices = new Dictionary<string, int>
        {
            ["hp_chunk"] = 2, ["card_draw"] = 3, ["card_toss"] = 3, ["click"] = 2, ["denied"] = 1,
            ["arrow_volley"] = 4, ["thunder"] = 2, ["rune_cast"] = 2, ["coins"] = 2,
        };
        const float StealFadeSec = 0.03f; // a stolen or silenced voice fades this fast, so it doesn't click

        sealed class Voice
        {
            public AudioSource Src;
            public string Name;
            public float Gain;           // this play's own volume (before the master volume)
            public float FadeStart = -1f; // set when it's being cut
        }

        sealed class Pending { public float At; public string Name; public float Pitch, Volume, Vary; }

        static GameObject _host;
        static readonly Dictionary<string, AudioClip[]> Clips = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, List<Voice>> Playing = new Dictionary<string, List<Voice>>();
        static readonly List<Voice> Fading = new List<Voice>();
        static readonly List<AudioSource> Idle = new List<AudioSource>();
        static readonly List<Pending> Queue = new List<Pending>();
        static bool _enabled;
        static float _volume = 0.7f;

        public static bool Enabled => _enabled;

        // Load every clip once; the host object carries the audio sources.
        public static void Init()
        {
            if (_host != null) return;
            // A plain runtime object: it lives through scene loads and is destroyed when the
            // play session ends, so the next session builds a fresh one (statics survive).
            _host = new GameObject("Sfx");
            Object.DontDestroyOnLoad(_host);
            Clips.Clear();
            Playing.Clear();
            Fading.Clear();
            Idle.Clear();
            Queue.Clear();
            foreach (var kv in GameData.Audio)
            {
                var list = new List<AudioClip>();
                foreach (var f in MiniJson.A(kv.Value))
                {
                    var clip = Resources.Load<AudioClip>("Audio/" + System.IO.Path.GetFileNameWithoutExtension(f as string));
                    if (clip != null) list.Add(clip);
                }
                if (list.Count > 0) Clips[kv.Key] = list.ToArray();
            }
        }

        static float Curve(float v) => v * v;

        public static void SetVolume(float v)
        {
            _volume = Mathf.Clamp01(v);
            foreach (var list in Playing.Values)
                foreach (var voice in list) voice.Src.volume = voice.Gain * Curve(_volume);
        }

        // Off silences everything at once, including sounds already ringing or scheduled.
        public static void SetEnabled(bool on)
        {
            _enabled = on;
            if (on) return;
            Queue.Clear();
            foreach (var list in Playing.Values) { foreach (var v in list) Cut(v); list.Clear(); }
        }

        // Play a sound. pitch is a playback-rate factor (also shifts length), volume scales
        // this one play, delayMs (real milliseconds) starts it later, vary adds a random pitch
        // spread (0.04 = ±4%) so repeats don't sound identical.
        public static void Play(string name, float pitch = 1f, float volume = 1f, float delayMs = 0f, float vary = 0f)
        {
            if (!_enabled || _host == null) return;
            // A timer rather than the audio clock: the voice cap must count a sound when it
            // really starts, or a staggered burst would steal its own first notes.
            if (delayMs > 0f)
            {
                Queue.Add(new Pending { At = Time.unscaledTime + delayMs / 1000f, Name = name, Pitch = pitch, Volume = volume, Vary = vary });
                return;
            }
            if (!Clips.TryGetValue(name, out var clips) || _volume <= 0f) return;
            if (!Playing.TryGetValue(name, out var playing)) Playing[name] = playing = new List<Voice>();
            int cap = Voices.TryGetValue(name, out var c) ? c : DefaultVoices;
            while (playing.Count >= cap) { Cut(playing[0]); playing.RemoveAt(0); }

            var src = Take();
            src.clip = clips[Random.Range(0, clips.Length)];
            src.pitch = pitch * (1f + Random.Range(-1f, 1f) * vary);
            src.volume = volume * Curve(_volume);
            src.Play();
            playing.Add(new Voice { Src = src, Name = name, Gain = volume });
        }

        // Every frame (GameRoot.Update): start scheduled sounds, finish fades, free sources.
        public static void Tick()
        {
            if (_host == null) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < Queue.Count; i++)
            {
                var p = Queue[i];
                if (p.At > now) continue;
                Queue.RemoveAt(i--);
                Play(p.Name, p.Pitch, p.Volume, 0f, p.Vary);
            }
            for (int i = Fading.Count - 1; i >= 0; i--)
            {
                var v = Fading[i];
                float k = (now - v.FadeStart) / StealFadeSec;
                if (k >= 1f) { v.Src.Stop(); Idle.Add(v.Src); Fading.RemoveAt(i); }
                else v.Src.volume = v.Gain * Curve(_volume) * (1f - k);
            }
            foreach (var list in Playing.Values)
                for (int i = list.Count - 1; i >= 0; i--)
                    if (!list[i].Src.isPlaying) { Idle.Add(list[i].Src); list.RemoveAt(i); }
        }

        static void Cut(Voice v)
        {
            v.FadeStart = Time.unscaledTime;
            Fading.Add(v);
        }

        static AudioSource Take()
        {
            if (Idle.Count > 0)
            {
                var s = Idle[Idle.Count - 1];
                Idle.RemoveAt(Idle.Count - 1);
                return s;
            }
            var src = _host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            return src;
        }

        // A card's sounds (cards.json sfx, else by kind). "play": as it lands, only for cards
        // that don't hit (a rune's cast, a plain skill's landing); "hit": with each of its hits.
        // A relic's hit has no card, so its own tags decide.
        public static string CardSound(string cardId, string kind, string[] hitTags = null)
        {
            var def = cardId != null ? Cards.Get(cardId) : null;
            if (def != null && def.Sfx.TryGetValue(kind, out var own)) return own;
            var tags = def?.Tags ?? hitTags ?? System.Array.Empty<string>();
            bool Has(string t) => System.Array.IndexOf(tags, t) >= 0;
            if (kind == "play") return Has("rune") ? "rune_cast" : def?.Type == CardTypes.Skill ? "card_land" : null;
            return Has("lightning") ? "zap" : Has("arrow") ? "arrow_impact" : "impact";
        }
    }
}
