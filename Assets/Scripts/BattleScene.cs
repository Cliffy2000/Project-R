// The battle field. The backdrop is the map: a long strip of path at the screen's height
// (times overscan). Each wave's enemy stands at a fixed spot on it, spread evenly from the
// first fight (the left of the map) to the last (its right end). The party walks along the
// map from enemy to enemy and the view follows it, so the map and the enemies move together
// on screen while the party keeps its place. A longer picture spreads the enemies further.
//
// The figures are the placeholder standees (Elf, Mage, Dummy prefabs). Their sizes and
// heights on screen come once from the web version's 2.5D projection (camHeight, horizon,
// focal, depths), when a fight starts; groundOffset moves them onto the backdrop's path.
// In Edit mode the backdrop is kept at its real shape (see Update).

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[ExecuteAlways] // in Edit mode it only keeps the backdrop at its real shape (see Update)
public sealed class BattleScene : MonoBehaviour
{
    [Header("Projection (the web scene's numbers)")]
    [SerializeField] float camHeight = 2f;
    [Tooltip("The horizon's height, as a fraction of the screen's.")]
    [SerializeField] float horizon = 0.2f;
    [Tooltip("Focal length, as a fraction of the screen's height.")]
    [SerializeField] float focal = 1.4f;
    [Tooltip("The sideways focal length is at most this fraction of the screen's width.")]
    [SerializeField] float focalMaxWidth = 0.78f;
    [Tooltip("The party's place relative to the enemy it fights (projection units).")]
    [SerializeField] float partyOffset = -7f;
    [Tooltip("The projection's camera relative to the enemy (sets where on screen the fight sits).")]
    [SerializeField] float camOffset = -3.5f;
    [Tooltip("Pixels the whole scene moves down (negative: up), onto the backdrop's path.")]
    [SerializeField] float groundOffset = 0f;
    [SerializeField] float walkTime = 1.6f;
    [Tooltip("The walking bob: its period, and its height as a fraction of a figure's size.")]
    [SerializeField] float bobTime = 0.4f;
    [SerializeField] float bobHeight = 0.06f;

    [Header("Party")]
    [SerializeField] RectTransform elf;
    [SerializeField] Vector3 elfPlace = new Vector3(0f, 9.4f, 1.5f); // x offset, depth, height
    [SerializeField] RectTransform mage;
    [SerializeField] Vector3 magePlace = new Vector3(-1.6f, 10.8f, 1.5f);

    [Header("Enemies")]
    [Tooltip("The enemy standee each wave's enemy is made from (hidden itself).")]
    [SerializeField] RectTransform enemyTemplate;
    [Tooltip("Enemies' heights are their own (Data/enemies.json).")]
    [SerializeField] float enemyDepth = 10.2f;
    [Tooltip("The current enemy's rings: a solid one and a soft one around it (CSS box-shadow 3px and 9px).")]
    [SerializeField] float ringSolid = 3.375f;
    [SerializeField] float ringSoft = 10.125f;
    [Tooltip("A defeated enemy fades out after this delay, over this time.")]
    [SerializeField] float fadeDelay = 0.35f;
    [SerializeField] float fadeTime = 0.5f;
    [Tooltip("A hit enemy's flinch: its time, sideways shove (fraction of its width) and tilt.")]
    [SerializeField] float flinchTime = 0.28f;
    [SerializeField] float flinchShove = 0.08f;
    [SerializeField] float flinchTilt = 3f;

    [Header("Backdrop")]
    [SerializeField] UnityEngine.UI.Image backdrop;
    [SerializeField] float overscan = 1f;

    [Header("Combo")]
    [Tooltip("The Combo counter floats this many pixels above the party's tallest head.")]
    [SerializeField] RectTransform combo;
    [SerializeField] float comboGap = 15.75f;

    sealed class Enemy
    {
        public RectTransform Root, Body;
        public CanvasGroup Group;
        public GameObject Rings;
        public LocalizedText Label;
        public float Height;
        public bool Defeated;
        public Coroutine Fade, Flinch;
    }

    readonly List<Enemy> _enemies = new();
    float _camX, _partyX;  // the projection's camera and party (fixed: only sizes and heights come from it)
    float _view;           // how far along the map the view is, in pixels
    float _enemyX0;        // the first enemy's place on screen (and on the map)
    bool _walking;
    float _walkStart;
    const float W = 1920f, H = 1080f;

    public bool Walking => _walking;

    // Screen point (canvas pixels, from the top left) and scale for a world spot.
    Vector3 Project(float x, float depth)
    {
        float f = H * focal;
        float fx = Mathf.Min(f, W * focalMaxWidth);
        return new Vector3(W / 2f + fx * (x - _camX) / depth, H * horizon + f * camHeight / depth + groundOffset, f / depth);
    }

