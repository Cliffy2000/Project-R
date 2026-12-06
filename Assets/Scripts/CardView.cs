// A card's face. It only displays; it never works anything out. Show sets everything the
// card is (frame, picture, ribbon, name, text, cost) from its data. During a fight,
// SetNumber and SetCost change just the numbers (after a buff, a relic, Combo...) without
// touching the rest. A number or cost that differs from the card's own is colored: green
// when higher, red when lower. A changed cost swaps the orb for a green one (cheaper) or a
// red one (dearer), its number in light ink with a soft shadow. The text comes from
// Data/Text/<language>/cards.json and follows the language; keyword names are bold (every
// keyword in Data/keywords.json: whoever loads the game data sets Keywords).
// The card is a fixed size with fixed parts (no layout groups); the only layout is the two
// text lines, centred together under the ribbon, cut with "..." beyond their room (the first
// three lines tall, the second four).

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Keywords is set again whenever the data loads
public sealed class CardView : MonoBehaviour
{
    // Keyword ids whose names show bold in card text (GameData.KeywordIds).
    public static IReadOnlyList<string> Keywords = new[] { "combo" };
    // A keyword's name -> its pattern, built once.
    static readonly Dictionary<string, Regex> Patterns = new();

    public enum Owner { Elf, Mage }
    public enum Rarity { Common, Uncommon, Rare, Red }

    [Serializable]
    public struct Number
    {
        public string name;
        public int value;
    }

    [Header("Card")]
    [Tooltip("The card's id (Data/cards.json).")]
    [SerializeField] string id;
    [SerializeField] Owner owner;
    [SerializeField] Rarity rarity;
    [Tooltip("The card's picture.")]
    [SerializeField] Sprite picture;
    [SerializeField, Min(0)] int cost;
    [SerializeField] bool upgraded;
    [Tooltip("The card's own numbers, by the names its text uses ({d} is d).")]
    [SerializeField] Number[] numbers = Array.Empty<Number>();

    [Header("Parts")]
    [SerializeField] Image frame;
    [SerializeField] UIShape window;
    [SerializeField] Image art;
    [SerializeField] Image ribbon;
    [SerializeField] TMP_Text title;
    [SerializeField] RectTransform textArea;
    [SerializeField] TMP_Text line1;
    [SerializeField] TMP_Text line2;
    [SerializeField] Image orb;
    [SerializeField] TMP_Text costText;
    [SerializeField] GameObject order;
    [SerializeField] TMP_Text orderText;
    [Tooltip("The accent outline of a selected card.")]
    [SerializeField] GameObject selection;
    [SerializeField] UIShape shadow;

    [Header("Looks")]
    [SerializeField] Sprite elfFrame;
    [SerializeField] Sprite mageFrame;
    [SerializeField] Sprite elfOrb;
    [SerializeField] Sprite mageOrb;
    [Tooltip("The orb when the cost is lower than the card's own, and higher.")]
    [SerializeField] Sprite cheaperOrb;
    [SerializeField] Sprite dearerOrb;
    [Tooltip("The cost number's material on a changed cost: its font with a soft shadow.")]
    [SerializeField] Material costShadow;
    [Tooltip("Common, uncommon, rare, red.")]
    [SerializeField] Sprite[] ribbons = new Sprite[4];
    [Tooltip("The name's color, on every ribbon.")]
    [SerializeField] Color titleInk = Color.white;
    [Tooltip("The + of an upgraded card on each ribbon: common, uncommon, rare, red.")]
    [SerializeField] Color[] plusInk = { Hex("#b3550f"), Hex("#f2a65a"), Hex("#f2a65a"), Hex("#ffd27a") };
    [Tooltip("Name sizes by length (letters; CJK count 2): up to 13, up to 17, longer.")]
    [SerializeField] float[] titleSizes = { 12.66f, 11.39f, 10.55f };
    [SerializeField] Color elfInk = Hex("#1d2128");
    [SerializeField] Color mageInk = Hex("#f1e7e7");
    [SerializeField] Color elfKeyword = Hex("#8a5c08");
    [SerializeField] Color mageKeyword = Hex("#f3c75b");
    [SerializeField] Color elfWindow = Hex("#4a4f57");
    [SerializeField] Color mageWindow = Hex("#4b1220");
    [SerializeField] Color elfCostInk = Hex("#2a1d06");
    [SerializeField] Color mageCostInk = Hex("#fff4f4");
    [SerializeField] Color elfHigher = Hex("#1e7a34");
    [SerializeField] Color elfLower = Hex("#b02a2a");
    [SerializeField] Color mageHigher = Hex("#8fe39a");
    [SerializeField] Color mageLower = Hex("#ff8f8f");
    [Tooltip("Space between the two text lines, in pixels.")]
    [SerializeField] float lineGap = 4.22f;

