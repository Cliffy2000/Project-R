// Card lifting and pointer drag (drag.js). A floating copy ("ghost") leaves the hand,
// while the original stays as an empty slot until the card resolves.

using System;
using System.Collections;
using AdvDeck.Core;
using UnityEngine;
using UnityEngine.UIElements;
using T = AdvDeck.Core.GameConfig.Timing;
using D = AdvDeck.Core.GameConfig.Drop;

namespace AdvDeck.Presentation
{
    public sealed class Drag
    {
        readonly MonoBehaviour _host;
        readonly VisualElement _app, _dragLayer, _hand;

        // The press in progress (one pointer at a time, like the prototype's window listeners).
        sealed class Press
        {
            public int PointerId;
            public VisualElement El;
            public Card Card;
            public Vector2 Start, Off;
            public Rect Rect;
            public Ghost Ghost;
            public Func<Vector2, bool> CanDrop;
            public Func<Ghost, Vector2, bool> OnDrop;
            public Action OnClick;
            public Action<Vector2?> OnMove;
            public bool CanDrag;
            // Recent pointer samples (time, position) for the release velocity.
            public readonly System.Collections.Generic.List<(float t, Vector2 p)> Samples = new System.Collections.Generic.List<(float, Vector2)>();
        }

        Press _press;

        public Drag(MonoBehaviour host, VisualElement app, VisualElement dragLayer, VisualElement hand)
        {
            _host = host; _app = app; _dragLayer = dragLayer; _hand = hand;
            _app.RegisterCallback<PointerMoveEvent>(OnMove);
            _app.RegisterCallback<PointerUpEvent>(e => { if (e.button == 0) End(e.pointerId, e.position, true); });
            _app.RegisterCallback<PointerCancelEvent>(e => End(e.pointerId, e.position, false));
            _app.RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId, Vector2.zero, false));
        }

        public bool Pressing => _press != null;

        // Make a ghost of a hand card at its current spot on screen.
        public Ghost Lift(VisualElement el)
        {
            // A normal-size card centered where this one is drawn (the slot may be drawn
            // scaled, e.g. shrunk while another card is zoomed).
            var r = el.worldBound;
            var info = (CardInfo)el.userData;
            var ghost = new Ghost { El = CardView.Build(info, true), Uid = info.Uid };
            float w = el.layout.width, h = el.layout.height;
            if (float.IsNaN(w) || w <= 0f) { w = r.width; h = r.height; }
            ghost.El.style.width = w;
            ghost.El.style.height = h;
            ghost.Move(r.center.x - w / 2f, r.center.y - h / 2f);
            _dragLayer.Add(ghost.El);
            el.AddToClassList("is-lifted");
            return ghost;
        }

        // A press that doesn't move is a click (onClick). A drag makes a ghost that follows the
        // pointer (onMove(pos) while dragging, onMove(null) at the end); on release,
        // onDrop(ghost, pos) returns true if it took the card, otherwise the card flies home.
        // canDrag false allows clicks only. The grab offset is kept inside the card, so a press
        // on a zoomed copy still holds the card by a sensible spot.
        public void Begin(PointerDownEvent e, VisualElement el, Card card, Func<Vector2, bool> canDrop,
            Func<Ghost, Vector2, bool> onDrop, Action onClick = null, Action<Vector2?> onMove = null, bool canDrag = true)
        {
            if (e.button != 0 || _press != null) return;
            // The ghost is a normal-size card centered on the slot (its home if it flies back);
            // the grab point is where the press fell on the pressed element (the slot, or the
            // zoomed copy over it), scaled onto that card.
            var slot = el.worldBound;
            float w = el.layout.width, h = el.layout.height;
            if (float.IsNaN(w) || w <= 0f) { w = slot.width; h = slot.height; }
            var rect = new Rect(slot.center.x - w / 2f, slot.center.y - h / 2f, w, h);
            var pressed = (e.currentTarget as VisualElement)?.worldBound ?? slot;
            Vector2 f = new Vector2(Mathf.InverseLerp(pressed.xMin, pressed.xMax, e.position.x), Mathf.InverseLerp(pressed.yMin, pressed.yMax, e.position.y));
            Vector2 off = new Vector2(f.x * w, f.y * h);
            _press = new Press
            {
                PointerId = e.pointerId, El = el, Card = card,
                Start = e.position, Off = off, Rect = rect,
                CanDrop = canDrop, OnDrop = onDrop, OnClick = onClick, OnMove = onMove, CanDrag = canDrag,
            };
            _app.CapturePointer(e.pointerId);
        }

        void OnMove(PointerMoveEvent e)
        {
            var p = _press;
            if (p == null || e.pointerId != p.PointerId) return;
            Vector2 pos = e.position;
            float now = Anim.Now;
            p.Samples.Add((now, pos));
            while (p.Samples.Count > 2 && now - p.Samples[0].t > D.VelocityWindowSec) p.Samples.RemoveAt(0);
            if (p.Ghost == null)
            {
                if (!p.CanDrag || Vector2.Distance(pos, p.Start) < T.DragThresholdPx) return;
                p.Ghost = Lift(p.El);
                _app.AddToClassList("is-dragging");
            }
            p.Ghost.Move(pos.x - p.Off.x, pos.y - p.Off.y);
            p.OnMove?.Invoke(pos);
        }

        void End(int pointerId, Vector2 pos, bool released)
        {
            var p = _press;
            if (p == null || pointerId != p.PointerId) return;
            _press = null;
            if (_app.HasPointerCapture(pointerId)) _app.ReleasePointer(pointerId);
            _app.RemoveFromClassList("is-dragging");
            p.OnMove?.Invoke(null);
            if (p.Ghost == null)
            {
                if (released) p.OnClick?.Invoke();
                return;
            }

            var g = p.Ghost;
            g.Velocity = ReleaseVelocity(p);
            if (released && p.CanDrop(pos) && p.OnDrop(g, pos)) return;

            // Released over the hand: fly back into it.
            g.El.AddToClassList("is-returning");
            _host.StartCoroutine(FlyHome(g, p));
        }

        // How fast the pointer was moving when it let go (px/s); zero if it had stopped.
        static Vector2 ReleaseVelocity(Press p)
        {
            var s = p.Samples;
            if (s.Count < 2 || Anim.Now - s[s.Count - 1].t > D.VelocityWindowSec) return Vector2.zero;
            float dt = s[s.Count - 1].t - s[0].t;
            return dt > 1e-4f ? (s[s.Count - 1].p - s[0].p) / dt : Vector2.zero;
        }

        IEnumerator FlyHome(Ghost g, Press p)
        {
            Vector2 from = g.Pos, to = p.Rect.min;
            float removeAt = Anim.Now + Speed.T(T.ReturnMs);
            yield return Anim.Run(T.ReturnTransitionMs, k =>
            {
                float e = Ease.Out.Evaluate(k);
                g.Move(Mathf.LerpUnclamped(from.x, to.x, e), Mathf.LerpUnclamped(from.y, to.y, e));
            });
            while (Anim.Now < removeAt) yield return null;
            g.El.RemoveFromHierarchy();
            // The hand may have re-rendered meanwhile, so find the current element.
            var current = FindInHand(g.Uid);
            (current ?? p.El).RemoveFromClassList("is-lifted");
        }

        public VisualElement FindInHand(int uid)
        {
            foreach (var child in _hand.Children())
                if (CardView.UidOf(child) == uid) return child;
            return null;
        }
    }
}
