// A map pin's hover: its plate darkens and opens its details (the description, the list
// of locations or waves, and the line about clicking), and the pin draws over its
// neighbours so the opened plate isn't covered. On every map pin (world and region).

using UnityEngine;
using UnityEngine.EventSystems;

public sealed class PinHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The plate's background.")]
    [SerializeField] UIShape plate;
    [Tooltip("The details under the name, shown on hover.")]
    [SerializeField] GameObject details;
    [SerializeField] Color fill = new Color(16f / 255f, 18f / 255f, 22f / 255f, 0.78f);
    [SerializeField] Color border = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] Color hoverFill = new Color(16f / 255f, 18f / 255f, 22f / 255f, 0.94f);
    [SerializeField] Color hoverBorder = new Color(1f, 1f, 1f, 0.16f);

    void Awake() => Show(false);
    void OnDisable() => Show(false);

    public void OnPointerEnter(PointerEventData e)
    {
        transform.SetAsLastSibling();
        Show(true);
    }

    public void OnPointerExit(PointerEventData e) => Show(false);

    void Show(bool open)
    {
        details.SetActive(open);
        plate.FillColor = open ? hoverFill : fill;
        plate.BorderColor = open ? hoverBorder : border;
    }
}
