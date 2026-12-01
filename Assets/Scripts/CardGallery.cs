// The card gallery: every card in the game in a scrolling grid, for looking them over.
// Opened from the deck menu's "View card gallery"; closed by its close button, a click
// outside the panel, or Escape. The cards are made the first time it opens, from the game
// data (GameData: Data/cards.json, keywords.json and combat_settings.json); each card's
// picture is the sprite named after its id.
// The battle reuses it to show a pile (ShowCards): its own title and cards.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CardGallery : MonoBehaviour
{
    [Tooltip("Data/cards.json.")]
    [SerializeField] TextAsset cardData;
    [Tooltip("Data/keywords.json.")]
    [SerializeField] TextAsset keywords;
    [Tooltip("Data/combat_settings.json.")]
    [SerializeField] TextAsset combatSettings;
    [Tooltip("Card pictures, each named after its card's id.")]
    [SerializeField] Sprite[] pictures;
    [SerializeField] CardView cardPrefab;
    [Tooltip("Where the cards go (a grid inside the scroll view).")]
    [SerializeField] RectTransform grid;
    [SerializeField] ScrollRect scroll;
    [Tooltip("The \"23 cards\" line.")]
    [SerializeField] LocalizedText count;
    [SerializeField] LocalizedText title;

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

    // A given set of cards under a given title (a battle's deck or discard pile).
    public void ShowCards(string titleKey, IReadOnlyList<CardDef> cards, IReadOnlyList<Sprite> art)
    {
        gameObject.SetActive(true);
        _built = true; // not the whole gallery
        title.Key = titleKey;
        var pictures = new Dictionary<string, Sprite>();
        foreach (var p in art) if (p != null) pictures[p.name] = p;
        var views = grid.GetComponentsInChildren<CardView>(true);
        for (int i = 0; i < Mathf.Max(views.Length, cards.Count); i++)
        {
            var view = i < views.Length ? views[i] : Instantiate(cardPrefab, grid);
            view.gameObject.SetActive(i < cards.Count);
            if (i >= cards.Count) continue;
            var def = cards[i];
            view.name = def.Id;
            view.Show(def.Id, def.Owner, def.Rarity, pictures.TryGetValue(def.Id, out var s) ? s : null, def.Cost, def.Upgraded, def.Numbers());
        }
        count.SetValue("n", cards.Count.ToString());
        scroll.verticalNormalizedPosition = 1f;
    }

    void Build()
    {
        _built = true;
        var data = GameData.Load(cardData.text, keywords.text, combatSettings.text);
        CardView.Keywords = data.KeywordIds;
        var art = new Dictionary<string, Sprite>();
        foreach (var p in pictures) if (p != null) art[p.name] = p;
        foreach (var def in data.CardList)
        {
            var card = Instantiate(cardPrefab, grid);
            card.name = def.Id;
            card.Show(def.Id, def.Owner, def.Rarity, art.TryGetValue(def.Id, out var s) ? s : null, def.Cost, false, def.Numbers());
        }
        count.SetValue("n", data.CardList.Count.ToString());
    }
}
