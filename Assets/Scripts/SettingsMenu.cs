// The settings menu (top right, above everything): the gear opens and closes the panel,
// and a click anywhere outside the gear and the panel closes it. The panel is a
// placeholder for now: its language picker, switches and slider don't do anything yet.

using UnityEngine;
using UnityEngine.InputSystem;

public sealed class SettingsMenu : MonoBehaviour
{
    [SerializeField] RectTransform button;
    [SerializeField] RectTransform panel;

    void Awake() => panel.gameObject.SetActive(false);

    // Hooked to the gear's On Click in the prefab.
    public void Toggle() => panel.gameObject.SetActive(!panel.gameObject.activeSelf);

    void Update()
    {
        if (!panel.gameObject.activeSelf) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        Vector2 point = mouse.position.ReadValue();
        // Screen Space Overlay canvas: no camera.
        if (!RectTransformUtility.RectangleContainsScreenPoint(button, point) &&
            !RectTransformUtility.RectangleContainsScreenPoint(panel, point))
            panel.gameObject.SetActive(false);
    }
}
