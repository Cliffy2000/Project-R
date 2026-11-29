// 2.5D field (scene.js). The world is a long path along x; depth (z) goes into the screen.
// A perspective camera at CamHeight uses an off-center projection that reproduces the
// prototype's mapping exactly: sx = W/2 + fx*(x - camX)/depth, sy = horizon + f*(h - y)/depth.
// Sky and hills are screen-space layers (as the canvas drew them), ground, path and
// details are world geometry, and units are flat standees. Draw order comes from render queues.
// A location with a painted backdrop (Resources/Backdrops) shows it instead of the procedural
// sky, hills and ground: one screen-space quad, a little wider than the screen, that pans
// from its left edge (first wave) to its right edge (last wave) as the party walks.

using System.Collections;
using System.Collections.Generic;
using AdvDeck.Core;
using UnityEngine;
using F = AdvDeck.Core.GameConfig.Field;
using P = AdvDeck.Core.GameConfig.Palette;
using T = AdvDeck.Core.GameConfig.Timing;

namespace AdvDeck.Presentation
{
    public sealed class FieldView
    {
        // Render queues: backdrop first, units on top (sorted by depth like the CSS z-index).
        const int QSky = 1000, QHillFar = 1001, QHillMid = 1002, QHillNear = 1003, QGround = 1004, QPath = 1005, QDetails = 1006;
        const int QUnits = 3000;

        const float SkyDepth = 2900f, HillFarDepth = 2800f, HillMidDepth = 2700f, HillNearDepth = 2600f;
        const float BackdropOverscan = 1.12f; // scene.js BACKDROP_OVERSCAN
        const float BackdropW = 1600f, BackdropH = 900f;

        // A location's look (scene.js THEME_KNOBS), read from its theme in locations.json.
        // Missing keys fall back to the default palette.
        public sealed class Theme
        {
            public Color SkyTop = Pal.C(P.SkyTop), SkyBottom = Pal.C(P.SkyBottom);
            public Color HillFar = Pal.C(P.HillFar), HillMid = Pal.C(P.HillMid), HillNear = Pal.C(P.HillNear);
            public Color GroundFar = Pal.C(P.GroundFar), GroundNear = Pal.C(P.GroundNear);
            public Color Path = Pal.C(P.Path), PathEdge = Pal.C(P.PathEdge), Stone = Pal.C(P.Stone), Tuft = Pal.C(P.Tuft);
            public Color TreeColor = Pal.C("#4a6450");
            public Color? Snow;
            public Color? Ink;            // unit label color on dark ground
            public string Hills = "rolling"; // rolling | peaks | dunes
            public float HillScale = 1f, Trees, TuftRatio = 0.6f;

            public static Theme From(Dictionary<string, object> raw)
            {
                var t = new Theme();
                if (raw == null) return t;
                Color C(string key, Color def) => raw.TryGetValue(key, out var v) && v is string hex ? ParseColor(hex, def) : def;
                float N(string key, float def) => raw.TryGetValue(key, out var v) && v is double d ? (float)d : def;
                t.SkyTop = C("skyTop", t.SkyTop); t.SkyBottom = C("skyBottom", t.SkyBottom);
                t.HillFar = C("hillFar", t.HillFar); t.HillMid = C("hillMid", t.HillMid); t.HillNear = C("hillNear", t.HillNear);
                t.GroundFar = C("groundFar", t.GroundFar); t.GroundNear = C("groundNear", t.GroundNear);
                t.Path = C("path", t.Path); t.PathEdge = C("pathEdge", t.PathEdge);
                t.Stone = C("stone", t.Stone); t.Tuft = C("tuft", t.Tuft); t.TreeColor = C("treeColor", t.TreeColor);
                if (raw.TryGetValue("snow", out var sn) && sn is string snHex) t.Snow = ParseColor(snHex, Color.white);
                if (raw.TryGetValue("ink", out var ink) && ink is string inkStr) t.Ink = ParseColor(inkStr, Color.white);
                if (raw.TryGetValue("hills", out var h) && h is string hs) t.Hills = hs;
                t.HillScale = N("hillScale", 1f); t.Trees = N("trees", 0f); t.TuftRatio = N("tuftRatio", 0.6f);
                return t;
            }

