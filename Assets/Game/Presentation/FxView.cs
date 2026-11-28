// Card effects on the field (fx.js), drawn as vectors in one UI layer: arrow streaks,
// sword slashes, staff embers, lightning bolts and chain arcs, impact rings, and arrows
// stuck in the current enemy (they thunk in, and burn away when lightning arcs).
// Positions come from the unit standees each frame, in panel (CSS) pixels.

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
        const float ArrowFlightMs = 130f;

        // Where stuck arrows sit on the enemy: x from the body's center line and y from its
        // feet (fractions of its size), and the shaft angle in degrees (fx.js ARROW_SLOTS).
        static readonly Vector3[] Slots =
        {
            new Vector3(-0.06f, 0.62f, 14f), new Vector3(0.05f, 0.44f, 22f), new Vector3(-0.1f, 0.36f, 8f), new Vector3(0.08f, 0.72f, 18f),
            new Vector3(-0.02f, 0.52f, 26f), new Vector3(0.11f, 0.3f, 12f), new Vector3(-0.12f, 0.68f, 20f), new Vector3(0.02f, 0.26f, 16f),
        };

        static readonly Color Shaft = Pal.C("#6b5a45"), Fletch = Pal.C("#f0ece2"), Tip = Pal.C("#3a3f47");
        static readonly Color BoltCore = Pal.C("#eef4ff"), BoltGlow = Pal.C("#8fb8ff"), Ember = Pal.C("#f2a65a"), EmberHot = Pal.C("#ffe2a8");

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

        sealed class Slash : Effect
        {
            public Vector2 A, C, B;
            static Vector2 Q(Vector2 a, Vector2 c, Vector2 b, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
            public override void Draw(Painter2D p, float k)
            {
                float reveal = Mathf.Clamp01(Ease.CssEaseOut.Evaluate(Mathf.Clamp01(k / 0.55f)));
                float alpha = k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                for (int pass = 0; pass < 2; pass++)
                {
                    p.lineWidth = pass == 0 ? 11f : 5f;
                    p.strokeColor = new Color(1f, 1f, 1f, alpha * (pass == 0 ? 0.25f : 1f));
                    p.BeginPath();
                    p.MoveTo(A);
                    for (int i = 1; i <= 16; i++) p.LineTo(Q(A, C, B, reveal * i / 16f));
                    p.Stroke();
                }
            }
        }

        sealed class Embers : Effect
        {
            public Vector2 At;
            public Vector2[] Dirs;
            public float[] Dists, Durs;
            public override void Draw(Painter2D p, float k)
            {
                float elapsed = k * Dur;
                for (int i = 0; i < Dirs.Length; i++)
                {
                    float t = Mathf.Clamp01(elapsed / Durs[i]);
                    if (t >= 1f) continue;
                    float e = Ease.Out.Evaluate(t);
                    var pos = At + Dirs[i] * Dists[i] * e + new Vector2(0f, -Dists[i] * 0.3f * e);
                    float r = 4f * Mathf.Lerp(1f, 0.3f, t);
                    p.fillColor = Color.Lerp(EmberHot, Ember, t).WithAlpha(1f - t);
                    p.BeginPath(); p.Arc(pos, r + 2f, 0f, 360f); p.Fill();
                }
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

        sealed class Stuck
        {
            public int Slot;
            public float Born = -1f, Burn = -1f;
        }

        readonly List<Effect> _effects = new List<Effect>();
        readonly List<Stuck> _stuck = new List<Stuck>();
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

        public void SlashAt(BodyRect t)
        {
            var c = t.At(0.42f);
            float s = t.Size * 0.9f;
            Add(new Slash
            {
                A = new Vector2(c.x - s * 0.45f, c.y + s * 0.2f + J(s * 0.08f)),
                C = new Vector2(c.x - s * 0.05f, c.y - s * 0.35f),
                B = new Vector2(c.x + s * 0.45f, c.y - s * 0.25f + J(s * 0.08f)),
                Dur = Speed.T(240f),
            });
        }

        public void EmbersAt(BodyRect t, int count = 7)
        {
            var e = new Embers { At = t.At(0.42f), Dirs = new Vector2[count], Dists = new float[count], Durs = new float[count] };
            float longest = 0f;
            for (int i = 0; i < count; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                e.Dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                e.Dists[i] = t.Size * (0.18f + (float)_rng.NextDouble() * 0.22f);
                e.Durs[i] = Speed.T(320f + (float)_rng.NextDouble() * 120f);
                longest = Mathf.Max(longest, e.Durs[i]);
            }
            e.Dur = longest;
            Add(e);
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

        // Chain arc from the enemy to its k-th stuck arrow.
        public void ArcTo(BodyRect target, int k)
        {
            var live = _stuck.FindAll(s => s.Burn < 0f);
            var to = k < live.Count ? ArrowTip(target, live[k].Slot) : target.At(0.42f);
            BoltBetween(target.At(0.42f), to, 2f, 5, 0.18f, 160f);
        }

        public void ImpactAt(BodyRect t) => Add(new Impact { At = t.At(0.42f), Dur = Speed.T(220f) });

        void Add(Effect e)
        {
            e.Start = Anim.Now;
            _effects.Add(e);
            MarkDirtyRepaint();
        }

        // ---------- Stuck arrows ----------

        public int LiveArrows => _stuck.FindAll(s => s.Burn < 0f).Count;

        // Grow or shrink the stuck arrows; shrinking burns them away (animated).
        public void SetStuckArrows(int count, bool animate = true)
        {
            var live = _stuck.FindAll(s => s.Burn < 0f);
            if (count > live.Count)
            {
                for (int i = live.Count; i < count; i++)
                    _stuck.Add(new Stuck { Slot = i % Slots.Length, Born = animate ? Anim.Now : -1f });
            }
            else
            {
                for (int i = count; i < live.Count; i++)
                {
                    if (animate) live[i].Burn = Anim.Now;
                    else _stuck.Remove(live[i]);
                }
            }
            MarkDirtyRepaint();
        }

        static Vector2 ArrowTip(BodyRect b, int slot)
        {
            var s = Slots[slot];
            return new Vector2(b.Center.x + b.Size * s.x, b.Bottom - b.Size * s.y);
        }

        void DrawStuck(Painter2D p, BodyRect enemy)
        {
            if (!enemy.Valid) return;
            float now = Anim.Now, thunk = Speed.T(180f), burn = Speed.T(380f);
            _stuck.RemoveAll(s => s.Burn >= 0f && now - s.Burn > burn);
            foreach (var s in _stuck)
            {
                var slot = Slots[s.Slot];
                float ang = slot.z;
                var tip = ArrowTip(enemy, s.Slot);
                float len = enemy.Size * 0.36f;
                if (s.Born >= 0f && now - s.Born < thunk)
                {
                    float k = (now - s.Born) / thunk;
                    ang += 6f * Mathf.Sin(k * Mathf.PI);
                    tip.x -= 10f * (1f - k);
                }
                float rad = ang * Mathf.Deg2Rad;
                var back = new Vector2(-Mathf.Cos(rad), -Mathf.Sin(rad)); // toward the archer
                var tail = tip + back * len;
                float alpha = 1f;
                bool burning = s.Burn >= 0f;
                if (burning) alpha = 1f - (now - s.Burn) / burn;
                p.lineCap = LineCap.Round;
                if (burning)
                {
                    p.lineWidth = 7f;
                    p.strokeColor = BoltGlow.WithAlpha(0.45f * alpha);
                    p.BeginPath(); p.MoveTo(tip); p.LineTo(tail); p.Stroke();
                }
                p.lineWidth = 3f;
                p.strokeColor = (burning ? BoltCore : Shaft).WithAlpha(alpha);
                p.BeginPath(); p.MoveTo(tip); p.LineTo(tip + back * len * 0.76f); p.Stroke();
                p.strokeColor = (burning ? BoltCore : Fletch).WithAlpha(alpha);
                p.BeginPath(); p.MoveTo(tip + back * len * 0.78f); p.LineTo(tail); p.Stroke();
            }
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
            DrawStuck(p, Body("enemy"));
            foreach (var e in _effects)
            {
                float k = e.K;
                if (k < 0f || k >= 1f) continue;
                e.Draw(p, k);
            }
        }
    }
}
