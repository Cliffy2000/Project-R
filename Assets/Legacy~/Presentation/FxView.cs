// Card effects on the field (fx.js), drawn as vectors in one UI layer: arrow streaks,
// lightning bolts and impact rings. Positions come from the unit standees each frame,
// in panel (CSS) pixels.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    // Where a standee's body sits on screen, in panel pixels.
    public struct BodyRect
    {
        public Vector2 Center; // body center
        public float Bottom;   // feet line
        public float Size;     // body height
        public float Width => Size * 0.54f;
        public float Top => Bottom - Size;
        public float Left => Center.x - Width / 2f;
        // A point on the body: fy from top (0) to bottom (1), fx from left (0) to right (1).
        public Vector2 At(float fy, float fx = 0.5f) => new Vector2(Left + Width * fx, Top + Size * fy);
        public bool Valid => Size > 0f;
    }

    public sealed class FxView : VisualElement
    {
        public const float ArrowFlightMs = 264f;

        static readonly Color Shaft = Pal.C("#6b5a45"), Fletch = Pal.C("#f0ece2"), Tip = Pal.C("#3a3f47");
        static readonly Color BoltCore = Pal.C("#eef4ff"), BoltGlow = Pal.C("#8fb8ff");

        abstract class Effect
        {
            public float Start, Dur;
            public float K => Dur <= 0f ? 1f : (Anim.Now - Start) / Dur;
            public abstract void Draw(Painter2D p, float k);
        }

        sealed class ArrowShot : Effect
        {
            public Vector2 From, To;
            public override void Draw(Painter2D p, float k)
            {
                var head = Vector2.Lerp(From, To, k);
                var dir = (To - From).normalized;
                var tail = head - dir * 46f;
                p.lineWidth = 3f;
                p.lineCap = LineCap.Round;
                p.strokeColor = Fletch;
                p.BeginPath(); p.MoveTo(tail + dir * 12f); p.LineTo(head - dir * 10f); p.Stroke();
                p.strokeColor = Tip;
                p.BeginPath(); p.MoveTo(head - dir * 10f); p.LineTo(head); p.Stroke();
            }
        }

        sealed class Bolt : Effect
        {
            public Vector2[] Points;
            public float Width;
            public override void Draw(Painter2D p, float k)
            {
                // Flicker: 1 -> 0.35 (30%) -> 1 (50%) -> 0.
                float a = k < 0.3f ? Mathf.Lerp(1f, 0.35f, k / 0.3f) : k < 0.5f ? Mathf.Lerp(0.35f, 1f, (k - 0.3f) / 0.2f) : Mathf.Lerp(1f, 0f, (k - 0.5f) / 0.5f);
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                for (int pass = 0; pass < 2; pass++)
                {
                    p.lineWidth = pass == 0 ? Width * 3.2f : Width;
                    p.strokeColor = pass == 0 ? BoltGlow.WithAlpha(0.35f * a) : BoltCore.WithAlpha(a);
                    p.BeginPath();
                    p.MoveTo(Points[0]);
                    for (int i = 1; i < Points.Length; i++) p.LineTo(Points[i]);
                    p.Stroke();
                }
            }
        }

        sealed class Impact : Effect
        {
            public Vector2 At;
            public override void Draw(Painter2D p, float k)
            {
                float e = Ease.CssEaseOut.Evaluate(k);
                p.lineWidth = 3f;
                p.strokeColor = new Color(1f, 1f, 1f, 0.9f * (1f - e));
                p.BeginPath(); p.Arc(At, 22f * Mathf.Lerp(0.3f, 1f, e), 0f, 360f); p.Stroke();
            }
        }

        readonly List<Effect> _effects = new List<Effect>();
        readonly System.Random _rng = new System.Random();

        // Supplied by GameUI each frame: body rects of the elf, the mage and the current enemy.
        public Func<string, BodyRect> Body = _ => default;

        public FxView()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("layer");
            generateVisualContent += Draw;
        }

        float J(float r) => (float)(_rng.NextDouble() * 2.0 - 1.0) * r;

        // ---------- Attack visuals ----------

        public void ArrowAt(BodyRect target)
        {
            var elf = Body("elf");
            if (!elf.Valid || !target.Valid) return;
            var from = elf.At(0.35f, 0.7f);
            var to = target.At(0.42f) + new Vector2(J(target.Size * 0.08f), J(target.Size * 0.15f));
            Add(new ArrowShot { From = from, To = to, Dur = Speed.T(ArrowFlightMs) });
        }

        public void BoltBetween(Vector2 from, Vector2 to, float width = 3f, int segments = 8, float spread = 0.12f, float ms = 200f)
        {
            var d = to - from;
            float len = d.magnitude;
            if (len < 1f) return;
            var n = new Vector2(-d.y, d.x) / len;
            var pts = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float f = (float)i / segments;
                float off = i == 0 || i == segments ? 0f : J(len * spread);
                pts[i] = from + d * f + n * off;
            }
            Add(new Bolt { Points = pts, Width = width, Dur = Speed.T(ms) });
        }

        public void BoltAt(BodyRect target, bool hit)
        {
            var mage = Body("mage");
            if (!mage.Valid || !target.Valid) return;
            BoltBetween(mage.At(0.3f, 0.6f), target.At(0.42f), hit ? 3f : 5f);
        }

        public void ImpactAt(BodyRect t) => Add(new Impact { At = t.At(0.42f), Dur = Speed.T(220f) });

        // Thunder: a heavy bolt from the top of the screen onto the target, and a fainter
        // branch beside it (the pale flash over everything is GameUI.SkyFlash).
        public void SkyStrike(BodyRect target)
        {
            if (!target.Valid) return;
            var to = target.At(0.42f);
            var top = new Vector2(to.x + J(40f), -10f);
            BoltBetween(top, to, 5f, 12, 0.06f, 260f);
            BoltBetween(new Vector2(top.x + J(60f), -10f), new Vector2(to.x + J(30f), to.y - target.Size * 0.6f), 2f, 9, 0.08f, 180f);
        }

        void Add(Effect e)
        {
            e.Start = Anim.Now;
            _effects.Add(e);
            MarkDirtyRepaint();
        }

        // ---------- Frame ----------

        public void Tick()
        {
            _effects.RemoveAll(e => e.K >= 1f);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            foreach (var e in _effects)
            {
                float k = e.K;
                if (k < 0f || k >= 1f) continue;
                e.Draw(p, k);
            }
        }
    }
}