            // "#rrggbb" or "rgba(r, g, b, a)".
            static Color ParseColor(string s, Color def)
            {
                s = s.Trim();
                if (s.StartsWith("#")) return Pal.C(s);
                if (s.StartsWith("rgba(") || s.StartsWith("rgb("))
                {
                    var parts = s.Substring(s.IndexOf('(') + 1).TrimEnd(')').Split(',');
                    float P(int i) => float.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
                    return new Color(P(0) / 255f, P(1) / 255f, P(2) / 255f, parts.Length > 3 ? P(3) : 1f);
                }
                return def;
            }
        }

        Theme _th = new Theme();
        public Theme CurrentTheme => _th;

        // Swap the terrain to a location's theme.
        public void SetTheme(Dictionary<string, object> raw, string backdrop = null)
        {
            SetBackdrop(backdrop);
            _th = Theme.From(raw);
            _cam.backgroundColor = _th.SkyTop;
            _detailList.Clear();
            BuildDetailList();
            BuildGround();
            BuildPath();
            if (_w > 0) { BuildSky(); BuildDetails(); }
        }
        const float GroundFarZ = 2000f, GroundHalfWidth = 20000f;

        public sealed class Unit
        {
            public string Label, Glyph;
            public bool IsEnemy, IsBoss;
            public int WaveIndex = -1;
            public float Height, Depth, Dx;
            public bool Current, Defeated, Walking;

            public GameObject Root, Body;
            public MeshRenderer Shadow, BodyRenderer, DropShadow, RingAccent, RingSoft;
            public Mesh ShadowMesh, BodyMesh, DropMesh, RingAccentMesh, RingSoftMesh;
            public Material ShadowMat, BodyMat, DropMat, RingAccentMat, RingSoftMat;
            public Color BodyColor;

            // Opacity transition (.unit { transition: opacity .5s var(--ease) .35s }).
            public float Alpha = 1f, AlphaFrom = 1f, AlphaTo = 1f, AlphaStart = -1f;
            public float FlinchStart = -1f;
            public float WalkStart;

            // Screen-space results for the UI layer (screen pixels, top-left origin).
            public Vector2 FeetPx, BodyCenterPx;
            public float SizePx, BodyRotDeg;
        }

        readonly Camera _cam;
        readonly Shader _shader;
        readonly Transform _root;
        readonly List<Unit> _party = new List<Unit>();
        readonly List<Unit> _enemies = new List<Unit>();

        float _w, _h, _f, _fx, _horizon, _kx, _cssPx = 1f;
        float _camX = F.CamOffset;
        float _partyX = F.PartyOffset;
        int _walkGen;

        Mesh _sky, _hillFar, _hillMid, _hillNear, _ground, _path, _details;
        readonly List<MeshRenderer> _procedural = new List<MeshRenderer>(); // hidden while a backdrop shows
        Mesh _backdropMesh;
        MeshRenderer _backdropMr;
        Material _backdropMat;
        Texture2D _backdropTex;
        string _backdropName;
        readonly Vector3[] _bdVerts = new Vector3[4];
        readonly Vector2[] _bdUv = new Vector2[4];
        readonly MeshBuilder _mb = new MeshBuilder();
        readonly List<Object> _owned = new List<Object>(); // meshes, materials and objects to destroy on Dispose

        struct Detail { public float X, Depth, Size; public bool Stone; }
        readonly List<Detail> _detailList = new List<Detail>();

        public float CamX => _camX;
        public float PartyX => _partyX;
        public IReadOnlyList<Unit> Party => _party;
        public IReadOnlyList<Unit> Enemies => _enemies;

        public FieldView(Camera cam, Transform root)
        {
            _cam = cam;
            _root = root;
            _shader = Resources.Load<Shader>("FieldUnlit");
            if (_shader == null) Debug.LogError("[FieldView] FieldUnlit shader not found in Resources.");

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = _th.SkyTop;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 3000f;
            cam.transform.rotation = Quaternion.identity;

            _sky = MakeLayer("Sky", QSky, cam.transform);
            _hillFar = MakeLayer("HillFar", QHillFar, cam.transform);
            _hillMid = MakeLayer("HillMid", QHillMid, cam.transform);
            _hillNear = MakeLayer("HillNear", QHillNear, cam.transform);
            _ground = MakeLayer("Ground", QGround, root);
            _path = MakeLayer("Path", QPath, root);
            _details = MakeLayer("Details", QDetails, root);
            MakeBackdrop(cam.transform);

            BuildDetailList();
            BuildGround();
            BuildPath();

            for (int i = 0; i < F.Party.Length; i++)
            {
                var p = F.Party[i];
                var u = MakeUnit($"Ally_{p.Label}", false, false, p.Height, p.Depth, Pal.C(P.Ally));
                u.Label = p.Label; u.Glyph = p.Glyph; u.Dx = p.Dx;
                _party.Add(u);
            }
        }

