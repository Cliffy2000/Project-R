// The map at two scales (map.js). The world map (Resources/Maps/world) has a pin per
// country; clicking one zooms into that country's map, a crop of the same land with its
// upgrade sites and combat locations. Each pin has a label plate that expands on hover.
// Combat locations: clicking an open one enters it (cleared ones can be replayed).
// Upgrade sites: clicking opens the upgrade window (gem upgrades, kept for the game).
// Everything sits in a 1600 x 900 map space scaled to cover the screen (SVG "xMidYMid slice").
// Nothing on the map makes a sound except buying an upgrade.

using System;
using System.Collections.Generic;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public sealed class MapView
    {
        const float MapW = 1600f, MapH = 900f;
        const float ZoomMs = 640f;    // world → country zoom
        const float HideMs = 180f;    // pins and title stepping aside as the zoom starts
        const float ArriveMs = 360f;  // the country's pins and title fading in after it
        const float FlipX = 1150f;    // pins further right put their plate on the left
        const float ReadyPulseMs = 1400f;
        static readonly CubicBezier ZoomEase = new CubicBezier(0.65f, 0f, 0.35f, 1f);

        static readonly Color Accent = Pal.C("#f2a65a"), Ink = Pal.C("#1f2228"), Grey = Pal.C("#c9ccd1");
        static readonly Color Lilac = Pal.C("#c9b8f0");

        readonly VisualElement _layer, _stage, _image, _nodes, _title, _modal;
        readonly Label _eyebrow, _sub;
        readonly Button _back;
        readonly IHandlers _handlers;
        GameState _state;
        string _key = "";
        string _openSite;            // the upgrade site whose window is open
        float _scale = 1f;
        Vector2 _offset;
        bool _zooming;
        readonly List<VisualElement> _readyHalos = new List<VisualElement>();

        public MapView(VisualElement layer, IHandlers handlers)
        {
            _layer = layer;
            _handlers = handlers;

            // The stage carries the picture and the pins; the zoom moves it as one.
            _stage = new VisualElement { pickingMode = PickingMode.Ignore };
            _stage.AddToClassList("layer");
            _stage.AddToClassList("map__stage");
            _image = new VisualElement { pickingMode = PickingMode.Ignore };
            _image.AddToClassList("map__image");
            _nodes = new VisualElement { pickingMode = PickingMode.Ignore };
            _nodes.AddToClassList("layer");
            _nodes.AddToClassList("map__nodes");
            _stage.Add(_image);
            _stage.Add(_nodes);

            _title = new VisualElement { pickingMode = PickingMode.Ignore };
            _title.AddToClassList("map__title");
            _title.AddToClassList("panel-glass");
            _eyebrow = new Label(Lang.Tr("map.world").ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            _eyebrow.AddToClassList("panel__eyebrow");
            _eyebrow.AddToClassList("w-600");
            _sub = new Label { pickingMode = PickingMode.Ignore };
            _sub.AddToClassList("map__sub");
            _title.Add(_eyebrow);
            _title.Add(_sub);

            // Back to the world map, under the title: dark glass, so it reads on any map.
            _back = new Button(() => { _openSite = null; _handlers.OnShowCountry(null); });
            _back.AddToClassList("btn");
            _back.AddToClassList("map__back");
            _back.AddToClassList("pill");
            var arrow = new Label("←") { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("map__back-arrow");
            arrow.AddToClassList("w-700");
            var backText = new Label(Lang.Tr("map.back")) { pickingMode = PickingMode.Ignore };
            backText.AddToClassList("map__back-text");
            backText.AddToClassList("w-600");
            _back.Add(arrow);
            _back.Add(backText);
            Pill.Attach(_back);

            _modal = new VisualElement();
            _modal.AddToClassList("layer");
            _modal.AddToClassList("map-modal");
            _modal.RegisterCallback<ClickEvent>(e => { if (e.target == _modal) CloseSite(); });

            _layer.Add(_stage);
            _layer.Add(_title);
            _layer.Add(_back);
            _layer.Add(_modal);
            UiFonts.Apply(_layer);
            _layer.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            // Escape closes the upgrade window (hooked on the panel root once it exists).
            _layer.RegisterCallback<AttachToPanelEvent>(_ => HookKeys());
            HookKeys();
            _layer.schedule.Execute(PulseReady).Every(0);
        }

        VisualElement _keyRoot;

        void HookKeys()
        {
            var root = _layer.panel?.visualTree;
            if (root == null || root == _keyRoot) return;
            _keyRoot = root;
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape && _openSite != null) CloseSite(); }, TrickleDown.TrickleDown);
        }

        // ---------- Coordinates ----------

        void Layout()
        {
            var r = _layer.layout;
            if (float.IsNaN(r.width) || r.width <= 0f) return;
            _scale = Mathf.Max(r.width / MapW, r.height / MapH);
            _offset = new Vector2((r.width - MapW * _scale) / 2f, (r.height - MapH * _scale) / 2f);
            _image.style.left = _offset.x;
            _image.style.top = _offset.y;
            _image.style.width = MapW * _scale;
            _image.style.height = MapH * _scale;
            PlaceNodes();
        }

        Vector2 M(float x, float y) => _offset + new Vector2(x, y) * _scale;

        // ---------- Render ----------

        public void Render(GameState state)
        {
            _state = state;
            var country = state.MapCountry != null ? World.Country(state.MapCountry) : null;
            string key = string.Join(",", state.Cleared) + "|" + state.ActiveDeck + "|" + state.MapCountry + "|" + state.Gems + "|" + _openSite
                + "|" + string.Join(",", new List<string>(Keys(state.Upgrades)));
            if (key == _key) return;
            _key = key;

            _nodes.Clear();
            _readyHalos.Clear();
            _layer.EnableInClassList("is-country", country != null);
            _image.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Maps/" + (country != null ? country.Map : World.WorldMap)));
            if (country != null) BuildCountry(country, state);
            else BuildWorld(state);
            _back.style.display = country != null ? DisplayStyle.Flex : DisplayStyle.None;
            RenderModal(country, state);
            UiFonts.Apply(_nodes);
            UiFonts.Apply(_title);
            PlaceNodes();
        }

        static IEnumerable<string> Keys(Dictionary<string, int> d) { foreach (var kv in d) yield return kv.Key + kv.Value; }

        // ---------- World ----------

        void BuildWorld(GameState state)
        {
            _eyebrow.text = Lang.Tr("map.world").ToUpperInvariant();
            _sub.text = Lang.Tr("map.locationsCleared", "n", state.Cleared.Count, "total", Locations.All.Count);
            foreach (var c in World.Countries)
            {
                var locs = World.LocationsIn(c.Id);
                int done = locs.FindAll(l => state.Cleared.Contains(l.Id)).Count;
                bool open = World.CountryOpen(state, c.Id);
                string kind = done == locs.Count ? "is-cleared" : open ? "is-open" : "is-sealed";
                string line = (done == locs.Count ? Lang.Tr("map.allCleared") : open ? Lang.Tr("map.countryCleared", "n", done, "total", locs.Count) : Lang.Tr("map.notOpen")).ToUpperInvariant();
                string foot = open ? Lang.Tr("map.travel") : Lang.Tr("map.lookAround", "hint", Locations.UnlockHint(locs[0]));

                var more = More(c.Blurb);
                var list = new VisualElement { pickingMode = PickingMode.Ignore };
                list.AddToClassList("map-plate__waves");
                foreach (var l in locs)
                {
                    bool cleared = state.Cleared.Contains(l.Id);
                    var row = Row(l.Name, cleared ? Lang.Tr("map.cleared") : Lang.Tr("map.tier", "n", l.Tier), false);
                    row.EnableInClassList("is-done", cleared);
                    list.Add(row);
                }
                more.Add(list);
                more.Add(L(foot, "map-plate__foot", "w-600"));

                var flagColor = kind == "is-cleared" ? Ink : kind == "is-sealed" ? Grey : Accent;
                var node = Pin(c.PinX, c.PinY, 26f, new Glyph(GlyphShape.Flag, flagColor, 2.8f), line, c.Name, more, "map-node--country", kind);
                var id = c.Id;
                node.RegisterCallback<ClickEvent>(e => { if (e.button == 0 && !_zooming) ZoomInto(World.Country(id), () => _handlers.OnShowCountry(id)); });
                _nodes.Add(node);
            }
        }

        // ---------- Country ----------

        void BuildCountry(CountryDef country, GameState state)
        {
            var locs = World.LocationsIn(country.Id);
            int done = locs.FindAll(l => state.Cleared.Contains(l.Id)).Count;
            _eyebrow.text = country.Name.ToUpperInvariant();
            _sub.text = Lang.Tr("map.locationsCleared", "n", done, "total", locs.Count);

            foreach (var site in country.Sites)
            {
                bool ready = site.Upgrades.Exists(id => { var step = World.NextStep(state, id); return step != null && state.Gems >= step.Cost; });
                string line = (site.Upgrades.Count == 0 ? Lang.Tr("map.upgradesSoon") : ready ? Lang.Tr("map.upgradeReady") : Lang.Tr("map.upgrades")).ToUpperInvariant();
                var more = More(site.Blurb);
                more.Add(L(Lang.Tr("map.seeUpgrades"), "map-plate__foot", "w-600"));
                var node = Pin(site.X, site.Y, 15f, new Glyph(GlyphShape.Roof, ready ? Color.white : Lilac, 2.4f), line, site.Name, more, "map-node--site", ready ? "is-ready" : null);
                if (ready) _readyHalos.Add(node.Q(className: "map-node__halo"));
                var id = site.Id;
                node.RegisterCallback<ClickEvent>(e => { if (e.button == 0) { _openSite = id; Render(_state); } });
                _nodes.Add(node);
            }

            foreach (var loc in locs)
            {
                bool cleared = state.Cleared.Contains(loc.Id);
                bool locked = !cleared && !Locations.IsUnlocked(loc, state.Cleared);
                string kind = cleared ? "is-cleared" : locked ? "is-locked" : "is-open";
                string line = (cleared ? Lang.Tr("map.cleared") : locked ? Lang.Tr("map.locked") : Lang.Tr("map.tierBoss", "n", loc.Tier, "boss", loc.Waves[loc.Waves.Count - 1].Name)).ToUpperInvariant();
                string foot = locked ? Locations.UnlockHint(loc) : cleared ? Lang.Tr("map.replay") : Lang.Tr("map.enter");
                var more = More(loc.Blurb);
                var waves = new VisualElement { pickingMode = PickingMode.Ignore };
                waves.AddToClassList("map-plate__waves");
                foreach (var w in loc.Waves) waves.Add(Row(w.Boss ? Lang.Tr("map.boss", "name", w.Name) : w.Name, Lang.Tr("map.hp", "n", w.Hp), w.Boss));
                more.Add(waves);
                more.Add(L(foot, "map-plate__foot", "w-600"));

                VisualElement glyph = cleared ? new Glyph(GlyphShape.Check, Ink, 2.6f)
                    : locked ? MakeLock()
                    : new Glyph(GlyphShape.Swords, Accent, 2.4f);
                var node = Pin(loc.X, loc.Y, 15f, glyph, line, loc.Name, more, null, kind);
                if (!locked)
                {
                    var id = loc.Id;
                    node.RegisterCallback<ClickEvent>(e => { if (e.button == 0) _handlers.OnEnterLocation(id); });
                }
                _nodes.Add(node);
            }
        }

        // ---------- Upgrade window ----------

        void CloseSite()
        {
            _openSite = null;
            if (_state != null) Render(_state);
        }

        // Each upgrade this site offers, its level and the next step's price.
        void RenderModal(CountryDef country, GameState state)
        {
            _modal.Clear();
            var site = country != null && _openSite != null ? country.Sites.Find(s => s.Id == _openSite) : null;
            _modal.style.display = site != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (site == null) return;

            var panel = new VisualElement();
            panel.AddToClassList("panel");
            panel.AddToClassList("panel--wide");
            panel.AddToClassList("map-modal__panel");
            panel.Add(L(Lang.Tr("site.eyebrow", "facility", Lang.Tr("facility." + site.Facility)).ToUpperInvariant(), "panel__eyebrow", "w-600"));
            panel.Add(L(site.Name, "panel__title", "w-700"));
            panel.Add(L(site.Blurb, "panel__body", null));

            if (site.Upgrades.Count > 0)
            {
                var list = new VisualElement();
                list.AddToClassList("upgrade-list");
                foreach (var id in site.Upgrades)
                {
                    var up = World.Upgrade(id);
                    if (up == null) continue;
                    int level = World.Level(state, id);
                    var step = World.NextStep(state, id);
                    var row = new VisualElement();
                    row.AddToClassList("upgrade");
                    if (list.childCount > 0) row.AddToClassList("upgrade--gap");
                    var text = new VisualElement { pickingMode = PickingMode.Ignore };
                    text.AddToClassList("upgrade__body");
                    var head = new VisualElement { pickingMode = PickingMode.Ignore };
                    head.AddToClassList("upgrade__head");
                    head.Add(L(up.Name, "upgrade__name", "w-700"));
                    head.Add(L(Lang.Tr("upgrade.level", "n", level, "max", up.Levels.Count), "upgrade__level", "w-600"));
                    text.Add(head);
                    text.Add(L(up.Text, "upgrade__text", null));
                    row.Add(text);
                    if (step != null)
                    {
                        var upId = id;
                        var btn = new Button(() => _handlers.OnBuyUpgrade(upId));
                        btn.AddToClassList("btn");
                        btn.AddToClassList("upgrade__buy");
                        btn.AddToClassList("w-600");
                        btn.AddToClassList("pill");
                        bool afford = state.Gems >= step.Cost;
                        btn.EnableInClassList("btn--primary", afford);
                        btn.SetEnabled(afford);
                        btn.Add(L(Lang.Tr("upgrade.buy", "n", level + 1), "upgrade__buy-text", null));
                        var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                        dot.AddToClassList("gem-dot");
                        dot.AddToClassList("upgrade__gem");
                        btn.Add(dot);
                        btn.Add(L(step.Cost.ToString(), "upgrade__buy-text", null));
                        Pill.Attach(btn);
                        row.Add(btn);
                    }
                    else row.Add(L(Lang.Tr("upgrade.max"), "upgrade__max", "w-600"));
                    list.Add(row);
                }
                panel.Add(list);
            }

            panel.Add(L(Lang.Tr("upgrade.soon"), "upgrade__soon", null));
            var close = new Button(CloseSite) { text = Lang.Tr("common.close") };
            close.AddToClassList("btn");
            close.AddToClassList("w-600");
            close.AddToClassList("pill");
            close.AddToClassList("map-modal__close");
            Pill.Attach(close);
            panel.Add(close);
            int n = 0;
            foreach (var child in panel.Children()) if (n++ > 0) child.AddToClassList("panel__row");
            UiFonts.Apply(panel);
            _modal.Add(panel);
        }

        // ---------- Zoom ----------

        // The world map zooms into the country's crop before its map takes over. The country
        // map is that exact crop, so the zoom ends on the same picture and the swap is
        // seamless. Scaling about a fixed origin while translating makes the crop's center
        // glide in a straight line; ease-in-out keeps both ends soft.
        void ZoomInto(CountryDef country, Action done)
        {
            var r = _layer.layout;
            if (country == null || float.IsNaN(r.width) || r.width <= 0f) { done(); return; }
            _zooming = true;
            _layer.AddToClassList("is-zooming");
            var b = country.Bounds;
            var c = M(b.x + b.width / 2f, b.y + b.height / 2f); // the crop's center on screen
            float s = MapW / b.width;                             // the crop fills the view at this scale
            var to = new Vector2(r.width / 2f - s * c.x, r.height / 2f - s * c.y);
            _stage.style.transformOrigin = new TransformOrigin(0, 0);
            Fade(_nodes, 0f, HideMs);
            Fade(_title, 0f, HideMs);

            float start = Anim.Now, dur = Speed.T(ZoomMs);
            IVisualElementScheduledItem item = null;
            item = _stage.schedule.Execute(() =>
            {
                float k = dur <= 0f ? 1f : Mathf.Clamp01((Anim.Now - start) / dur);
                float e = ZoomEase.Evaluate(k);
                float sc = Mathf.Lerp(1f, s, e);
                _stage.style.translate = new Translate(to.x * e, to.y * e);
                _stage.style.scale = new Scale(new Vector2(sc, sc));
                if (k < 1f) return;
                item.Pause();
                _stage.style.translate = StyleKeyword.Null;
                _stage.style.scale = StyleKeyword.Null;
                _zooming = false;
                _layer.RemoveFromClassList("is-zooming");
                done();
                // The country's pins, title and back button fade in.
                foreach (var el in new[] { _nodes, _title, (VisualElement)_back })
                {
                    Fade(el, 0f, 0f);
                    var target = el;
                    el.schedule.Execute(() => Fade(target, 1f, ArriveMs)).ExecuteLater(16);
                }
            }).Every(0);
        }

        // Opacity eased over `ms` (0: at once), like the CSS opacity transitions.
        static void Fade(VisualElement el, float to, float ms)
        {
            el.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity") };
            el.style.transitionDuration = new List<TimeValue> { new TimeValue(Speed.T(ms), TimeUnit.Second) };
            el.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCirc) };
            el.style.opacity = to;
        }

        // An affordable site's halo breathes (site-ready keyframes, 1.4 s alternate).
        void PulseReady()
        {
            if (_readyHalos.Count == 0) return;
            float period = Speed.T(ReadyPulseMs);
            float ph = period <= 0f ? 0f : Mathf.PingPong(Anim.Now / period, 1f);
            float e = ph * ph * (3f - 2f * ph); // ease-in-out
            var c = new Color(168f / 255f, 121f / 255f, 230f / 255f, Mathf.Lerp(0.35f, 0.08f, e));
            foreach (var h in _readyHalos) h.style.backgroundColor = c;
        }

        // ---------- Pins and plates ----------

        // A pin: a zero-size anchor at the map point carrying its halo, dot, glyph and label
        // plate, so its visible parts take the pointer and their events reach the node.
        // r is the dot's radius in map units (the dot's 3px ring sits on it, the halo is r + 11).
        VisualElement Pin(float x, float y, float r, VisualElement glyph, string status, string name, VisualElement more, string extra, string kind)
        {
            var node = new VisualElement { userData = new Vector2(x, y) };
            node.AddToClassList("map-node");
            if (extra != null) node.AddToClassList(extra);
            if (kind != null) node.AddToClassList(kind);

            var halo = new VisualElement();
            halo.AddToClassList("map-node__halo");
            float hr = r + 11f;
            halo.style.left = halo.style.top = -hr;
            halo.style.width = halo.style.height = hr * 2f;
            halo.style.borderTopLeftRadius = halo.style.borderTopRightRadius = halo.style.borderBottomLeftRadius = halo.style.borderBottomRightRadius = hr;
            node.Add(halo);

            var dot = new VisualElement();
            dot.AddToClassList("map-node__dot");
            float dr = r + 1.5f;
            dot.style.left = dot.style.top = -dr;
            dot.style.width = dot.style.height = dr * 2f;
            dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = dr;
            glyph.pickingMode = PickingMode.Ignore;
            dot.Add(glyph);
            node.Add(dot);

            var plate = new VisualElement();
            plate.AddToClassList("map-plate");
            float gap = r + 9f;
            if (x > FlipX) { plate.style.left = StyleKeyword.Auto; plate.style.right = gap; plate.AddToClassList("is-left"); }
            else plate.style.left = gap;
            plate.Add(L(status, "map-plate__status", "w-700"));
            plate.Add(L(name, "map-plate__name", "w-600"));
            plate.Add(more);
            node.Add(plate);

            // Hover expands this plate in place; the node comes to the front so the expanded
            // plate sits above the others.
            node.RegisterCallback<PointerEnterEvent>(_ => { node.AddToClassList("is-hover"); node.BringToFront(); });
            node.RegisterCallback<PointerLeaveEvent>(_ => node.RemoveFromClassList("is-hover"));
            return node;
        }

        // Pins keep their map size, scaled like the rest of the map.
        void PlaceNodes()
        {
            foreach (var node in _nodes.Children())
            {
                var p = (Vector2)node.userData;
                var at = M(p.x, p.y);
                node.style.left = at.x;
                node.style.top = at.y;
                node.style.scale = new Scale(new Vector2(_scale, _scale));
            }
        }

        static VisualElement More(string blurb)
        {
            var more = new VisualElement { pickingMode = PickingMode.Ignore };
            more.AddToClassList("map-plate__more");
            more.Add(L(blurb, "map-plate__blurb", null));
            return more;
        }

        static VisualElement Row(string left, string right, bool strong)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("map-plate__wave");
            row.Add(L(left, "map-plate__wave-name", strong ? "w-600" : null));
            row.Add(L(right, "map-plate__hp", "w-600"));
            return row;
        }

        static Label L(string text, string cls, string weight)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            if (cls != null) l.AddToClassList(cls);
            if (weight != null) l.AddToClassList(weight);
            return l;
        }

        // ---------- Glyphs ----------

        enum GlyphShape { Flag, Swords, Roof, Check }

        // A pin's stroked symbol (map.js inline SVG paths), drawn centered on the dot.
        [NoAutoStaticsCleanup] // read-only path table
        sealed class Glyph : VisualElement
        {
            // Polylines in the pin's own units, centered on (0, 0).
            static readonly Dictionary<GlyphShape, float[][]> Paths = new Dictionary<GlyphShape, float[][]>
            {
                [GlyphShape.Flag] = new[] { new float[] { -5, 8, -5, -9 }, new float[] { -5, -9, 7, -9, 4, -4.5f, 7, 0, -5, 0 } },
                [GlyphShape.Swords] = new[] { new float[] { -6, -6, 6, 6 }, new float[] { 6, -6, -6, 6 }, new float[] { -7, 3, -3, 7 }, new float[] { 7, 3, 3, 7 } },
                [GlyphShape.Roof] = new[] { new float[] { -8, 1, 0, -7, 8, 1 }, new float[] { -5.5f, -1, -5.5f, 7, 5.5f, 7, 5.5f, -1 } },
                [GlyphShape.Check] = new[] { new float[] { -6, 0, -1.5f, 5, 7, -5 } },
            };

            readonly GlyphShape _shape;
            readonly Color _color;
            readonly float _width;

            public Glyph(GlyphShape shape, Color color, float width)
            {
                _shape = shape; _color = color; _width = width;
                AddToClassList("map-node__glyph-art");
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                var c = new Vector2(layout.width / 2f, layout.height / 2f);
                p.strokeColor = _color;
                p.lineWidth = _width;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                foreach (var line in Paths[_shape])
                {
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(line[0], line[1]));
                    for (int i = 2; i + 1 < line.Length; i += 2) p.LineTo(c + new Vector2(line[i], line[i + 1]));
                    p.Stroke();
                }
            }
        }

        static VisualElement MakeLock()
        {
            var lockEl = new VisualElement { pickingMode = PickingMode.Ignore };
            lockEl.AddToClassList("map-node__lock");
            lockEl.generateVisualContent += DrawLock;
            return lockEl;
        }

        // Padlock: body 12 x 9 (r 2) and a 3.5 radius shackle, centered like map.js's.
        static void DrawLock(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var el = ctx.visualElement;
            var o = new Vector2(el.layout.width / 2f, el.layout.height / 2f);
            p.fillColor = Grey;
            p.BeginPath();
            SoftShadow.TraceRoundedRect(p, o.x - 6f, o.y - 2f, 12f, 9f, 2f);
            p.Fill();
            p.strokeColor = Grey;
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(o + new Vector2(-3.5f, -2f));
            p.LineTo(o + new Vector2(-3.5f, -5f));
            p.Arc(o + new Vector2(0f, -5f), 3.5f, 180f, 360f);
            p.LineTo(o + new Vector2(3.5f, -2f));
            p.Stroke();
        }
    }
}
