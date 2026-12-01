// What a fight's events look like as they happen. Plays a Combat action's events as a short
// timeline: hits start hitGap apart, each with its visual effect (a HitEffect, picked by the
// attack's fx or the hit's keyword; none yet) and lands after that effect's travel time. As
// a hit lands its damage number rises from the enemy, the enemy flinches and the health bar
// drops. The Combo counter above the party updates as each hit lands, in the color of the
// last hit's keyword (Data/keywords.json), hidden at 0, and pops when it changes. A replay
// says so over the enemy.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class BattleFx : MonoBehaviour
{
    [SerializeField] BattleScene scene;
    [SerializeField] HpBar hpBar;

    [Header("Timeline (seconds)")]
    [SerializeField] float hitGap = 0.09f;
    [Tooltip("The hits' visual effects (see HitEffect), found by name.")]
    [SerializeField] HitEffect[] effects = System.Array.Empty<HitEffect>();

    [Header("Combo counter")]
    [SerializeField] CanvasGroup combo;
    [SerializeField] TMP_Text comboNumber;
    [SerializeField] TMP_Text comboLabel;
    [SerializeField] float comboFadeTime = 0.25f;
    [SerializeField] float popTime = 0.22f;
    [SerializeField] float popScale = 1.45f;
    [Tooltip("The number's border (CSS -webkit-text-stroke 2px): thickness (0-1 of the font's outline range) and color. The label gets a thinner one.")]
    [SerializeField] float outline = 0.32f;
    [SerializeField] float labelOutline = 0.22f;
    [SerializeField] Color outlineColor = new Color(0.04f, 0.047f, 0.063f, 0.85f);

    [Header("Damage numbers")]
    [Tooltip("A damage number (copied for each hit; hidden itself). The callout is the Replay word.")]
    [SerializeField] TMP_Text floater;
    [SerializeField] TMP_Text callout;
    [Tooltip("Pixels above the enemy's head a number starts at.")]
    [SerializeField] float floaterGap = 11.25f;
    [SerializeField] float floaterTime = 0.8f;

    readonly List<TMP_Text> _floaters = new();
    readonly Dictionary<string, HitEffect> _effects = new();
    GameData _data;

    // The game's data: the keywords' colors. Called by BattleView once it has loaded it.
    public void Bind(GameData data) => _data = data;

    void Awake()
    {
        // Each text gets its own copy of the font material, with the border on.
        foreach (var (t, w) in new[] { (comboNumber, outline), (comboLabel, labelOutline) })
        {
            var m = t.fontMaterial;
            m.EnableKeyword(ShaderUtilities.Keyword_Outline); // the mobile SDF shader draws it only with this on
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, w);
            m.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
            t.outlineWidth = w;
            t.outlineColor = outlineColor;
        }
        foreach (var e in effects) if (e != null) _effects[e.Id] = e;
    }

    HitEffect EffectFor(Combat.Event hit)
    {
        if (hit.Fx != null && _effects.TryGetValue(hit.Fx, out var named)) return named;
        return hit.Keyword != null && _effects.TryGetValue(hit.Keyword, out var byKeyword) ? byKeyword : null;
    }
    int _comboShown = -1;
    Coroutine _pop, _fade;

    // Plays one action's events. Hits are scheduled now, so the health bar knows they're coming.
    public void Play(List<Combat.Event> events, int wave)
    {
        float delay = 0f, lastImpact = 0f;
        foreach (var e in events)
        {
            switch (e.Kind)
            {
                case Combat.EventKind.Combo:
                {
                    // A hit's Combo shows as it lands; a rune's right away.
                    int value = e.Amount; string kw = e.Keyword;
                    After(Mathf.Max(lastImpact, delay), () => ShowCombo(value, kw));
                    break;
                }
                case Combat.EventKind.NewTurn:
                    After(lastImpact, () => ShowCombo(0, null));
                    break;
                case Combat.EventKind.Replay:
                    After(delay, () => Callout(wave));
                    delay += hitGap;
                    break;
                case Combat.EventKind.Hit:
                {
                    var effect = EffectFor(e);
                    float hitAt = delay + (effect != null ? effect.Travel : 0f);
                    string token = hpBar.ExpectHit();
                    int amount = e.Amount;
                    if (effect != null)
                    {
                        var hit = e;
                        After(delay, () =>
                        {
                            var space = (RectTransform)effect.transform.parent;
                            effect.Play(scene.AttackerPoint(hit.Card?.Def.Owner, space), scene.TargetPoint(wave, space), hit);
                        });
                    }
                    After(hitAt, () =>
                    {
                        Floater(wave, amount);
                        scene.Flinch(wave);
                        hpBar.Hit(amount, token);
                    });
                    lastImpact = Mathf.Max(lastImpact, hitAt);
                    delay += hitGap;
                    break;
                }
            }
        }
    }

    // The big number above the party: hidden at 0, colored by the Combo's keyword, pops when it changes.
    public void ShowCombo(int value, string keyword, bool pop = true)
    {
        bool changed = value != _comboShown;
        _comboShown = value;
        var c = _data != null && keyword != null && _data.DamageKeywords.TryGetValue(keyword, out var k) ? k.Color : _data?.ComboColor ?? Color.white;
        comboNumber.color = c;
        comboLabel.color = c;
        comboNumber.text = value.ToString();
        if (comboNumber.fontMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
            comboNumber.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(c.r, c.g, c.b, 0.6f));
        float target = value > 0 ? 1f : 0f;
        if (!Mathf.Approximately(combo.alpha, target))
        {
            if (_fade != null) StopCoroutine(_fade);
            float from = combo.alpha;
            _fade = StartCoroutine(WorldMap.Animate(comboFadeTime, k => k, k => combo.alpha = Mathf.Lerp(from, target, k)));
        }
        if (pop && changed && value > 0)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(popTime, WorldMap.FadeEase, k => comboNumber.rectTransform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, k)));
        }
    }

    void Floater(int wave, int amount)
    {
        var t = _floaters.Find(f => !f.gameObject.activeSelf);
        if (t == null)
        {
            t = Instantiate(floater, floater.transform.parent);
            t.name = "Damage";
            _floaters.Add(t);
        }
        t.text = amount.ToString();
        StartCoroutine(Rise(t, wave));
    }

    void Callout(int wave)
    {
        var t = Instantiate(callout, callout.transform.parent);
        t.name = "Replay";
        t.text = Language.Get("fx.replay");
        t.fontStyle |= FontStyles.UpperCase;
        StartCoroutine(Rise(t, wave, destroy: true));
    }

    // CSS float-up: from 8 px low at 0.7 scale and invisible, to 6 px up at 1.1 scale at 20%,
    // to 48 px up, fading out.
    IEnumerator Rise(TMP_Text t, int wave, bool destroy = false)
    {
        var enemy = scene.EnemyAt(wave);
        var r = t.rectTransform;
        t.transform.SetAsLastSibling();
        t.gameObject.SetActive(true);
        Vector2 at = (Vector2)r.parent.InverseTransformPoint(enemy.position) + new Vector2(0f, scene.EnemySize(wave) + floaterGap);
        for (float time = 0f; time < floaterTime; time += Time.unscaledDeltaTime)
        {
            float k = time / floaterTime;
            float y, s, a;
            if (k < 0.2f)
            {
                float p = WorldMap.FadeEase(k / 0.2f);
                y = Mathf.Lerp(-9f, 6.75f, p); s = Mathf.Lerp(0.7f, 1.1f, p); a = p;
            }
            else
            {
                float p = WorldMap.FadeEase((k - 0.2f) / 0.8f);
                y = Mathf.Lerp(6.75f, 54f, p); s = Mathf.Lerp(1.1f, 1f, p); a = 1f - p;
            }
            r.anchoredPosition = at + new Vector2(0f, y);
            r.localScale = Vector3.one * s;
            t.alpha = a;
            yield return null;
        }
        if (destroy) Destroy(t.gameObject); else t.gameObject.SetActive(false);
    }

    void After(float delay, System.Action action) => StartCoroutine(AfterRoutine(delay, action));

    static IEnumerator AfterRoutine(float delay, System.Action action)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        action();
    }

    public void ResetFx()
    {
        StopAllCoroutines();
        foreach (var f in _floaters) f.gameObject.SetActive(false);
        comboNumber.rectTransform.localScale = Vector3.one;
        _comboShown = -1;
        combo.alpha = 0f;
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
}
