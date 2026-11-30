// The deck menu on the world map (top left): the button opens and closes the dropdown,
// and a click anywhere outside the button and the dropdown closes it. Choosing a deck
// does nothing yet. The dropdown opens a fixed gap below the button, whatever the
// button's height (its text size depends on the language).

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class DeckMenu : MonoBehaviour
{
    [SerializeField] RectTransform button;
    [SerializeField] RectTransform dropdown;
    [Tooltip("Space between the button's bottom and the dropdown, in pixels.")]
    [SerializeField] float gap = 11.25f;

    void Awake() => dropdown.gameObject.SetActive(false);

    // Hooked to the button's On Click in the prefab.
    public void Toggle()
    {
        bool open = !dropdown.gameObject.activeSelf;
        if (open)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(button);
            float bottom = button.anchoredPosition.y - button.rect.height * button.pivot.y;
            dropdown.anchoredPosition = new Vector2(dropdown.anchoredPosition.x, bottom - gap);
        }
        dropdown.gameObject.SetActive(open);
    }

    void Update()
    {
        if (!dropdown.gameObject.activeSelf) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        Vector2 point = mouse.position.ReadValue();
        // Screen Space Overlay canvas: no camera.
        if (!RectTransformUtility.RectangleContainsScreenPoint(button, point) &&
            !RectTransformUtility.RectangleContainsScreenPoint(dropdown, point))
            dropdown.gameObject.SetActive(false);
    }
}
