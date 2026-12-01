// Bends a text along a gentle arch, like a name on a ribbon: the middle of the text box
// rises by Rise pixels above its ends, and each letter tilts with the curve. Put it on a
// text object; the text bends each time it's rebuilt, before it's drawn.

using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
[ExecuteAlways]
public sealed class CurvedText : MonoBehaviour
{
    [Tooltip("How far the middle of the text box sits above its ends, in pixels.")]
    [SerializeField] float rise = 8.4f;

    TMP_Text _text;

    void OnEnable()
    {
        _text = GetComponent<TMP_Text>();
        _text.OnPreRenderText += Bend;
        _text.ForceMeshUpdate();
    }

    void OnDisable()
    {
        _text.OnPreRenderText -= Bend;
        _text.ForceMeshUpdate(); // straight again
    }

    void OnValidate()
    {
        if (_text != null && isActiveAndEnabled) _text.SetAllDirty();
    }

    // The arch is a parabola over the text box's width: y = rise * (1 - (x / half)^2).
    void Bend(TMP_TextInfo info)
    {
        if (info.characterCount == 0) return;
        Rect box = _text.rectTransform.rect;
        float half = box.width * 0.5f;
        if (half <= 0f) return;

        for (int i = 0; i < info.characterCount; i++)
        {
            var ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            var verts = info.meshInfo[ch.materialReferenceIndex].vertices;
            int v = ch.vertexIndex;
            // The letter turns about the middle of its baseline.
            var pivot = new Vector3((ch.bottomLeft.x + ch.topRight.x) * 0.5f, ch.baseLine, 0f);
            float t = (pivot.x - box.center.x) / half;
            float lift = rise * (1f - t * t);
            float angle = Mathf.Atan(-2f * rise * t / half) * Mathf.Rad2Deg;
            var turn = Matrix4x4.Translate(pivot + new Vector3(0f, lift, 0f))
                       * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle))
                       * Matrix4x4.Translate(-pivot);
            for (int k = 0; k < 4; k++) verts[v + k] = turn.MultiplyPoint3x4(verts[v + k]);
        }
    }
}