    readonly Dictionary<string, int> _live = new();
    int _liveCost;
    float _line1Size, _line2Size; // the sizes set on the text objects, before the language's offset
    bool _sized;

    void OnEnable()
    {
        Language.Changed += Refresh;
        Show();
    }

    void OnDisable() => Language.Changed -= Refresh;

    // ---------- What the card is ----------

    public void Show(string id, Owner owner, Rarity rarity, Sprite picture, int cost, bool upgraded, Number[] numbers)
    {
        this.id = id; this.owner = owner; this.rarity = rarity; this.picture = picture;
        this.cost = cost; this.upgraded = upgraded; this.numbers = numbers ?? Array.Empty<Number>();
        Show();
    }

    void Show()
    {
        _live.Clear();
        _liveCost = cost;
        bool elf = owner == Owner.Elf;
        frame.sprite = elf ? elfFrame : mageFrame;
        window.FillColor = elf ? elfWindow : mageWindow;
        art.sprite = picture;
        art.enabled = picture != null;
        ribbon.sprite = ribbons[(int)rarity];
        title.color = titleInk;
        line1.color = line2.color = elf ? elfInk : mageInk;
        RefreshCost(); // the orb and its number, even before the language is ready
        Refresh();
    }

    // ---------- During a fight ----------

    // A number's current value (after buffs, Combo...). The card's own value clears it.
    public void SetNumber(string name, int value)
    {
        _live[name] = value;
        RefreshText();
    }

    public void SetCost(int value)
    {
        _liveCost = value;
        RefreshCost();
    }

    // Back to the card's own numbers and cost.
    public void ResetNumbers()
    {
        _live.Clear();
        _liveCost = cost;
        RefreshText();
        RefreshCost();
    }

    // The play-order badge (top right); 0 hides it.
    public void SetOrder(int n)
    {
        order.SetActive(n > 0);
        if (n > 0) orderText.text = n.ToString();
    }

    public void SetSelected(bool on) => selection.SetActive(on);

    // The drop shadow under the card (CSS box-shadow 0 y blur, black at alpha): it grows as
    // the card lifts (hover, drag) and tightens on the table.
    public void SetShadow(float y, float blur, float alpha)
    {
        var r = shadow.rectTransform;
        r.anchoredPosition = new Vector2(0f, -y);
        shadow.Softness = blur;
        shadow.FillColor = new Color(0f, 0f, 0f, alpha);
    }

    // ---------- Drawing ----------

    void Refresh()
    {
        if (!Language.Ready) return;
        RefreshTitle();
        RefreshText();
        RefreshCost();
    }

    void RefreshTitle()
    {
        string name = Language.Get($"cards.{id}.name");
        int width = 0;
        foreach (char c in name) width += c >= '　' && c <= '￯' ? 2 : 1;
        title.fontSize = width > 17 ? titleSizes[2] : width > 13 ? titleSizes[1] : titleSizes[0];
        title.text = upgraded ? $"{name}<color=#{ColorUtility.ToHtmlStringRGB(plusInk[(int)rarity])}>+</color>" : name;
    }

    void RefreshText()
    {
        if (!Language.Ready) return;
        if (!_sized) { _line1Size = line1.fontSize; _line2Size = line2.fontSize; _sized = true; }
        line1.fontSize = _line1Size + Language.TextSizeOffset;
        line2.fontSize = _line2Size + Language.TextSizeOffset;
        line1.text = Fill(Language.Get($"cards.{id}.line1"));
        line2.text = Fill(Language.Get($"cards.{id}.line2"));
        LayoutLines();
    }

