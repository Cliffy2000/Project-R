// A battle location's pin on a region map: crossed swords when open, a lock when locked,
// a check when cleared. Only the location's id and the pin's place are set in the prefab;
// everything it shows comes from the data when its region map draws it (Show): the status
// line (tier and boss, locked, or cleared), the name and description (Data/Text/<language>/
// locations.json), one row per wave (its enemy and health, the boss last) and the last line
// about clicking or unlocking. On hover (PinHover) it opens the details. Clicking an open or
// cleared pin starts its fight through the region map; hovering lights the halo.

using System;
using System.Collections.Generic;
using System.Linq;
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

    [Header("Parts")]
    [SerializeField] UIShape dot;
    [SerializeField] UIShape halo;
    [SerializeField] Graphic swords;
    [SerializeField] Graphic lockIcon;
    [SerializeField] Graphic check;
    [SerializeField] LocalizedText status;
    [SerializeField] LocalizedText locationName;
    [SerializeField] LocalizedText blurb;
    [Tooltip("A wave's row (copied for each wave): a Label with the enemy and a Value with its health.")]
    [SerializeField] RectTransform waveRow;
    [Tooltip("The boss row's label font (the others keep the row's own).")]
    [SerializeField] TMP_FontAsset bossFont;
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

    State _state;
    TMP_FontAsset _rowFont;
    readonly List<RectTransform> _rows = new();

    public string Location => location;

    // Hooked to the pin's button in the prefab.
    public void Enter()
    {
        if (_state == State.Locked) return;
        GetComponentInParent<RegionMap>(true).Enter(this);
    }

    // Draws the pin for its location as it stands now.
    public void Show(GameData data, Progress progress)
    {
        if (!data.Locations.TryGetValue(location, out var loc))
        {
            Debug.LogError($"[Map] pin {name}: \"{location}\" isn't a location in Data/locations.json", this);
            return;
        }
        _state = progress.StateOf(loc);
        locationName.Key = $"locations.{location}.name";
        blurb.Key = $"locations.{location}.blurb";
        switch (_state)
        {
            case State.Open:
                status.SetValue("n", loc.Tier.ToString());
                status.SetValue("boss", $"@enemies.{loc.Boss.Id}.name");
                status.Key = loc.Boss.Boss ? "map.tierBoss" : "map.tier"; // the tutorial's fights have no boss
                foot.Key = "map.enter";
                break;
            case State.Locked:
                status.Key = "map.locked";
                string needed = loc.Requires.FirstOrDefault(r => !progress.IsCleared(r));
                if (needed != null)
                {
                    foot.SetValue("name", $"@locations.{needed}.name");
                    foot.Key = "map.unlockAfter";
                }
                else foot.Key = loc.Tier switch { <= 0 => "map.unlockOpen", 1 => "map.unlockTier1", 2 => "map.unlockTier2", _ => "map.unlockTier3" };
                break;
            case State.Cleared:
                status.Key = "map.cleared";
                foot.Key = "map.replay";
                break;
        }
        Rows(loc.Waves);
        Paint();
    }

    // One row per wave: the enemy ("Boss · name" for a boss) and its health.
    void Rows(WaveDef[] waves)
    {
        if (_rows.Count == 0) { _rows.Add(waveRow); _rowFont = waveRow.Find("Label").GetComponent<TMP_Text>().font; }
        while (_rows.Count < waves.Length)
        {
            var copy = Instantiate(waveRow, waveRow.parent);
            copy.name = $"Row {_rows.Count + 1}";
            _rows.Add(copy);
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.gameObject.SetActive(i < waves.Length);
            if (i >= waves.Length) continue;
            var w = waves[i];
            var label = row.Find("Label").GetComponent<LocalizedText>();
            if (w.Boss)
            {
                label.SetValue("name", $"@enemies.{w.Enemy.Id}.name");
                label.Key = "map.boss";
            }
            else label.Key = $"enemies.{w.Enemy.Id}.name";
            label.GetComponent<TMP_Text>().font = w.Boss && bossFont != null ? bossFont : _rowFont;
            var value = row.Find("Value").GetComponent<LocalizedText>();
            value.SetValue("n", w.Hp.ToString());
            value.Key = "map.hp";
        }
    }

#if UNITY_EDITOR
    // A preview while editing (after the inspector change, since OnValidate can't switch objects).
    void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null && dot != null && foot != null) Paint(); };
#endif

    // The colors and the icon for the state.
    void Paint()
    {
        var look = _state == State.Locked ? locked : _state == State.Cleared ? cleared : open;
        swords.gameObject.SetActive(_state == State.Open);
        lockIcon.gameObject.SetActive(_state == State.Locked);
        check.gameObject.SetActive(_state == State.Cleared);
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
