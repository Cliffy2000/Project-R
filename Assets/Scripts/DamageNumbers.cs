// The damage number that rises from the enemy as a hit lands (a HitEffect, listed under
// BattleFx's Every Hit). Like the web version: it pops up just above the enemy's head, grows,
// rises and fades.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class DamageNumbers : HitEffect
{
    [Tooltip("The number (copied for each hit; hidden itself).")]
    [SerializeField] TMP_Text number;
    [Tooltip("Pixels above the enemy's head a number starts at.")]
    [SerializeField] float gap = 11.25f;
    [SerializeField] float time = 0.8f;
    [Tooltip("Where it starts and peaks (pixels up, at 0 and 20% of the time), and where it ends.")]
    [SerializeField] Vector3 rise = new Vector3(-9f, 6.75f, 54f);
    [Tooltip("Its size at the start, the peak and the end.")]
    [SerializeField] Vector3 scale = new Vector3(0.7f, 1.1f, 1f);

    readonly List<TMP_Text> _pool = new();

    public override void Land(Place at, Combat.Event hit)
    {
        var t = _pool.Find(x => !x.gameObject.activeSelf);
        if (t == null)
        {
            t = Instantiate(number, number.transform.parent);
            t.name = "Damage";
            _pool.Add(t);
        }
        t.text = hit.Amount.ToString();
        StartCoroutine(Rise(t, at.Head + new Vector2(0f, gap)));
    }

    IEnumerator Rise(TMP_Text t, Vector2 from)
    {
        var r = t.rectTransform;
        t.transform.SetAsLastSibling();
        t.gameObject.SetActive(true);
        for (float s = 0f; s < time; s += Time.unscaledDeltaTime)
        {
            float k = s / time;
            float y, size, a;
            if (k < 0.2f)
            {
                float p = WorldMap.FadeEase(k / 0.2f);
                y = Mathf.Lerp(rise.x, rise.y, p); size = Mathf.Lerp(scale.x, scale.y, p); a = p;
            }
            else
            {
                float p = WorldMap.FadeEase((k - 0.2f) / 0.8f);
                y = Mathf.Lerp(rise.y, rise.z, p); size = Mathf.Lerp(scale.y, scale.z, p); a = 1f - p;
            }
            r.anchoredPosition = from + new Vector2(0f, y);
            r.localScale = Vector3.one * size;
            t.alpha = a;
            yield return null;
        }
        t.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        foreach (var t in _pool) t.gameObject.SetActive(false);
    }
}
