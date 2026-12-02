// The enemy's health bar (the web version's hpbar.js). Health drops hit by hit, at the
// moment each hit lands (BattleFx schedules them with the damage numbers): every hit is a
// fixed-length motion that starts hard and eases out, so a bigger hit moves faster, and
// hits close together overlap. Each impact also jolts the bar and flashes the chunk it
// knocked off. The damage preview (hovered card or queued sequence) sits on the bar's right
// end; once cards are played, their part freezes its left edge and drains with the health
// until it is used up, while the preview of anything still queued waits on its left.
// Enough damage to kill turns the bar red and a red pill left of the numbers says so.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class HpBar : MonoBehaviour
{
    [SerializeField] RectTransform track;
    [SerializeField] UIShape fill;
    [SerializeField] UIShape preview;
    [SerializeField] UIShape drain;
    [Tooltip("The flash of a knocked-off chunk (copied for each hit; hidden itself).")]
    [SerializeField] UIShape chip;
    [SerializeField] TMP_Text label;
    [Tooltip("The lethal tag: a pill (its Text inside) set just left of the label's numbers, shown when the damage would kill.")]
    [SerializeField] RectTransform lethalTag;
    [SerializeField] TMP_Text lethalText;
    [Tooltip("The pill's padding around its word (x: each side, y: top and bottom).")]
    [SerializeField] Vector2 lethalPadding = new Vector2(9f, 2.25f);
    [Tooltip("Space between the lethal tag (or the damage) and the numbers.")]
    [SerializeField] float labelGap = 9f;

    [Header("Timing")]
    [SerializeField] float hitTime = 0.26f;
    [SerializeField] float chipTime = 0.32f;
    [SerializeField] float kickTime = 0.18f;
    [Tooltip("The preview's width and right end ease to new values over these times.")]
    [SerializeField] float previewWidthTime = 0.25f;
    [SerializeField] float previewMoveTime = 0.35f;
    [Tooltip("The preview pulses between these opacities, one way in this time.")]
    [SerializeField] Vector2 pulse = new Vector2(0.7f, 1f);
    [SerializeField] float pulseTime = 1.1f;

    [Header("Colors")]
    [SerializeField] Color fillColor = Hex("#f2a65a");
    [SerializeField] Color previewColor = Hex("#fbe7c4");
    [SerializeField] Color lethalFill = Hex("#e0524a");
    [SerializeField] Color lethalPreview = Hex("#ff9186");
    [SerializeField] Color damageInk = Hex("#fff4dc");

    string _key;
    int _max = 1, _hpNow;
    float _shown;
    (float from, float to, float start, float dur)? _tween;
    int _pending, _preview, _landed;
    bool _lethal, _frozenLethal, _holding;
    float? _frozen;
    // The preview's eased right end and width (CSS transitions).
    Ease _pRight, _pWidth;
    readonly List<UIShape> _chips = new();
    Coroutine _kick;

    struct Ease
    {
        public float From, To, Start, Time;
        public float Value(float now) => Time <= 0f || now >= Start + Time ? To : Mathf.Lerp(From, To, WorldMap.FadeEase((now - Start) / Time));
        public bool Moving(float now) => Time > 0f && now < Start + Time + 0.05f;
        public void Set(float to, float now, float time)
        {
            if (Mathf.Approximately(to, To)) return;
            From = Value(now); To = to; Start = now; Time = time;
        }
    }

    void OnEnable() => Language.Changed += Draw;
    void OnDisable() => Language.Changed -= Draw;

    // Every render: the current enemy and what the player is previewing.
    public void Sync(int hp, int maxHp, string enemyKey, int previewDamage)
    {
        float now = Time.unscaledTime;
        if (enemyKey != _key)
        {
            _key = enemyKey;
            _shown = hp;
            _tween = null;
            _pending = 0;
            _frozen = null;
            _holding = false;
            _pRight = new Ease { To = (float)hp / maxHp };
            _pWidth = new Ease();
        }
        else if (_pending == 0 && _tween == null) _shown = hp; // changed without hits
        _max = Mathf.Max(1, maxHp);
        _hpNow = hp;
        _preview = previewDamage;
        _lethal = previewDamage > 0 && previewDamage >= hp;
        _pRight.Set((float)_hpNow / _max, now, previewMoveTime);
        _pWidth.Set((float)_preview / _max, now, previewWidthTime);
        Draw();
    }

    // Cards were just played that deal `amount`: keep the preview's left edge there and let
    // it drain as the hits land. With hold, it stays through a sequence until Release.
    public void Freeze(int amount, bool hold = false)
    {
        if (amount <= 0) return;
        _frozen = Mathf.Max(0f, (_frozen ?? _shown) - amount);
        _frozenLethal = _frozen <= 0f;
        _landed = 0;
        _holding = hold;
        Draw();
    }

    public void Release()
    {
        _holding = false;
        Draw();
    }

    // A hit was scheduled; the token keeps a hit meant for an earlier enemy from landing here.
    public string ExpectHit()
    {
        _pending++;
        return _key;
    }

    public void Hit(int amount, string token)
    {
        if (token != _key) return;
        _pending = Mathf.Max(0, _pending - 1);
        _landed++;
        float before = _tween?.to ?? _shown;
        float to = Mathf.Max(0f, before - amount);
        _tween = (_shown, to, Time.unscaledTime, hitTime);
        Impact(before, to);
    }

    void Update()
    {
        if (_tween is { } t)
        {
            float k = Mathf.Min(1f, (Time.unscaledTime - t.start) / t.dur);
            _shown = t.from + (t.to - t.from) * (1f - Mathf.Pow(1f - k, 4f)); // most of the drop up front
            if (k >= 1f) { _shown = t.to; _tween = null; }
            Draw();
            return;
        }
        // Otherwise only while the preview pulses or eases, or a played preview drains.
        float now = Time.unscaledTime;
        if (_pending > 0 || _frozen != null || _pWidth.To > 0f || _pWidth.Moving(now) || _pRight.Moving(now)) Draw();
    }

    // The jolt: the bar kicks and the lost chunk flashes white, then fades.
    void Impact(float from, float to)
    {
        if (from <= to) return;
        if (_kick != null) StopCoroutine(_kick);
        _kick = StartCoroutine(Kick());
        var c = _chips.Find(x => !x.gameObject.activeSelf);
        if (c == null)
        {
            c = Instantiate(chip, chip.transform.parent);
            c.name = "Chip";
            _chips.Add(c);
        }
        c.transform.SetAsLastSibling();
        c.gameObject.SetActive(true);
        Span(c.rectTransform, to / _max, from / _max);
        StartCoroutine(ChipFlash(c));
    }

    IEnumerator ChipFlash(UIShape c)
    {
        // Opacity 1, 0.85 at a quarter, then 0 (ease-out).
        for (float t = 0f; t < chipTime; t += Time.unscaledDeltaTime)
        {
            float k = t / chipTime;
            c.color = new Color(1f, 1f, 1f, k < 0.25f ? Mathf.Lerp(1f, 0.85f, EaseOut(k / 0.25f)) : Mathf.Lerp(0.85f, 0f, EaseOut((k - 0.25f) / 0.75f)));
            yield return null;
        }
        c.gameObject.SetActive(false);
    }

    IEnumerator Kick()
    {
        // translate 0 → (-3, 1.5) at 25% → (2, -1) at 55% → 0, in CSS pixels (y down).
        var keys = new[] { (0f, Vector2.zero), (0.25f, new Vector2(-3.375f, -1.6875f)), (0.55f, new Vector2(2.25f, 1.125f)), (1f, Vector2.zero) };
        for (float t = 0f; t < kickTime; t += Time.unscaledDeltaTime)
        {
            float k = t / kickTime;
            int i = k < 0.25f ? 0 : k < 0.55f ? 1 : 2;
            float seg = (k - keys[i].Item1) / (keys[i + 1].Item1 - keys[i].Item1);
            track.anchoredPosition = Vector2.Lerp(keys[i].Item2, keys[i + 1].Item2, EaseOut(seg));
            yield return null;
        }
        track.anchoredPosition = Vector2.zero;
        _kick = null;
    }

    void Draw()
    {
        if (fill == null) return;
        float now = Time.unscaledTime;
        // A played preview is used up once its hits have landed and the health has settled.
        if (_frozen != null && _landed > 0 && _tween == null && _pending == 0 && (!_holding || _shown <= _frozen + 0.01f)) _frozen = null;

        Span(fill.rectTransform, 0f, _shown / _max);
        // Played damage: from the drawn health down to where those hits end.
        bool draining = _frozen != null;
        float drainLeft = draining ? Mathf.Min(_shown, _frozen.Value) : _shown;
        Span(drain.rectTransform, drainLeft / _max, _shown / _max);
        drain.gameObject.SetActive(draining && _shown > drainLeft);
        // Still choosing: the preview's right end is the health once every played hit lands.
        float right = _pRight.Value(now), width = _pWidth.Value(now);
        Span(preview.rectTransform, right - width, right);
        preview.gameObject.SetActive(width > 0.0005f);

        bool isLethal = _lethal || (draining && _frozenLethal);
        fill.FillColor = isLethal ? lethalFill : fillColor;
        var pc = isLethal ? lethalPreview : previewColor;
        float wave = Mathf.PingPong(now / pulseTime, 1f);
        pc.a = Mathf.Lerp(pulse.x, pulse.y, Mathf.SmoothStep(0f, 1f, wave));
        preview.FillColor = pc;
        drain.FillColor = isLethal ? lethalPreview : previewColor;

        if (!Language.Ready) return;
        int hp = Mathf.CeilToInt(_shown - 0.001f);
        string numbers = $"{hp} / {_max}";
        string head = "";
        if (isLethal)
        {
            // Room for the tag in the text, the tag drawn over it (the label is right-aligned).
            string word = Language.Get("hp.lethal");
            if (lethalText.text != word) lethalText.text = word;
            var size = lethalText.GetPreferredValues(word);
            lethalTag.sizeDelta = new Vector2(size.x, size.y) + lethalPadding * 2f;
            lethalTag.anchoredPosition = new Vector2(-label.GetPreferredValues(numbers).x - labelGap, 0f);
            head = $"<space={lethalTag.sizeDelta.x + labelGap}>";
        }
        else if (_preview > 0) head = $"<b><color=#{ColorUtility.ToHtmlStringRGB(damageInk)}>−{_preview}</color></b><space={labelGap}>";
        if (lethalTag.gameObject.activeSelf != isLethal) lethalTag.gameObject.SetActive(isLethal);
        string text = head + numbers;
        if (label.text != text) label.text = text;
    }

    static void Span(RectTransform r, float left, float right)
    {
        r.anchorMin = new Vector2(Mathf.Clamp01(left), 0f);
        r.anchorMax = new Vector2(Mathf.Clamp01(Mathf.Max(left, right)), 1f);
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static float EaseOut(float x) => WorldMap.Bezier(0f, 0f, 0.58f, 1f, x);
    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
}
