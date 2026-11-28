// Played cards rest on the screen where they were put down, then go into
// the discard pile: dropped cards one by one, a sequence as one group (board.js).

using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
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

        public void Move(float x, float y)
        {
            Pos = new Vector2(x, y);
            El.style.translate = new Translate(x, y);
        }
    }

    [NoAutoStaticsCleanup] // static readonly easing tables only
    public sealed class Board
    {
        readonly MonoBehaviour _host;
        readonly VisualElement _boardLayer;
        readonly VisualElement _discardEl;
        readonly Action _onArrive, _onIdle;

        readonly List<Ghost> _cards = new List<Ghost>(); // on the table (settling or resting)
        int _resting;  // of those, how many have finished settling
        int _flying;   // on their way to the discard pile
        int _gen;      // bumps on reset so stale animations and timers do nothing

        static readonly Func<float, float> Fall = Ease.Fall.Evaluate;
        static readonly Func<float, float> CssEaseOut = Ease.CssEaseOut.Evaluate;

        public Board(MonoBehaviour host, VisualElement boardLayer, VisualElement discardEl, Action onArrive, Action onIdle)
        {
            _host = host; _boardLayer = boardLayer; _discardEl = discardEl; _onArrive = onArrive; _onIdle = onIdle;
        }

        public bool Active => _cards.Count > 0 || _flying > 0;

        // Cards already counted in the engine's discard pile but not arrived on screen.
        public int Pending => _resting + _flying;

        // Put a ghost down. rise > 0 first lifts it that many pixels straight up.
        // hold: true gives the card its own timer into the discard pile; false leaves
        // it resting until SweepLater() is called (a sequence sweeps as one group).
        public IEnumerator Place(Ghost ghost, float rise = 0f, bool hold = true)
        {
            int myGen = _gen;
            _cards.Add(ghost);
            float x = ghost.Pos.x, y = ghost.Pos.y;

            if (rise > 0f)
            {
                float y0 = y;
                yield return Anim.Run(T.RiseMs, k => ghost.Move(x, Mathf.LerpUnclamped(y0, y0 - rise, Ease.Out.Evaluate(k))));
                y -= rise;
                if (myGen != _gen) yield break; // reset meanwhile: the ghost is gone
            }

            // Falls onto the table, slightly overshoots, and bounces back a touch.
            // It now sits under the overlay, and its shadow tightens as it touches down.
            _boardLayer.Add(ghost.El);
            ghost.El.AddToClassList("is-on-board");
            float[] offsets = { 0f, 0.6f, 1f };
            float[] ys = { y, y + T.SettlePx + T.SettleBouncePx, y + T.SettlePx };
            var easings = new[] { Fall, CssEaseOut };
            yield return Anim.Run(T.SettleMs, k => ghost.Move(x, Anim.Keys(k, offsets, ys, easings)));

            if (myGen != _gen) yield break;
            _resting += 1;
            if (hold) SweepLater(new List<Ghost> { ghost });
        }

        // Sweep these cards into the discard pile after the hold time.
        public void SweepLater(List<Ghost> batch)
        {
            int myGen = _gen;
            _host.StartCoroutine(After(T.HoldMs, () => { if (myGen == _gen) Sweep(batch); }));
        }

        static IEnumerator After(float ms, Action fn)
        {
            yield return Anim.Wait(ms);
            fn();
        }

        void Sweep(List<Ghost> batch)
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
                _host.StartCoroutine(Fly(g, tx, ty, i, myGen));
            }
        }

        IEnumerator Fly(Ghost g, float tx, float ty, int index, int myGen)
        {
            float x = g.Pos.x, y = g.Pos.y;
            float w = g.El.layout.width, h = g.El.layout.height;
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
