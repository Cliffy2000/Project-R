// Settings menu (settings.js): language (English or Chinese; switching saves it and restarts
// the game), fast mode, and a passkey-locked dev mode, which also turns on the sound effects
// and shows their volume slider (both still in development).
// Remembered between sessions; works fine if storage is unavailable.

using System;
using System.Security.Cryptography;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using AdvDeck.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    [NoAutoStaticsCleanup] // IsDev is set again by Init each session
    public sealed class SettingsMenu
    {
        const string Key = "adv-deck-settings";
        // SHA-256 of the dev passkey, so the key itself never sits in the code (the same hash as
        // the web version's settings.js). To change it, hash the new key and paste it here.
        const string DevKeyHash = "e602aa37057de6e56c0b77d6a41e1135ab668a42194edd66c7d0527ae927a741";
        const float ShakeMs = 360f;

        [Serializable]
        sealed class Data { public string lang = "en"; public bool fastMode; public int sfxVolume = 70; public bool dev; }

        // Fires when dev mode flips, for dev features to hook into.
        public static event Action<bool> DevChanged;
        public static bool IsDev { get; private set; }

        readonly VisualElement _app, _settings, _panel, _fast, _dev, _devKey, _volInput, _volFill, _volThumb;
        readonly TextField _keyInput;
        readonly Label _volValue;
        readonly Data _data = new Data();
        IVisualElementScheduledItem _shake;

        public SettingsMenu(VisualElement app, VisualElement settings)
        {
            _app = app;
            _settings = settings;
            _panel = settings.Q("settingsPanel");
            _fast = settings.Q("fastToggle");
            _dev = settings.Q("devToggle");
            _devKey = settings.Q("devKey");
            _keyInput = settings.Q<TextField>("devKeyInput");
            _volInput = settings.Q("volumeInput");
            _volFill = settings.Q("volumeFill");
            _volThumb = settings.Q("volumeThumb");
            _volValue = settings.Q<Label>("volumeValue");
        }

        static Data Read()
        {
            var d = new Data();
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key, "{}"), d); } catch { /* ignore */ }
            return d;
        }

        public static bool LoadFastMode() => Read().fastMode;

        // The saved language, set before anything builds text (GameRoot.OnEnable).
        public static string LoadLanguage() => Read().lang;

        void Save()
        {
            try { PlayerPrefs.SetString(Key, JsonUtility.ToJson(_data)); PlayerPrefs.Save(); } catch { /* ignore */ }
        }

        public static void ApplySpeed(VisualElement app, bool fast)
        {
            Speed.Set(fast ? T.FastFactor : 1f);
            app.EnableInClassList("fast", fast); // USS transitions that scale with --speed
        }

        void Apply()
        {
            ApplySpeed(_app, _data.fastMode);
            Sfx.SetVolume(_data.sfxVolume / 100f);
            Sfx.SetEnabled(_data.dev); // sound effects are still in development: dev mode only
            IsDev = _data.dev;
            _app.EnableInClassList("is-dev", _data.dev);
        }

        public void Init()
        {
            var d = Read();
            _data.fastMode = d.fastMode;
            _data.sfxVolume = Mathf.Clamp(d.sfxVolume, 0, 100);
            _data.dev = d.dev;
            _data.lang = d.lang == "zh" ? "zh" : "en";
            Apply();
            _fast.EnableInClassList("is-checked", _data.fastMode);
            _dev.EnableInClassList("is-checked", _data.dev);
            SetOpen(false);

            _settings.Q<Button>("settingsBtn").clicked += () => SetOpen(!_panel.ClassListContains("is-open"));
            _fast.RegisterCallback<ClickEvent>(_ =>
            {
                _data.fastMode = !_data.fastMode;
                _fast.EnableInClassList("is-checked", _data.fastMode);
                Apply();
                Save();
            });
            // Any click outside the gear button and its panel closes it.
            _app.RegisterCallback<ClickEvent>(e =>
            {
                if (e.button != 0) return;
                if (e.target is VisualElement ve && (ve == _settings || _settings.Contains(ve))) return;
                SetOpen(false);
            });

            InitLanguage();
            InitVolume();
            InitDev();
        }

        // ---------- Language ----------

        // Two options side by side, each naming itself in its own language. Picking the other
        // one saves it and reloads the scene, so everything is rebuilt in that language.
        void InitLanguage()
        {
            var box = _settings.Q("langOptions");
            box.Clear();
            for (int i = 0; i < Lang.Ids.Length; i++)
            {
                string id = Lang.Ids[i];
                var opt = new Button { text = Lang.Label(id) };
                opt.AddToClassList("lang__option");
                opt.AddToClassList("w-600");
                opt.EnableInClassList("is-active", id == Lang.Current);
                Pill.Attach(opt);
                opt.clicked += () =>
                {
                    if (id == Lang.Current) return;
                    _data.lang = id;
                    Save();
                    Lang.Set(id);
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                };
                box.Add(opt);
            }
            UiFonts.Apply(box);
        }

        void SetOpen(bool open) => _panel.EnableInClassList("is-open", open);

        // ---------- Effects volume ----------

        // Applied live while dragging; saved on release.
        void InitVolume()
        {
            ShowVolume();
            bool dragging = false;
            void SetFrom(Vector2 local)
            {
                float w = _volInput.layout.width;
                if (float.IsNaN(w) || w <= 0f) return;
                int v = Mathf.RoundToInt(Mathf.Clamp01(local.x / w) * 100f);
                if (v == _data.sfxVolume) return;
                _data.sfxVolume = v;
                Sfx.SetVolume(v / 100f);
                ShowVolume();
            }
            _volInput.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                dragging = true;
                _volInput.CapturePointer(e.pointerId);
                _volInput.AddToClassList("is-dragging");
                SetFrom(e.localPosition);
                e.StopPropagation();
            });
            _volInput.RegisterCallback<PointerMoveEvent>(e => { if (dragging) SetFrom(e.localPosition); });
            _volInput.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!dragging) return;
                dragging = false;
                _volInput.ReleasePointer(e.pointerId);
                _volInput.RemoveFromClassList("is-dragging");
                Save();
            });
            _volInput.RegisterCallback<GeometryChangedEvent>(_ => ShowVolume());
        }

        void ShowVolume()
        {
            _volValue.text = _data.sfxVolume.ToString();
            _volFill.style.width = Length.Percent(_data.sfxVolume);
            _volThumb.style.left = Length.Percent(_data.sfxVolume);
        }

        // ---------- Dev mode ----------

        static string Sha256(string text)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        void SetDev(bool on)
        {
            if (_data.dev == on) return;
            _data.dev = on;
            _dev.EnableInClassList("is-checked", on);
            Apply();
            Save();
            DevChanged?.Invoke(on);
        }

        // Turning dev mode on asks for the passkey in a small field under the toggle; the
        // switch only flips once the key checks out. Turning it off needs nothing.
        void InitDev()
        {
            _keyInput.textEdition.placeholder = Lang.Tr("settings.passkey");
            _keyInput.maskChar = '•';
            // A pill: the radius follows half the field's height (USS would clamp 99px into an ellipse).
            _keyInput.schedule.Execute(() => { var box = _keyInput.Q(className: "unity-base-text-field__input"); if (box != null) Pill.Attach(box); });
            _keyInput.textEdition.hidePlaceholderOnFocus = false;

            _dev.RegisterCallback<ClickEvent>(_ =>
            {
                if (_data.dev) { CloseKey(); SetDev(false); return; }
                if (_devKey.ClassListContains("is-open")) { CloseKey(); return; } // a second click cancels the prompt
                _devKey.AddToClassList("is-open");
                _keyInput.schedule.Execute(() => _keyInput.Focus());
            });

            _settings.Q<Button>("devKeyUnlock").clicked += Submit;
            _keyInput.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n') { Submit(); e.StopPropagation(); }
                else if (e.keyCode == KeyCode.Escape) { CloseKey(); e.StopPropagation(); }
            }, TrickleDown.TrickleDown);
        }

        void Submit()
        {
            bool ok = false;
            try { ok = Sha256(_keyInput.value ?? "") == DevKeyHash; } catch { /* no hashing: stays off */ }
            if (!ok)
            {
                _keyInput.SetValueWithoutNotify("");
                Shake();
                return;
            }
            CloseKey();
            SetDev(true);
        }

        void CloseKey()
        {
            _devKey.RemoveFromClassList("is-open");
            _keyInput.SetValueWithoutNotify("");
            _keyInput.RemoveFromClassList("is-wrong");
            _shake?.Pause();
            _keyInput.style.translate = StyleKeyword.Null;
        }

        // A wrong key: the field turns red and shakes (devkey-shake keyframes).
        void Shake()
        {
            _keyInput.AddToClassList("is-wrong");
            _shake?.Pause();
            float start = Anim.Now, dur = Speed.T(ShakeMs);
            var offs = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
            var xs = new[] { 0f, -6f, 5f, -3f, 2f, 0f };
            _shake = _keyInput.schedule.Execute(() =>
            {
                float k = dur <= 0f ? 1f : Mathf.Clamp01((Anim.Now - start) / dur);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                int i = 0;
                while (i < offs.Length - 2 && e > offs[i + 1]) i++;
                float u = (e - offs[i]) / (offs[i + 1] - offs[i]);
                _keyInput.style.translate = new Translate(Mathf.Lerp(xs[i], xs[i + 1], Mathf.Clamp01(u)), 0);
                if (k >= 1f) { _keyInput.style.translate = StyleKeyword.Null; _shake.Pause(); }
            }).Every(0);
        }
    }
}