        // ---------- Setup ----------

        // Everything the field creates is rebuilt at runtime and never saved with the scene.
        T Own<T>(T obj) where T : Object
        {
            obj.hideFlags = HideFlags.DontSave;
            _owned.Add(obj);
            return obj;
        }

        GameObject NewObject(string name, Transform parent)
        {
            var go = Own(new GameObject(name));
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public void Dispose()
        {
            _walkGen++;
            for (int i = _owned.Count - 1; i >= 0; i--) Kill(_owned[i]);
            _owned.Clear();
            _party.Clear();
            _enemies.Clear();
        }

        Material MakeMaterial(int queue, Color color)
        {
            var m = Own(new Material(_shader) { renderQueue = queue });
            m.SetColor("_BaseColor", color);
            return m;
        }

        Mesh MakeLayer(string name, int queue, Transform parent)
        {
            var go = NewObject(name, parent);
            var mesh = Own(new Mesh { name = name });
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MakeMaterial(queue, Color.white);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _procedural.Add(mr);
            return mesh;
        }

        // The backdrop quad: four screen-space corners at the sky's depth, its UVs the visible
        // window of the image (set every frame in DrawBackdrop).
        void MakeBackdrop(Transform parent)
        {
            var go = NewObject("Backdrop", parent);
            _backdropMesh = Own(new Mesh { name = "Backdrop" });
            _backdropMesh.MarkDynamic();
            _backdropMesh.vertices = _bdVerts;
            _backdropMesh.uv = _bdUv;
            _backdropMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            go.AddComponent<MeshFilter>().sharedMesh = _backdropMesh;
            _backdropMr = go.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("FieldBackdrop");
            if (shader == null) Debug.LogError("[FieldView] FieldBackdrop shader not found in Resources.");
            _backdropMat = Own(new Material(shader) { renderQueue = QSky });
            _backdropMr.sharedMaterial = _backdropMat;
            _backdropMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _backdropMr.receiveShadows = false;
            _backdropMr.enabled = false;
        }

        // Show a location's backdrop (null: back to the procedural field).
        void SetBackdrop(string name)
        {
            if (name == _backdropName) return;
            _backdropName = name;
            _backdropTex = string.IsNullOrEmpty(name) ? null : Resources.Load<Texture2D>("Backdrops/" + name);
            if (!string.IsNullOrEmpty(name) && _backdropTex == null) Debug.LogWarning($"[FieldView] Backdrop \"{name}\" not found in Resources/Backdrops.");
            bool on = _backdropTex != null;
            _backdropMat.mainTexture = _backdropTex;
            _backdropMr.enabled = on;
            foreach (var mr in _procedural) mr.enabled = !on;
        }

        // The image covers the screen at 112%, centered vertically; horizontally it pans from
        // its left edge at the first wave to its right edge at the last.
        void DrawBackdrop()
        {
            float k = Mathf.Max(_w / BackdropW, _h / BackdropH) * BackdropOverscan;
            float bw = BackdropW * k, bh = BackdropH * k;
            float last = Mathf.Max(1, _enemies.Count - 1) * F.Spacing;
            float p = Mathf.Clamp01((_camX - F.CamOffset) / last);
            float x0 = -(bw - _w) * p, y0 = (_h - bh) / 2f;
            float u0 = -x0 / bw, u1 = (_w - x0) / bw;
            float vTop = 1f + y0 / bh, vBottom = 1f - (_h - y0) / bh;
            _bdVerts[0] = ScreenToCamLocal(0f, 0f, SkyDepth);
            _bdVerts[1] = ScreenToCamLocal(_w, 0f, SkyDepth);
            _bdVerts[2] = ScreenToCamLocal(_w, _h, SkyDepth);
            _bdVerts[3] = ScreenToCamLocal(0f, _h, SkyDepth);
            _bdUv[0] = new Vector2(u0, vTop);
            _bdUv[1] = new Vector2(u1, vTop);
            _bdUv[2] = new Vector2(u1, vBottom);
            _bdUv[3] = new Vector2(u0, vBottom);
            _backdropMesh.vertices = _bdVerts;
            _backdropMesh.uv = _bdUv;
            _backdropMesh.RecalculateBounds();
        }

        MeshRenderer MakePart(string name, Transform parent, out Mesh mesh, out Material mat, Color color)
        {
            var go = NewObject(name, parent);
            mesh = Own(new Mesh { name = name });
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mat = MakeMaterial(QUnits, color);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        Unit MakeUnit(string name, bool enemy, bool boss, float height, float depth, Color bodyColor)
        {
            var u = new Unit { IsEnemy = enemy, IsBoss = boss, Height = height, Depth = depth, BodyColor = bodyColor };
            u.Root = NewObject(name, _root);
            u.Shadow = MakePart("Shadow", u.Root.transform, out u.ShadowMesh, out u.ShadowMat, Color.white);
            u.Body = NewObject("Body", u.Root.transform);
            u.RingSoft = MakePart("RingSoft", u.Body.transform, out u.RingSoftMesh, out u.RingSoftMat, Pal.C(P.AccentSoft));
            u.RingAccent = MakePart("RingAccent", u.Body.transform, out u.RingAccentMesh, out u.RingAccentMat, Pal.C(P.Accent));
            u.DropShadow = MakePart("DropShadow", u.Body.transform, out u.DropMesh, out u.DropMat, new Color(0f, 0f, 0f, 0.12f));
            u.BodyRenderer = MakePart("BodyFace", u.Body.transform, out u.BodyMesh, out u.BodyMat, bodyColor);

            // CSS z-index: round(2000 - depth * 50); nearer units draw on top.
            int rank = Mathf.Clamp(Mathf.RoundToInt(2000f - depth * 50f) - 1300, 0, 300);
            int q = QUnits + rank * 6;
            u.ShadowMat.renderQueue = q;
            u.RingSoftMat.renderQueue = q + 1;
            u.RingAccentMat.renderQueue = q + 2;
            u.DropMat.renderQueue = q + 3;
            u.BodyMat.renderQueue = q + 4;
            return u;
        }

        // Small seeded random so ground details stay put (same generator as scene.js).
        static System.Func<double> Seeded(int seed)
        {
            return () =>
            {
                unchecked
                {
                    seed = seed + 0x6d2b79f5;
                    int t = (seed ^ (int)((uint)seed >> 15)) * (1 | seed);
                    t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                    return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
                }
            };
        }

        void BuildDetailList()
        {
            var rand = Seeded(F.DetailSeed);
            for (int i = 0; i < F.DetailCount; i++)
            {
                float depth = 5f + (float)rand() * 26f;
                bool onPath = depth > F.PathNear && depth < F.PathFar;
                float x = -20f + (float)rand() * 90f;
                bool stone = onPath || !(rand() < _th.TuftRatio);
                float size = 0.5f + (float)rand() * 0.8f;
                _detailList.Add(new Detail { X = x, Depth = depth, Size = size, Stone = stone });
            }
            _detailList.Sort((a, b) => b.Depth.CompareTo(a.Depth)); // far first
        }

        // Ground: screen-space gradient horizon -> bottom. Screen fraction t = 2f/((H-horizon) z) = 4.516/z,
        // independent of window size, so the strip is built once with rows spaced evenly in t.
        void BuildGround()
        {
            _mb.Clear();
            Color far = _th.GroundFar, near = _th.GroundNear;
            float k = F.CamHeight * F.FocalFrac / (1f - F.HorizonFrac);
            float tMin = k / GroundFarZ;
            const int rows = 64;
            int prevL = -1, prevR = -1;
            for (int i = 0; i <= rows; i++)
            {
                float t = Mathf.Lerp(1.08f, tMin, (float)i / rows);
                float z = k / t;
                Color c = Color.Lerp(far, near, Mathf.Clamp01(t));
                int l = _mb.V(new Vector3(-GroundHalfWidth, 0f, z), c);
                int r = _mb.V(new Vector3(GroundHalfWidth, 0f, z), c);
                if (prevL >= 0) _mb.Quad(prevL, l, r, prevR);
                prevL = l; prevR = r;
            }
            _mb.ApplyTo(_ground);
        }

        // Path: a full-width band between PathFar and PathNear, edge -> path -> path -> edge in screen space.
        void BuildPath()
        {
            _mb.Clear();
            Color edge = _th.PathEdge, path = _th.Path;
            float[] fr = { 0f, 0.04f, 0.08f, 0.12f, 0.88f, 0.92f, 0.96f, 1f };
            int prevL = -1, prevR = -1;
            foreach (float f in fr)
            {
                float inv = 1f / F.PathFar + f * (1f / F.PathNear - 1f / F.PathFar);
                float z = 1f / inv;
                Color c = f < 0.12f ? Color.Lerp(edge, path, f / 0.12f) : f > 0.88f ? Color.Lerp(path, edge, (f - 0.88f) / 0.12f) : path;
                int l = _mb.V(new Vector3(-GroundHalfWidth, 0f, z), c);
                int r = _mb.V(new Vector3(GroundHalfWidth, 0f, z), c);
                if (prevL >= 0) _mb.Quad(prevL, l, r, prevR);
                prevL = l; prevR = r;
            }
            _mb.ApplyTo(_path);
        }

        // ---------- Resize-dependent geometry ----------

        void Resize()
        {
            _w = _cam.pixelWidth;
            _h = _cam.pixelHeight;
            _horizon = _h * F.HorizonFrac;
            _f = _h * F.FocalFrac;
            _fx = Mathf.Min(_f, _w * F.FocalXMaxFrac); // keeps both sides on screen when the window is narrow
            _kx = _f / _fx;

            BuildSky();
            BuildDetails();
            foreach (var u in _party) BuildUnitMeshes(u);
            foreach (var u in _enemies) BuildUnitMeshes(u);
        }

        // CSS pixels (panel units) per screen pixel, for the few fixed-pixel sizes in the field.
        public void SetCssPixelScale(float screenPxPerCssPx)
        {
            if (Mathf.Abs(screenPxPerCssPx - _cssPx) < 1e-3f) return;
            _cssPx = screenPxPerCssPx;
            if (_w > 0) Resize();
        }

        Vector3 ScreenToCamLocal(float sx, float sy, float depth) =>
            new Vector3((sx - _w / 2f) * depth / _fx, (_horizon - sy) * depth / _f, depth);

        void BuildSky()
        {
            _mb.Clear();
            Color top = _th.SkyTop, bottom = _th.SkyBottom;
            float d = SkyDepth;
            float[] ys = { 0f, _horizon, _horizon + 2f };
            Color[] cs = { top, bottom, bottom };
            for (int i = 0; i < ys.Length; i++)
            {
                _mb.V(ScreenToCamLocal(-10f, ys[i], d), cs[i]);
                _mb.V(ScreenToCamLocal(_w + 10f, ys[i], d), cs[i]);
            }
            _mb.Quad(0, 1, 3, 2);
            _mb.Quad(2, 3, 5, 4);
            _mb.ApplyTo(_sky);
        }

        // Hill height profile (roughly 0..2.6) for the theme's hill shape.
        float Profile(float a)
        {
            if (_th.Hills == "peaks") return 2.6f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(a)), 1.5f) + 0.25f * Mathf.Sin(a * 3.1f);
            if (_th.Hills == "dunes") return 1.25f + 1.05f * Mathf.Sin(a * 0.6f) + 0.2f * Mathf.Sin(a * 1.7f + 0.4f);
            return 1.2f + Mathf.Sin(a) + 0.45f * Mathf.Sin(a * 2.3f + 1.7f);
        }

