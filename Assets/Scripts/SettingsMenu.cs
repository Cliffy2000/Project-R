// The settings menu (top right, above everything): the gear opens and closes the panel,
// and a click anywhere outside the gear and the panel closes it. Fast mode doubles the
// game's speed (every animation runs on game time), and is saved between launches. During
// a fight the panel also shows the give-up button: the first click asks to confirm, the
// second leaves the fight for the region map, with the location still uncleared. The
// volume slider and dev mode don't do anything yet.

using UnityEngine;
using UnityEngine.InputSystem;

public sealed class SettingsMenu : MonoBehaviour
{
    [SerializeField] RectTransform button;
    [SerializeField] RectTransform panel;
    [Tooltip("Fast mode's switch (its Knob slides across).")]
    [SerializeField] UIShape fastSwitch;
    [Tooltip("The give-up button; its section (with the line above and the hint) shows only during a fight.")]
    [SerializeField] UIShape giveUp;
    [Tooltip("In the scene: the battle the give-up button leaves.")]
    [SerializeField] BattleView battle;

    const float FastSpeed = 2f;
    const string FastModeKey = "fastMode";

    static readonly Color SwitchOff = new Color(1f, 1f, 1f, 0.14f), KnobOff = Hex("#ecebe8");
    static readonly Color SwitchOn = Hex("#f2a65a"), KnobOn = Hex("#1b1208");
    static readonly Color GiveUpFill = new Color(1f, 1f, 1f, 0.06f), GiveUpBorder = Hex("#e5534b80"), GiveUpText = Hex("#f1b5b0");
    static readonly Color ConfirmFill = Hex("#c9443c"), ConfirmText = Color.white;

    bool _fast, _confirming;
    float _knobOff;

    void Awake()
    {
        panel.gameObject.SetActive(false);
        _knobOff = Knob.anchoredPosition.x;
        _fast = PlayerPrefs.GetInt(FastModeKey, 0) == 1;
        ShowFast();
    }

    RectTransform Knob => (RectTransform)fastSwitch.transform.Find("Knob");
    GameObject GiveUpSection => giveUp.transform.parent.parent.gameObject;

    // Hooked to the gear's On Click in the prefab.
    public void Toggle()
    {
        bool open = !panel.gameObject.activeSelf;
        panel.gameObject.SetActive(open);
        if (open) ShowGiveUp(false);
    }

    // Hooked to the fast mode row's On Click in the prefab.
    public void ToggleFast()
    {
        _fast = !_fast;
        PlayerPrefs.SetInt(FastModeKey, _fast ? 1 : 0);
        PlayerPrefs.Save();
        ShowFast();
    }

    // Hooked to the give-up button's On Click in the prefab. Two clicks, to avoid accidents.
    public void GiveUp()
    {
        if (!_confirming) { ShowGiveUp(true); return; }
        panel.gameObject.SetActive(false);
        battle.GiveUp();
    }

    void ShowFast()
    {
        Time.timeScale = _fast ? FastSpeed : 1f;
        fastSwitch.FillColor = _fast ? SwitchOn : SwitchOff;
        var knob = Knob;
        var shape = knob.GetComponent<UIShape>();
        shape.FillColor = _fast ? KnobOn : KnobOff;
        // The switch's width from its layout (the panel may not have been laid out yet).
        float width = fastSwitch.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth;
        float travel = width - knob.sizeDelta.x - 2f * _knobOff;
        knob.anchoredPosition = new Vector2(_fast ? _knobOff + travel : _knobOff, knob.anchoredPosition.y);
    }

    void ShowGiveUp(bool confirming)
    {
        _confirming = confirming;
        GiveUpSection.SetActive(battle != null && battle.InFight);
        giveUp.FillColor = confirming ? ConfirmFill : GiveUpFill;
        giveUp.BorderColor = confirming ? ConfirmFill : GiveUpBorder;
        var label = giveUp.GetComponentInChildren<LocalizedText>();
        label.Key = confirming ? "settings.giveUpConfirm" : "settings.giveUp";
        label.GetComponent<TMPro.TMP_Text>().color = confirming ? ConfirmText : GiveUpText;
    }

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

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
}
