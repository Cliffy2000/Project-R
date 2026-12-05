// Played cards rest on the screen where they were put down, then each goes into the
// discard pile on its own timer (the web version's board.js). Cards are "ghosts": copies
// of the hand's cards that fly around on their own layer while the hand keeps its slots.
// Positions are canvas pixels from the screen's centre (the layer covers the screen).

using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class Board : MonoBehaviour
{
    [Tooltip("Where cards rest once played (above the HUD, under the result panel).")]
    [SerializeField] RectTransform table;
    [Tooltip("The discard pile's count: cards sweep into it, and it bumps as each arrives.")]
    [SerializeField] RectTransform discardPile;
    [SerializeField] TMP_Text discardCount;

    [Header("Timing (seconds) and distances (pixels)")]
    [Tooltip("A sequence card's flight from the hand to its spot.")]
    [SerializeField] float flyTime = 0.26f;
    [Tooltip("A lifted card (dragged, or flying to its spot) is this much bigger, with a deeper shadow.")]
    [SerializeField] float liftScale = 1.04f;
    [Tooltip("Laying it down: over settleTime it shrinks back to its size, sinks settle pixels and its shadow tightens, in one eased motion.")]
    [SerializeField] float settleTime = 0.18f;
    [SerializeField] float settle = 6.75f;
    [Tooltip("How long a played card rests before going to the pile.")]
    [SerializeField] float holdTime = 0.55f;
    [SerializeField] float sweepTime = 0.34f;
    [SerializeField] float sweepStagger = 0.07f;
    [Tooltip("A thrown card (discarded, or left in the hand at the end of a turn) is tossed to the pile: its arc rises this fraction of the distance, and it turns this many degrees on the way.")]
    [SerializeField] float tossArc = 0.45f;
    [SerializeField] float tossSpin = -24f;
    [SerializeField] float bumpTime = 0.3f;
    [SerializeField] Color bumpColor = new Color(0.949f, 0.651f, 0.353f);

    [Header("Card shadows (y, blur, alpha)")]
    [SerializeField] Vector3 lifted = new Vector3(12.4f, 22.5f, 0.34f);
    [SerializeField] Vector3 onTable = new Vector3(2.25f, 6.75f, 0.26f);

    readonly List<CardView> _cards = new(); // on the table (settling or resting)
    int _resting, _flying, _gen;
    Color _countColor;
    Coroutine _bump;

    public event Action Arrived; // a card reached the discard pile
    public event Action Idle;    // the table is empty and nothing is flying
    public event Action<CardView> Released; // a card is done (in the pile, or cleared away): its owner reuses it

    public bool Active => _cards.Count > 0 || _flying > 0;
    // Cards already in the engine's discard pile but not arrived on screen.
    public int Pending => _resting + _flying;

    void Awake() => _countColor = discardCount.color;

    // A card picked up: a little bigger, its shadow deeper (dragging, or before it flies).
    public void LiftCard(CardView ghost)
    {
        ghost.transform.localScale = Vector3.one * liftScale;
        ghost.SetShadow(lifted.x, lifted.y, lifted.z);
    }

    // Put a ghost down. With `to` it first flies there from where it is. onLand runs the
    // moment it reaches the table (the card is played then); the coroutine ends once it
    // has settled. hold: false leaves it resting until SweepLater.
    public IEnumerator Place(CardView ghost, Vector2? to = null, Action onLand = null, bool hold = true)
    {
        int gen = _gen;
        _cards.Add(ghost);
        var r = (RectTransform)ghost.transform;
        r.SetParent(table, true);
        Vector2 at = r.anchoredPosition;
        if (to is { } spot)
        {
            // Picked up as it leaves the hand, carried to its spot.
            Vector2 from = at;
            yield return WorldMap.Animate(flyTime, WorldMap.FadeEase, k =>
            {
                r.anchoredPosition = Vector2.LerpUnclamped(from, spot, k);
                r.localScale = Vector3.one * Mathf.Lerp(1f, liftScale, k);
            });
            ghost.SetShadow(lifted.x, lifted.y, lifted.z);
            at = spot;
        }
        if (gen != _gen) yield break;

        // Laid down: it shrinks to its size, sinks a little and its shadow tightens, no bounce.
        onLand?.Invoke();
        float startScale = r.localScale.x;
        for (float t = 0f; t < settleTime; t += Time.deltaTime)
        {
            float k = WorldMap.FadeEase(t / settleTime);
            r.anchoredPosition = at - new Vector2(0f, settle * k);
            r.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, k);
            var sh = Vector3.Lerp(lifted, onTable, k);
            ghost.SetShadow(sh.x, sh.y, sh.z);
            yield return null;
        }
        r.anchoredPosition = at - new Vector2(0f, settle);
        r.localScale = Vector3.one;
        ghost.SetShadow(onTable.x, onTable.y, onTable.z);
        if (gen != _gen) yield break;
        _resting++;
        if (hold) SweepLater(new List<CardView> { ghost });
    }

    // Sweep these cards into the discard pile after the hold time.
    public void SweepLater(List<CardView> batch) => StartCoroutine(SweepAfter(batch, _gen));

    IEnumerator SweepAfter(List<CardView> batch, int gen)
    {
        yield return new WaitForSeconds(holdTime);
        if (gen == _gen) Sweep(batch);
    }

    // Send cards straight into the discard pile (discards, the end of a turn).
    public void Toss(List<CardView> batch)
    {
        if (batch.Count == 0) return;
        foreach (var g in batch) g.transform.SetParent(table, true);
        _cards.AddRange(batch);
        _resting += batch.Count;
        Sweep(batch, arc: true);
    }

    // How long a toss of this many cards takes to reach the pile.
    public float TossTime(int cards) => cards <= 0 ? 0f : sweepTime + (cards - 1) * sweepStagger;

    void Sweep(List<CardView> batch, bool arc = false)
    {
        foreach (var g in batch) _cards.Remove(g);
        _resting -= batch.Count;
        var target = (Vector2)table.InverseTransformPoint(discardPile.TransformPoint(discardPile.rect.center));
        for (int i = 0; i < batch.Count; i++)
        {
            StartCoroutine(SweepOne(batch[i], target, i * sweepStagger, _gen, arc));
            Sfx.Play("card_toss", delay: i * sweepStagger, vary: 0.05f);
        }
    }

    IEnumerator SweepOne(CardView g, Vector2 target, float delay, int gen, bool arc)
    {
        _flying++;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        var r = (RectTransform)g.transform;
        var group = g.GetComponent<CanvasGroup>();
        Vector2 from = r.anchoredPosition;
        Vector3 scale = r.localScale;
        // A toss moves evenly through its arc (a thrown thing doesn't speed up), a sweep picks up speed.
        System.Func<float, float> ease = arc ? x => WorldMap.Bezier(0.3f, 0.1f, 0.7f, 0.9f, x) : x => WorldMap.Bezier(0.5f, 0f, 0.75f, 0f, x);
        var turn = r.localRotation;
        yield return WorldMap.Animate(sweepTime, ease, k =>
        {
            if (arc) r.localRotation = turn * Quaternion.Euler(0f, 0f, tossSpin * k);
            // Thrown: along a gentle curve rising above the straight line (a quadratic curve
            // through a point lifted tossArc of the distance over the middle).
            if (arc)
            {
                var top = (from + target) / 2f + Vector2.up * (Vector2.Distance(from, target) * tossArc);
                r.anchoredPosition = Vector2.LerpUnclamped(Vector2.LerpUnclamped(from, top, k), Vector2.LerpUnclamped(top, target, k), k);
            }
            else r.anchoredPosition = Vector2.LerpUnclamped(from, target, k);
            r.localScale = Vector3.LerpUnclamped(scale, Vector3.one * 0.12f, k);
            if (group != null) group.alpha = Mathf.Lerp(1f, 0.3f, k);
        });
        Release(g);
        if (gen != _gen) yield break;
        _flying--;
        Bump();
        Arrived?.Invoke();
        if (!Active) Idle?.Invoke();
    }

    // The pile's count pops (scale 1.4, accent color at 40%) as a card arrives.
    void Bump()
    {
        if (_bump != null) StopCoroutine(_bump);
        _bump = StartCoroutine(BumpRoutine());
    }

    IEnumerator BumpRoutine()
    {
        var r = discardCount.rectTransform;
        for (float t = 0f; t < bumpTime; t += Time.deltaTime)
        {
            float k = t / bumpTime;
            float p = k < 0.4f ? WorldMap.FadeEase(k / 0.4f) : 1f - WorldMap.FadeEase((k - 0.4f) / 0.6f);
            r.localScale = Vector3.one * Mathf.Lerp(1f, 1.4f, p);
            discardCount.color = Color.Lerp(_countColor, bumpColor, p);
            yield return null;
        }
        r.localScale = Vector3.one;
        discardCount.color = _countColor;
        _bump = null;
    }

    void Release(CardView g)
    {
        if (Released != null) Released(g); else Destroy(g.gameObject);
    }

    public void ResetBoard()
    {
        _gen++;
        StopAllCoroutines();
        foreach (var g in table.GetComponentsInChildren<CardView>()) Release(g);
        _cards.Clear();
        _resting = 0;
        _flying = 0;
        discardCount.rectTransform.localScale = Vector3.one;
        discardCount.color = _countColor;
    }
}