        // One hill layer, plus snow caps above its snow line and pines along its ridge
        // when the theme has them (later triangles draw over earlier ones).
        void BuildHills(Mesh mesh, float depth, float parallax, float baseY, float amp, float freq, Color fill,
            bool snowLine = false, float treeSize = 0f, int seed = 0)
        {
            _mb.Clear();
            amp *= _th.HillScale;
            float bottom = _horizon + 2f;
            float ToWorld(float sx) => (sx - _w / 2f) / (_h * 0.1f) + _camX * parallax;
            float YAt(float wx) => baseY - amp * Profile(wx * freq);

            int prevTop = -1, prevBot = -1;
            for (float sx = 0f; sx <= _w + 6f; sx += 6f)
            {
                float y = YAt(ToWorld(sx));
                int t = _mb.V(ScreenToCamLocal(sx, y, depth), fill);
                int b = _mb.V(ScreenToCamLocal(sx, bottom, depth), fill);
                if (prevTop >= 0) _mb.Quad(prevTop, t, b, prevBot);
                prevTop = t; prevBot = b;
            }

            if (snowLine && _th.Snow.HasValue)
            {
                var snow = _th.Snow.Value;
                float line = baseY - amp * 1.75f;
                prevTop = prevBot = -1;
                for (float sx = 0f; sx <= _w + 6f; sx += 6f)
                {
                    float y = YAt(ToWorld(sx));
                    float capBottom = Mathf.Max(y, line);
                    int t = _mb.V(ScreenToCamLocal(sx, y, depth), snow);
                    int b = _mb.V(ScreenToCamLocal(sx, capBottom, depth), snow);
                    if (prevTop >= 0) _mb.Quad(prevTop, t, b, prevBot);
                    prevTop = t; prevBot = b;
                }
            }

            if (treeSize > 0f && _th.Trees > 0f)
            {
                // Pines on a fixed world grid, so they scroll with the hills.
                const float step = 0.55f;
                int first = Mathf.FloorToInt(ToWorld(-40f) / step), last = Mathf.CeilToInt(ToWorld(_w + 40f) / step);
                for (int k = first; k <= last; k++)
                {
                    float r = (float)Seeded(k * 7919 + seed)();
                    if (r > _th.Trees) continue;
                    float wx = k * step + r * 0.3f;
                    float sx = (wx - _camX * parallax) * _h * 0.1f + _w / 2f;
                    float y = YAt(wx) + 2f;
                    float h = treeSize * (0.7f + r * 0.6f);
                    int a = _mb.V(ScreenToCamLocal(sx, y - h, depth), _th.TreeColor);
                    int b = _mb.V(ScreenToCamLocal(sx + h * 0.32f, y, depth), _th.TreeColor);
                    int c = _mb.V(ScreenToCamLocal(sx - h * 0.32f, y, depth), _th.TreeColor);
                    _mb.Tri(a, b, c);
                }
            }
            _mb.ApplyTo(mesh);
        }

