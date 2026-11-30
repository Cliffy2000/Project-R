// The deck menu on the world map (top left): the button opens and closes the dropdown,
// and a click anywhere outside the button and the dropdown closes it. Choosing a deck
// does nothing yet.

using UnityEngine;
using UnityEngine.InputSystem;

public sealed class DeckMenu : MonoBehaviour
{
    [SerializeField] RectTransform button;
    [SerializeField] RectTransform dropdown;

    void Awake() => dropdown.gameObject.SetActive(false);

    // Hooked to the button's On Click in the prefab.
    public void Toggle() => dropdown.gameObject.SetActive(!dropdown.gameObject.activeSelf);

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
