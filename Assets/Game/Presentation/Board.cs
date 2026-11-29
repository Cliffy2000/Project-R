// Played cards rest on the screen where they were put down, then each goes into
// the discard pile on its own timer (board.js; sequences no longer sweep as a group).

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    // A floating copy of a hand card. Pos is its top-left corner in panel pixels.
    public sealed class Ghost
    {
        public VisualElement El;
        public int Uid;
        public Vector2 Pos;
        public Vector2 Velocity; // px/s at release (drag), carried into the drop
        public bool Released;    // played or thrown: no longer holds its hand slot open

        public void Move(float x, float y)
        {
            Pos = new Vector2(x, y);
            El.style.translate = new Translate(x, y);
        }
    }

    public sealed class Board
    {
        readonly MonoBehaviour _host;
        readonly VisualElement _boardLayer;
        readonly VisualElement _discardEl;
        readonly Action _onArrive, _onIdle;

        readonly List<Ghost> _cards = new List<Ghost>(); // on the table (settling or resting)
        int _resting;  // of those, how many have touched down (and been played)
        int _flying;   // on their way to the discard pile
        int _gen;      // bumps on reset so stale animations and timers do nothing

        public Board(MonoBehaviour host, VisualElement boardLayer, VisualElement discardEl, Action onArrive, Action onIdle)
        {
            _host = host; _boardLayer = boardLayer; _discardEl = discardEl; _onArrive = onArrive; _onIdle = onIdle;
        }

        public bool Active => _cards.Count > 0 || _flying > 0;

        // Cards already counted in the engine's discard pile but not arrived on screen.
        public int Pending => _resting + _flying;

        // Put a ghost down where it is: it falls onto the table under gravity (keeping any
        // release velocity), bounces and settles. On touchdown it sits under the overlay,
        // its shadow tightens, onTouchdown runs (the card is played) and its own timer to
        // the discard pile starts.
        public IEnumerator Place(Ghost ghost, Action onTouchdown = null)
        {
            int myGen = _gen;
            _cards.Add(ghost);
            float x = ghost.Pos.x, y0 = ghost.Pos.y;
            _boardLayer.Add(ghost.El);

            var sim = new DropPhysics(ghost.Velocity.y);
            float last = Anim.Now;
            while (!sim.Settled)
            {
                yield return null;
                if (myGen != _gen || !_cards.Contains(ghost)) yield break; // reset or swept meanwhile
                float now = Anim.Now;
                bool touchdown = sim.Advance((now - last) / Mathf.Max(Speed.Factor, 1e-4f));
                last = now;
                ghost.Move(x, y0 + sim.Y);
                if (touchdown)
                {
                    ghost.El.AddToClassList("is-on-board"); // shadow tightens as it touches down
                    ghost.Released = true; ghost.El.AddToClassList("is-released"); // a later copy of this card in the hand (after a reshuffle) must show
                    _resting += 1;
                    SweepLater(new List<Ghost> { ghost });
                    onTouchdown?.Invoke();
                }
            }
        }

        // Sweep these cards into the discard pile after the hold time.
        public void SweepLater(List<Ghost> batch)
        {
            int myGen = _gen;
            _host.StartCoroutine(After(T.HoldMs, () => { if (myGen == _gen) Sweep(batch, 0.5f); }));
        }

        static IEnumerator After(float ms, Action fn)
        {
            yield return Anim.Wait(ms);
            fn();
        }

        // Send cards straight into the discard pile (discards, end of turn).
        public void Toss(List<Ghost> batch)
        {
            if (batch.Count == 0) return;
            foreach (var g in batch) { g.Released = true; g.El.AddToClassList("is-released"); if (g.El.parent != _boardLayer) _boardLayer.Add(g.El); }
            _cards.AddRange(batch);
            _resting += batch.Count;
            Sweep(batch);
        }

        // volume: a played card drifting to the pile is quieter than a card thrown away.
        void Sweep(List<Ghost> batch, float volume = 1f)
        {
            int myGen = _gen;
            _cards.RemoveAll(batch.Contains);
            _resting -= batch.Count;
            var target = _discardEl.worldBound;
            float tx = target.center.x, ty = target.center.y;

            for (int i = 0; i < batch.Count; i++)
            {
                var g = batch[i];
                _flying += 1;
                Sfx.Play("card_toss", volume: volume, delayMs: i * T.SweepStaggerMs * Speed.Factor, vary: 0.05f);
                _host.StartCoroutine(Fly(g, tx, ty, i, myGen));
            }
        }

        IEnumerator Fly(Ghost g, float tx, float ty, int index, int myGen)
        {
            float x = g.Pos.x, y = g.Pos.y;
            // A ghost lifted this frame has no layout yet; its size is set inline.
            float w = g.El.layout.width, h = g.El.layout.height;
            if (float.IsNaN(w) || w <= 0f) { w = g.El.style.width.value.value; h = g.El.style.height.value.value; }
            float toX = tx - w / 2f, toY = ty - h / 2f;
            yield return Anim.Run(T.SweepMs, k =>
            {
                float e = Ease.In.Evaluate(k);
                g.El.style.translate = new Translate(Mathf.LerpUnclamped(x, toX, e), Mathf.LerpUnclamped(y, toY, e));
                float s = Mathf.LerpUnclamped(1f, T.SweepScale, e);
                g.El.style.scale = new Scale(new Vector2(s, s));
                g.El.style.opacity = Mathf.LerpUnclamped(1f, T.SweepOpacity, e);
            }, index * T.SweepStaggerMs);

            g.El.RemoveFromHierarchy();
            if (myGen != _gen) yield break;
            _flying -= 1;
            _onArrive();
            if (!Active) _onIdle();
        }

        public void Reset()
        {
            _gen += 1;
            foreach (var g in _cards) g.El.RemoveFromHierarchy();
            _cards.Clear();
            _resting = 0;
            _flying = 0;
        }
    }
}
