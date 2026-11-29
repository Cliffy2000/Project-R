// Rendering (ui.js + map.js deck menu). Reads state, writes UI elements. Never changes
// game state. Also places the unit labels, glyphs, damage numbers and the Combo counter
// over the field standees, and drives the card effects layer (FxView) from engine events.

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
        public string ShopMode;   // "upgrade" | "remove" while choosing a deck card in the shop
        public int Zoom = -1;     // uid of the card shown enlarged, -1 for none
        public int Hover = -1;    // uid of the hovered (or dragged) card, for the damage preview
    }

    public interface IHandlers
    {
        bool OnDrop(int uid, Ghost ghost);
        bool OnDiscardDrop(int uid, Ghost ghost);
        void OnDiscardSelected();
        void OnZoom(int uid);
        void OnHover(int uid);
        void OnToggleSelect(int uid);
        void OnPlaySequence();
        void OnEndRound();
        void OnContinue();
        void OnRestart();
        void OnEnterLocation(string id);
        void OnSetActiveDeck(string id);
        void OnReturnToMap();
        void OnGiveUp();
        void OnBuyCard(int i);
        void OnBuyRelic(int i);
        void OnShopAction(string action);
        void OnShopPickCard(int uid);
        void OnShowCountry(string id);
        void OnBuyUpgrade(string id);
    }

    [NoAutoStaticsCleanup] // static readonly easing tables only
    public sealed class GameUI
    {
        readonly MonoBehaviour _host;
        readonly IHandlers _handlers;
        public readonly VisualElement App;
        readonly VisualElement _unitsLayer, _boardLayer, _dragLayer, _zoomLayer, _overlay;
        readonly VisualElement _topbar, _topbarRight, _enemyBar, _hud, _hudRight;
        readonly Label _waveLabel, _enemyName, _enemyHp, _tokens, _gems, _round, _drawCount, _discardCount, _discardsLeft;
        readonly VisualElement _enemyFill, _apPips, _settings, _settingsPanel, _relicBar, _deckMenu, _settingsFight;
        readonly VisualElement _discardZone, _combo;
        readonly DashedBox _discardDash;
        readonly Label _comboNum, _comboLabel;
        readonly Button _playSeq, _endRound, _giveUp, _discardSel;
        public readonly VisualElement Hand, DiscardPile, DrawPile;
        public readonly FxView Fx;
        public readonly MapView Map;
        public Drag Drag { get; private set; }
        public HpBar HpBar { get; private set; }

        string _overlayKey = "", _deckMenuKey = "", _relicKey = "";
        Coroutine _overlayFade, _bump;

        public GameUI(MonoBehaviour host, VisualElement root, IHandlers handlers)
        {
            _host = host;
            _handlers = handlers;
            App = root.Q("app");
            _unitsLayer = root.Q("unitsLayer");
            _boardLayer = root.Q("boardLayer");
            _dragLayer = root.Q("dragLayer");
            _zoomLayer = root.Q("zoomLayer");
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
            _gems = root.Q<Label>("gems");
            _round = root.Q<Label>("round");
            _apPips = root.Q("apPips");
            _drawCount = root.Q<Label>("drawCount");
            _discardCount = root.Q<Label>("discardCount");
            _discardsLeft = root.Q<Label>("discardsLeft");
            _discardZone = root.Q("discardZone");
            HpBar = new HpBar(root);
            _discardDash = root.Q<DashedBox>("discardDash");
            _discardSel = root.Q<Button>("discardSel");
            _playSeq = root.Q<Button>("playSeq");
            _endRound = root.Q<Button>("endRound");
            _settings = root.Q("settings");
            _settingsPanel = root.Q("settingsPanel");
            _settingsFight = root.Q("settingsFight");
            _giveUp = root.Q<Button>("giveUp");
            _relicBar = root.Q("relicBar");
            _deckMenu = root.Q("deckMenu");
            Hand = root.Q("hand");
            DiscardPile = root.Q("discardPile");
            DrawPile = root.Q("drawPile");

            Fx = new FxView();
            root.Q("fxLayer").Add(Fx);

            // The Combo counter floats above the party (placed in PlaceUnits).
            _combo = new VisualElement { pickingMode = PickingMode.Ignore };
            _combo.AddToClassList("combo");
            _comboNum = new Label("0") { pickingMode = PickingMode.Ignore };
            _comboNum.AddToClassList("combo__num");
            _comboNum.AddToClassList("w-900i");
            _comboLabel = new Label(Lang.Tr("combo").ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            _comboLabel.AddToClassList("combo__label");
            _comboLabel.AddToClassList("w-800i");
            _combo.Add(_comboNum);
            _combo.Add(_comboLabel);
            root.Q("fxLayer").Add(_combo);
            Map = new MapView(root.Q("mapLayer"), handlers);

            UiFonts.ApplyRoot(App);
            _overlay.style.display = DisplayStyle.None;

            App.RegisterCallback<GeometryChangedEvent>(_ => ApplyNarrow());
            ApplyStaticText(root);
            App.Query(className: "pill").ForEach(Pill.Attach);
            foreach (var col in new[] { root.Q("topbarLeft"), _topbarRight, root.Q("hudLeft"), _hudRight })
                KeepContentWidth(col);
            WatchHudPanels();
        }

        // The interface's fixed text in the current language: elements named "i18n:<key>"
        // take strings.json's text ("I18N:<key>": upper-case, for the caps labels), and a few
        // named controls are set here directly.
        static void ApplyStaticText(VisualElement root)
        {
            root.Query<TextElement>().ForEach(te =>
            {
                if (te.name == null || te.name.Length < 6) return;
                if (te.name.StartsWith("i18n:")) te.text = Lang.Tr(te.name.Substring(5));
                else if (te.name.StartsWith("I18N:")) te.text = Lang.Tr(te.name.Substring(5)).ToUpperInvariant();
            });
            void Set(string name, string key) { if (root.Q<TextElement>(name) is TextElement te) te.text = Lang.Tr(key); }
            Set("discardSel", "hud.discardSel");
            Set("playSeq", "hud.playSeq");
            Set("endRound", "hud.endTurn");
            Set("giveUp", "settings.giveUp");
            Set("devKeyUnlock", "settings.unlock");
            if (root.Q<Label>("enemyLethal") is Label lethal) lethal.text = Lang.Tr("hp.lethal").ToUpperInvariant();
            if (root.Q("tokensPill") is VisualElement tp) tp.tooltip = Lang.Tr("top.tokensTip");
            if (root.Q("gemsPill") is VisualElement gp) gp.tooltip = Lang.Tr("top.gemsTip");
        }

        // Interactive wiring (Play mode only).
        public void Bind()
        {
            Drag = new Drag(_host, App, _dragLayer, Hand);
            _playSeq.clicked += () => { if (!Blocked) _handlers.OnPlaySequence(); };
            _endRound.clicked += () => { if (!Blocked) _handlers.OnEndRound(); };
            _discardSel.clicked += () => { if (!Blocked) _handlers.OnDiscardSelected(); };
            _giveUp.clicked += () => _handlers.OnGiveUp();
            new SettingsMenu(App, _settings).Init();
            // Any click outside the deck menu closes it.
            App.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is VisualElement ve && (ve == _deckMenu || _deckMenu.Contains(ve))) return;
                _deckMenu.Q("deckMenuPanel")?.RemoveFromClassList("is-open");
            });
        }

        ViewState _view;
        bool Blocked => _view != null && _view.Walking; // .app.is-walking .hud__side { pointer-events: none }

        public void CloseSettings() => _settingsPanel.RemoveFromClassList("is-open");

        // The give-up button asks for a second click before acting.
        public bool ConfirmGiveUp()
        {
            if (_giveUp.ClassListContains("is-confirm")) return true;
            _giveUp.AddToClassList("is-confirm");
            _giveUp.text = Lang.Tr("settings.giveUpConfirm");
            return false;
        }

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
            // The side panels may eat into the 20 px gaps, as the prototype's grid lets them,
            // so the hand only wraps when the panels would touch it (or below 900 px).
            float cardW = narrow ? 112f : CardView.W, gap = 8f, colGap = 10f;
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
            bool onMap = state.Phase == Phase.Map;
            App.EnableInClassList("is-map", onMap);
            if (onMap) { Map.Render(state); RenderDeckMenu(state); }
            RenderTopbar(state, view);
            RenderHud(state, view);
            RenderGiveUp(state);
            RenderOverlay(state, view);
        }

        void RenderTopbar(GameState state, ViewState view)
        {
            var enemy = state.CurrentEnemy;
            if (enemy != null && state.Location != null)
            {
                _waveLabel.text = Lang.Tr("top.wave", "location", state.Location.Name, "n", state.WaveIndex + 1, "total", state.Waves.Count).ToUpperInvariant();
                _enemyName.text = enemy.Name;

                // Damage preview: the queued sequence plus the hovered card (if not queued).
                // The health bar draws it (and the hits as they land).
                var uids = new List<int>(view.Selection);
                if (view.Hover >= 0 && !uids.Contains(view.Hover)) uids.Add(view.Hover);
                uids.RemoveAll(u => !state.Hand.Exists(c => c.Uid == u));
                int dmg = view.Busy ? 0 : Math.Min(enemy.Hp, GameEngine.PreviewDamage(state, uids));
                HpBar.Sync(enemy.Hp, enemy.MaxHp, $"{state.Location.Id}:{state.WaveIndex}", dmg);
            }
            _tokens.text = state.Tokens.ToString();
            _gems.text = state.Gems.ToString();

            // Owned relics; hover shows what each does.
            string key = string.Join(",", state.Relics);
            if (key == _relicKey) return;
            _relicKey = key;
            _relicBar.Clear();
            foreach (var id in state.Relics)
            {
                var r = Relics.Get(id);
                var chip = new Label(r.Name) { tooltip = r.Text };
                chip.AddToClassList("relic-chip");
                chip.AddToClassList("panel-glass");
                chip.AddToClassList("pill");
                chip.AddToClassList("w-600");
                Pill.Attach(chip);
                _relicBar.Add(chip);
            }
            UiFonts.Apply(_relicBar);
        }

        void RenderHud(GameState state, ViewState view)
        {
            _round.text = $"{state.Round} / {state.RoundsInWave}";
            int pips = Mathf.Max(state.Rules.ActionPoints, state.Ap);
            while (_apPips.childCount < pips)
            {
                var pip = new VisualElement();
                pip.AddToClassList("pip");
                if (_apPips.childCount == 0) pip.AddToClassList("pip--first");
                _apPips.Add(pip);
            }
            while (_apPips.childCount > pips) _apPips.RemoveAt(_apPips.childCount - 1);
            int i = 0;
            foreach (var pip in _apPips.Children()) pip.EnableInClassList("is-full", i++ < state.Ap);

            _drawCount.text = state.DrawPile.Count.ToString();
            _discardCount.text = Math.Max(0, state.Discard.Count - view.Pending).ToString();
            _discardsLeft.text = Lang.Tr("hud.discardsLeft", "n", state.DiscardsLeft);
            _discardZone.EnableInClassList("is-empty", state.DiscardsLeft == 0);

            bool inCombat = state.Phase == Phase.Combat && !view.Busy;
            int selCost = 0;
            foreach (int uid in view.Selection)
            {
                var card = state.Hand.Find(c => c.Uid == uid);
                if (card != null) selCost += GameEngine.EffectiveCost(state, card);
            }
            int n = view.Selection.Count;
            _playSeq.SetEnabled(inCombat && n > 0 && selCost <= state.Ap - view.LandingCost);
            _discardSel.SetEnabled(inCombat && n > 0 && n <= state.DiscardsLeft);
            _discardSel.text = n > 0 ? Lang.Tr("hud.discardSelN", "n", n) : Lang.Tr("hud.discardSel");
            _endRound.SetEnabled(inCombat);
            _endRound.EnableInClassList("is-ready", inCombat && state.Ap == 0);
        }

        // Highlights the discard area while a dragged card is over it.
        void SetDiscardHover(bool over)
        {
            if (over == _discardZone.ClassListContains("is-over")) return;
            _discardZone.EnableInClassList("is-over", over);
            _discardDash.LineColor = over ? Pal.C(GameConfig.Palette.Accent) : new Color(1f, 1f, 1f, 0.24f);
        }

        // The give-up option only exists while fighting a location.
        void RenderGiveUp(GameState state)
        {
            bool inFight = state.Phase == Phase.Combat || state.Phase == Phase.Between;
            _settingsFight.EnableInClassList("is-visible", inFight);
            _giveUp.RemoveFromClassList("is-confirm");
            _giveUp.text = Lang.Tr("settings.giveUp");
        }

        // ---------- Deck menu (map, top left) ----------

        void RenderDeckMenu(GameState state)
        {
            var counts = new List<string>();
            foreach (var kv in state.Decks) counts.Add(kv.Value.Count.ToString());
            string key = state.ActiveDeck + "|" + string.Join(",", counts);
            if (key == _deckMenuKey) return;
            _deckMenuKey = key;
            bool wasOpen = _deckMenu.Q("deckMenuPanel")?.ClassListContains("is-open") ?? false;
            _deckMenu.Clear();

            var active = Decks.Find(state.ActiveDeck);
            var panel = new VisualElement { name = "deckMenuPanel" };
            panel.AddToClassList("deck-menu__panel");
            panel.EnableInClassList("is-open", wasOpen);

            var btn = new Button(() => panel.ToggleInClassList("is-open"));
            btn.AddToClassList("deck-menu__button");
            btn.AddToClassList("panel-glass");
            btn.Add(Lbl(Lang.Tr("deck.active").ToUpperInvariant(), "deck-menu__eyebrow", "w-600"));
            btn.Add(Lbl(active.Name, "deck-menu__name", "w-700"));
            _deckMenu.Add(btn);

            panel.Add(Lbl(Lang.Tr("deck.yours").ToUpperInvariant(), "settings__title", "caps", "w-600"));
            foreach (var d in Decks.All)
            {
                string id = d.Id;
                var row = new Button(() => _handlers.OnSetActiveDeck(id));
                row.AddToClassList("deck-row");
                row.EnableInClassList("is-active", id == state.ActiveDeck);
                row.Add(Lbl(d.Name, "deck-row__name", "w-700"));
                row.Add(Lbl(Lang.Tr("deck.meta", "pairing", d.Pairing, "n", state.Decks[id].Count), "deck-row__meta"));
                if (id == state.ActiveDeck) row.Add(Lbl(Lang.Tr("deck.activeBadge").ToUpperInvariant(), "deck-row__badge", "w-700"));
                panel.Add(row);
            }
            var build = new Button { text = Lang.Tr("deck.build"), tooltip = Lang.Tr("deck.comingNext") };
            build.AddToClassList("btn");
            build.AddToClassList("pill");
            build.AddToClassList("w-600");
            build.AddToClassList("deck-menu__build");
            build.SetEnabled(false);
            Pill.Attach(build);
            panel.Add(build);
            _deckMenu.Add(panel);
            UiFonts.Apply(_deckMenu);
        }

        static Label Lbl(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = true };
            foreach (var c in classes) if (c != null) l.AddToClassList(c);
            return l;
        }

        // ---------- Hand ----------

        bool GhostOut(int uid)
        {
            // Ghosts already played or thrown (is-released) don't count: that card may be back.
            foreach (var layer in new[] { _dragLayer, _boardLayer })
                foreach (var child in layer.Children())
                    if (CardView.UidOf(child) == uid && !child.ClassListContains("is-released")) return true;
            return false;
        }

        readonly HashSet<int> _shown = new HashSet<int>(); // card uids on screen, to animate new draws

        void RenderHand(GameState state, ViewState view)
        {
            // A drop on the discard area discards; anywhere else outside the hand plays.
            bool InZone(Vector2 p) => _discardZone.worldBound.Contains(p);
            bool OutsideHand(Vector2 p)
            {
                var r = Hand.worldBound;
                float m = T.HandDropMarginPx;
                return p.x < r.xMin - m || p.x > r.xMax + m || p.y < r.yMin - m || p.y > r.yMax + m;
            }

            Hand.Clear();
            _zoomLayer.Clear();
            Hand.EnableInClassList("has-zoom", view.Zoom >= 0);
            var added = new List<VisualElement>();
            for (int i = 0; i < state.Hand.Count; i++)
            {
                var card = state.Hand[i];
                int order = view.Selection.IndexOf(card.Uid);
                var info = new CardInfo { Uid = card.Uid, Def = GameEngine.CardDefOf(state, card), Cost = GameEngine.EffectiveCost(state, card), Order = order };
                var el = CardView.Build(info, false);
                if (i == 0) el.AddToClassList("card--first");
                if (order >= 0) el.AddToClassList("is-selected");
                // Unplayable cards stay pressable: they can still be zoomed or discarded.
                if (!GameEngine.CanPlay(state, card)) el.AddToClassList("is-unplayable");
                // A card whose ghost is out (dragged or flying to the board) leaves an empty slot.
                if (GhostOut(card.Uid)) el.AddToClassList("is-lifted");

                void Press(PointerDownEvent e)
                {
                    if (view.Busy || view.Walking || Drag == null || Drag.Pressing) return;
                    Drag.Begin(e, el, card, p => InZone(p) || OutsideHand(p),
                        (g, p) => InZone(p) ? _handlers.OnDiscardDrop(card.Uid, g) : _handlers.OnDrop(card.Uid, g),
                        onClick: () => _handlers.OnZoom(card.Uid),
                        onMove: p =>
                        {
                            SetDiscardHover(p.HasValue && InZone(p.Value));
                            _handlers.OnHover(p.HasValue ? card.Uid : -1); // a dragged card previews its damage
                        },
                        canDrag: state.Phase == Phase.Combat);
                }
                el.RegisterCallback<PointerDownEvent>(Press);
                // Right click (the browser's contextmenu, which fires on release on Windows).
                el.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (e.button != 1 || view.Busy || view.Walking || App.ClassListContains("is-dragging")) return;
                    _handlers.OnToggleSelect(card.Uid);
                });
                el.RegisterCallback<PointerEnterEvent>(_ => _handlers.OnHover(card.Uid));
                el.RegisterCallback<PointerLeaveEvent>(_ => { if (!App.ClassListContains("is-dragging")) _handlers.OnHover(-1); });
                Hand.Add(el);
                if (!_shown.Contains(card.Uid)) added.Add(el);

                if (card.Uid == view.Zoom) ShowZoom(el, info, Press);
            }

            // Cards new to the hand fly in from the deck, one after another.
            _shown.Clear();
            foreach (var c in state.Hand) _shown.Add(c.Uid);
            for (int i = 0; i < added.Count; i++) AnimateDraw(added[i], i);
            UpdateHudRows();
        }

        // ---------- Zoom: the clicked card grows, the rest of the hand shrinks a little ----------

        // UI Toolkit draws in hierarchy order, so the enlarged card is a copy in a layer above
        // the hand, over its slot; the slot itself goes invisible. Pressing the copy acts on
        // the card (click to shrink it back, drag to play or discard it).
        void ShowZoom(VisualElement source, CardInfo info, EventCallback<PointerDownEvent> press)
        {
            source.AddToClassList("is-zoom-source");
            var copy = CardView.Build(info, false, zoom: true);
            copy.AddToClassList("card--zoom");
            if (info.Order >= 0) copy.AddToClassList("is-selected");
            // Side panel beside the card; it flips to the left if it would leave the screen.
            var kw = CardView.KeywordPanel(info.Def);
            float gap = CardView.W * 0.06f;
            kw.style.left = CardView.W + gap;
            copy.Add(kw);
            kw.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (kw.worldBound.xMax > App.layout.width - 8f && kw.style.left.value.value > 0f)
                    kw.style.left = -kw.layout.width - gap;
            });
            copy.RegisterCallback<PointerDownEvent>(press);
            copy.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button == 1 && _view != null && !_view.Busy && !App.ClassListContains("is-dragging")) _handlers.OnToggleSelect(info.Uid);
            });
            copy.style.visibility = Visibility.Hidden;
            _zoomLayer.Add(copy);
            void Place()
            {
                // The slot is shrunk with the rest of the hand; the copy takes the card's
                // full size, standing on the slot's bottom center.
                var r = source.worldBound;
                float w = source.layout.width, h = source.layout.height;
                if (float.IsNaN(r.width) || r.width <= 0f || float.IsNaN(w) || w <= 0f) return;
                copy.style.left = r.center.x - w / 2f;
                copy.style.top = r.yMax - h;
                copy.style.width = w;
                copy.style.height = h;
                copy.style.visibility = Visibility.Visible;
            }
            source.RegisterCallback<GeometryChangedEvent>(_ => Place());
            Place();
        }

        // ---------- Sound ----------

        // Thunder's sky flash: a brief pale wash over the whole screen (fx.js .fx-flash).
        VisualElement _flash;
        Coroutine _flashRun;

        void SkyFlash()
        {
            if (_flash == null)
            {
                _flash = new VisualElement { pickingMode = PickingMode.Ignore };
                _flash.AddToClassList("layer");
                _flash.AddToClassList("fx-flash");
            }
            App.Add(_flash); // last child: over everything
            if (_flashRun != null) _host.StopCoroutine(_flashRun);
            _flashRun = _host.StartCoroutine(Anim.Run(240f, k =>
            {
                _flash.style.opacity = 0.22f * (1f - Ease.CssEaseOut.Evaluate(k));
                if (k >= 1f) _flash.RemoveFromHierarchy();
            }));
        }

        // ---------- Draw animation ----------

        const float DrawMs = 360f, DrawStaggerMs = 70f;

        void AnimateDraw(VisualElement el, int index)
        {
            el.style.opacity = 0f;
            bool started = false;
            void Start()
            {
                if (started) return;
                var r = el.worldBound;
                var from = DrawPile.worldBound;
                if (float.IsNaN(r.width) || r.width <= 0f || from.width <= 0f) return;
                started = true;
                Sfx.Play("card_draw", delayMs: index * DrawStaggerMs * Speed.Factor, vary: 0.04f);
                Vector2 d = from.center - r.center;
                _host.StartCoroutine(DrawIn(el, d, index * DrawStaggerMs));
            }
            el.RegisterCallback<GeometryChangedEvent>(_ => Start());
        }

        IEnumerator DrawIn(VisualElement el, Vector2 d, float delayMs)
        {
            el.style.translate = new Translate(d.x, d.y);
            el.style.scale = new Scale(new Vector2(0.2f, 0.2f));
            yield return Anim.Run(DrawMs, k =>
            {
                float e = Ease.Out.Evaluate(k);
                el.style.translate = new Translate(d.x * (1f - e), d.y * (1f - e));
                float sc = Mathf.LerpUnclamped(0.2f, 1f, e);
                el.style.scale = new Scale(new Vector2(sc, sc));
                el.style.opacity = e;
            }, delayMs);
            // Hand the element back to its stylesheet (hover, selection, lifted).
            el.style.translate = StyleKeyword.Null;
            el.style.scale = StyleKeyword.Null;
            el.style.opacity = StyleKeyword.Null;
        }

        // ---------- Overlay: shop, rewards, loss ----------

        void RenderOverlay(GameState state, ViewState view)
        {
            var enemy = state.CurrentEnemy;
            var r = state.LastReward;
            string key = "";
            if (view.HoldOverlay || state.Phase == Phase.Map) key = "";
            else if (state.Phase == Phase.Between && state.Shop != null)
                key = ShopKey(state, view);
            else if (state.Phase == Phase.Between || state.Phase == Phase.Cleared || state.Phase == Phase.Won)
                key = $"reward|{state.Phase}|{enemy?.Name}|{r?.Tokens}|{r?.Bonus}|{r?.Gems}|{r?.Score}|{state.Tokens}|{state.Gems}";
            else if (state.Phase == Phase.Lost && enemy != null)
                key = $"lost|{enemy.Name}|{enemy.Hp}";

            // Only rebuild when the content changes, so the panel doesn't re-animate.
            if (key == _overlayKey) return;
            bool wasHidden = _overlayKey == "";
            _overlayKey = key;
            // As a win panel first appears (not on every shop refresh).
            if (wasHidden && key != "")
            {
                if (state.Phase == Phase.Between) Sfx.Play("coins");
                else if (state.Phase == Phase.Cleared || state.Phase == Phase.Won) Sfx.Play("reward");
            }
            _overlay.Clear();
            if (key == "")
            {
                _overlay.style.display = DisplayStyle.None;
                return;
            }

            VisualElement panel;
            if (key.StartsWith("shop")) panel = ShopPanel(state, view);
            else
            {
                panel = new VisualElement();
                panel.AddToClassList("panel");
                Button btn;
                if (state.Phase == Phase.Lost)
                {
                    panel.Add(PanelLabel(Lang.Tr("panel.outOfTurns").ToUpperInvariant(), "panel__eyebrow", "w-600"));
                    panel.Add(PanelLabel(Lang.Tr("panel.survived", "enemy", Lang.Zh ? enemy.Name : enemy.Name.ToLowerInvariant()), "panel__title", "w-700"));
                    panel.Add(PanelLabel(Lang.Tr("panel.lostBody", "hp", enemy.Hp, "location", state.Location?.Name), "panel__body", null));
                    btn = new Button(() => _handlers.OnReturnToMap()) { text = Lang.Tr("panel.returnToMap") };
                }
                else
                {
                    bool won = state.Phase == Phase.Won, cleared = state.Phase == Phase.Cleared;
                    panel.Add(PanelLabel((won ? Lang.Tr("panel.runComplete") : cleared ? Lang.Tr("panel.locCleared", "location", state.Location?.Name) : Lang.Tr("panel.waveCleared")).ToUpperInvariant(), "panel__eyebrow", "w-600"));
                    panel.Add(PanelLabel(Lang.Tr("panel.defeated", "enemy", enemy?.Name), "panel__title", "w-700"));
                    var lines = new VisualElement();
                    lines.AddToClassList("panel__lines");
                    bool final = won || cleared;
                    bool first = true;
                    void Add(string left, string right)
                    {
                        lines.Add(Line(left, right, first ? null : "panel__line--gap"));
                        first = false;
                    }
                    // After the boss, tokens no longer matter (they reset with the location).
                    if (r.Tokens > 0 && !final) Add(Lang.Tr("panel.tokens"), $"+{r.Tokens}");
                    if (r.Bonus > 0 && !final) Add(Lang.Tr("panel.unusedTurns", "n", r.UnusedRounds), $"+{r.Bonus}");
                    if (r.Gems > 0) Add(Lang.Tr("panel.gems"), $"+{r.Gems}");
                    if (final) Add(Lang.Tr("panel.score"), r.Score.ToString());
                    lines.Add(final ? Line(Lang.Tr("panel.gems"), GemTag(state.Gems), "is-total") : Line(Lang.Tr("panel.tokens"), state.Tokens.ToString(), "is-total"));
                    panel.Add(lines);
                    btn = won ? new Button(() => _handlers.OnRestart()) { text = Lang.Tr("panel.newGame") }
                        : cleared ? new Button(() => _handlers.OnReturnToMap()) { text = Lang.Tr("panel.returnToMap") }
                        : new Button(() => _handlers.OnContinue()) { text = Lang.Tr("panel.continue") };
                }
                StylePrimary(btn);
                panel.Add(btn);
                int n = 0;
                foreach (var child in panel.Children()) if (n++ > 0) child.AddToClassList("panel__row");
            }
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

        static void StylePrimary(Button btn)
        {
            btn.AddToClassList("btn");
            btn.AddToClassList("btn--primary");
            btn.AddToClassList("w-600");
            btn.AddToClassList("pill");
            Pill.Attach(btn);
        }

        static Button SmallButton(string text, Action onClick, bool enabled, params string[] extra)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            b.AddToClassList("btn--small");
            b.AddToClassList("w-600");
            b.AddToClassList("pill");
            foreach (var c in extra) b.AddToClassList(c);
            b.SetEnabled(enabled);
            Pill.Attach(b);
            return b;
        }

        static string ShopKey(GameState s, ViewState v)
        {
            var parts = new List<string> { "shop", s.Tokens.ToString(), v.ShopMode ?? "", s.Deck.Count.ToString(), string.Join(",", s.Relics) };
            foreach (var o in s.Shop.Cards) parts.Add(o.Id + o.Sold);
            foreach (var o in s.Shop.Relics) parts.Add(o.Id + o.Sold);
            foreach (var c in s.Deck) if (c.Upgraded) parts.Add("u" + c.Uid);
            return string.Join("|", parts);
        }

        // A price, like the web's tokenTag: the token dot and the number.
        static VisualElement TokenTag(int n)
        {
            var tag = new VisualElement();
            tag.AddToClassList("price");
            tag.pickingMode = PickingMode.Ignore;
            var dot = new VisualElement();
            dot.AddToClassList("token-dot");
            dot.pickingMode = PickingMode.Ignore;
            tag.Add(dot);
            var num = new Label(n.ToString());
            num.AddToClassList("price__num");
            num.AddToClassList("w-700");
            num.pickingMode = PickingMode.Ignore;
            tag.Add(num);
            return tag;
        }

        // A button showing an optional label and a price ("Upgrade a card  • 2").
        static Button PriceButton(string label, int price, Action onClick, bool enabled, bool small)
        {
            var b = new Button(onClick) { text = "" };
            b.AddToClassList("btn");
            b.AddToClassList("btn--price");
            if (small) b.AddToClassList("btn--small");
            b.AddToClassList("w-600");
            b.AddToClassList("pill");
            if (!string.IsNullOrEmpty(label))
            {
                var l = new Label(label);
                l.AddToClassList("btn__label");
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
            }
            b.Add(TokenTag(price));
            b.SetEnabled(enabled);
            Pill.Attach(b);
            return b;
        }

        // A label row ending in a price ("CHOOSE A CARD TO UPGRADE · • 2").
        static VisualElement LabelWithPrice(string text, int price, string cls)
        {
            var row = new VisualElement();
            row.AddToClassList(cls);
            row.AddToClassList("label-price");
            row.Add(PanelLabel(text + " ·", "label-price__text", "w-600"));
            row.Add(TokenTag(price));
            return row;
        }

        VisualElement ShopPanel(GameState state, ViewState view)
        {
            var r = state.LastReward;
            // Scrolls when taller than the screen (the web's overflow-y: auto), rather than
            // squeezing its rows.
            var panel = new ScrollView(ScrollViewMode.Vertical)
            {
                verticalScrollerVisibility = ScrollerVisibility.Auto,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            panel.AddToClassList("panel");
            panel.AddToClassList("panel--shop");

            var head = new VisualElement();
            head.AddToClassList("shop__head");
            var left = new VisualElement();
            left.Add(PanelLabel(Lang.Tr("shop.title").ToUpperInvariant(), "panel__eyebrow", "w-600"));
            left.Add(PanelLabel(Lang.Tr("panel.defeated", "enemy", state.CurrentEnemy?.Name), "panel__title", "w-700"));
            var parts = new List<string>();
            if (r.Tokens > 0) parts.Add($"{Lang.Tr("panel.tokens")} +{r.Tokens}");
            if (r.Bonus > 0) parts.Add($"{Lang.Tr("panel.unusedTurns", "n", r.UnusedRounds)} +{r.Bonus}");
            if (r.Gems > 0) parts.Add($"{Lang.Tr("panel.gems")} +{r.Gems}");
            left.Add(PanelLabel(string.Join(" · ", parts), "shop__reward", null));
            head.Add(left);
            var tokens = new VisualElement();
            tokens.AddToClassList("shop__tokens");
            tokens.AddToClassList("panel-glass");
            tokens.AddToClassList("pill");
            var dot = new VisualElement();
            dot.AddToClassList("token-dot");
            tokens.Add(dot);
            tokens.Add(PanelLabel(state.Tokens.ToString(), "w-700", null));
            Pill.Attach(tokens);
            head.Add(tokens);
            panel.Add(head);

            // Choosing a card from the deck to upgrade or remove.
            if (view.ShopMode != null)
            {
                bool upgrading = view.ShopMode == "upgrade";
                int price = upgrading ? Shop.UpgradePrice : Shop.RemovePrice(state);
                panel.Add(LabelWithPrice((upgrading ? Lang.Tr("shop.chooseUpgrade") : Lang.Tr("shop.chooseRemove")).ToUpperInvariant(), price, "shop__label"));
                var grid = new VisualElement();
                grid.AddToClassList("shop__row");
                grid.AddToClassList("shop__deck");
                foreach (var card in state.Deck)
                {
                    bool ok = upgrading ? Shop.CanUpgrade(state, card) : state.Deck.Count > 5;
                    var def = upgrading && ok ? Cards.Get(card.Id).Upgraded : GameEngine.CardDefOf(state, card);
                    int uid = card.Uid;
                    var b = new Button(() => _handlers.OnShopPickCard(uid));
                    b.AddToClassList("card-mini");
                    b.style.backgroundColor = Color.clear;
                    b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 0;
                    b.style.paddingLeft = b.style.paddingRight = b.style.paddingTop = b.style.paddingBottom = 0;
                    b.Add(Mini(def));
                    b.SetEnabled(ok);
                    grid.Add(b);
                }
                panel.Add(grid);
                var foot = new VisualElement();
                foot.AddToClassList("shop__foot");
                var cancel = new Button(() => _handlers.OnShopAction("cancel")) { text = Lang.Tr("shop.cancel") };
                cancel.AddToClassList("btn");
                cancel.AddToClassList("w-600");
                cancel.AddToClassList("pill");
                Pill.Attach(cancel);
                foot.Add(cancel);
                panel.Add(foot);
                return panel;
            }

            panel.Add(PanelLabel(Lang.Tr("shop.cards").ToUpperInvariant(), "shop__label", "w-600"));
            var cards = new VisualElement();
            cards.AddToClassList("shop__row");
            for (int i = 0; i < state.Shop.Cards.Count; i++)
            {
                var o = state.Shop.Cards[i];
                int idx = i;
                var item = new VisualElement();
                item.AddToClassList("shop-item");
                item.EnableInClassList("is-sold", o.Sold);
                var holder = new VisualElement();
                holder.AddToClassList("card-mini");
                holder.Add(Mini(Cards.Get(o.Id)));
                item.Add(holder);
                item.Add(o.Sold ? SmallButton(Lang.Tr("shop.sold"), null, false)
                    : PriceButton(null, o.Price, () => _handlers.OnBuyCard(idx), state.Tokens >= o.Price, true));
                cards.Add(item);
            }
            panel.Add(cards);

            panel.Add(PanelLabel(Lang.Tr("shop.relics", "n", state.Relics.Count, "max", Shop.RelicSlots).ToUpperInvariant(), "shop__label", "w-600"));
            var relics = new VisualElement();
            relics.AddToClassList("shop__row");
            bool full = state.Relics.Count >= Shop.RelicSlots;
            for (int i = 0; i < state.Shop.Relics.Count; i++)
            {
                var o = state.Shop.Relics[i];
                var def = Relics.Get(o.Id);
                int idx = i;
                var tile = new VisualElement();
                tile.AddToClassList("relic-offer");
                tile.EnableInClassList("is-sold", o.Sold);
                tile.Add(PanelLabel(def.Name, "relic-offer__name", "w-700"));
                tile.Add(PanelLabel(def.Text, "relic-offer__text", null));
                tile.Add(o.Sold ? SmallButton(Lang.Tr("shop.sold"), null, false)
                    : PriceButton(null, o.Price, () => _handlers.OnBuyRelic(idx), !full && state.Tokens >= o.Price, true));
                relics.Add(tile);
            }
            if (state.Shop.Relics.Count == 0) relics.Add(PanelLabel(Lang.Tr("shop.noRelics"), "panel__body", null));
            panel.Add(relics);

            panel.Add(PanelLabel(Lang.Tr("shop.services").ToUpperInvariant(), "shop__label", "w-600"));
            var services = new VisualElement();
            services.AddToClassList("shop__row");
            services.AddToClassList("shop__services");
            int removeAt = Shop.RemovePrice(state);
            services.Add(PriceButton(Lang.Tr("shop.upgrade"), Shop.UpgradePrice, () => _handlers.OnShopAction("upgrade"), state.Tokens >= Shop.UpgradePrice, false));
            services.Add(PriceButton(Lang.Tr("shop.remove"), removeAt, () => _handlers.OnShopAction("remove"), state.Tokens >= removeAt, false));
            services.Add(PriceButton(Lang.Tr("shop.reroll"), Shop.RerollPrice, () => _handlers.OnShopAction("reroll"), state.Tokens >= Shop.RerollPrice, false));
            panel.Add(services);

            var footer = new VisualElement();
            footer.AddToClassList("shop__foot");
            var go = new Button(() => _handlers.OnContinue()) { text = Lang.Tr("panel.continue") };
            StylePrimary(go);
            footer.Add(go);
            panel.Add(footer);
            return panel;
        }

        static VisualElement Mini(CardDef def)
        {
            var el = CardView.Build(new CardInfo { Uid = -1, Def = def, Cost = def.Cost }, false);
            el.pickingMode = PickingMode.Ignore;
            el.Query().ForEach(c => c.pickingMode = PickingMode.Ignore);
            return el;
        }

        static Label PanelLabel(string text, string cls, string weight)
        {
            var l = new Label(text);
            l.AddToClassList(cls);
            if (weight != null) l.AddToClassList(weight);
            return l;
        }

        static VisualElement Line(string left, string right, string extra) => Line(left, new Label(right), extra);

        static VisualElement Line(string left, VisualElement right, string extra)
        {
            var li = new VisualElement();
            li.AddToClassList("panel__line");
            if (extra != null) li.AddToClassList(extra);
            if (extra == "is-total") li.AddToClassList("w-600");
            li.Add(new Label(left));
            li.Add(right);
            return li;
        }

        // The gem total, like the web's gemTag: the gem diamond and the number.
        static VisualElement GemTag(int n)
        {
            var tag = new VisualElement();
            tag.AddToClassList("price");
            var dot = new VisualElement();
            dot.AddToClassList("gem-dot");
            tag.Add(dot);
            var num = new Label(n.ToString());
            num.AddToClassList("price__num");
            tag.Add(num);
            return tag;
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
            public BodyRect Body;
        }

        sealed class Floater
        {
            public Label El;
            public UnitEl Unit;
            public float Start, Dur;
        }

        readonly Dictionary<FieldView.Unit, UnitEl> _units = new Dictionary<FieldView.Unit, UnitEl>();
        readonly List<Floater> _floaters = new List<Floater>();
        FieldView _field;
        int _currentWave;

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
            ue.Label = new Label((u.IsEnemy ? u.Label : Lang.Tr("unit." + u.Label.ToLowerInvariant())).ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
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
            _field = field;
            // Units the field no longer has (enemies rebuilt on a new game).
            var live = new HashSet<FieldView.Unit>(field.Party);
            live.UnionWith(field.Enemies);
            var stale = new List<FieldView.Unit>();
            foreach (var kv in _units) if (!live.Contains(kv.Key)) stale.Add(kv.Key);
            foreach (var u in stale) { _units[u].Root.RemoveFromHierarchy(); _units.Remove(u); }

            var ink = field.CurrentTheme.Ink;
            foreach (var u in live)
            {
                var ue = GetUnit(u);
                PlaceUnit(u, ue, cssPerScreenPx);
                if (ink.HasValue) ue.Label.style.color = ink.Value;
                else ue.Label.style.color = StyleKeyword.Null;
            }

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

            PlaceCombo();
            HpBar.Tick();
            Fx.Body = Body;
            Fx.Tick();
        }

        // ---------- Combo counter ----------

        // Centered over the party, just above the taller standee.
        void PlaceCombo()
        {
            float x = 0f, top = float.MaxValue;
            int n = 0;
            foreach (var who in new[] { "elf", "mage" })
            {
                var b = Body(who);
                if (!b.Valid) continue;
                x += b.Center.x;
                top = Mathf.Min(top, b.Top);
                n++;
            }
            if (n == 0) return;
            _combo.style.translate = new Translate(x / n, top - 14f);
        }

        static readonly Color ComboWhite = Color.white, ComboArrow = Pal.C("#a6ec7a"), ComboLightning = Pal.C("#7fdcff");
        Coroutine _comboFade, _comboPop;
        float _comboOpacity;

        // Hidden at 0; colored by the Combo's color; pops when it changes.
        public void SetCombo(int value, string color, bool pop = true)
        {
            var c = color == ComboColors.Arrow ? ComboArrow : color == ComboColors.Lightning ? ComboLightning : ComboWhite;
            _comboNum.style.color = c;
            _comboLabel.style.color = c;
            bool changed = _comboNum.text != value.ToString();
            if (value > 0) _comboNum.text = value.ToString();
            float target = value > 0 ? 1f : 0f;
            if (!Mathf.Approximately(target, _comboOpacity))
            {
                if (_comboFade != null) _host.StopCoroutine(_comboFade);
                float from = _comboOpacity;
                _comboFade = _host.StartCoroutine(Anim.Run(250f, k =>
                {
                    _comboOpacity = Mathf.LerpUnclamped(from, target, k);
                    _combo.style.opacity = _comboOpacity;
                }));
            }
            if (pop && changed && value > 0)
            {
                if (_comboPop != null) _host.StopCoroutine(_comboPop);
                _comboPop = _host.StartCoroutine(Anim.Run(220f, k =>
                {
                    float sc = Mathf.LerpUnclamped(1.45f, 1f, Ease.Out.Evaluate(k));
                    _comboNum.style.scale = new Scale(new Vector2(sc, sc));
                }));
            }
        }

        // Body rects for the effects layer: "elf", "mage" or "enemy" (the current one).
        BodyRect Body(string who)
        {
            if (_field == null) return default;
            if (who == "enemy")
                return _currentWave < _field.Enemies.Count && _units.TryGetValue(_field.Enemies[_currentWave], out var e) ? e.Body : default;
            foreach (var p in _field.Party)
                if (string.Equals(p.Label, who, StringComparison.OrdinalIgnoreCase) && _units.TryGetValue(p, out var ue)) return ue.Body;
            return default;
        }

        static void PlaceUnit(FieldView.Unit u, UnitEl ue, float s)
        {
            ue.SizeCss = u.SizePx * s;
            ue.Root.style.translate = new Translate(u.FeetPx.x * s, u.FeetPx.y * s);
            ue.Root.style.opacity = u.Alpha;
            ue.Label.style.top = ue.SizeCss * 0.1f;
            ue.Body = new BodyRect { Center = new Vector2(u.BodyCenterPx.x * s, u.BodyCenterPx.y * s), Bottom = u.FeetPx.y * s, Size = ue.SizeCss };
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

        // Match the Combo counter to the state with no animation (new wave, new location).
        public void SyncCombo(GameState state)
        {
            _currentWave = state.WaveIndex;
            SetCombo(state.Phase == Phase.Map ? 0 : state.Combo.Value, state.Combo.Color, pop: false);
        }

        // A damage number (or a word like "REPLAY") over a unit, floating up.
        void FloatText(FieldView.Unit unit, string text, string extraClass)
        {
            var ue = GetUnit(unit);
            var num = new Label(text) { pickingMode = PickingMode.Ignore };
            num.AddToClassList("floater");
            num.AddToClassList("w-800");
            if (extraClass != null) num.AddToClassList(extraClass);
            UiFonts.Apply(num);
            ue.Root.Add(num);
            var f = new Floater { El = num, Unit = ue, Start = Anim.Now, Dur = Speed.T(T.FloaterMs) };
            PlaceFloater(f, 0f);
            _floaters.Add(f);
        }

        // Plays engine events as a short timeline (fx.js playEvents): each hit gets its own
        // visual, the damage number lands on impact, and the Combo counter updates as each
        // hit lands (a rune's Combo right away).
        public void Animate(List<GameEvent> events, GameState state, FieldView field)
        {
            _currentWave = state.WaveIndex;
            if (events == null || events.Count == 0 || state.WaveIndex >= field.Enemies.Count) return;
            var enemyUnit = field.Enemies[state.WaveIndex];
            int wave = state.WaveIndex;
            float delayMs = 0f, lastImpactMs = 0f;

            foreach (var ev in events)
            {
                switch (ev.Type)
                {
                    case GameEventType.Combo:
                    {
                        int to = ev.To;
                        string color = ev.Color;
                        _host.StartCoroutine(AfterMs(Mathf.Max(lastImpactMs, delayMs * Speed.Factor), () => SetCombo(to, color)));
                        continue;
                    }
                    case GameEventType.NewRound:
                        _host.StartCoroutine(AfterMs(lastImpactMs, () => SetCombo(0, null, false)));
                        continue;
                    case GameEventType.Replay:
                        _host.StartCoroutine(AfterMs(delayMs * Speed.Factor, () => { FloatText(enemyUnit, Lang.Tr("fx.replay").ToUpperInvariant(), "floater--callout"); Sfx.Play("replay"); }));
                        delayMs += T.DamageStaggerMs;
                        continue;
                    case GameEventType.Play:
                    {
                        // A card that doesn't hit makes its own sound as it lands (a rune's cast).
                        string sound = Sfx.CardSound(ev.Card?.Id, "play");
                        if (sound != null) _host.StartCoroutine(AfterMs(delayMs * Speed.Factor, () => Sfx.Play(sound, vary: 0.03f)));
                        continue;
                    }
                    case GameEventType.Defeated:
                    {
                        // The kill sounds as its last hit lands (the boss is checked now, before the scene moves on).
                        bool boss = wave < state.Waves.Count && state.Waves[wave].Boss;
                        _host.StartCoroutine(AfterMs(lastImpactMs, () => Sfx.Play(boss ? "boss_defeated" : "defeated")));
                        continue;
                    }
                    case GameEventType.Damage:
                        break;
                    default:
                        continue;
                }

                var tags = ev.Tags ?? Array.Empty<string>();
                bool Has(string t) => Array.IndexOf(tags, t) >= 0;
                float travel = 0f;
                Action visual;
                string landSound = null; // sounds with the damage number, not when the attack starts
                string hitSound = Sfx.CardSound(ev.CardId, "hit", tags);
                if (Has("lightning"))
                {
                    // The bolt is on screen 40 ms before it counts: its sound starts with the flash.
                    travel = 40f;
                    bool fromSky = ev.CardId != null && Cards.Get(ev.CardId)?.Strike == "sky";
                    visual = fromSky
                        ? () => { Fx.SkyStrike(Body("enemy")); SkyFlash(); Sfx.Play(hitSound, vary: 0.04f); }
                        : () => { Fx.BoltAt(Body("enemy"), true); Sfx.Play(hitSound, vary: 0.05f); };
                }
                else if (Has("arrow"))
                {
                    travel = FxView.ArrowFlightMs;
                    visual = () => Fx.ArrowAt(Body("enemy")); // no bow sound: the arrow is heard when it hits
                    landSound = hitSound;
                }
                else
                {
                    visual = () => Fx.ImpactAt(Body("enemy"));
                    landSound = hitSound;
                }

                float at = delayMs * Speed.Factor, hitAt = (delayMs + travel) * Speed.Factor;
                string amount = ev.Amount.ToString();
                int dealt = ev.Amount;
                string token = HpBar.ExpectHit();
                _host.StartCoroutine(AfterMs(at, visual));
                // The damage number and the health bar's drop land together.
                _host.StartCoroutine(AfterMs(hitAt, () =>
                {
                    FloatText(enemyUnit, amount, null);
                    HpBar.Hit(dealt, token);
                    if (landSound != null) Sfx.Play(landSound, vary: 0.05f);
                    field.Flinch(wave); // restart the flinch animation
                }));
                lastImpactMs = Mathf.Max(lastImpactMs, hitAt);
                delayMs += T.DamageStaggerMs;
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
