// Dragon Blade's cast (a CastEffect, id "dragon_blade"): the payoff, given time to land.
//   A beat first (StartDelay): nothing moves for a moment as the card lands.
//   The dash: the elf darts forward fast, all the way to where the thrust starts, fading as she
//     goes and gone the instant the thrust begins, there (her figure only; the Fervor gauge stays).
//   The thrust: a bright streak drives rightward into the enemy, with a glint, a flash and a
//     jolt, and its sound (db_thrust, striking with the jolt). It deals nothing.
//   The leap: her own figure, as a blur of motion, shoots straight up from where the thrust ended:
//     a few see-through copies of her figure (its shape only), one just behind another, each
//     stretching tall and thin as it speeds up, its top reaching the gleam's height just as it
//     fades out there. It's her moving, not a cut.
//   The gleam: near the top of the screen, above the enemy, a star of light swells: the blade
//     catching the light.
//   The cut: from the gleam, one straight, sharp, near-vertical line of light comes down through the enemy in an instant, with a
//     strong flash and a heavy shake; it gleams briefly and is gone.
//   The hits land only once the cut has finished (Lead), one after another, each on its own beat
//     (TickGap; DragonBladeHits times them), however many there are. The last is the finishing
//     blow: a white and red burst with a few short sparks at the enemy's chest, a strong flash and a heavy shake,
//     with the big finishing number (DamageNumbers).
//   The return: after the last hit, she fades back in, sliding from the right into her place.
// The shape and timing below are the effect's design, fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DragonBlade : CastEffect
{
    [Tooltip("The trail (copied for each streak; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The pale flash over the field (hidden; shared), and the parts that shake.")]
    [SerializeField] Graphic flash;
    [SerializeField] RectTransform[] shake;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // Seconds between the card's hits landing (DragonBladeHits uses it too).
    public const float TickGap = 0.1f;

    // The elf's figure parts that stay put and shown (by name).
    static readonly string[] Keep = { "FervorGauge" };

    // The dash: seconds (it ends as the thrust starts, where the thrust starts).
    const float DashTime = 0.22f;

    // The thrust (seconds from the start): it runs level at ThrustHeight of the enemy's height above
    // its feet, from ThrustFrom to ThrustTo (across, from the enemy's target point, in fractions of
    // its height): the point goes only a little way into the enemy.
    const float ThrustAt = 0.4f, ThrustSweep = 0.09f, ThrustWidth = 10f;
    const float ThrustHeight = 0.2f, ThrustFrom = -1f, ThrustTo = -0.19f;

    // The leap: copies of her figure (LeapEchoes, LeapEchoGap seconds apart, the first LeapAlpha
    // strong) rising from the enemy's feet under where the thrust ended over LeapTime seconds,
    // speeding up, stretching to LeapStretch times her height and LeapNarrow of her width, fading
    // out as they go; each ends with its top at the gleam's height.
    const float LeapAt = 0.52f, LeapTime = 0.1f, LeapEchoGap = 0.02f, LeapAlpha = 0.5f, LeapStretch = 2.4f, LeapNarrow = 0.6f;
    const int LeapEchoes = 3;

    // The gleam: above the head (GleamX, a fraction of the enemy's height, to the right), GleamInset
    // of the screen's height below its top.
    const float GleamAt = 1.1f, GleamRise = 0.25f, GleamSize = 26f, GleamX = -0.05f, GleamInset = 0.06f;

    // The cut: straight down from the gleam, stopping hard just short of the feet (CutDown of the
    // enemy's height, from its head), leaning only CutLean to the left over its length; quick and
    // thin, at full speed to the end (CutEase), then gone fast.
    const float CutAt = 1.45f, CutSweep = 0.078f, CutShine = 0.12f, CutFade = 0.1f, CutEase = 0.3f;
    const float CutWidth = 9f, CutGlow = 14f, CutGlint = 34f, CutDown = 0.95f, CutLean = 0f;
    const float CutFlash = 0.32f, CutFlashTime = 0.45f, CutShakeAmount = 14f, CutShakeTime = 0.35f;

    // The finishing blow: the burst's size, its sparks (a few on each side, short), the flash and
    // the shake; the burst is white and red: a white core in a red glow, the sparks red with white
    // cores.
    const float FinaleBurst = 46f, FinaleSparkReach = 0.45f, FinaleSparkTime = 0.32f, FinaleFlash = 0.26f, FinaleFlashTime = 0.4f, FinaleShake = 12f, FinaleShakeTime = 0.32f;
    const int FinaleSparks = 4;
    static readonly Color FinaleGlow = new(1f, 0.18f, 0.24f, 0.6f), FinaleSpark = new(1f, 0.3f, 0.32f, 1f);

    // The return: seconds after the last hit lands before she comes back, how long that takes, and how far right she appears.
    const float ReturnAfter = 0.6f, ReturnTime = 0.45f, ReturnFrom = 100f;

    TrailPool _pool;
    RectTransform _caster;
    readonly List<GameObject> _blurs = new();
    readonly List<(RectTransform part, Vector2 home, CanvasGroup group)> _parts = new();
    int _hits;

    // The beat before anything moves (seconds); every time below counts from its end.
    const float StartDelay = 0.25f;

    // When the hits start, from the end of the beat: once the whole cut, gleam and fade are done.
    const float HitsAt = CutAt + CutSweep + CutShine + CutFade;
    public override float Lead => StartDelay + HitsAt;
    public override float Length => LengthWith(3);
    public override float LengthWith(int hits) => Lead + Mathf.Max(0, hits - 1) * TickGap + ReturnAfter + ReturnTime;

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at) => Play(caster, play, at, 3);

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at, int hits)
    {
        _pool ??= new TrailPool(line);
        Restore();
        _hits = hits;
        _caster = caster;
        foreach (RectTransform part in caster)
        {
            if (System.Array.IndexOf(Keep, part.name) >= 0) continue;
            if (!part.TryGetComponent<CanvasGroup>(out var group)) group = part.gameObject.AddComponent<CanvasGroup>();
            _parts.Add((part, part.anchoredPosition, group));
        }
        StartCoroutine(Run(at));
    }

    void Move(float offset, float alpha)
    {
        foreach (var (part, home, group) in _parts)
        {
            if (part == null) continue;
            part.anchoredPosition = home + new Vector2(offset, 0f);
            group.alpha = alpha;
        }
    }

    IEnumerator Run(HitEffect.Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size, s = size;
        var (top, screen) = Screen(space);
        var gleamAt = new Vector2(at.Head.x + GleamX * h, top - GleamInset * screen);
        float thrustY = at.Head.y - (1f - ThrustHeight) * at.Size;
        var thrustEnd = new Vector2(at.To.x + ThrustTo * h, thrustY);
        float t0 = Time.time + StartDelay;
        IEnumerator Until(float time) { while (Time.time - t0 < time) yield return null; }

        // The dash: from her place to the thrust's start (in her own units), speeding up, fading out
        // as she arrives.
        var thrustStart = new Vector2(at.To.x + ThrustFrom * h, thrustY);
        Vector2 her = space.InverseTransformPoint(_caster.position);
        float dash = _caster.InverseTransformVector(space.TransformVector(new Vector3(thrustStart.x - her.x, 0f, 0f))).x;
        yield return Until(ThrustAt - DashTime);
        StartCoroutine(WorldMap.Animate(DashTime, x => x * x, x => Move(dash * x, 1f - x * x)));

        // The thrust.
        yield return Until(ThrustAt);
        Sfx.Play("db_thrust");
        Streak(space, thrustStart, thrustEnd,
            new SlashTrail.Look { Width = ThrustWidth * s, Glow = 10f * s, Glint = 22f * s, Sweep = ThrustSweep, Trail = 0.8f, Shine = 0.08f, Fade = 0.2f, Alpha = 1f, Ease = 1f, Depth = k => 0.5f + 0.5f * k });
        StartCoroutine(After(ThrustSweep * 0.7f, () =>
        {
            StartCoroutine(FieldFx.Flash(flash, 0.1f, 0.18f));
            StartCoroutine(FieldFx.Shake(shake, 5f, 0.15f));
        }));

        // The leap.
        yield return Until(LeapAt);
        var body = _caster.Find("Body") as RectTransform;
        if (body != null)
        {
            var feet = new Vector2(thrustEnd.x, at.Head.y - at.Size);
            // Her height in space's units: stretched, her top ends at the gleam's height.
            float tall = space.InverseTransformVector(body.TransformVector(new Vector3(0f, body.rect.height, 0f))).y;
            var high = new Vector2(feet.x, gleamAt.y - tall * LeapStretch);
            for (int i = 0; i < LeapEchoes; i++) StartCoroutine(Blur(body, space, feet, high, i * LeapEchoGap, LeapAlpha * (1f - i / (float)LeapEchoes)));
        }

        // The gleam.
        yield return Until(GleamAt);
        var gleam = Tinted(_pool.Get("Gleam"), line.glowColor, line.sparkColor);
        StartCoroutine(Release(gleam, gleam.Star(gleam.ToLocal(space, gleamAt), GleamSize * s, GleamRise, CutAt - GleamAt - GleamRise + 0.1f)));

        // The cut: a straight line, thin and quick.
        yield return Until(CutAt);
        Sfx.Play("db_slash");
        Streak(space, gleamAt, new Vector2(gleamAt.x - CutLean * h, at.Head.y - CutDown * at.Size),
            new SlashTrail.Look { Width = CutWidth * s, Glow = CutGlow * s, Glint = CutGlint * s, Sweep = CutSweep, Trail = 0.95f, Shine = CutShine, Fade = CutFade, Alpha = 1f, Ease = CutEase });
        StartCoroutine(After(CutSweep * 0.6f, () =>
        {
            StartCoroutine(FieldFx.Flash(flash, CutFlash, CutFlashTime));
            StartCoroutine(FieldFx.Shake(shake, CutShakeAmount, CutShakeTime));
        }));

        // The hits land from Lead, one per TickGap (BattleFx); the last is the finishing blow.
        if (_hits > 0)
        {
            yield return Until(HitsAt + (_hits - 1) * TickGap);
            var burst = Tinted(_pool.Get("Finale"), FinaleGlow, FinaleSpark);
            var chest = burst.ToLocal(space, at.To);
            StartCoroutine(Release(burst, burst.Star(chest, FinaleBurst * s, 0.04f, 0.4f)));
            foreach (var dir in new[] { new Vector2(1f, 0.25f), new Vector2(-1f, 0.25f) })
            {
                var sp = Tinted(_pool.Get("FinaleSparks"), FinaleGlow, FinaleSpark);
                var local = sp.ToLocal(space, at.To);
                StartCoroutine(Release(sp, sp.Sparks(local, sp.ToLocal(space, at.To + dir) - local, FinaleSparks, FinaleSparkReach * h, FinaleSparkTime)));
            }
            StartCoroutine(FieldFx.Flash(flash, FinaleFlash, FinaleFlashTime));
            StartCoroutine(FieldFx.Shake(shake, FinaleShake, FinaleShakeTime));
        }

        // After the last hit, the return.
        yield return Until(HitsAt + Mathf.Max(0, _hits - 1) * TickGap + ReturnAfter);
        yield return WorldMap.Animate(ReturnTime, x => 1f - (1f - x) * (1f - x), x => Move(ReturnFrom * (1f - x), x));
        Restore();
    }

    // The top of the screen and its height, in space's units.
    static (float top, float height) Screen(RectTransform space)
    {
        var root = (RectTransform)space.GetComponentInParent<Canvas>().rootCanvas.transform;
        var c = new Vector3[4];
        root.GetWorldCorners(c);
        float top = space.InverseTransformPoint(c[1]).y, bottom = space.InverseTransformPoint(c[0]).y;
        return (top, top - bottom);
    }

    // One copy of her figure shooting up from `from` to `to` (her feet's path, in space's units):
    // speeding up, stretching tall and thin, fading.
    IEnumerator Blur(RectTransform body, RectTransform space, Vector2 from, Vector2 to, float delay, float alpha)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        var ghost = Instantiate(body.gameObject, body.parent);
        _blurs.Add(ghost);
        // Her shape only: no lettering on it.
        foreach (var text in ghost.GetComponentsInChildren<TMPro.TMP_Text>(true))
            if (text.gameObject == ghost) text.enabled = false; else Destroy(text.gameObject);
        var r = (RectTransform)ghost.transform;
        r.SetParent(space, true);
        r.SetAsLastSibling();
        var scale = r.localScale;
        if (!ghost.TryGetComponent<CanvasGroup>(out var group)) group = ghost.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        for (float t = 0f; t < LeapTime; t += Time.deltaTime)
        {
            float k = t / LeapTime, go = k * k;
            r.position = space.TransformPoint(Vector2.Lerp(from, to, go));
            r.localScale = new Vector3(scale.x * Mathf.Lerp(1f, LeapNarrow, k), scale.y * Mathf.Lerp(1f, LeapStretch, go), scale.z);
            group.alpha = alpha * (1f - k);
            yield return null;
        }
        _blurs.Remove(ghost);
        Destroy(ghost);
    }

    // A straight streak between two points (in the effect's parent's space).
    void Streak(RectTransform space, Vector2 a, Vector2 b, SlashTrail.Look look)
    {
        var path = new List<Vector2>();
        for (int i = 0; i <= 24; i++) path.Add(Vector2.Lerp(a, b, i / 24f));
        var t = Tinted(_pool.Get("Streak"), line.glowColor, line.sparkColor);
        StartCoroutine(Release(t, t.Sweep(t.ToLocal(space, path), look)));
    }

    // A copy in the given glow and spark colors (the core stays white).
    SlashTrail Tinted(SlashTrail t, Color glow, Color spark)
    {
        t.glowColor = glow;
        t.sparkColor = spark;
        t.edgeColor = line.edgeColor;
        return t;
    }

    IEnumerator After(float delay, System.Action action)
    {
        yield return new WaitForSeconds(delay);
        action();
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    // Back in place and fully shown (also if the fight ends partway).
    void Restore()
    {
        foreach (var (part, home, group) in _parts)
        {
            if (part == null) continue;
            part.anchoredPosition = home;
            group.alpha = 1f;
        }
        _parts.Clear();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        foreach (var b in _blurs) if (b != null) Destroy(b);
        _blurs.Clear();
        Restore();
        _pool?.ReleaseAll();
    }
}
