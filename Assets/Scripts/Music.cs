// Music: one track at a time, looping, at the music volume (the settings menu's master × music,
// on the same square law as the sound effects), followed live as the sliders move. A track can
// fade in from silence as it starts (looping back to its start doesn't fade) and fade out as it
// stops; the fade is squared too, so a fade-in creeps up from nothing. Playing the track that's
// already on carries it on (back up to full if it was fading out). A track can be played
// quieter than the music volume (its gain: 0.5 is half as loud). Nothing sits in the scene:
// the first track played makes the player, kept for the rest of the session. Fades run on real
// time, so fast mode doesn't hurry them.

using UnityEngine;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] // _on: the player made this play session
public sealed partial class Music : MonoBehaviour
{
    static Music _on;
    AudioSource _source;
    float _level = 1f;           // the fade: 0 silent, 1 full
    float _gain = 1f;            // the track's own loudness, times the music volume
    float _from, _to = 1f, _seconds, _t = 1f;

    public static void Play(AudioClip clip, float fadeInSeconds, float gain = 1f)
    {
        if (clip == null) return;
        if (_on == null)
        {
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            _on = go.AddComponent<Music>();
            _on._source = go.AddComponent<AudioSource>();
            _on._source.loop = true;
            _on._source.playOnAwake = false;
            _on._source.spatialBlend = 0f;
        }
        var s = _on._source;
        _on._gain = gain;
        if (s.clip == clip && s.isPlaying)
        {
            _on.FadeTo(1f, fadeInSeconds);
            return;
        }
        s.clip = clip;
        _on._level = fadeInSeconds > 0f ? 0f : 1f;
        _on.FadeTo(1f, fadeInSeconds);
        _on.Apply();
        s.Play();
    }

    public static void Stop(float fadeOutSeconds)
    {
        if (_on == null || !_on._source.isPlaying) return;
        _on.FadeTo(0f, fadeOutSeconds);
        if (fadeOutSeconds <= 0f) _on._source.Stop();
    }

    void FadeTo(float to, float seconds)
    {
        _from = _level;
        _to = to;
        _seconds = seconds;
        _t = seconds > 0f ? 0f : 1f;
        if (_t >= 1f) _level = to;
    }

    void Update()
    {
        if (_t < 1f)
        {
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / _seconds);
            _level = Mathf.Lerp(_from, _to, _t);
            if (_t >= 1f && _to <= 0f) _source.Stop();
        }
        Apply();
    }

    void Apply()
    {
        float v = Mathf.Clamp01(SettingsMenu.MusicVolume * _level);
        _source.volume = v * v * _gain;
    }

    void OnDestroy()
    {
        if (_on == this) _on = null;
    }
}