        void BuildDetails()
        {
            _mb.Clear();
            Color stone = _th.Stone, tuft = _th.Tuft;
            foreach (var d in _detailList)
            {
                float r = d.Size * 0.1f; // world radius (r = size * 0.1 * scale on screen)
                if (d.Stone)
                {
                    _mb.Ellipse(d.X, 0f, r * _kx, r * 0.42f, stone, stone, d.Depth, 18);
                }
                else
                {
                    float width = Mathf.Max(_cssPx * d.Depth / _f, r * 0.16f);
                    for (int i = -1; i <= 1; i++)
                    {
                        var a = new Vector2(d.X + i * r * 0.3f * _kx, 0f);
                        var b = new Vector2(d.X + i * r * 0.55f * _kx, r * (i == 0 ? 1.3f : 0.9f));
                        _mb.Line(a, b, width, tuft, d.Depth);
                    }
                }
            }
            _mb.ApplyTo(_details);
        }

        // Standee geometry in "f-space"; the unit root is scaled by kx horizontally.
        void BuildUnitMeshes(Unit u)
        {
            float h = u.Height;
            float px = _cssPx * u.Depth / _f; // one CSS pixel in world units at this depth
            float w = h * 0.54f, rt = h * 0.27f, rb = h * 0.08f;

            _mb.Clear();
            var shadowCol = Pal.C(P.UnitShadow);
            _mb.Ellipse(0f, 0f, h * 0.42f, h * 0.07f, shadowCol.WithAlpha(P.UnitShadowAlpha), shadowCol.WithAlpha(0f));
            _mb.ApplyTo(u.ShadowMesh);

            _mb.Clear(); _mb.RoundedRect(0f, 0f, w, h, rt, rb, Color.white); _mb.ApplyTo(u.BodyMesh);
            _mb.Clear(); _mb.RoundedRect(0f, -2f * px, w, h, rt, rb, Color.white); _mb.ApplyTo(u.DropMesh);
            float s1 = 3f * px, s2 = 9f * px;
            _mb.Clear(); _mb.RoundedRect(0f, 0f, w + 2 * s1, h + 2 * s1, rt + s1, rb + s1, Color.white); _mb.ApplyTo(u.RingAccentMesh);
            _mb.Clear(); _mb.RoundedRect(0f, 0f, w + 2 * s2, h + 2 * s2, rt + s2, rb + s2, Color.white); _mb.ApplyTo(u.RingSoftMesh);

            u.Body.transform.localPosition = new Vector3(0f, h / 2f, 0f);
        }

