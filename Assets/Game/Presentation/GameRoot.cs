// Scene entry point (main.js): owns the game state and wires UI input to the engine.
// In Play mode it runs the game; in Edit mode it only previews the field and the
// interface for a fresh game, so the scene shows the real look without playing.

using System.Collections;
using System.Collections.Generic;
using AdvDeck.Core;
using UnityEngine;
using UnityEngine.UIElements;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    [ExecuteAlways]
    public sealed class GameRoot : MonoBehaviour, IHandlers
    {
        [SerializeField] Camera fieldCamera;
        [SerializeField] UIDocument document;

        FieldView _field;
        GameUI _ui;
        Board _board;
        GameState _state;
        readonly ViewState _view = new ViewState();
        VisualElement _boundRoot;

        // For console / CLI checks while prototyping (window.game).
        public GameState State => _state;
        public ViewState View => _view;
        public Board Board => _board;
        public FieldView Field => _field;
        public GameUI UI => _ui;

        void OnEnable()
        {
            if (fieldCamera == null) return;
            Lang.Set(SettingsMenu.LoadLanguage()); // before anything builds text
            // Play mode opens on the world map; the Edit-mode preview shows a fight.
            _state = Application.isPlaying ? GameEngine.CreateRun() : GameEngine.CreateGame(seed: 1);
            if (Application.isPlaying) Sfx.Init();
            _field = new FieldView(fieldCamera, transform);
            if (_state.Location != null) _field.SetTheme(_state.Location.Theme, _state.Location.Backdrop);
            _field.Sync(_state);
            _field.Tick();
            EnsureUi();
        }

        void OnDisable()
        {
            StopAllCoroutines();
            _field?.Dispose();
            _field = null;
            _ui = null;
            _boundRoot = null;
        }

        void Update()
        {
            if (_field == null) return;
            EnsureUi();
            Sfx.Tick();
            _field.Tick();
            if (_ui != null && _boundRoot.panel != null)
            {
                float panelH = _boundRoot.panel.visualTree.layout.height;
                float screenH = fieldCamera.pixelHeight;
                if (panelH > 0f && screenH > 0f)
                {
                    float cssPerScreenPx = panelH / screenH;
                    _field.SetCssPixelScale(1f / cssPerScreenPx);
                    _ui.PlaceUnits(_field, cssPerScreenPx);
                }
            }
        }

        // (Re)binds the interface whenever the document builds a new visual tree.
        void EnsureUi()
        {
            if (document == null) return;
            var root = document.rootVisualElement;
            if (root == null || root == _boundRoot || root.Q("app") == null) return;
            _boundRoot = root;
            _ui = new GameUI(this, root, this);
            if (Application.isPlaying)
            {
                _ui.Bind();
                _board = new Board(this, root.Q("boardLayer"), _ui.DiscardPile,
                    onArrive: () =>
                    {
                        RefreshView();
                        _ui.RenderChrome(_state, _view);
                        _ui.Bump();
                    },
                    onIdle: () =>
                    {
                        RefreshView();
                        _ui.RenderChrome(_state, _view);
                    });
                UpdateView();
            }
            else
            {
                SettingsMenu.ApplySpeed(_ui.App, false);
                _ui.Render(_state, _view);
            }
        }

        // ---------- Handlers ----------

        Card CardIn(int uid) => _state.Hand.Find(c => c.Uid == uid);

        // Called by a drag release outside the hand. Returns false to send the card home.
        public bool OnDrop(int uid, Ghost ghost)
        {
            var card = CardIn(uid);
            if (_view.Busy || card == null) return false;
            int cost = GameEngine.EffectiveCost(_state, card);
            if (!GameEngine.CanPlay(_state, card) || _state.Ap - _view.LandingCost < cost)
            {
                Sfx.Play("denied"); // the card flies home: say why it bounced
                return false;
            }
            _view.LandingCost += cost;
            _view.Zoom = -1;
            // The card's previewed damage drains away with the health as its hits land.
            FreezePreview(new List<int> { uid });
            CardView.RemoveOrderBadge(ghost.El); // played on its own, not as part of the queue
            StartCoroutine(DropThenPlay(uid, ghost, cost));
            return true;
        }

        IEnumerator DropThenPlay(int uid, Ghost ghost, int cost)
        {
            // Damage resolves on touchdown; the card keeps bouncing and settling after.
            yield return _board.Place(ghost, () =>
            {
                _view.LandingCost -= cost;
                UpdateView(GameEngine.PlayCard(_state, uid));
            });
        }

        // Dropped on the discard area: throw it (uses a discard) and draw a replacement.
        public bool OnDiscardDrop(int uid, Ghost ghost)
        {
            if (_view.Busy || CardIn(uid) == null || !GameEngine.CanDiscard(_state)) return false;
            _view.Selection.Remove(uid);
            if (_view.Zoom == uid) _view.Zoom = -1;
            _board.Toss(new List<Ghost> { ghost });
            UpdateView(GameEngine.DiscardCards(_state, new[] { uid }));
            return true;
        }

        // Right click selects cards, in order. A selection can be played as a sequence or discarded.
        public void OnToggleSelect(int uid)
        {
            if (_view.Busy || _state.Phase != Phase.Combat) return;
            if (_view.Selection.Remove(uid)) Sfx.Play("deselect");
            else
            {
                // The queue can't cost more than the actions left.
                var card = CardIn(uid);
                if (card == null) return;
                if (QueuedCost() + GameEngine.EffectiveCost(_state, card) > _state.Ap - _view.LandingCost) { Sfx.Play("denied"); return; }
                _view.Selection.Add(uid);
                // Each queued card a step higher, so the order is heard as well as seen.
                Sfx.Play("select", pitch: Mathf.Pow(2f, Mathf.Min(_view.Selection.Count - 1, 6) / 12f));
            }
            UpdateView();
        }

        int QueuedCost()
        {
            int sum = 0;
            foreach (int u in _view.Selection) { var c = CardIn(u); if (c != null) sum += GameEngine.EffectiveCost(_state, c); }
            return sum;
        }

        // Cards were just played: their previewed damage keeps its left edge and drains.
        void FreezePreview(List<int> uids, bool hold = false)
        {
            var enemy = _state.CurrentEnemy;
            if (enemy == null) return;
            uids = uids.FindAll(u => CardIn(u) != null);
            _ui.HpBar.Freeze(Mathf.Min(enemy.Hp, GameEngine.PreviewDamage(_state, uids)), hold);
        }

        public void OnDiscardSelected()
        {
            var uids = _view.Selection.FindAll(u => CardIn(u) != null && _ui.Drag.FindInHand(u) != null);
            if (_view.Busy || !GameEngine.CanDiscard(_state, uids.Count)) return;
            _board.Toss(uids.ConvertAll(u => _ui.Drag.Lift(_ui.Drag.FindInHand(u))));
            _view.Selection.Clear();
            _view.Zoom = -1;
            UpdateView(GameEngine.DiscardCards(_state, uids));
        }

        // The hovered card previews its damage on the enemy's health bar.
        public void OnHover(int uid)
        {
            if (_view.Hover == uid) return;
            _view.Hover = uid;
            _ui.RenderChrome(_state, _view);
        }

        // Left click (without dragging) enlarges a card; clicking it again shrinks it back.
        public void OnZoom(int uid)
        {
            _view.Zoom = _view.Zoom == uid ? -1 : uid;
            Sfx.Play(_view.Zoom >= 0 ? "zoom_in" : "zoom_out");
            UpdateView();
        }

        public void OnPlaySequence()
        {
            if (_view.Busy || _view.Selection.Count == 0) return;
            FreezePreview(new List<int>(_view.Selection), hold: true);
            StartCoroutine(PlaySequence());
        }

        IEnumerator PlaySequence()
        {
            _view.Busy = true;
            _view.Zoom = -1;
            _ui.App.AddToClassList("is-busy");
            UpdateView();
            foreach (int uid in new List<int>(_view.Selection))
            {
                if (_state.Phase != Phase.Combat) break;
                var card = CardIn(uid);
                var el = _ui.Drag.FindInHand(uid);
                if (card == null || el == null || !GameEngine.CanPlay(_state, card)) continue;
                // Fly from its hand slot to a spot near the screen center, keeping its order
                // number, then drop there and play on touchdown. Each card then goes to the
                // discard pile on its own timer.
                var ghost = _ui.Drag.Lift(el);
                yield return FlyToCenter(ghost);
                yield return _board.Place(ghost, () => UpdateView(GameEngine.PlayCard(_state, uid)));
                yield return Anim.Wait(T.SequenceBeatMs);
            }
            _view.Selection.Clear();
            _view.Busy = false;
            _ui.App.RemoveFromClassList("is-busy");
            _ui.HpBar.Release(); // the played preview clears once its last hits have landed
            UpdateView();
        }

        // A slightly randomized spot around the center of the screen (main.js sequenceSpot).
        IEnumerator FlyToCenter(Ghost ghost)
        {
            var app = _ui.App.layout;
            var size = new Vector2(ghost.El.style.width.value.value, ghost.El.style.height.value.value);
            float Jitter(float r) => UnityEngine.Random.Range(-r, r);
            float tx = app.width / 2f - size.x / 2f + Jitter(T.SequenceSpreadXPx);
            float ty = app.height * T.SequenceCenterYFrac - size.y / 2f + Jitter(T.SequenceSpreadYPx);
            Vector2 from = ghost.Pos;
            yield return Anim.Run(T.SequenceFlyMs, k =>
            {
                float e = Ease.Out.Evaluate(k);
                ghost.Move(Mathf.LerpUnclamped(from.x, tx, e), Mathf.LerpUnclamped(from.y, ty, e));
            });
        }

        public void OnEndRound()
        {
            if (_view.Busy || _state.Phase != Phase.Combat) return;
            // Unplayed cards go to the discard pile (unless this was the last turn).
            if (_state.Round < _state.Rules.RoundsPerWave)
            {
                var ghosts = new List<Ghost>();
                foreach (var c in _state.Hand)
                {
                    var el = _ui.Drag.FindInHand(c.Uid);
                    if (el != null) ghosts.Add(_ui.Drag.Lift(el));
                }
                _board.Toss(ghosts);
            }
            _view.Selection.Clear();
            _view.Zoom = -1;
            UpdateView(GameEngine.EndRound(_state));
        }

        public void OnContinue() => StartCoroutine(Continue());

        IEnumerator Continue()
        {
            _view.ShopMode = null;
            GameEngine.NextWave(_state);
            _view.Walking = true;
            _ui.SetWalking(true);
            UpdateView();
            yield return _field.WalkTo(_state.WaveIndex);
            _view.Walking = false;
            _ui.SetWalking(false);
        }

        public void OnSetActiveDeck(string deckId)
        {
            GameEngine.SetActiveDeck(_state, deckId);
            UpdateView();
        }

        public void OnEnterLocation(string id)
        {
            GameEngine.EnterLocation(_state, id);
            if (_state.Location == null) return;
            ResetField();
            _field.SetTheme(_state.Location.Theme, _state.Location.Backdrop);
            UpdateView();
        }

        // The map: a country's map, or the world map (null).
        public void OnShowCountry(string id)
        {
            GameEngine.ShowCountry(_state, id);
            UpdateView();
        }

        public void OnBuyUpgrade(string id)
        {
            Sfx.Play(GameEngine.BuyUpgrade(_state, id) ? "coins" : "denied");
            UpdateView();
        }

        public void OnReturnToMap()
        {
            StopAllCoroutines();
            _view.Busy = false;
            _ui.App.RemoveFromClassList("is-busy");
            GameEngine.ReturnToMap(_state);
            ResetField();
            UpdateView();
        }

        // Leave the current fight (from the settings menu). Two clicks, to avoid accidents.
        public void OnGiveUp()
        {
            if (!_ui.ConfirmGiveUp()) return;
            _ui.CloseSettings();
            OnReturnToMap();
        }

        // A new game after clearing everything: fresh map, decks and gems.
        public void OnRestart()
        {
            _state = GameEngine.CreateRun(_state.ActiveDeck);
            ResetField();
            UpdateView();
        }

        // Tokens spent: the coin sound, or the denied bump if the shop refused.
        static void Purchased(bool ok) => Sfx.Play(ok ? "coins" : "denied");

        public void OnBuyCard(int i) { Purchased(Shop.BuyCard(_state, i)); UpdateView(); }
        public void OnBuyRelic(int i) { Purchased(Shop.BuyRelic(_state, i)); UpdateView(); }

        public void OnShopAction(string action)
        {
            if (action == "reroll") Purchased(Shop.Reroll(_state));
            else _view.ShopMode = action == "cancel" ? null : action;
            UpdateView();
        }

        public void OnShopPickCard(int uid)
        {
            if (_view.ShopMode == "upgrade") Purchased(Shop.UpgradeCard(_state, uid));
            if (_view.ShopMode == "remove") Purchased(Shop.RemoveCard(_state, uid));
            _view.ShopMode = null;
            UpdateView();
        }

        void ResetField()
        {
            _view.Selection.Clear();
            _view.LandingCost = 0;
            _view.ShopMode = null;
            _view.Zoom = -1;
            _board.Reset();
            _field.Reset(0);
            if (_view.Walking)
            {
                _view.Walking = false;
                _ui.SetWalking(false);
            }
        }

        // ---------- View ----------

        void RefreshView()
        {
            _view.Pending = _board.Pending;
            // Hold the reward / loss panel until the board has cleared.
            _view.HoldOverlay = _view.Busy || _board.Active;
        }

        // Drop selected or zoomed cards that left the hand.
        void PruneSelection()
        {
            _view.Selection.RemoveAll(uid => CardIn(uid) == null);
            // Trim the queue's tail if the actions left no longer cover it.
            while (_view.Selection.Count > 0 && QueuedCost() > _state.Ap - _view.LandingCost) _view.Selection.RemoveAt(_view.Selection.Count - 1);
            if (_view.Zoom >= 0 && CardIn(_view.Zoom) == null) _view.Zoom = -1;
            if (_view.Hover >= 0 && CardIn(_view.Hover) == null) _view.Hover = -1;
        }

        void UpdateView(List<GameEvent> events = null)
        {
            Shop.Ensure(_state);
            if (!_view.Busy) PruneSelection();
            RefreshView();
            _field.Sync(_state);
            // Actions play their effects; plain refreshes (new wave, new location) just match the Combo.
            // Effects are scheduled before rendering, so the health bar knows hits are on the way.
            if (events != null && events.Count > 0) _ui.Animate(events, _state, _field);
            else _ui.SyncCombo(_state);
            // While a sequence fires, the hand keeps its layout (played cards leave empty
            // slots) so every queued card rises from where it sat.
            if (_view.Busy) _ui.RenderChrome(_state, _view);
            else _ui.Render(_state, _view);
        }
    }
}
