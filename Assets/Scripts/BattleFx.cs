// What a fight's events look like as they happen. Plays a Combat action's events as a short
// timeline:
//   a card played: its cast effect on the one casting it (CastEffect, by the card's "cast" or
//     its owner), and its hits wait for the cast's lead time;
//   a hit: hitGap after the one before, its picked hit effect launches (HitEffect, by the
//     attack's "fx" or its damage keyword) and the hit lands after that effect's travel time:
//     the Every Hit effects (the damage number) play, the enemy flinches, the health bar drops;
//   Combo: the counter above the party changes as the hit lands, in the color of the last hit's
//     keyword (Data/keywords.json), hidden at 0, popping when it changes;
//   a replay: "Replay" rises over the enemy;
//   Fervor: the elf's gauge changes as the hit that filled it lands.
// With no effects listed, a card's hits start at once and land at once. Play returns how long
// the action takes to play out (its last hit landed, its casts done), for the next card to wait.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class BattleFx : MonoBehaviour
{
    [SerializeField] BattleScene scene;
    [SerializeField] HpBar hpBar;

    [Header("Timeline")]
    [Tooltip("Seconds between the starts of a card's hits.")]
    [SerializeField] float hitGap = 0.09f;
    [Tooltip("Played when a card is played, picked by name (see CastEffect).")]
    [SerializeField] CastEffect[] casts = System.Array.Empty<CastEffect>();
    [Tooltip("Played for a hit, picked by name (see HitEffect).")]
    [SerializeField] HitEffect[] effects = System.Array.Empty<HitEffect>();
    [Tooltip("Played for every hit as it lands (the damage number).")]
    [SerializeField] HitEffect[] everyHit = System.Array.Empty<HitEffect>();

    [Header("Combo counter")]
    [SerializeField] CanvasGroup combo;
    [SerializeField] TMP_Text comboNumber;
    [SerializeField] TMP_Text comboLabel;
    [SerializeField] float comboFadeTime = 0.25f;
    [SerializeField] float popTime = 0.22f;
    [SerializeField] float popScale = 1.45f;
    [Tooltip("The number's border: thickness (0-1 of the font's outline range) and color. The label gets a thinner one.")]
    [SerializeField] float outline = 0.16f;
    [SerializeField] float labelOutline = 0.1f;
    [SerializeField] Color outlineColor = new Color(0.04f, 0.047f, 0.063f, 0.85f);

    [Header("Fervor")]
    [Tooltip("The elf's Fervor gauge.")]
    [SerializeField] FervorGauge fervor;

    [Header("Replay")]
    [Tooltip("The Replay word (copied each time; hidden itself).")]
    [SerializeField] TMP_Text callout;
    [SerializeField] float calloutGap = 11.25f;
    [SerializeField] float calloutTime = 0.8f;

    readonly Dictionary<string, CastEffect> _casts = new();
    readonly Dictionary<string, HitEffect> _effects = new();
    GameData _data;
    int _comboShown = -1;
    Coroutine _pop, _fade;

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
        foreach (var c in casts) if (c != null) _casts[c.Id] = c;
        foreach (var e in effects) if (e != null) _effects[e.Id] = e;
    }

    CastEffect CastFor(Combat.Card card)
    {
        if (card == null) return null;
        if (card.Def.Cast != null && _casts.TryGetValue(card.Def.Cast, out var named)) return named;
        return _casts.TryGetValue(card.Def.Owner == CardView.Owner.Elf ? "elf" : "mage", out var owner) ? owner : null;
    }

    HitEffect EffectFor(Combat.Event hit)
    {
        if (hit.Fx != null && _effects.TryGetValue(hit.Fx, out var named)) return named;
        return hit.Keyword != null && _effects.TryGetValue(hit.Keyword, out var byKeyword) ? byKeyword : null;
    }

    // Plays one action's events and returns the seconds until they've played out. Hits are
    // scheduled now, so the health bar knows they're coming.
    public float Play(List<Combat.Event> events, int wave)
    {
        float delay = 0f, lastImpact = 0f, castsDone = 0f;
        int nth = 0;          // the hit's number in its card's play (or replay)
        float cardStart = 0f; // when that play's first hit started
        for (int index = 0; index < events.Count; index++)
        {
            var e = events[index];
            switch (e.Kind)
            {
                case Combat.EventKind.Play:
                {
                    nth = 0;
                    string playSound = Sfx.CardSound(e.Card?.Def, "play");
                    if (playSound != null) After(delay, () => Sfx.Play(playSound, vary: 0.03f));
                    var cast = CastFor(e.Card);
                    if (cast == null) break;
                    var play = e;
                    int hits = 0; // this play's hits (up to the next card played)
                    for (int j = index + 1; j < events.Count && events[j].Kind != Combat.EventKind.Play; j++)
                        if (events[j].Kind == Combat.EventKind.Hit && events[j].Card == e.Card) hits++;
                    After(delay, () => cast.Play(scene.Caster(play.Card.Def.Owner), play, PlaceIn((RectTransform)cast.transform.parent, play.Card, wave), hits));
                    castsDone = Mathf.Max(castsDone, delay + cast.LengthWith(hits));
                    if (cast.StrikeAt >= 0f) After(delay + cast.StrikeAt, () => scene.Flinch(wave)); // it strikes, dealing nothing
                    delay += cast.Lead;
                    break;
                }
                case Combat.EventKind.Combo:
                {
                    // A hit's Combo shows as it lands; a rune's right away.
                    int value = e.Amount; string kw = e.Keyword;
                    After(Mathf.Max(lastImpact, delay), () => ShowCombo(value, kw));
                    break;
                }
                case Combat.EventKind.Fervor:
                {
                    int level = e.Amount, points = e.Level;
                    After(Mathf.Max(lastImpact, delay), () => ShowFervor(level, points));
                    break;
                }
                case Combat.EventKind.NewTurn:
                    After(lastImpact, () => ShowCombo(0, null));
                    break;
                case Combat.EventKind.Replay:
                    After(delay, () => { Callout(wave); Sfx.Play("replay"); });
                    delay += hitGap;
                    nth = 0;
                    break;
                case Combat.EventKind.Hit:
                {
                    var effect = EffectFor(e);
                    if (nth == 0) cardStart = delay;
                    int n = nth++;
                    float hitAt = effect != null ? cardStart + effect.LandAt(e, n, hitGap) : delay;
                    string token = hpBar.ExpectHit();
                    var hit = e;
                    if (effect != null) After(delay, () => effect.Launch(PlaceFor(effect, hit, wave), hit, n));
                    After(hitAt, () =>
                    {
                        bool finale = effect != null && effect.Finale(n);
                        // Its sound: the effect's, else the card's, else its keyword's; a finishing hit a little louder.
                        Sfx.Play(effect?.HitSound(n) ?? Sfx.CardSound(hit.Card?.Def, "hit", hit.Keyword), volume: finale ? 1.15f : 1f, vary: 0.05f);
                        bool leadUp = !finale && effect != null && System.Linq.Enumerable.Any(System.Linq.Enumerable.Range(n + 1, 32), effect.Finale); // a finishing hit is still to come
                        if (effect != null) effect.Land(PlaceFor(effect, hit, wave), hit);
                        foreach (var always in everyHit)
                        {
                            if (always == null) continue;
                            var place = PlaceFor(always, hit, wave);
                            place.Finale = finale;
                            place.LeadUp = leadUp;
                            always.Land(place, hit);
                        }
                        scene.Flinch(wave);
                        hpBar.Hit(hit.Amount, token);
                    });
                    lastImpact = Mathf.Max(lastImpact, hitAt);
                    delay += hitGap;
                    break;
                }
            }
        }
        return Mathf.Max(lastImpact, castsDone);
    }

    // A hit's points, in the effect's parent's space.
    HitEffect.Place PlaceFor(HitEffect effect, Combat.Event hit, int wave) => PlaceIn((RectTransform)effect.transform.parent, hit.Card, wave);

    HitEffect.Place PlaceIn(RectTransform space, Combat.Card card, int wave)
    {
        return new HitEffect.Place
        {
            From = scene.AttackerPoint(card?.Def.Owner, space),
            To = scene.TargetPoint(wave, space),
            Head = scene.HeadPoint(wave, space),
            Size = scene.EnemyHeight(wave, space),
        };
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
        float target = value > 0 ? 1f : 0f;
        if (!Mathf.Approximately(combo.alpha, target))
        {
            if (_fade != null) StopCoroutine(_fade);
            float from = combo.alpha;
            _fade = StartCoroutine(WorldMap.Animate(comboFadeTime, x => x, x => combo.alpha = Mathf.Lerp(from, target, x)));
        }
        if (pop && changed && value > 0)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(popTime, WorldMap.FadeEase, x => comboNumber.rectTransform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, x)));
        }
    }

    // The Fervor gauge on screen (beside the elf).
    public RectTransform FervorGauge => fervor != null ? (RectTransform)fervor.transform : null;

    // The Fervor gauge: level 0 (none) to 3 (red), and the points inside it.
    public void ShowFervor(int level, int points, bool animate = true)
    {
        if (fervor == null || _data == null) return;
        fervor.Show(level, points, level < 3 ? _data.FervorToNext[level] : 0, animate);
    }

    // "Replay" rises over the enemy like a damage number.
    void Callout(int wave)
    {
        var t = Instantiate(callout, callout.transform.parent);
        t.name = "Replay";
        t.text = Language.Get("fx.replay");
        t.fontStyle |= FontStyles.UpperCase;
        StartCoroutine(Rise(t, scene.HeadPoint(wave, (RectTransform)t.transform.parent) + new Vector2(0f, calloutGap)));
    }

    IEnumerator Rise(TMP_Text t, Vector2 from)
    {
        var r = t.rectTransform;
        t.gameObject.SetActive(true);
        for (float s = 0f; s < calloutTime; s += Time.deltaTime)
        {
            float k = s / calloutTime;
            float p = k < 0.2f ? WorldMap.FadeEase(k / 0.2f) : WorldMap.FadeEase((k - 0.2f) / 0.8f);
            r.anchoredPosition = from + new Vector2(0f, k < 0.2f ? Mathf.Lerp(-9f, 6.75f, p) : Mathf.Lerp(6.75f, 54f, p));
            r.localScale = Vector3.one * (k < 0.2f ? Mathf.Lerp(0.7f, 1.1f, p) : Mathf.Lerp(1.1f, 1f, p));
            t.alpha = k < 0.2f ? p : 1f - p;
            yield return null;
        }
        Destroy(t.gameObject);
    }

    void After(float delay, System.Action action) => StartCoroutine(AfterRoutine(delay, action));

    static IEnumerator AfterRoutine(float delay, System.Action action)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        action();
    }

    public void ResetFx()
    {
        StopAllCoroutines();
        comboNumber.rectTransform.localScale = Vector3.one;
        _comboShown = -1;
        combo.alpha = 0f;
    }
}