        // ---------- State ----------

        public void Sync(GameState state)
        {
            if (_enemies.Count != state.Waves.Count)
            {
                foreach (var e in _enemies)
                {
                    foreach (var o in new Object[] { e.ShadowMesh, e.BodyMesh, e.DropMesh, e.RingAccentMesh, e.RingSoftMesh,
                                 e.ShadowMat, e.BodyMat, e.DropMat, e.RingAccentMat, e.RingSoftMat, e.Root })
                    {
                        _owned.Remove(o);
                        Kill(o);
                    }
                }
                _enemies.Clear();
                for (int i = 0; i < state.Waves.Count; i++)
                {
                    var w = state.Waves[i];
                    var u = MakeUnit($"Enemy_{i}_{w.Name}", true, w.Boss, w.Boss ? F.BossHeight : F.MinionHeight, F.EnemyDepth, Pal.C(P.Enemy));
                    u.Label = w.Name; u.Glyph = ""; u.WaveIndex = i;
                    if (_w > 0) BuildUnitMeshes(u);
                    _enemies.Add(u);
                }
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                var w = state.Waves[i];
                e.Current = i == state.WaveIndex && w.Hp > 0;
                SetDefeated(e, w.Hp <= 0);
            }
        }

        void SetDefeated(Unit u, bool defeated)
        {
            if (u.Defeated == defeated) return;
            u.Defeated = defeated;
            u.AlphaFrom = u.Alpha;
            u.AlphaTo = defeated ? 0f : 1f;
            u.AlphaStart = Time.unscaledTime;
        }