    void RefreshCost()
    {
        costText.text = _liveCost.ToString();
        bool elf = owner == Owner.Elf, changed = _liveCost != cost;
        orb.sprite = !changed ? (elf ? elfOrb : mageOrb) : _liveCost < cost ? cheaperOrb : dearerOrb;
        costText.color = changed || !elf ? mageCostInk : elfCostInk;
        costText.fontSharedMaterial = changed && costShadow != null ? costShadow : costText.font.material;
    }

    // The text with its numbers filled in (colored where they differ from the card's own)
    // and keyword names in bold.
    string Fill(string template)
    {
        if (string.IsNullOrEmpty(template)) return "";
        bool elf = owner == Owner.Elf;
        string s = template;
        foreach (var n in numbers)
        {
            string shown = n.value.ToString();
            if (_live.TryGetValue(n.name, out int now) && now != n.value)
            {
                var c = now > n.value ? (elf ? elfHigher : mageHigher) : (elf ? elfLower : mageLower);
                shown = $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{now}</color>";
            }
            s = s.Replace("{" + n.name + "}", shown);
        }
        string ink = ColorUtility.ToHtmlStringRGB(elf ? elfKeyword : mageKeyword);
        string bold = $"<b><color=#{ink}>$0</color></b>";
        foreach (var k in Keywords)
        {
            string word = Language.Get($"keywords.{k}.name");
            if (!Patterns.TryGetValue(word, out var pattern))
            {
                // Whole words, in any case, where words have spaces; anywhere in Japanese and Chinese.
                bool latin = Regex.IsMatch(word, @"^[\x00-\x7F]+$");
                pattern = new Regex(latin ? $@"\b{Regex.Escape(word)}\b" : Regex.Escape(word), latin ? RegexOptions.IgnoreCase : RegexOptions.None);
                Patterns[word] = pattern;
            }
            s = pattern.Replace(s, bold);
        }
        return s;
    }

    // The two lines sit centred together in the text area, the gap between them; the first is at
    // most three lines tall and the second four (its fuller rules), cut with "..." beyond that.
    string _laid1, _laid2;
    float _laidWidth;

    void LayoutLines()
    {
        float width = textArea.rect.width;
        // Measuring is the slow part: skip it when the lines and the room are as they were.
        if (line1.text == _laid1 && line2.text == _laid2 && Mathf.Approximately(width, _laidWidth)) return;
        _laid1 = line1.text; _laid2 = line2.text; _laidWidth = width;
        float h1 = LineHeight(line1, width, 3);
        bool second = line2.text.Length > 0;
        line2.gameObject.SetActive(second);
        float h2 = second ? LineHeight(line2, width, 4) : 0f;
        float total = h1 + (second ? lineGap + h2 : 0f);
        float top = (textArea.rect.height - total) * 0.5f;
        Place(line1, top, h1);
        if (second) Place(line2, top + h1 + lineGap, h2);
    }

    static float LineHeight(TMP_Text t, float width, int lines)
    {
        float full = t.GetPreferredValues(t.text, width, 0f).y;
        // That many lines' height in the text's own script (CJK fallback fonts have taller lines).
        char sample = 'A';
        foreach (char c in t.text) if (c >= '　') { sample = c; break; }
        float most = t.GetPreferredValues(string.Join("\n", System.Linq.Enumerable.Repeat(sample.ToString(), lines)), width, 0f).y;
        // A little room: mixed scripts measure a fraction taller than the sample.
        return Mathf.Min(full, most + 2f);
    }

    static void Place(TMP_Text t, float top, float height)
    {
        var r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.offsetMin = new Vector2(0f, -top - height);
        r.offsetMax = new Vector2(0f, -top);
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;

#if UNITY_EDITOR
    // Test hooks (the component's ⋮ menu, in Play mode): a fake buff, debuff and cost change.
    [ContextMenu("Test: numbers +3, cost -1")]
    void TestUp() { foreach (var n in numbers) SetNumber(n.name, n.value + 3); SetCost(Mathf.Max(0, cost - 1)); }

    [ContextMenu("Test: numbers -2, cost +1")]
    void TestDown() { foreach (var n in numbers) SetNumber(n.name, n.value - 2); SetCost(cost + 1); }

    [ContextMenu("Test: reset")]
    void TestReset() => ResetNumbers();
#endif
}
