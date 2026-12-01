// The battle field (the web version's scene.js): the party and every wave's enemy stand
// along one long path, placed by the same 2.5D projection as the web game (world x along
// the path, depth into the screen). Each wave's enemy is SPACING further along; between
// waves the camera walks to the next one (the party bobs as it walks) and the backdrop
// pans from its left edge (first wave) to its right edge (last wave). The backdrop is
// drawn overscan times bigger than the screen, centred. In Edit mode it's kept at that
// real shape too (at the first wave's pan), so the prefab shows the art as it plays.
//
// The figures are the placeholder standees (Elf, Mage, Dummy prefabs): sized from their
// projected height like the web's CSS (body 0.54 x 1 of the size, round top, nearly square
// bottom; label 0.1 of the size under the feet). groundOffset moves the whole scene up or
// down onto a backdrop's path (0: the web's placement, feet about halfway down).
// The backdrop can be any width: it fills the screen's height (times overscan) and the
// rest runs off the sides, so a longer picture pans further from wave to wave.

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
    [Tooltip("World units between waves.")]
    [SerializeField] float spacing = 7f;
    [Tooltip("The party's place relative to the current enemy.")]
    [SerializeField] float partyOffset = -7f;
    [Tooltip("The camera's place relative to the current enemy.")]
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
    [SerializeField] float enemyDepth = 10.2f;
    [SerializeField] float minionHeight = 1.3f;
    [SerializeField] float bossHeight = 2.2f;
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
    float _camX, _partyX;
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
    public void Setup(string location, IReadOnlyList<WaveDef> waves)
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
                Height = waves[i].Boss ? bossHeight : minionHeight,
            };
            if (e.Group == null) e.Group = root.gameObject.AddComponent<CanvasGroup>();
            e.Label.Key = $"locations.{location}.{(waves[i].Boss ? "boss" : "minion")}";
            e.Group.alpha = 1f;
            _enemies.Add(e);
        }
        Reset(0);
    }

    public void Reset(int wave)
    {
        _walking = false;
        _camX = wave * spacing + camOffset;
        _partyX = wave * spacing + partyOffset;
        Place();
    }

    // Who is current and who is beaten (after every action).
    public void Sync(Combat c)
    {
        for (int i = 0; i < _enemies.Count; i++)
        {
            var e = _enemies[i];
            bool beaten = i < c.WaveIndex || (i == c.WaveIndex && c.EnemyHp <= 0);
            e.Rings.SetActive(i == c.WaveIndex && !beaten);
            if (beaten && !e.Defeated)
            {
                e.Defeated = true;
                e.Fade = StartCoroutine(FadeOut(e));
            }
        }
    }

    // Walk the camera (and the party with it) to a wave's enemy.
    public IEnumerator WalkTo(int wave)
    {
        float fromCam = _camX, fromParty = _partyX;
        float toCam = wave * spacing + camOffset, toParty = wave * spacing + partyOffset;
        _walking = true;
        _walkStart = Time.unscaledTime;
        for (float t = 0f; t < walkTime; t += Time.unscaledDeltaTime)
        {
            float k = t / walkTime;
            float e = k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;
            _camX = Mathf.Lerp(fromCam, toCam, e);
            _partyX = Mathf.Lerp(fromParty, toParty, e);
            Place();
            yield return null;
        }
        _camX = toCam;
        _partyX = toParty;
        _walking = false;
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

    public Vector2 TargetPoint(int wave, RectTransform space) =>
        wave < _enemies.Count ? (Vector2)space.InverseTransformPoint(Chest(_enemies[wave].Root, 0.42f)) : Vector2.zero;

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
        for (float t = 0f; t < flinchTime; t += Time.unscaledDeltaTime)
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

    IEnumerator FadeOut(Enemy e)
    {
        yield return new WaitForSecondsRealtime(fadeDelay);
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
        float k = Mathf.Repeat((Time.unscaledTime - _walkStart) / bobTime, 1f);
        float up = k < 0.5f ? Mathf.SmoothStep(0f, 1f, k * 2f) : Mathf.SmoothStep(1f, 0f, (k - 0.5f) * 2f);
        Bob(elf, elfPlace, up);
        Bob(mage, magePlace, up);
    }

    void Bob(RectTransform unit, Vector3 place, float up)
    {
        var body = (RectTransform)unit.Find("Body");
        body.anchoredPosition = new Vector2(0f, up * bobHeight * body.rect.height);
    }

    // ---------- Placing ----------

    void Place()
    {
        PlaceUnit(elf, _partyX + elfPlace.x, elfPlace.y, elfPlace.z);
        PlaceUnit(mage, _partyX + magePlace.x, magePlace.y, magePlace.z);
        if (!_walking)
        {
            ((RectTransform)elf.Find("Body")).anchoredPosition = Vector2.zero;
            ((RectTransform)mage.Find("Body")).anchoredPosition = Vector2.zero;
        }
        for (int i = 0; i < _enemies.Count; i++)
            PlaceUnit(_enemies[i].Root, i * spacing, enemyDepth, _enemies[i].Height);

        // The Combo counter: over the middle of the party, above its tallest head.
        var a = Project(_partyX + elfPlace.x, elfPlace.y);
        var b = Project(_partyX + magePlace.x, magePlace.y);
        float top = Mathf.Min(a.y - elfPlace.z * a.z, b.y - magePlace.z * b.z);
        combo.anchoredPosition = new Vector2((a.x + b.x) / 2f, -(top - comboGap));

        // The backdrop pans across the waves.
        int last = Mathf.Max(1, _enemies.Count - 1);
        PlaceBackdrop(Mathf.Clamp01((_camX - camOffset) / (last * spacing)));
    }

    // The backdrop at its real shape: the screen's height times overscan, as wide as the
    // picture makes it, panned by progress (0: its left edge, first wave; 1: its right edge).
    void PlaceBackdrop(float progress)
    {
        if (backdrop == null) return;
        var art = backdrop.sprite != null ? backdrop.sprite.rect.size : new Vector2(W, H);
        float scale = Mathf.Max(W / art.x, H / art.y) * overscan;
        var size = art * scale;
        var r = backdrop.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = size;
        r.anchoredPosition = new Vector2(-(size.x - W) * progress, -(H - size.y) / 2f);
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
        if (glyph != null) glyph.fontSize = size * 0.2f;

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