        public void Flinch(int waveIndex)
        {
            if (waveIndex < 0 || waveIndex >= _enemies.Count) return;
            _enemies[waveIndex].FlinchStart = Time.unscaledTime; // restart the flinch animation
        }

        // ---------- Camera ----------

        public IEnumerator WalkTo(int waveIndex)
        {
            int gen = ++_walkGen;
            float fromCam = _camX, fromParty = _partyX;
            float toCam = waveIndex * F.Spacing + F.CamOffset, toParty = waveIndex * F.Spacing + F.PartyOffset;
            float start = Time.unscaledTime;
            foreach (var p in _party) { p.Walking = true; p.WalkStart = start; }
            while (true)
            {
                if (gen != _walkGen) yield break;
                float t = Mathf.Min(1f, (Time.unscaledTime - start) / (T.WalkMs * Speed.Factor / 1000f));
                float e = Ease.InOutQuad(t);
                _camX = fromCam + (toCam - fromCam) * e;
                _partyX = fromParty + (toParty - fromParty) * e;
                if (t >= 1f) break;
                yield return null;
            }
            foreach (var p in _party) p.Walking = false;
        }

        public void Reset(int waveIndex = 0)
        {
            _walkGen++;
            _camX = waveIndex * F.Spacing + F.CamOffset;
            _partyX = waveIndex * F.Spacing + F.PartyOffset;
            foreach (var p in _party) p.Walking = false;
        }

        // ---------- Frame ----------

        public void Tick()
        {
            if (!Mathf.Approximately(_w, _cam.pixelWidth) || !Mathf.Approximately(_h, _cam.pixelHeight)) Resize();

            _cam.transform.position = new Vector3(_camX, F.CamHeight, 0f);
            _cam.projectionMatrix = Projection();
            if (_backdropTex != null) DrawBackdrop();

            BuildHills(_hillFar, HillFarDepth, 0.06f, _horizon - _h * 0.06f, _h * 0.04f, 0.22f, _th.HillFar, snowLine: true);
            BuildHills(_hillMid, HillMidDepth, 0.18f, _horizon - _h * 0.025f, _h * 0.025f, 0.42f, _th.HillMid,
                snowLine: true, treeSize: _h * 0.03f, seed: 1);
            BuildHills(_hillNear, HillNearDepth, 0.35f, _horizon - _h * 0.004f, _h * 0.014f, 0.75f, _th.HillNear,
                treeSize: _h * 0.05f, seed: 2);

            float now = Time.unscaledTime;
            foreach (var p in _party) PlaceUnit(p, _partyX + p.Dx, now);
            foreach (var e in _enemies) PlaceUnit(e, e.WaveIndex * F.Spacing, now);
        }

