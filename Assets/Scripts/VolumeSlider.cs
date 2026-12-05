// A volume slider in the settings menu: press or drag anywhere along it to set its value
// (0 to 1); the fill grows from the left to the thumb, and the row's Value shows it as 0–100.
// It sits on the row's Slider object (an invisible image there catches the presses); Changed
// tells the settings menu.

using UnityEngine;
using UnityEngine.EventSystems;

public sealed class VolumeSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [SerializeField] RectTransform fill;
    [SerializeField] RectTransform thumb;
    [Tooltip("The row's number (0–100).")]
    [SerializeField] TMPro.TMP_Text value;

    public float Value { get; private set; }
    public event System.Action<float> Changed;

    // Shown without telling anyone (the saved value at start).
    public void Set(float v)
    {
        Value = Mathf.Clamp01(v);
        fill.anchorMax = new Vector2(Value, fill.anchorMax.y);
        thumb.anchorMin = new Vector2(Value, thumb.anchorMin.y);
        thumb.anchorMax = new Vector2(Value, thumb.anchorMax.y);
        value.text = Mathf.RoundToInt(Value * 100f).ToString();
    }

    public void OnPointerDown(PointerEventData e) => Drag(e);
    public void OnDrag(PointerEventData e) => Drag(e);

    void Drag(PointerEventData e)
    {
        var r = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var local)) return;
        float v = Mathf.InverseLerp(r.rect.xMin, r.rect.xMax, local.x);
        if (Mathf.Approximately(v, Value)) return;
        Set(v);
        Changed?.Invoke(Value);
    }
}