    // A location's enemies, one per wave, and the camera at its first wave.
    public void Setup(IReadOnlyList<WaveDef> waves)
    {
        foreach (var e in _enemies) Destroy(e.Root.gameObject);
        _enemies.Clear();
        enemyTemplate.gameObject.SetActive(false);
        for (int i = 0; i < waves.Count; i++)
        {
            var root = (RectTransform)Instantiate(enemyTemplate, enemyTemplate.parent).transform;
            root.name = $"Enemy {i + 1}";
            root.gameObject.SetActive(true);
            root.SetSiblingIndex(enemyTemplate.GetSiblingIndex());
            var e = new Enemy
            {
                Root = root,
                Body = (RectTransform)root.Find("Body"),
                Group = root.GetComponent<CanvasGroup>(),
                Rings = root.Find("Rings").gameObject,
                Label = root.Find("Label").GetComponent<LocalizedText>(),
                Height = waves[i].Enemy.Height,
            };
            if (e.Group == null) e.Group = root.gameObject.AddComponent<CanvasGroup>();
            e.Label.Key = $"enemies.{waves[i].Enemy.Id}.name";
            e.Group.alpha = 1f;
            _enemies.Add(e);
        }
        Reset(0);
    }

    public void Reset(int wave)
    {
        _walking = false;
        _camX = camOffset;
        _partyX = partyOffset;
        SizeAll();
        _view = ViewAt(wave);
        Place();
    }

    // The map's length (the backdrop at the screen's height), an enemy's spot on it, and
    // where the view stands for a wave's fight (the party keeps its place on screen).
    float MapLength()
    {
        var art = backdrop != null && backdrop.sprite != null ? backdrop.sprite.rect.size : new Vector2(W, H);
        return art.x * Mathf.Max(W / art.x, H / art.y) * overscan;
    }

    float SpotOf(int i)
    {
        int n = _enemies.Count;
        float last = MapLength() - (W - _enemyX0); // the last fight sits where the map ends
        return n <= 1 ? _enemyX0 : Mathf.Lerp(_enemyX0, Mathf.Max(_enemyX0, last), (float)i / (n - 1));
    }

    float ViewAt(int wave) => Mathf.Clamp(SpotOf(wave) - _enemyX0, 0f, Mathf.Max(0f, MapLength() - W));

