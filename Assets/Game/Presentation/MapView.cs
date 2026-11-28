// World map (map.js): a vector landmass with a small node per location and a label plate
// beside it. Hovering shows details; clicking an open, uncleared node enters it. Drawn in
// a 1600 x 900 map space scaled to cover the screen (SVG "xMidYMid slice").

using System;
using System.Collections.Generic;
using AdvDeck.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public sealed class MapView
    {
        const float MapW = 1600f, MapH = 900f;
        static readonly Color Sea = Pal.C("#8da7b3"), Land = Pal.C("#b8c4a1"), Coast = new Color(1f, 1f, 1f, 0.4f);
        const string DefaultGround = "#86996f";

        // Main continent plus a few islands, as cubic bezier paths (map.js LAND).
        static readonly float[][] LandPaths =
        {
            new float[] { 90,520, 60,380,150,230,300,190, 430,150,520,90,700,110, 860,128,960,70,1120,100, 1260,125,1380,170,1470,250,
                1560,330,1540,450,1500,540, 1460,640,1530,760,1420,830, 1290,905,1100,860,960,850, 820,842,700,890,540,860,
                380,830,260,860,170,770, 100,700,110,620,90,520 },
            new float[] { 1430,110, 1480,70,1560,90,1570,140, 1580,190,1520,215,1475,195, 1430,175,1395,140,1430,110 },
            new float[] { 60,180, 80,130,150,120,175,160, 195,195,160,240,115,236, 75,232,45,215,60,180 },
            new float[] { 1240,880, 1260,850,1330,850,1345,880, 1355,900,1300,915,1265,905, 1240,880 },
        };

        readonly VisualElement _layer, _canvas, _nodes, _card, _title;
        readonly Label _sub;
        readonly IHandlers _handlers;
        GameState _state;
        string _key = "";
        float _scale = 1f;
        Vector2 _offset;

        public MapView(VisualElement layer, IHandlers handlers)
        {
            _layer = layer;
            _handlers = handlers;
            _canvas = new VisualElement { pickingMode = PickingMode.Ignore };
            _canvas.AddToClassList("layer");
            _canvas.generateVisualContent += DrawCanvas;
            _nodes = new VisualElement { pickingMode = PickingMode.Ignore };
            _nodes.AddToClassList("layer");

            _title = new VisualElement { pickingMode = PickingMode.Ignore };
            _title.AddToClassList("map__title");
            _title.AddToClassList("panel-glass");
            var eyebrow = new Label("WORLD MAP") { pickingMode = PickingMode.Ignore };
            eyebrow.AddToClassList("panel__eyebrow");
            eyebrow.AddToClassList("w-600");
            _sub = new Label { pickingMode = PickingMode.Ignore };
            _sub.AddToClassList("map__sub");
            _title.Add(eyebrow);
            _title.Add(_sub);

            _card = new VisualElement { pickingMode = PickingMode.Ignore };
            _card.AddToClassList("map-card");
            _card.AddToClassList("panel-glass");
            _card.style.display = DisplayStyle.None;

            _layer.Add(_canvas);
            _layer.Add(_nodes);
            _layer.Add(_title);
            _layer.Add(_card);
            _layer.RegisterCallback<GeometryChangedEvent>(_ => Layout());
        }

        // ---------- Coordinates ----------

        void Layout()
        {
            var r = _layer.layout;
            if (float.IsNaN(r.width) || r.width <= 0f) return;
            _scale = Mathf.Max(r.width / MapW, r.height / MapH);
            _offset = new Vector2((r.width - MapW * _scale) / 2f, (r.height - MapH * _scale) / 2f);
            _canvas.MarkDirtyRepaint();
            PlaceNodes();
        }

        Vector2 M(float x, float y) => _offset + new Vector2(x, y) * _scale;

        // ---------- Painting ----------

        void DrawCanvas(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var r = _layer.layout;
            p.fillColor = Sea;
            p.BeginPath();
            p.MoveTo(Vector2.zero); p.LineTo(new Vector2(r.width, 0f)); p.LineTo(new Vector2(r.width, r.height)); p.LineTo(new Vector2(0f, r.height));
            p.ClosePath();
            p.Fill();

            foreach (var path in LandPaths) { TraceLand(p, path); p.fillColor = Land; p.Fill(); }

            // Each location's region: soft blobs in its ground color (stacked ellipses stand in for the SVG blur).
            foreach (var loc in Locations.All)
            {
                var c = Pal.C(ThemeString(loc, "groundNear") ?? DefaultGround);
                for (int i = 0; i < 9; i++)
                {
                    float f = 1.35f - i * 0.11f;
                    p.fillColor = c.WithAlpha(0.11f);
                    Ellipse(p, loc.X, loc.Y, 260f * f, 180f * f);
                    p.Fill();
                }
            }

            // Repaint the sea over anything that spilled past the coast (the SVG clips instead).
            p.fillColor = Sea;
            p.BeginPath();
            p.MoveTo(Vector2.zero); p.LineTo(new Vector2(r.width, 0f)); p.LineTo(new Vector2(r.width, r.height)); p.LineTo(new Vector2(0f, r.height));
            p.ClosePath();
            foreach (var path in LandPaths) TraceLand(p, path, begin: false);
            p.Fill(FillRule.OddEven);

            foreach (var path in LandPaths)
            {
                TraceLand(p, path);
                p.strokeColor = Coast;
                p.lineWidth = 6f * _scale;
                p.Stroke();
            }

            foreach (var loc in Locations.All) DrawLandmarks(p, loc);
        }

        void TraceLand(Painter2D p, float[] d, bool begin = true)
        {
            if (begin) p.BeginPath();
            p.MoveTo(M(d[0], d[1]));
            for (int i = 2; i + 5 < d.Length; i += 6)
                p.BezierCurveTo(M(d[i], d[i + 1]), M(d[i + 2], d[i + 3]), M(d[i + 4], d[i + 5]));
            p.ClosePath();
        }

        void Ellipse(Painter2D p, float cx, float cy, float rx, float ry)
        {
            p.BeginPath();
            for (int i = 0; i <= 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                var pt = M(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.ClosePath();
        }

        static string ThemeString(LocationDef loc, string key) => loc.Theme.TryGetValue(key, out var v) ? v as string : null;

        void Tri(Painter2D p, LocationDef loc, float dx, float dy, float w, float h, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(M(loc.X + dx, loc.Y + dy - h));
            p.LineTo(M(loc.X + dx + w / 2f, loc.Y + dy));
            p.LineTo(M(loc.X + dx - w / 2f, loc.Y + dy));
            p.ClosePath();
            p.Fill();
        }

        // Small landmarks around each location, in its own colors (map.js landmarks).
        void DrawLandmarks(Painter2D p, LocationDef loc)
        {
            Color T(string key, string fallback) => Pal.C(ThemeString(loc, key) ?? fallback);
            switch (loc.Id)
            {
                case "meadow":
                    p.strokeColor = Pal.C("#7f9568");
                    p.lineWidth = 4f * _scale;
                    p.lineCap = LineCap.Round;
                    foreach (var (dx, dy) in new[] { (-120f, -40f), (60f, -80f), (-60f, 70f), (120f, 50f), (-170f, 30f), (10f, 110f) })
                    {
                        float x = loc.X + dx, y = loc.Y + dy, w = 22f;
                        p.BeginPath();
                        p.MoveTo(M(x - w, y));
                        p.QuadraticCurveTo(M(x, y - w * 0.8f), M(x + w, y));
                        p.Stroke();
                    }
                    break;
                case "pinewood":
                {
                    var tree = T("treeColor", "#3b5545");
                    var spots = new[] { (-130f, -40f), (-100f, -70f), (-70f, -30f), (70f, -80f), (100f, -50f), (130f, -75f), (60f, 70f), (-110f, 60f), (150f, 20f), (-150f, 10f) };
                    for (int i = 0; i < spots.Length; i++) Tri(p, loc, spots[i].Item1, spots[i].Item2, 22f, 34f + (i % 3) * 6f, tree);
                    break;
                }
                case "dunes":
                {
                    var c = T("hillNear", "#c6a06c");
                    foreach (var (dx, dy) in new[] { (-130f, -40f), (90f, -60f), (-70f, 70f), (130f, 50f), (10f, 110f) })
                    {
                        float x = loc.X + dx, y = loc.Y + dy;
                        p.fillColor = c;
                        p.BeginPath();
                        p.MoveTo(M(x - 55f, y));
                        p.QuadraticCurveTo(M(x - 10f, y - 30f), M(x + 55f, y));
                        p.ClosePath();
                        p.Fill();
                    }
                    break;
                }
                case "frost":
                case "keep":
                {
                    var hill = T("hillMid", "#8fa4b5");
                    var snow = ThemeString(loc, "snow");
                    foreach (var (dx, dy, w, h) in new[] { (-120f, -30f, 80f, 80f), (-20f, -80f, 100f, 100f), (100f, -40f, 70f, 70f), (150f, 40f, 60f, 60f) })
                    {
                        Tri(p, loc, dx, dy, w, h, hill);
                        if (snow != null) Tri(p, loc, dx, dy - h * 0.62f, w * 0.38f, h * 0.38f, Pal.C(snow));
                    }
                    if (loc.Id == "keep")
                    {
                        var tree = T("treeColor", "#2f3040");
                        Tri(p, loc, 40f, 70f, 26f, 40f, tree);
                        Tri(p, loc, 70f, 75f, 22f, 34f, tree);
                    }
                    break;
                }
                case "ember":
                {
                    // Two dark peaks and a volcano: flat crater, lava glow, streaks down the slope, smoke.
                    var rock = T("hillNear", "#4a3b3a");
                    var lava = Pal.C("#e07a45");
                    float x = loc.X, y = loc.Y;
                    Tri(p, loc, -110f, -25f, 70f, 70f, rock);
                    Tri(p, loc, 110f, -10f, 60f, 60f, rock);
                    p.fillColor = rock;
                    p.BeginPath();
                    p.MoveTo(M(x - 58f, y - 60f)); p.LineTo(M(x - 13f, y - 150f)); p.LineTo(M(x + 13f, y - 150f)); p.LineTo(M(x + 58f, y - 60f));
                    p.ClosePath();
                    p.Fill();
                    p.fillColor = lava;
                    Ellipse(p, x, y - 150f, 13f, 4f);
                    p.Fill();
                    p.strokeColor = lava;
                    p.lineWidth = 3f * _scale;
                    p.lineCap = LineCap.Round;
                    p.BeginPath(); p.MoveTo(M(x - 5f, y - 148f)); p.LineTo(M(x - 15f, y - 112f)); p.Stroke();
                    p.BeginPath(); p.MoveTo(M(x + 6f, y - 148f)); p.LineTo(M(x + 12f, y - 122f)); p.Stroke();
                    p.fillColor = new Color(90f / 255f, 80f / 255f, 80f / 255f, 0.4f);
                    foreach (var (dx, dy, rr) in new[] { (6f, -170f, 7f), (15f, -186f, 9f), (28f, -200f, 11f) })
                    {
                        Ellipse(p, x + dx, y + dy, rr, rr);
                        p.Fill();
                    }
                    break;
                }
            }
        }

        // ---------- Nodes ----------

        enum NodeKind { Open, Locked, Cleared }

        NodeKind KindOf(LocationDef loc) =>
            _state.Cleared.Contains(loc.Id) ? NodeKind.Cleared : !Locations.IsUnlocked(loc, _state.Cleared) ? NodeKind.Locked : NodeKind.Open;

        public void Render(GameState state)
        {
            _state = state;
            _sub.text = $"{state.Cleared.Count} of {Locations.All.Count} locations cleared";
            string key = string.Join(",", state.Cleared) + "|" + state.ActiveDeck;
            if (key == _key) return;
            _key = key;
            _card.style.display = DisplayStyle.None;
            _nodes.Clear();
            foreach (var loc in Locations.All) _nodes.Add(BuildNode(loc));
            UiFonts.Apply(_nodes);
            PlaceNodes();
        }

        VisualElement BuildNode(LocationDef loc)
        {
            var kind = KindOf(loc);
            string status = kind == NodeKind.Cleared ? "CLEARED" : kind == NodeKind.Locked ? "LOCKED"
                : $"TIER {loc.Tier} · BOSS: {loc.Waves[loc.Waves.Count - 1].Name.ToUpperInvariant()}";

            var node = new VisualElement { userData = loc };
            node.AddToClassList("map-node");
            node.AddToClassList(kind == NodeKind.Open ? "is-open" : kind == NodeKind.Locked ? "is-locked" : "is-cleared");

            // The node itself is a zero-size anchor, so its visible parts take the pointer;
            // their hover and click events reach the node.
            var halo = new VisualElement();
            halo.AddToClassList("map-node__halo");
            node.Add(halo);
            var dot = new VisualElement();
            dot.AddToClassList("map-node__dot");
            var glyph = new Label(kind == NodeKind.Cleared ? "✓" : kind == NodeKind.Locked ? "" : loc.Name.Substring(0, 1)) { pickingMode = PickingMode.Ignore };
            glyph.AddToClassList("map-node__glyph");
            glyph.AddToClassList("w-700");
            dot.Add(glyph);
            if (kind == NodeKind.Locked)
            {
                var lockEl = new VisualElement { pickingMode = PickingMode.Ignore };
                lockEl.AddToClassList("map-node__lock");
                lockEl.generateVisualContent += DrawLock;
                dot.Add(lockEl);
            }
            node.Add(dot);

            var plate = new VisualElement();
            plate.AddToClassList("map-plate");
            var st = new Label(status) { pickingMode = PickingMode.Ignore };
            st.AddToClassList("map-plate__status");
            st.AddToClassList("w-700");
            var nm = new Label(loc.Name) { pickingMode = PickingMode.Ignore };
            nm.AddToClassList("map-plate__name");
            nm.AddToClassList("w-600");
            plate.Add(st);
            plate.Add(nm);
            node.Add(plate);

            node.RegisterCallback<PointerEnterEvent>(_ => ShowCard(loc, kind, dot));
            node.RegisterCallback<PointerLeaveEvent>(_ => _card.style.display = DisplayStyle.None);
            if (kind == NodeKind.Open)
                node.RegisterCallback<ClickEvent>(e => { if (e.button == 0) _handlers.OnEnterLocation(loc.Id); });
            return node;
        }

        static void DrawLock(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var c = Pal.C("#c9ccd1");
            p.fillColor = c;
            p.BeginPath();
            SoftShadow.TraceRoundedRect(p, 4f, 9f, 12f, 9f, 2f);
            p.Fill();
            p.strokeColor = c;
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(6.5f, 9f));
            p.LineTo(new Vector2(6.5f, 6f));
            p.Arc(new Vector2(10f, 6f), 3.5f, 180f, 360f);
            p.LineTo(new Vector2(13.5f, 9f));
            p.Stroke();
        }

        // Nodes keep their map size, scaled like the rest of the map.
        void PlaceNodes()
        {
            foreach (var node in _nodes.Children())
            {
                var loc = (LocationDef)node.userData;
                var at = M(loc.X, loc.Y);
                node.style.left = at.x;
                node.style.top = at.y;
                node.style.scale = new Scale(new Vector2(_scale, _scale));
            }
        }

        void ShowCard(LocationDef loc, NodeKind kind, VisualElement dot)
        {
            _card.Clear();
            void Line(string text, string cls)
            {
                var l = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = true };
                l.AddToClassList(cls);
                _card.Add(l);
            }
            Line(loc.Name, "map-card__name");
            Line(loc.Blurb, "map-card__blurb");
            var waves = new List<string>();
            foreach (var w in loc.Waves) waves.Add($"{w.Name} <color=#F2A65A><b>{w.Hp}</b></color>");
            Line(string.Join(" · ", waves), "map-card__waves");
            var foot = new VisualElement { pickingMode = PickingMode.Ignore };
            foot.AddToClassList("map-card__foot");
            foot.Add(new Label($"Tier {loc.Tier}") { pickingMode = PickingMode.Ignore });
            foot.Add(new Label(kind == NodeKind.Locked ? Locations.UnlockHint(loc) : kind == NodeKind.Cleared ? "Cleared" : "Click to enter") { pickingMode = PickingMode.Ignore });
            _card.Add(foot);
            UiFonts.Apply(_card);
            _card.style.display = DisplayStyle.Flex;

            // Above the node if there's room, otherwise below; kept on screen.
            _card.schedule.Execute(() =>
            {
                var r = dot.worldBound;
                var layer = _layer.worldBound;
                float w = _card.layout.width, h = _card.layout.height;
                float cx = r.center.x - layer.x, top = r.yMin - layer.y, bottom = r.yMax - layer.y;
                float left = Mathf.Clamp(cx - w / 2f, 16f, layer.width - w - 16f);
                float y = top - h - 16f > 80f ? top - h - 16f : bottom + 16f;
                _card.style.left = left;
                _card.style.top = y;
            });
        }
    }
}
