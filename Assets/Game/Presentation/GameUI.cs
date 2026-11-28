// Rendering (ui.js). Reads state, writes UI elements. Never changes game state.
// Also places the unit labels, glyphs and damage numbers over the field standees.

using System;
using System.Collections;
using System.Collections.Generic;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;
using R = AdvDeck.Core.GameConfig.Rules;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    // UI-only state (main.js view).
    public sealed class ViewState
    {
        public readonly List<int> Selection = new List<int>(); // queued card uids, in play order
        public bool Busy;         // a sequence is firing
        public int LandingCost;   // AP of dropped cards still settling
        public int Pending;       // cards in the engine's discard that haven't arrived on screen
        public bool HoldOverlay;
        public bool Walking;      // the party walks to the next enemy
        public bool Picking = true; // the deck picker is open (start of a run)
    }

    public interface IHandlers
    {
        bool OnDrop(int uid, Ghost ghost);
        void OnToggleSelect(int uid);
        void OnPlaySequence();
        void OnEndRound();
        void OnContinue();
        void OnRestart();
        void OnPickDeck(string deckId);
    }

    [NoAutoStaticsCleanup] // static readonly easing tables only
    public sealed class GameUI
    {
        readonly MonoBehaviour _host;
        readonly IHandlers _handlers;
        public readonly VisualElement App;
        readonly VisualElement _unitsLayer, _boardLayer, _dragLayer, _overlay;
        readonly VisualElement _topbar, _topbarRight, _enemyBar, _hud, _hudRight;
        readonly Label _waveLabel, _enemyName, _enemyHp, _tokens, _round, _drawCount, _discardCount;
        readonly VisualElement _enemyFill, _apPips, _counters, _settings, _settingsPanel;
        readonly Button _playSeq, _endRound;
        public readonly VisualElement Hand, DiscardPile;
        public Drag Drag { get; private set; }

        string _overlayKey = "";
        Coroutine _overlayFade, _bump;

        public GameUI(MonoBehaviour host, VisualElement root, IHandlers handlers)
        {
            _host = host;
            _handlers = handlers;
            App = root.Q("app");
            _unitsLayer = root.Q("unitsLayer");
            _boardLayer = root.Q("boardLayer");
            _dragLayer = root.Q("dragLayer");
            _overlay = root.Q("overlay");
            _topbar = root.Q("topbar");
            _topbarRight = root.Q("topbarRight");
            _enemyBar = root.Q("enemyBar");
            _hud = root.Q("hud");
            _hudRight = root.Q("hudRight");
            _waveLabel = root.Q<Label>("waveLabel");
            _enemyName = root.Q<Label>("enemyName");
            _enemyHp = root.Q<Label>("enemyHp");
            _enemyFill = root.Q("enemyFill");
            _tokens = root.Q<Label>("tokens");
            _round = root.Q<Label>("round");
            _apPips = root.Q("apPips");
            _counters = root.Q("counters");
            _drawCount = root.Q<Label>("drawCount");
            _discardCount = root.Q<Label>("discardCount");
            _playSeq = root.Q<Button>("playSeq");
            _endRound = root.Q<Button>("endRound");
            _settings = root.Q("settings");
            _settingsPanel = root.Q("settingsPanel");
            Hand = root.Q("hand");
            DiscardPile = root.Q("discardPile");

            UiFonts.ApplyRoot(App);
            _overlay.style.display = DisplayStyle.None;

            for (int i = 0; i < R.ActionPoints; i++)
            {
                var pip = new VisualElement();
                pip.AddToClassList("pip");
                if (i == 0) pip.AddToClassList("pip--first");
                _apPips.Add(pip);
            }

            App.RegisterCallback<GeometryChangedEvent>(_ => ApplyNarrow());
            App.Query(className: "pill").ForEach(Pill.Attach);
            foreach (var col in new[] { root.Q("topbarLeft"), _topbarRight, root.Q("hudLeft"), _hudRight })
                KeepContentWidth(col);
            WatchHudPanels();
        }

        // Interactive wiring (Play mode only).
        public void Bind()
        {
            Drag = new Drag(_host, App, _dragLayer, Hand);
            _playSeq.clicked += () => { if (!Blocked) _handlers.OnPlaySequence(); };
            _endRound.clicked += () => { if (!Blocked) _handlers.OnEndRound(); };
            new SettingsMenu(App, _settings).Init();
        }

        ViewState _view;
        bool Blocked => _view != null && _view.Walking; // .app.is-walking .hud__side { pointer-events: none }

        // A side column is at least as wide as its content, like a CSS grid track sized
        // minmax(auto, 1fr): it grows with its share but never squeezes its panels.
        static void KeepContentWidth(VisualElement col)
        {
            void Measure()
            {
                float w = 0f;
                foreach (var child in col.Children())
                {
                    var s = child.resolvedStyle;
                    if (s.display == DisplayStyle.None || s.position == Position.Absolute) continue;
                    w += child.layout.width + s.marginLeft + s.marginRight;
                }
                if (float.IsNaN(w)) return;
                if (Mathf.Abs(col.resolvedStyle.minWidth.value - w) > 0.5f) col.style.minWidth = w;
            }
            foreach (var child in col.Children()) child.RegisterCallback<GeometryChangedEvent>(_ => Measure());
        }

        void WatchHudPanels()
        {
            foreach (var col in new[] { _hud.Q("hudLeft"), _hudRight })
                foreach (var child in col.Children()) child.RegisterCallback<GeometryChangedEvent>(_ => UpdateHudRows());
        }

        // ---------- Narrow screens (@media max-width: 900px) ----------

        void ApplyNarrow()
        {
            bool narrow = App.layout.width <= 900f;
            if (narrow != App.ClassListContains("narrow") || float.IsNaN(App.layout.width))
            {
                App.EnableInClassList("narrow", narrow);
                // The enemy bar moves onto its own row.
                if (narrow) _enemyBar.BringToFront();
                else _enemyBar.PlaceBehind(_topbarRight);
            }
            UpdateHudRows();
        }

        // Cards keep their full size, so when the stats panel, a full hand and the side panel
        // don't fit in one row, the hand moves to its own row under the panels (always below
        // 900 px, as in the prototype). Sized for a full hand so the layout doesn't jump as
        // cards are played.
        void UpdateHudRows()
        {
            float width = App.layout.width;
            if (float.IsNaN(width) || width <= 0f) return;
            bool narrow = App.ClassListContains("narrow");
            var hs = _hud.resolvedStyle;
            float cardW = narrow ? 104f : 128f, gap = 12f, colGap = 20f;
            int cards = Mathf.Max(R.HandSize, Hand.childCount);
            float handW = cards * cardW + (cards - 1) * gap;
            var left = _hud.Q("hudLeft");
            float need = hs.paddingLeft + hs.paddingRight + Natural(left) + Natural(_hudRight) + handW + 2f * colGap;
            bool wrap = narrow || need > width;
            if (wrap != _hud.ClassListContains("hud--wrap")) _hud.EnableInClassList("hud--wrap", wrap);
            bool handLast = _hud.IndexOf(Hand) == _hud.childCount - 1;
            if (wrap && !handLast) Hand.BringToFront();
            else if (!wrap && handLast) Hand.PlaceBehind(_hudRight);
        }

        static float Natural(VisualElement col)
        {
            float w = 0f;
            foreach (var child in col.Children())
            {
                var s = child.resolvedStyle;
                if (s.display == DisplayStyle.None || s.position == Position.Absolute) continue;
                w += child.layout.width + s.marginLeft + s.marginRight;
            }
            return float.IsNaN(w) ? 0f : w;
        }

        // ---------- Render ----------

        public void Render(GameState state, ViewState view)
        {
            RenderHand(state, view);
            RenderChrome(state, view);
        }

        // Everything except the hand, so it can refresh mid-drag without disturbing it.
        public void RenderChrome(GameState state, ViewState view)
        {
            _view = view;
            RenderTopbar(state);
            RenderHud(state, view);
            RenderOverlay(state, view);
        }

        void RenderTopbar(GameState state)
        {
            var enemy = state.CurrentEnemy;
            _waveLabel.text = $"WAVE {state.WaveIndex + 1} OF {state.Waves.Count}";
            _enemyName.text = enemy.Name;
            _enemyHp.text = $"{enemy.Hp} / {enemy.MaxHp}";
            _enemyFill.style.width = Length.Percent(100f * enemy.Hp / enemy.MaxHp);
            _tokens.text = state.Tokens.ToString();
        }

        void RenderHud(GameState state, ViewState view)
        {
            _round.text = $"{state.Round} / {R.RoundsPerWave}";
            int i = 0;
            foreach (var pip in _apPips.Children()) pip.EnableInClassList("is-full", i++ < state.Ap);

            // Deck counters (Heat, Charge, lodged arrows...). Hidden while zero. They sit on
            // their own row under Round/Actions and wrap further if there are many.
            _counters.Clear();
            foreach (var c in GameEngine.CounterList(state))
            {
                if (c.Value <= 0) continue;
                var stat = new VisualElement();
                stat.AddToClassList("stat");
                stat.AddToClassList("counter-stat");
                var label = new Label(c.Def.Label.ToUpperInvariant());
                label.AddToClassList("stat__label");
                label.AddToClassList("caps");
                label.AddToClassList("w-600");
                var value = new Label(c.Value.ToString());
                value.AddToClassList("stat__value");
                value.AddToClassList("w-700");
                stat.Add(label);
                stat.Add(value);
                UiFonts.Apply(stat);
                _counters.Add(stat);
            }
            _counters.style.display = _counters.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;

            _drawCount.text = state.DrawPile.Count.ToString();
            _discardCount.text = Math.Max(0, state.Discard.Count - view.Pending).ToString();

            bool inCombat = state.Phase == Phase.Combat && !view.Busy;
            _playSeq.SetEnabled(inCombat && view.Selection.Count > 0);
            _endRound.SetEnabled(inCombat);
            _endRound.EnableInClassList("is-ready", inCombat && state.Ap == 0);
        }

        bool GhostOut(int uid)
        {
            foreach (var layer in new[] { _dragLayer, _boardLayer })
                foreach (var child in layer.Children())
                    if (CardView.UidOf(child) == uid) return true;
            return false;
        }

        void RenderHand(GameState state, ViewState view)
        {
            // A drop counts as a play anywhere outside the hand area.
            Func<Vector2, bool> canDrop = p =>
            {
                var r = Hand.worldBound;
                float m = T.HandDropMarginPx;
                return p.x < r.xMin - m || p.x > r.xMax + m || p.y < r.yMin - m || p.y > r.yMax + m;
            };

            Hand.Clear();
            for (int i = 0; i < state.Hand.Count; i++)
            {
                var card = state.Hand[i];
                int order = view.Selection.IndexOf(card.Uid);
                var info = new CardInfo { Uid = card.Uid, Def = GameEngine.CardDefOf(state, card), Cost = GameEngine.EffectiveCost(state, card), Order = order };
                var el = CardView.Build(info, false);
                if (i == 0) el.AddToClassList("card--first");
                if (order >= 0) el.AddToClassList("is-selected");
                el.SetEnabled(GameEngine.CanPlay(state, card));
                // A card whose ghost is out (dragged or flying to the board) leaves an empty slot.
                if (GhostOut(card.Uid)) el.AddToClassList("is-lifted");

                el.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (!el.enabledSelf || view.Busy || view.Walking || Drag == null || Drag.Pressing) return;
                    Drag.Begin(e, el, card, canDrop, g => _handlers.OnDrop(card.Uid, g));
                });
                // Right click (the browser's contextmenu, which fires on release on Windows).
                el.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (e.button != 1 || view.Busy || view.Walking || App.ClassListContains("is-dragging")) return;
                    _handlers.OnToggleSelect(card.Uid);
                });
                Hand.Add(el);
            }
            UpdateHudRows();
        }

        void RenderOverlay(GameState state, ViewState view)
        {
            var enemy = state.CurrentEnemy;
            var r = state.LastReward;
            string key = "";
            if (view.Picking) key = "picker";
            else if (view.HoldOverlay) key = "";
            else if (state.Phase == Phase.Between || state.Phase == Phase.Won)
                key = $"reward|{state.Phase}|{enemy.Name}|{r.Base}|{r.UnusedRounds}|{r.Bonus}|{state.Tokens}";
            else if (state.Phase == Phase.Lost)
                key = $"lost|{enemy.Name}|{enemy.Hp}";

            // Only rebuild when the content changes, so the panel doesn't re-animate.
            if (key == _overlayKey) return;
            bool wasHidden = _overlayKey == "";
            _overlayKey = key;
            _overlay.Clear();
            if (key == "")
            {
                _overlay.style.display = DisplayStyle.None;
                return;
            }

            var panel = new VisualElement();
            panel.AddToClassList("panel");
            Button btn = null;
            if (key == "picker")
            {
                panel.AddToClassList("panel--wide");
                panel.Add(PanelLabel("NEW RUN", "panel__eyebrow", "w-600"));
                panel.Add(PanelLabel("Choose a deck", "panel__title", "w-700"));
                var list = new ScrollView(ScrollViewMode.Vertical);
                list.AddToClassList("deck-list");
                for (int i = 0; i < Decks.All.Count; i++)
                {
                    var d = Decks.All[i];
                    var opt = new Button(() => _handlers.OnPickDeck(d.Id));
                    opt.AddToClassList("deck-option");
                    if (i > 0) opt.AddToClassList("deck-option--gap");
                    var head = new VisualElement { pickingMode = PickingMode.Ignore };
                    head.AddToClassList("deck-option__head");
                    head.Add(PanelLabel(d.Name, "deck-option__name", "w-700"));
                    head.Add(PanelLabel(d.Pairing, "deck-option__pairing", null));
                    opt.Add(head);
                    opt.Add(PanelLabel(d.Description, "deck-option__desc", null));
                    foreach (var l in opt.Query<Label>().ToList()) l.pickingMode = PickingMode.Ignore;
                    list.Add(opt);
                }
                if (App.layout.height > 0f) list.style.maxHeight = App.layout.height * 0.6f; // max-height: 60vh
                panel.Add(list);
            }
            else if (state.Phase == Phase.Lost)
            {
                panel.Add(PanelLabel("OUT OF ROUNDS", "panel__eyebrow", "w-600"));
                panel.Add(PanelLabel($"The {enemy.Name.ToLowerInvariant()} survived", "panel__title", "w-700"));
                panel.Add(PanelLabel($"It had {enemy.Hp} HP left.", "panel__body", null));
                btn = new Button(() => _handlers.OnRestart()) { text = "Try again" };
            }
            else
            {
                bool won = state.Phase == Phase.Won;
                panel.Add(PanelLabel(won ? "LOCATION CLEARED" : "WAVE CLEARED", "panel__eyebrow", "w-600"));
                panel.Add(PanelLabel($"{enemy.Name} defeated", "panel__title", "w-700"));
                var lines = new VisualElement();
                lines.AddToClassList("panel__lines");
                lines.Add(Line("Reward", $"+{r.Base}", null));
                lines.Add(Line($"Unused rounds × {r.UnusedRounds}", $"+{r.Bonus}", "panel__line--gap"));
                lines.Add(Line("Tokens", state.Tokens.ToString(), "is-total"));
                panel.Add(lines);
                btn = won
                    ? new Button(() => _handlers.OnRestart()) { text = "Play again" }
                    : new Button(() => _handlers.OnContinue()) { text = "Continue" };
            }
            if (btn != null)
            {
                btn.AddToClassList("btn");
                btn.AddToClassList("btn--primary");
                btn.AddToClassList("w-600");
                btn.AddToClassList("pill");
                Pill.Attach(btn);
                panel.Add(btn);
            }
            int n = 0;
            foreach (var child in panel.Children()) if (n++ > 0) child.AddToClassList("panel__row");
            UiFonts.Apply(panel);
            _overlay.Add(panel);
            _overlay.style.display = DisplayStyle.Flex;

            if (wasHidden)
            {
                if (_overlayFade != null) _host.StopCoroutine(_overlayFade);
                _overlay.style.opacity = 0f;
                _overlayFade = _host.StartCoroutine(Anim.Run(250f, k => _overlay.style.opacity = Ease.Out.Evaluate(k)));
            }
        }

        static Label PanelLabel(string text, string cls, string weight)
        {
            var l = new Label(text);
            l.AddToClassList(cls);
            if (weight != null) l.AddToClassList(weight);
            return l;
        }

        static VisualElement Line(string left, string right, string extra)
        {
            var li = new VisualElement();
            li.AddToClassList("panel__line");
            if (extra != null) li.AddToClassList(extra);
            if (extra == "is-total") li.AddToClassList("w-600");
            li.Add(new Label(left));
            li.Add(new Label(right));
            return li;
        }

        // ---------- Discard counter bump ----------

        public void Bump()
        {
            if (_bump != null) _host.StopCoroutine(_bump);
            var text = Pal.C(GameConfig.Palette.Text);
            var accent = Pal.C(GameConfig.Palette.Accent);
            float[] offsets = { 0f, 0.4f, 1f };
            float[] scales = { 1f, 1.4f, 1f };
            float[] mix = { 0f, 1f, 0f };
            var easings = new Func<float, float>[] { Ease.Out.Evaluate, Ease.Out.Evaluate };
            _bump = _host.StartCoroutine(Anim.Run(T.BumpMs, k =>
            {
                float s = Anim.Keys(k, offsets, scales, easings);
                _discardCount.style.scale = new Scale(new Vector2(s, s));
                _discardCount.style.color = Color.LerpUnclamped(text, accent, Anim.Keys(k, offsets, mix, easings));
            }));
        }

        // ---------- Hand steps aside while the party walks ----------

        float _handOpacity = 1f, _handShift;
        Coroutine _handFade, _handMove;
        static readonly CubicBezier CssEase = Ease.CssEase;

        public void SetWalking(bool walking)
        {
            App.EnableInClassList("is-walking", walking);
            float o0 = _handOpacity, y0 = _handShift;
            float o1 = walking ? 0f : 1f, y1 = walking ? 40f : 0f;
            if (_handFade != null) _host.StopCoroutine(_handFade);
            if (_handMove != null) _host.StopCoroutine(_handMove);
            _handFade = _host.StartCoroutine(Anim.Run(300f, k =>
            {
                _handOpacity = Mathf.LerpUnclamped(o0, o1, CssEase.Evaluate(k));
                Hand.style.opacity = _handOpacity;
            }));
            _handMove = _host.StartCoroutine(Anim.Run(400f, k =>
            {
                _handShift = Mathf.LerpUnclamped(y0, y1, Ease.Out.Evaluate(k));
                Hand.style.translate = new Translate(0f, _handShift);
            }));
        }

        // ---------- Units over the field ----------

        sealed class UnitEl
        {
            public VisualElement Root;
            public Label Label, Glyph;
            public float SizeCss;
        }

        sealed class Floater
        {
            public Label El;
            public UnitEl Unit;
            public float Start, Dur;
        }

        readonly Dictionary<FieldView.Unit, UnitEl> _units = new Dictionary<FieldView.Unit, UnitEl>();
        readonly List<Floater> _floaters = new List<Floater>();

        UnitEl GetUnit(FieldView.Unit u)
        {
            if (_units.TryGetValue(u, out var ue)) return ue;
            ue = new UnitEl { Root = new VisualElement { pickingMode = PickingMode.Ignore } };
            ue.Root.AddToClassList("unit");
            if (!string.IsNullOrEmpty(u.Glyph))
            {
                ue.Glyph = new Label(u.Glyph) { pickingMode = PickingMode.Ignore };
                ue.Glyph.AddToClassList("unit__glyph");
                ue.Glyph.AddToClassList("w-700");
                ue.Root.Add(ue.Glyph);
            }
            ue.Label = new Label(u.Label.ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            ue.Label.AddToClassList("unit__label");
            ue.Label.AddToClassList("w-600");
            ue.Root.Add(ue.Label);
            UiFonts.Apply(ue.Root);
            _unitsLayer.Add(ue.Root);
            _units[u] = ue;
            return ue;
        }

        // Called after the field has placed its standees this frame.
        public void PlaceUnits(FieldView field, float cssPerScreenPx)
        {
            // Units the field no longer has (enemies rebuilt on a new game).
            var live = new HashSet<FieldView.Unit>(field.Party);
            live.UnionWith(field.Enemies);
            var stale = new List<FieldView.Unit>();
            foreach (var kv in _units) if (!live.Contains(kv.Key)) stale.Add(kv.Key);
            foreach (var u in stale) { _units[u].Root.RemoveFromHierarchy(); _units.Remove(u); }

            foreach (var u in live) PlaceUnit(u, GetUnit(u), cssPerScreenPx);

            float now = Anim.Now;
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                float k = f.Dur <= 0f ? 1f : (now - f.Start) / f.Dur;
                if (k >= 1f)
                {
                    f.El.RemoveFromHierarchy();
                    _floaters.RemoveAt(i);
                    continue;
                }
                PlaceFloater(f, k);
            }
        }

        static void PlaceUnit(FieldView.Unit u, UnitEl ue, float s)
        {
            ue.SizeCss = u.SizePx * s;
            ue.Root.style.translate = new Translate(u.FeetPx.x * s, u.FeetPx.y * s);
            ue.Root.style.opacity = u.Alpha;
            ue.Label.style.top = ue.SizeCss * 0.1f;
            if (ue.Glyph != null)
            {
                float fs = ue.SizeCss * 0.2f;
                ue.Glyph.style.fontSize = fs;
                ue.Glyph.style.left = (u.BodyCenterPx.x - u.FeetPx.x) * s;
                ue.Glyph.style.top = (u.BodyCenterPx.y - u.FeetPx.y) * s;
                ue.Glyph.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-50f));
            }
        }

        static readonly float[] FloatOffsets = { 0f, 0.2f, 1f };
        static readonly float[] FloatOpacity = { 0f, 1f, 0f };
        static readonly float[] FloatY = { 8f, -6f, -48f };
        static readonly float[] FloatScale = { 0.7f, 1.1f, 1f };
        static readonly Func<float, float>[] FloatEase = { Ease.Out.Evaluate, Ease.Out.Evaluate };

        static void PlaceFloater(Floater f, float k)
        {
            f.El.style.bottom = f.Unit.SizeCss + 10f;
            f.El.style.opacity = Anim.Keys(k, FloatOffsets, FloatOpacity, FloatEase);
            f.El.style.translate = new Translate(Length.Percent(-50f), Anim.Keys(k, FloatOffsets, FloatY, FloatEase));
            float sc = Anim.Keys(k, FloatOffsets, FloatScale, FloatEase);
            f.El.style.scale = new Scale(new Vector2(sc, sc));
        }

        // One-shot effects driven by engine events, played after render.
        public void Animate(List<GameEvent> events, GameState state, FieldView field)
        {
            if (events == null || state.WaveIndex >= field.Enemies.Count) return;
            var enemy = field.Enemies[state.WaveIndex];
            float delayMs = 0f;
            foreach (var ev in events)
            {
                if (ev.Type != GameEventType.Damage) continue;
                int amount = ev.Amount, wave = state.WaveIndex;
                _host.StartCoroutine(AfterMs(delayMs, () =>
                {
                    var ue = GetUnit(enemy);
                    var num = new Label(amount.ToString()) { pickingMode = PickingMode.Ignore };
                    num.AddToClassList("floater");
                    num.AddToClassList("w-800");
                    UiFonts.Apply(num);
                    ue.Root.Add(num);
                    var f = new Floater { El = num, Unit = ue, Start = Anim.Now, Dur = Speed.T(T.FloaterMs) };
                    PlaceFloater(f, 0f);
                    _floaters.Add(f);
                    field.Flinch(wave); // restart the flinch animation
                }));
                delayMs += T.DamageStaggerMs * Speed.Factor;
            }
        }

        static IEnumerator AfterMs(float realMs, Action fn)
        {
            if (realMs > 0f)
            {
                float end = Anim.Now + realMs / 1000f;
                while (Anim.Now < end) yield return null;
            }
            fn();
        }
    }
}
