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
            _state = Application.isPlaying ? GameEngine.CreateGame() : GameEngine.CreateGame(seed: 1);
            _view.Picking = Application.isPlaying; // a run starts at the deck picker
            _field = new FieldView(fieldCamera, transform);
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
        int CostOf(int uid) => GameEngine.EffectiveCost(_state, CardIn(uid));

        // Called by a drag release outside the hand. Returns false to send the card home.
        public bool OnDrop(int uid, Ghost ghost)
        {
            var card = CardIn(uid);
            if (_view.Busy || card == null || !GameEngine.CanPlay(_state, card)) return false;
            int cost = GameEngine.EffectiveCost(_state, card);
            if (_state.Ap - _view.LandingCost < cost) return false;
            _view.LandingCost += cost;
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

        public void OnToggleSelect(int uid)
        {
            if (_view.Busy || _state.Phase != Phase.Combat) return;
            int i = _view.Selection.IndexOf(uid);
            if (i >= 0)
            {
                _view.Selection.RemoveAt(i);
            }
            else
            {
                int queued = 0;
                foreach (var u in _view.Selection) queued += CostOf(u);
                if (queued + CostOf(uid) > _state.Ap - _view.LandingCost) return;
                _view.Selection.Add(uid);
            }
            UpdateView();
        }

        public void OnPlaySequence()
        {
            if (_view.Busy || _view.Selection.Count == 0) return;
            StartCoroutine(PlaySequence());
        }

        IEnumerator PlaySequence()
        {
            _view.Busy = true;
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
            if (_view.Busy) return;
            UpdateView(GameEngine.EndRound(_state));
        }

        public void OnContinue() => StartCoroutine(Continue());

        IEnumerator Continue()
        {
            GameEngine.NextWave(_state);
            _view.Walking = true;
            _ui.SetWalking(true);
            UpdateView();
            yield return _field.WalkTo(_state.WaveIndex);
            _view.Walking = false;
            _ui.SetWalking(false);
        }

        public void OnPickDeck(string deckId)
        {
            _state = GameEngine.CreateGame(deckId);
            _view.Picking = false;
            ResetRun();
        }

        // Restart opens the deck picker again.
        public void OnRestart()
        {
            _view.Picking = true;
            ResetRun();
        }

        void ResetRun()
        {
            _view.Selection.Clear();
            _view.LandingCost = 0;
            _board.Reset();
            _field.Reset(0);
            if (_view.Walking)
            {
                _view.Walking = false;
                _ui.SetWalking(false);
            }
            UpdateView();
        }

        // ---------- View ----------

        void RefreshView()
        {
            _view.Pending = _board.Pending;
            // Hold the reward / loss panel until the board has cleared.
            _view.HoldOverlay = !_view.Picking && (_view.Busy || _board.Active);
        }

        // Drop queued cards that left the hand, and trim the tail if AP no longer covers it.
        void PruneSelection()
        {
            _view.Selection.RemoveAll(uid => CardIn(uid) == null);
            int budget = _state.Ap - _view.LandingCost;
            while (true)
            {
                int sum = 0;
                foreach (var u in _view.Selection) sum += CostOf(u);
                if (sum <= budget || _view.Selection.Count == 0) break;
                _view.Selection.RemoveAt(_view.Selection.Count - 1);
            }
        }

        void UpdateView(List<GameEvent> events = null)
        {
            if (!_view.Busy) PruneSelection();
            RefreshView();
            // While a sequence fires, the hand keeps its layout (played cards leave empty
            // slots) so every queued card rises from where it sat.
            if (_view.Busy) _ui.RenderChrome(_state, _view);
            else _ui.Render(_state, _view);
            _field.Sync(_state);
            _ui.Animate(events, _state, _field);
        }
    }
}