        Matrix4x4 Projection()
        {
            float n = _cam.nearClipPlane, fa = _cam.farClipPlane;
            var m = Matrix4x4.zero;
            m[0, 0] = 2f * _fx / _w;
            m[1, 1] = 2f * _f / _h;
            m[1, 2] = -(1f - 2f * F.HorizonFrac); // shifts the horizon to 38% from the top
            m[2, 2] = -(fa + n) / (fa - n);
            m[2, 3] = -2f * fa * n / (fa - n);
            m[3, 2] = -1f;
            return m;
        }

        public Vector2 ProjectPx(float x, float y, float depth) =>
            new Vector2(_w / 2f + _fx * (x - _camX) / depth, _horizon + _f * (F.CamHeight - y) / depth);

        void PlaceUnit(Unit u, float x, float now)
        {
            u.Root.transform.localPosition = new Vector3(x, 0f, u.Depth);
            u.Root.transform.localScale = new Vector3(_kx, 1f, 1f);

            // Opacity transition (delay .35s, duration .5s, --ease), both scaled by speed.
            if (u.AlphaStart >= 0f)
            {
                float delay = T.UnitFadeDelayMs * Speed.Factor / 1000f, dur = T.UnitFadeMs * Speed.Factor / 1000f;
                float k = Mathf.Clamp01((now - u.AlphaStart - delay) / Mathf.Max(dur, 1e-4f));
                u.Alpha = Mathf.Lerp(u.AlphaFrom, u.AlphaTo, Ease.Out.Evaluate(k));
                if (k >= 1f) u.AlphaStart = -1f;
            }

            // Flinch: 0% none, 30% translateX(8%) rotate(3deg), 100% none.
            float dx = 0f, rot = 0f;
            if (u.FlinchStart >= 0f)
            {
                float dur = T.FlinchMs * Speed.Factor / 1000f;
                float k = (now - u.FlinchStart) / Mathf.Max(dur, 1e-4f);
                if (k >= 1f) u.FlinchStart = -1f;
                else
                {
                    float amt = k < 0.3f ? Ease.Out.Evaluate(k / 0.3f) : 1f - Ease.Out.Evaluate((k - 0.3f) / 0.7f);
                    dx = 0.08f * u.Height * 0.54f * amt;
                    rot = 3f * amt;
                }
            }

            // Walking bob: translateY(-6%) at 50%, ease-in-out, looping.
            float dy = 0f;
            if (u.Walking)
            {
                float period = T.BobMs * Speed.Factor / 1000f;
                float ph = Mathf.Repeat((now - u.WalkStart) / Mathf.Max(period, 1e-4f), 1f);
                float amt = ph < 0.5f ? Ease.CssEaseInOut.Evaluate(ph / 0.5f) : 1f - Ease.CssEaseInOut.Evaluate((ph - 0.5f) / 0.5f);
                dy = 0.06f * u.Height * amt;
            }

            u.Body.transform.localPosition = new Vector3(dx, u.Height / 2f + dy, 0f);
            u.Body.transform.localRotation = Quaternion.Euler(0f, 0f, -rot); // CSS rotate() is clockwise

            bool ring = u.IsEnemy && u.Current;
            u.RingAccent.enabled = ring;
            u.RingSoft.enabled = ring;
            u.DropShadow.enabled = !ring;

            SetAlpha(u.ShadowMat, Color.white, u.Alpha);
            SetAlpha(u.BodyMat, u.BodyColor, u.Alpha);
            SetAlpha(u.DropMat, new Color(0f, 0f, 0f, 0.12f), u.Alpha);
            SetAlpha(u.RingAccentMat, Pal.C(P.Accent), u.Alpha);
            SetAlpha(u.RingSoftMat, Pal.C(P.AccentSoft), u.Alpha);

            u.FeetPx = ProjectPx(x, 0f, u.Depth);
            u.SizePx = u.Height * _f / u.Depth;
            u.BodyCenterPx = ProjectPx(x + dx * _kx, u.Height / 2f + dy, u.Depth);
            u.BodyRotDeg = rot;
        }

        static void SetAlpha(Material m, Color c, float alpha)
        {
            c.a *= alpha;
            m.SetColor("_BaseColor", c);
        }
    }
}
