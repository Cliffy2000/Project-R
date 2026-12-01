// A battle location's pin on a region map: crossed swords when open, a lock when locked,
// a check when cleared. Its plate shows the status line and the location's name, from
// Data/Text/<language>/locations.json; on hover (PinHover) it opens the description, the
// waves and a line about clicking. There's no save data yet, so the state is set by hand
// on each pin. Clicking an open or cleared pin starts its fight (the scene's BattleView);
// hovering lights the halo.

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattlePin : MonoBehaviour
{
    public enum State { Open, Locked, Cleared }

    [Serializable]
    public struct Look
    {
        public Color dotFill, dotBorder, icon, status, name, halo, foot;
    }

    [Tooltip("The location's id (Data/locations.json).")]
    [SerializeField] string location;
    [SerializeField, Min(1)] int tier = 1;
    [SerializeField] State state;

    [Header("Parts")]
    [SerializeField] UIShape dot;
    [SerializeField] UIShape halo;
    [SerializeField] Graphic swords;
    [SerializeField] Graphic lockIcon;
    [SerializeField] Graphic check;
    [SerializeField] LocalizedText status;
    [SerializeField] LocalizedText locationName;
    [SerializeField] LocalizedText blurb;
    [Tooltip("The last line of the details: what clicking does, or how to unlock.")]
    [SerializeField] LocalizedText foot;

    [Header("Colors")]
    [SerializeField] Look open = new Look
    {
        dotFill = Hex("#1f2228"), dotBorder = Hex("#f2a65a"), icon = Hex("#f2a65a"),
        status = Hex("#f2a65a"), name = Hex("#ecebe8"), halo = Hex("#f2a65a4d"), foot = Hex("#f2a65a"),
    };
    [SerializeField] Look locked = new Look
    {
        dotFill = Hex("#3a3e45"), dotBorder = Hex("#8b9099"), icon = Hex("#c9ccd1"),
        status = Hex("#9aa0a8"), name = Hex("#b9bdc4"), halo = Hex("#ffffff1f"), foot = Hex("#a3a8b0"),
    };
    [SerializeField] Look cleared = new Look
    {
        dotFill = Hex("#f2a65a"), dotBorder = Hex("#1f2228"), icon = Hex("#1f2228"),
        status = Hex("#9fd39a"), name = Hex("#ecebe8"), halo = Hex("#f2a65a4d"), foot = Hex("#9fd39a"),
    };

    // Hooked to the pin's button in the prefab.
    public void Enter()
    {
        if (state == State.Locked) return;
        var battle = FindAnyObjectByType<BattleView>(FindObjectsInactive.Include);
        if (battle != null) battle.Open(location);
    }

    void OnEnable()
    {
        Show();
        locationName.Key = $"locations.{location}.name";
        blurb.Key = $"locations.{location}.blurb";
        switch (state)
        {
            case State.Open:
                status.SetValue("n", tier.ToString());
                status.SetValue("boss", $"@locations.{location}.boss");
                status.Key = "map.tierBoss";
                foot.Key = "map.enter";
                break;
            case State.Locked:
                status.Key = "map.locked";
                foot.Key = tier <= 1 ? "map.unlockOpen" : tier == 2 ? "map.unlockTier2" : "map.unlockTier3";
                break;
            case State.Cleared:
                status.Key = "map.cleared";
                foot.Key = "map.replay";
                break;
        }
    }

#if UNITY_EDITOR
    // A preview while editing (after the inspector change, since OnValidate can't switch objects).
    void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null && dot != null && foot != null) Show(); };
#endif

    // The colors and the icon for the state.
    void Show()
    {
        var look = state == State.Locked ? locked : state == State.Cleared ? cleared : open;
        swords.gameObject.SetActive(state == State.Open);
        lockIcon.gameObject.SetActive(state == State.Locked);
        check.gameObject.SetActive(state == State.Cleared);
        dot.FillColor = look.dotFill;
        dot.BorderColor = look.dotBorder;
        halo.FillColor = look.halo;
        swords.color = lockIcon.color = check.color = look.icon;
        status.GetComponent<TMP_Text>().color = look.status;
        locationName.GetComponent<TMP_Text>().color = look.name;
        foot.GetComponent<TMP_Text>().color = look.foot;
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
}
