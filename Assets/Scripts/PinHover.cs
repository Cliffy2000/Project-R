// A map pin's hover: its plate darkens and opens its details (the description, the list
// of locations or waves, and the line about clicking), and the pin draws over its
// neighbours so the opened plate isn't covered. A plate that would open past the bottom
// of the screen slides up until it fits. On every map pin (world and region). Paused (by
// the tutorial) keeps every plate closed.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] // Paused resets each Play session
public sealed partial class PinHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The plate's background.")]
    [SerializeField] UIShape plate;
    [Tooltip("The details under the name, shown on hover.")]
    [SerializeField] GameObject details;
    [SerializeField] Color fill = new Color(16f / 255f, 18f / 255f, 22f / 255f, 0.78f);
    [SerializeField] Color border = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] Color hoverFill = new Color(16f / 255f, 18f / 255f, 22f / 255f, 0.94f);
    [SerializeField] Color hoverBorder = new Color(1f, 1f, 1f, 0.16f);
    [Tooltip("The least space kept between an open plate and the bottom of the screen, in pixels.")]
    [SerializeField] float margin = 12f;

    // While set, hovering opens nothing (the tutorial's hole stays the size it was given).
    public static bool Paused;

    RectTransform _plateRect;
    Vector2 _platePosition;

    void Awake()
    {
        _plateRect = plate.rectTransform;
        _platePosition = _plateRect.anchoredPosition;
        Show(false);
    }
    void OnDisable() => Show(false);

    public void OnPointerEnter(PointerEventData e)
    {
        if (Paused) return;
        transform.SetAsLastSibling();
        Show(true);
    }

    public void OnPointerExit(PointerEventData e) => Show(false);

    void Show(bool open)
    {
        details.SetActive(open);
        plate.FillColor = open ? hoverFill : fill;
        plate.BorderColor = open ? hoverBorder : border;
        _plateRect.anchoredPosition = _platePosition;
        if (open) KeepOnScreen();
    }

    void KeepOnScreen()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_plateRect);
        var corners = new Vector3[4];
        _plateRect.GetWorldCorners(corners);
        float bottom = corners[0].y;
        ((RectTransform)plate.canvas.rootCanvas.transform).GetWorldCorners(corners);
        float scale = _plateRect.parent.lossyScale.y;
        float lowest = corners[0].y + margin * scale;
        if (bottom < lowest)
            _plateRect.anchoredPosition += new Vector2(0f, (lowest - bottom) / scale);
    }
}