    // Who is current and who is beaten (after every action).
    // holdDefeat: seconds before a just-beaten enemy starts to fade (its card's effects still playing).
    public void Sync(Combat c, float holdDefeat = 0f)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            var e = _enemies[i];
            bool beaten = i < c.WaveIndex || (i == c.WaveIndex && c.EnemyHp <= 0);
            e.Rings.SetActive(i == c.WaveIndex && !beaten);
            if (beaten && !e.Defeated)
            {
                e.Defeated = true;
                e.Fade = StartCoroutine(FadeOut(e, holdDefeat));
                if (i == c.WaveIndex) Sfx.Play(i == _enemies.Count - 1 ? "boss_defeated" : "defeated", delay: holdDefeat);
            }
        }
    }

    // The party walks along the map to a wave's enemy; the view follows it.
    public IEnumerator WalkTo(int wave)
    {
        float from = _view, to = ViewAt(wave);
        _walking = true;
        _walkStart = Time.time;
        for (float t = 0f; t < walkTime; t += Time.deltaTime)
        {
            float k = t / walkTime;
            _view = Mathf.Lerp(from, to, k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f);
            Place();
            yield return null;
        }
        _view = to;
        _walking = false;
        Bob(elf, 0f);
        Bob(mage, 0f);
        Place();
    }

    // Where a hit starts (the attacking party member's chest; the party's middle for a hit with
    // no card) and where it lands (the enemy's body), in the given space.
    public Vector2 AttackerPoint(CardView.Owner? owner, RectTransform space)
    {
        Vector3 world = owner == CardView.Owner.Elf ? Chest(elf, 0.35f) : owner == CardView.Owner.Mage ? Chest(mage, 0.3f)
            : (Chest(elf, 0.35f) + Chest(mage, 0.3f)) / 2f;
        return space.InverseTransformPoint(world);
    }

    // The party member who plays a card of this owner.
    public RectTransform Caster(CardView.Owner owner) => owner == CardView.Owner.Elf ? elf : mage;

    // The top of the enemy's head, for things that rise from it.
    public Vector2 HeadPoint(int wave, RectTransform space) =>
        wave < _enemies.Count ? (Vector2)space.InverseTransformPoint(Chest(_enemies[wave].Root, 0f)) : Vector2.zero;

    public Vector2 TargetPoint(int wave, RectTransform space) =>
        wave < _enemies.Count ? (Vector2)space.InverseTransformPoint(Chest(_enemies[wave].Root, 0.42f)) : Vector2.zero;

    // The enemy's height, head to feet, in space's units.
    public float EnemyHeight(int wave, RectTransform space) => wave < _enemies.Count
        ? Vector2.Distance(space.InverseTransformPoint(Chest(_enemies[wave].Root, 0f)), space.InverseTransformPoint(Chest(_enemies[wave].Root, 1f)))
        : 0f;

    // A point down a standee's body: fromTop 0 is its head, 1 its feet.
    static Vector3 Chest(RectTransform unit, float fromTop)
    {
        var body = (RectTransform)unit.Find("Body");
        return body.TransformPoint(new Vector3(0f, body.rect.height * (1f - fromTop), 0f));
    }

    // The current enemy: its standee, and the point the damage numbers rise from.
    public RectTransform EnemyAt(int wave) => wave < _enemies.Count ? _enemies[wave].Root : null;
    public float EnemySize(int wave) => wave < _enemies.Count ? _enemies[wave].Body.rect.height : 0f;

    public void Flinch(int wave)
    {
        if (wave >= _enemies.Count) return;
        var e = _enemies[wave];
        if (e.Flinch != null) StopCoroutine(e.Flinch);
        e.Flinch = StartCoroutine(FlinchRoutine(e));
    }

    IEnumerator FlinchRoutine(Enemy e)
    {
        // Keyframes 0, 30% (shoved and tilted), 100%, each eased like the web's --ease.
        float width = e.Body.rect.width;
        for (float t = 0f; t < flinchTime; t += Time.deltaTime)
        {
            float k = t / flinchTime;
            float p = k < 0.3f ? WorldMap.FadeEase(k / 0.3f) : 1f - WorldMap.FadeEase((k - 0.3f) / 0.7f);
            e.Body.anchoredPosition = new Vector2(width * flinchShove * p, 0f);
            e.Body.localRotation = Quaternion.Euler(0f, 0f, -flinchTilt * p);
            yield return null;
        }
        e.Body.anchoredPosition = Vector2.zero;
        e.Body.localRotation = Quaternion.identity;
        e.Flinch = null;
    }

    IEnumerator FadeOut(Enemy e, float hold)
    {
        yield return new WaitForSeconds(hold + fadeDelay);
        yield return WorldMap.Animate(fadeTime, WorldMap.FadeEase, k => e.Group.alpha = 1f - k);
    }

    Sprite _placedSprite;
    float _placedOverscan;

    void Update()
    {
        // Edit mode: show the backdrop as it will be at the first wave, whenever its picture
        // (or the overscan) changes, so figures can be laid out over the real art.
        if (!Application.isPlaying)
        {
            if (backdrop != null && (backdrop.sprite != _placedSprite || overscan != _placedOverscan))
            {
                _placedSprite = backdrop.sprite;
                _placedOverscan = overscan;
                PlaceBackdrop(0f);
            }
            return;
        }
        if (!_walking) return;
        // The party bobs while it walks (CSS: up 6% and back every 0.4 s, ease-in-out).
        float k = Mathf.Repeat((Time.time - _walkStart) / bobTime, 1f);
        float up = k < 0.5f ? Mathf.SmoothStep(0f, 1f, k * 2f) : Mathf.SmoothStep(1f, 0f, (k - 0.5f) * 2f);
        Bob(elf, up);
        Bob(mage, up);
    }

    // A language change gives the party's boxes new names and sizes (their LocalizedText sets
    // its own size plus the language's offset, even when the name stays the same, as from
    // English to Chinese): fitted again, after every text has changed.
    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        var a = Glyph(elf); var b = Glyph(mage);
        if (a != null && b != null && (a.text != _namesMatched[0] || b.text != _namesMatched[1] || a.fontSize != _nameSize || b.fontSize != _nameSize)) MatchNames();
    }

    readonly string[] _namesMatched = new string[2];
    float _nameSize = -1f;

    static TMP_Text Glyph(RectTransform unit) => unit != null ? unit.Find("Body/Glyph")?.GetComponent<TMP_Text>() : null;

    // The party's two names at one size: the largest both fit their boxes at (never bigger
    // than PlaceUnit's size for a glyph), so a short name doesn't come out bigger.
    void MatchNames()
    {
        var a = Glyph(elf); var b = Glyph(mage);
        if (a == null || b == null) return;
        float size = Mathf.Min(FitSize(a), FitSize(b));
        foreach (var g in new[] { a, b })
        {
            g.enableAutoSizing = false;
            g.fontSize = size;
        }
        _nameSize = size;
        _namesMatched[0] = a.text;
        _namesMatched[1] = b.text;
    }

    static float FitSize(TMP_Text g)
    {
        float max = g.fontSizeMax;
        g.enableAutoSizing = false;
        g.fontSize = max;
        float room = g.rectTransform.rect.width - g.margin.x - g.margin.z;
        float wide = g.GetPreferredValues(g.text, float.PositiveInfinity, float.PositiveInfinity).x - g.margin.x - g.margin.z;
        return wide > room && wide > 0f ? max * room / wide : max;
    }

    void Bob(RectTransform unit, float up)
    {
        var body = (RectTransform)unit.Find("Body");
        body.anchoredPosition = new Vector2(0f, up * bobHeight * body.rect.height);
    }

    // ---------- Placing ----------

    // Sizes and heights, once per fight: the party where the web placed it, every enemy the
    // size of the first fight's (a boss bigger), and the Combo counter over the party.
    void SizeAll()
    {
        PlaceUnit(elf, _partyX + elfPlace.x, elfPlace.y, elfPlace.z);
        PlaceUnit(mage, _partyX + magePlace.x, magePlace.y, magePlace.z);
        MatchNames();
        _enemyX0 = Project(0f, enemyDepth).x;
        foreach (var e in _enemies) PlaceUnit(e.Root, 0f, enemyDepth, e.Height);

        var a = Project(_partyX + elfPlace.x, elfPlace.y);
        var b = Project(_partyX + magePlace.x, magePlace.y);
        float top = Mathf.Min(a.y - elfPlace.z * a.z, b.y - magePlace.z * b.z);
        combo.anchoredPosition = new Vector2((a.x + b.x) / 2f, -(top - comboGap));
    }

    // Where the view is along the map: the backdrop and the enemies move together.
    void Place()
    {
        PlaceBackdrop(_view);
        for (int i = 0; i < _enemies.Count; i++)
        {
            var r = _enemies[i].Root;
            r.anchoredPosition = new Vector2(SpotOf(i) - _view, r.anchoredPosition.y);
        }
    }

    // The backdrop at its real shape: the screen's height times overscan, as wide as the
    // picture makes it, with the view this many pixels along it.
    void PlaceBackdrop(float view)
    {
        if (backdrop == null) return;
        var art = backdrop.sprite != null ? backdrop.sprite.rect.size : new Vector2(W, H);
        float scale = Mathf.Max(W / art.x, H / art.y) * overscan;
        var size = art * scale;
        var r = backdrop.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = size;
        r.anchoredPosition = new Vector2(-view, -(H - size.y) / 2f);
    }

    // A standee at its feet, sized like the web's CSS from its projected height.
    void PlaceUnit(RectTransform unit, float x, float depth, float height)
    {
        var p = Project(x, depth);
        float size = height * p.z;
        unit.anchorMin = unit.anchorMax = new Vector2(0f, 1f);
        unit.anchoredPosition = new Vector2(p.x, -p.y);

        var body = (RectTransform)unit.Find("Body");
        body.sizeDelta = new Vector2(size * 0.54f, size);
        var shape = body.GetComponent<UIShape>();
        float round = size * 0.27f, flat = size * 0.08f;
        shape.Corners = new Vector4(round, round, flat, flat);
        var glyph = body.Find("Glyph")?.GetComponent<TMP_Text>();
        if (glyph != null)
        {
            // The character's name (in the language), as big as the body's width lets it be.
            glyph.enableAutoSizing = true;
            glyph.fontSizeMax = size * 0.2f;
            glyph.fontSizeMin = size * 0.04f;
            float pad = size * 0.06f;
            glyph.margin = new Vector4(pad, 0f, pad, 0f);
        }

        var shadow = (RectTransform)unit.Find("Shadow");
        shadow.sizeDelta = new Vector2(size * 0.84f, size * 0.14f);
        shadow.GetComponent<UIShape>().Softness = size * 0.07f;

        var label = (RectTransform)unit.Find("Label");
        label.anchoredPosition = new Vector2(0f, -size * 0.1f);

        var rings = unit.Find("Rings");
        if (rings != null)
        {
            SizeRing((RectTransform)rings.Find("Soft"), body.sizeDelta, ringSoft, round, flat);
            SizeRing((RectTransform)rings.Find("Solid"), body.sizeDelta, ringSolid, round, flat);
        }
    }

    static void SizeRing(RectTransform ring, Vector2 body, float spread, float round, float flat)
    {
        ring.sizeDelta = body + new Vector2(spread * 2f, spread * 2f);
        ring.anchoredPosition = new Vector2(0f, -spread);
        ring.GetComponent<UIShape>().Corners = new Vector4(round + spread, round + spread, flat + spread, flat + spread);
    }
}
