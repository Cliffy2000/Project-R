// Settings menu (settings.js). One toggle for now: fast mode (default off).
// Remembered between sessions; works fine if storage is unavailable.

using System;
using UnityEngine;
using UnityEngine.UIElements;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    public sealed class SettingsMenu
    {
        const string Key = "adv-deck-settings";

        [Serializable]
        sealed class Data { public bool fastMode; }

        readonly VisualElement _app, _settings, _panel, _toggle;
        readonly Data _data = new Data();

        public SettingsMenu(VisualElement app, VisualElement settings)
        {
            _app = app;
            _settings = settings;
            _panel = settings.Q("settingsPanel");
            _toggle = settings.Q("fastToggle");
        }

        public static bool LoadFastMode()
        {
            var d = new Data();
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key, "{}"), d); } catch { /* ignore */ }
            return d.fastMode;
        }

        void Load() => _data.fastMode = LoadFastMode();

        void Save()
        {
            try { PlayerPrefs.SetString(Key, JsonUtility.ToJson(_data)); PlayerPrefs.Save(); } catch { /* ignore */ }
        }

        public static void ApplySpeed(VisualElement app, bool fast)
        {
            Speed.Set(fast ? T.FastFactor : 1f);
            app.EnableInClassList("fast", fast); // USS transitions that scale with --speed
        }

        public void Init()
        {
            Load();
            ApplySpeed(_app, _data.fastMode);
            _toggle.EnableInClassList("is-checked", _data.fastMode);
            SetOpen(false);

            _settings.Q<Button>("settingsBtn").clicked += () => SetOpen(!_panel.ClassListContains("is-open"));
            _toggle.RegisterCallback<ClickEvent>(_ =>
            {
                _data.fastMode = !_data.fastMode;
                _toggle.EnableInClassList("is-checked", _data.fastMode);
                ApplySpeed(_app, _data.fastMode);
                Save();
            });
            // Any click outside the gear button and its panel closes it.
            _app.RegisterCallback<ClickEvent>(e =>
            {
                if (e.button != 0) return;
                if (e.target is VisualElement ve && (ve == _settings || _settings.Contains(ve))) return;
                SetOpen(false);
            });
        }

        void SetOpen(bool open) => _panel.EnableInClassList("is-open", open);
    }
}
