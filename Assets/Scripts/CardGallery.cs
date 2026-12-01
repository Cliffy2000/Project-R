// The card gallery: every card in the game in a scrolling grid, for looking them over.
// Opened from the deck menu's "View card gallery"; closed by its close button, a click
// outside the panel, or Escape. The cards are made the first time it opens, from
// Data/cards.json (each card's picture is the sprite named after its id).

using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CardGallery : MonoBehaviour
{
    [Tooltip("Data/cards.json.")]
    [SerializeField] TextAsset cardData;
    [Tooltip("Card pictures, each named after its card's id.")]
    [SerializeField] Sprite[] pictures;
    [SerializeField] CardView cardPrefab;
    [Tooltip("Where the cards go (a grid inside the scroll view).")]
    [SerializeField] RectTransform grid;
    [SerializeField] ScrollRect scroll;
    [Tooltip("The \"23 cards\" line.")]
    [SerializeField] LocalizedText count;

    bool _built;

    // Hooked to the deck menu's gallery button (in the scene).
    public void Open()
    {
        gameObject.SetActive(true);
        if (!_built) Build();
        scroll.verticalNormalizedPosition = 1f;
    }

    // Hooked to the close button and the dimmed backdrop.
    public void Close() => gameObject.SetActive(false);

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    void Build()
    {
        _built = true;
        var art = new Dictionary<string, Sprite>();
        foreach (var p in pictures) if (p != null) art[p.name] = p;

        int n = 0;
        foreach (var c in JObject.Parse(cardData.text)["cards"])
        {
            string id = (string)c["id"];
            if (id == null) continue; // a section heading
            var numbers = new List<CardView.Number>();
            if (c["values"] is JObject values)
                foreach (var v in values.Properties()) numbers.Add(new CardView.Number { name = v.Name, value = (int)v.Value });
            var card = Instantiate(cardPrefab, grid);
            card.name = id;
            card.Show(id,
                (string)c["owner"] == "elf" ? CardView.Owner.Elf : CardView.Owner.Mage,
                (string)c["rarity"] switch { "rare" => CardView.Rarity.Rare, "uncommon" => CardView.Rarity.Uncommon, _ => CardView.Rarity.Common },
                art.TryGetValue(id, out var s) ? s : null,
                (int)c["cost"], false, numbers.ToArray());
            n++;
        }
        count.SetValue("n", n.ToString());
    }
}
