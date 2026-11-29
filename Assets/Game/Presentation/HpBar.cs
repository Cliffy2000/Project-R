// The enemy's health bar (hpbar.js). Health drops hit by hit, at the moment each hit lands
// (GameUI.Animate schedules them with the damage numbers): every hit is a fixed-length
// motion that starts hard and eases out, so a bigger hit moves faster, and hits close
// together overlap. Each impact also jolts the bar and flashes the chunk it knocked off.
// The damage preview (hovered card or queued sequence) sits on the bar's right end; once
// cards are played, their part freezes its left edge and drains with the health until it
// is used up, while the preview of anything still queued waits on its left.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public sealed class HpBar
    {
        const float HitMs = 260f;   // one hit's motion
        const float ChipMs = 320f;  // the knocked-off chunk's flash
        const float KickMs = 180f;  // the bar's jolt
        static float EaseHit(float k) => 1f - Mathf.Pow(1f - k, 4f); // most of the drop up front

        readonly VisualElement _bar, _track, _fill, _preview, _drain;
        readonly Label _hp, _lethalChip;

        string _key;          // which enemy the bar shows (location:wave)
        int _max = 1;
        int _hpNow;           // the enemy's actual health (after every hit already played)
        float _shown;         // health as drawn
        bool _tweening; float _from, _to, _start, _dur;
        int _pending;         // hits scheduled but not landed
        int _previewDmg;      // previewed damage while choosing
        bool _lethal;
        float? _frozen;       // left edge of a played preview (health units)
        bool _frozenLethal;
        int _landed;          // hits landed since the preview froze
        bool _holding;        // a sequence is still playing: keep the played preview between cards
        float _kickStart = -1f;

        sealed class Chip { public VisualElement El; public float Start, Dur; }
        readonly List<Chip> _chips = new List<Chip>();

        public HpBar(VisualElement root)
        {
            _bar = root.Q("enemyBar");
            _fill = root.Q("enemyFill");
            _track = _fill.parent;
            _preview = root.Q("enemyPreview");
            _drain = root.Q("enemyDrain");
            _hp = root.Q<Label>("enemyHp");
            _lethalChip = root.Q<Label>("enemyLethal");
        }

        // Called on every render: the current enemy and what the player is previewing.
        public void Sync(int hp, int maxHp, string enemyKey, int previewDmg)
        {
            if (enemyKey != _key)
            {
                _key = enemyKey;
                _shown = hp;
                _tweening = false;
                _pending = 0;
                _frozen = null;
                _holding = false;
            }
            else if (_pending == 0 && !_tweening)
            {
                _shown = hp; // changed without hits (nothing animating)
            }
            _max = Mathf.Max(1, maxHp);
            _hpNow = hp;
            _previewDmg = previewDmg;
            _lethal = previewDmg > 0 && previewDmg >= hp;
            Draw();
        }

        // Cards were just played that deal `amount`: keep the preview's left edge there and
        // let it drain as the hits land. A card played while another still drains extends it.
        // With hold, it stays through the pauses between a sequence's cards until Release().
        public void Freeze(int amount, bool hold = false)
        {
            if (amount <= 0) return;
            _frozen = Mathf.Max(0f, (_frozen ?? _shown) - amount);
            _frozenLethal = _frozen.Value <= 0f;
            _landed = 0;
            _holding = hold;
            Draw();
        }

        public void Release()
        {
            _holding = false;
            Draw();
        }

        // A hit was scheduled (returns a token so a hit meant for an earlier enemy is ignored).
        public string ExpectHit()
        {
            _pending += 1;
            return _key;
        }

        // A hit lands: the bar moves toward its new value, starting from wherever it is now.
        public void Hit(int amount, string token)
        {
            if (token != _key) return;
            _pending = Mathf.Max(0, _pending - 1);
            _landed += 1;
            float before = _tweening ? _to : _shown;
            float to = Mathf.Max(0f, before - amount);
            _from = _shown; _to = to; _start = Anim.Now; _dur = Speed.T(HitMs); _tweening = true;
            Impact(before, to);
            Draw();
        }

        // The jolt: the bar kicks and the lost chunk flashes white, then fades.
        void Impact(float from, float to)
        {
            if (from <= to) return;
            Sfx.Play("hp_chunk", vary: 0.06f);
            _kickStart = Anim.Now;
            var el = new VisualElement { pickingMode = PickingMode.Ignore };
            el.AddToClassList("enemy-bar__chip");
            el.style.left = Length.Percent(100f * to / _max);
            el.style.width = Length.Percent(100f * (from - to) / _max);
            _track.Add(el);
            _chips.Add(new Chip { El = el, Start = Anim.Now, Dur = Speed.T(ChipMs) });
        }

        // Every frame: the hit motion, the chip flashes, the kick and the preview's breathing.
        public void Tick()
        {
            float now = Anim.Now;
            if (_tweening)
            {
                float k = _dur <= 0f ? 1f : Mathf.Clamp01((now - _start) / _dur);
                _shown = _from + (_to - _from) * EaseHit(k);
                if (k >= 1f) { _shown = _to; _tweening = false; }
                Draw();
            }

            for (int i = _chips.Count - 1; i >= 0; i--)
            {
                var c = _chips[i];
                float k = c.Dur <= 0f ? 1f : (now - c.Start) / c.Dur;
                if (k >= 1f) { c.El.RemoveFromHierarchy(); _chips.RemoveAt(i); continue; }
                // Opacity 1 → 0.85 by a quarter, then out (ease-out overall).
                float e = 1f - (1f - k) * (1f - k);
                c.El.style.opacity = e < 0.25f ? Mathf.Lerp(1f, 0.85f, e / 0.25f) : Mathf.Lerp(0.85f, 0f, (e - 0.25f) / 0.75f);
            }

            // bar-kick: (0,0) → (-3, 1.5) at 25% → (2, -1) at 55% → (0,0), ease-out.
            if (_kickStart >= 0f)
            {
                float dur = Speed.T(KickMs);
                float k = dur <= 0f ? 1f : (now - _kickStart) / dur;
                if (k >= 1f) { _kickStart = -1f; _track.style.translate = new Translate(0, 0); }
                else
                {
                    float e = 1f - (1f - k) * (1f - k);
                    var offs = new[] { 0f, 0.25f, 0.55f, 1f };
                    var lin = new System.Func<float, float>[] { u => u, u => u, u => u };
                    float x = Anim.Keys(e, offs, new[] { 0f, -3f, 2f, 0f }, lin);
                    float y = Anim.Keys(e, offs, new[] { 0f, 1.5f, -1f, 0f }, lin);
                    _track.style.translate = new Translate(x, y);
                }
            }

            float breathe = 0.85f + 0.15f * Mathf.Sin(now * Mathf.PI / 1.1f);
            _preview.style.opacity = breathe;
            _drain.style.opacity = breathe;
        }

        void Draw()
        {
            // A played preview is used up once its hits have landed and the health has settled.
            if (_frozen.HasValue && _landed > 0 && !_tweening && _pending == 0 && (!_holding || _shown <= _frozen.Value + 0.01f)) _frozen = null;

            float Pct(float v) => 100f * v / _max;
            _fill.style.width = Length.Percent(Pct(_shown));
            // Played damage: from the drawn health down to where those hits end.
            bool draining = _frozen.HasValue;
            _drain.style.right = Length.Percent(100f - Pct(_shown));
            _drain.style.width = Length.Percent(draining ? Pct(Mathf.Max(0f, _shown - _frozen.Value)) : 0f);
            // Still choosing: the preview's right end is the health once every played hit lands.
            _preview.style.right = Length.Percent(100f - Pct(_hpNow));
            _preview.style.width = Length.Percent(Pct(_previewDmg));
            bool isLethal = _lethal || (draining && _frozenLethal);
            _bar.EnableInClassList("is-lethal", isLethal);
            _lethalChip.style.display = isLethal ? DisplayStyle.Flex : DisplayStyle.None;

            int hp = Mathf.CeilToInt(_shown - 1e-4f);
            _hp.text = (!isLethal && _previewDmg > 0 ? $"<b><color=#FFF4DC>−{_previewDmg}</color></b>  " : "") + $"{hp} / {_max}";
        }
    }
}
