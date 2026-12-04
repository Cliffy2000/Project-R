// The thunder hit (a HitEffect, id "thunder", named by Thunderbolt's attack): a heavy bolt
// from the top of the field onto the enemy, a fainter branch beside it, and a brief pale flash
// over the field, as on the web version. The heavy bolt uses Bolt's settings; the branch has
// its own.

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkyStrike : Bolt
{
    [Tooltip("Pixels the bolt's top may stray sideways from straight above the enemy.")]
    [SerializeField] float wander = 40f;

    [Header("Branch")]
    [SerializeField] float branchWidth = 2f;
    [SerializeField] int branchSegments = 9;
    [SerializeField] float branchSpread = 0.08f;
    [SerializeField] float branchTime = 0.18f;
    [Tooltip("Pixels the branch's top may stray sideways from the bolt's.")]
    [SerializeField] float branchWander = 60f;
    [Tooltip("Pixels the branch's end may stray sideways from the enemy's middle.")]
    [SerializeField] float branchMiss = 30f;
    [Tooltip("How far above the enemy's middle the branch ends, as a fraction of the enemy's height.")]
    [SerializeField] float branchShort = 0.6f;

    [Header("Flash")]
    [Tooltip("The flash over the field (hidden; shown for each strike).")]
    [SerializeField] Graphic flash;
    [Tooltip("The flash's alpha at its brightest. The project blends in linear light, where a pale layer looks stronger: 0.13 looks like the web's 0.22.")]
    [SerializeField] float flashAlpha = 0.13f;
    [SerializeField] float flashTime = 0.24f;

    Coroutine _flashing;

    public override void Launch(Place at, Combat.Event hit)
    {
        // From just above the field's top edge.
        float top = ((RectTransform)transform.parent).rect.yMax + 10f;
        var from = new Vector2(at.To.x + Spread(wander), top);
        Strike(from, at.To);
        Strike(new Vector2(from.x + Spread(branchWander), top),
            new Vector2(at.To.x + Spread(branchMiss), at.To.y + at.Size * branchShort),
            branchWidth, branchSegments, branchSpread, branchTime);
        if (_flashing != null) StopCoroutine(_flashing);
        _flashing = StartCoroutine(Flash());
    }

    // Fades out from flashAlpha, quickly at first (the web's ease-out).
    IEnumerator Flash()
    {
        flash.transform.SetAsLastSibling();
        flash.gameObject.SetActive(true);
        for (float t = 0f; t < flashTime; t += Time.deltaTime)
        {
            flash.canvasRenderer.SetAlpha(flashAlpha * (1f - WorldMap.Bezier(0f, 0f, 0.58f, 1f, t / flashTime)));
            yield return null;
        }
        flash.gameObject.SetActive(false);
        _flashing = null;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (flash != null) flash.gameObject.SetActive(false);
        _flashing = null;
    }
}
