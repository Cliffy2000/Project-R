// The settings menu (top right, above everything): the gear opens and closes the panel,
// and a click anywhere outside the gear and the panel closes it. Fast mode doubles the
// game's speed (every animation runs on game time), and is saved between launches. During
// a fight the panel also shows the give-up button: the first click asks to confirm, the
// second leaves the fight for the region map, with the location still uncleared. Dev mode
// asks for a passkey first (a text box with an Enter button opens under its row); the right
// one turns it on, which for now jumps straight into the first tutorial fight (the fight's
// tutorial still runs). It isn't saved. Three volume sliders: master (everything), sound
// effects and music (kept for the music to come); sound effects play at master × effects. All
// three are saved between launches.

using UnityEngine;
using UnityEngine.InputSystem;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] // MusicVolume is per play session (set again from the saved sliders on Awake)
public sealed partial class SettingsMenu : MonoBehaviour
{
    [SerializeField] RectTransform button;
    [SerializeField] RectTransform panel;
    [Tooltip("Fast mode's switch (its Knob slides across).")]
    [SerializeField] UIShape fastSwitch;
    [Tooltip("The give-up button; its section (with the line above it) shows only during a fight.")]
    [SerializeField] UIShape giveUp;
    [Tooltip("In the scene: the battle the give-up button leaves.")]
    [SerializeField] BattleView battle;
    [Tooltip("Dev mode's switch, and the passkey row that opens under it (its text box).")]
    [SerializeField] UIShape devSwitch;
    [SerializeField] GameObject passkeyRow;
    [SerializeField] TMPro.TMP_InputField passkeyField;
    [Tooltip("The volume sliders: master, sound effects, music.")]
    [SerializeField] VolumeSlider masterVolume;
    [SerializeField] VolumeSlider effectsVolume;
    [SerializeField] VolumeSlider musicVolume;

    const float FastSpeed = 2f;
    const string FastModeKey = "fastMode";
    const string Passkey = "rrd";
    const string MasterKey = "masterVolume", EffectsKey = "effectsVolume", MusicKey = "musicVolume";
    const float MasterStart = 1f, EffectsStart = 0.7f, MusicStart = 0.7f;

    // The music's volume (master × music), for the music when it comes.
    public static float MusicVolume { get; private set; } = MasterStart * MusicStart;

    static readonly Color SwitchOff = new Color(1f, 1f, 1f, 0.14f), KnobOff = Hex("#ecebe8");
    static readonly Color SwitchOn = Hex("#f2a65a"), KnobOn = Hex("#1b1208");
    static readonly Color GiveUpFill = new Color(1f, 1f, 1f, 0.06f), GiveUpBorder = Hex("#e5534b80"), GiveUpText = Hex("#f1b5b0");
    static readonly Color ConfirmFill = Hex("#c9443c"), ConfirmText = Color.white;

    bool _fast, _confirming, _dev;
    float _knobOff;

    void Awake()
    {
        panel.gameObject.SetActive(false);
        _knobOff = Knob.anchoredPosition.x;
        _fast = PlayerPrefs.GetInt(FastModeKey, 0) == 1;
        ShowFast();
        ShowSwitch(devSwitch, false);
        passkeyRow.SetActive(false);
        passkeyField.onSubmit.AddListener(_ => SubmitPasskey());
        foreach (var (slider, key, start) in new[] { (masterVolume, MasterKey, MasterStart), (effectsVolume, EffectsKey, EffectsStart), (musicVolume, MusicKey, MusicStart) })
        {
            slider.Set(PlayerPrefs.GetFloat(key, start));
            slider.Changed += v => { PlayerPrefs.SetFloat(key, v); PlayerPrefs.Save(); ApplyVolumes(); };
        }
        ApplyVolumes();
    }

    void ApplyVolumes()
    {
        Sfx.SetVolume(masterVolume.Value * effectsVolume.Value);
        MusicVolume = masterVolume.Value * musicVolume.Value;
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

    // Hooked to the dev mode row's On Click in the prefab: off, it opens (or closes) the
    // passkey row; on, it turns dev mode off.
    public void ToggleDev()
    {
        if (_dev) { _dev = false; ShowSwitch(devSwitch, false); return; }
        bool open = !passkeyRow.activeSelf;
        passkeyRow.SetActive(open);
        if (!open) return;
        passkeyField.text = "";
        passkeyField.placeholder.GetComponent<LocalizedText>().Key = "settings.passkey";
        passkeyField.ActivateInputField();
    }

    // Hooked to the passkey's Enter button (and Enter in the text box).
    public void SubmitPasskey()
    {
        if (passkeyField.text != Passkey)
        {
            passkeyField.text = "";
            passkeyField.placeholder.GetComponent<LocalizedText>().Key = "settings.passkeyWrong";
            passkeyField.ActivateInputField();
            return;
        }
        _dev = true;
        ShowSwitch(devSwitch, true);
        passkeyRow.SetActive(false);
        panel.gameObject.SetActive(false);
        var tutorial = FindAnyObjectByType<Tutorial>(FindObjectsInactive.Include);
        if (tutorial != null) tutorial.SkipTutorial();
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
        ShowSwitch(fastSwitch, _fast);
    }

    void ShowSwitch(UIShape sw, bool on)
    {
        sw.FillColor = on ? SwitchOn : SwitchOff;
        var knob = (RectTransform)sw.transform.Find("Knob");
        knob.GetComponent<UIShape>().FillColor = on ? KnobOn : KnobOff;
        // The switch's width from its layout (the panel may not have been laid out yet).
        float width = sw.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth;
        float travel = width - knob.sizeDelta.x - 2f * _knobOff;
        knob.anchoredPosition = new Vector2(on ? _knobOff + travel : _knobOff, knob.anchoredPosition.y);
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
