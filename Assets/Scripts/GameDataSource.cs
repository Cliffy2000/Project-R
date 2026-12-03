// The game's data (GameData, from the files in Data), loaded once, the first time anything
// asks for it, and shared by everything in the scene: the battle, the card gallery and the
// region maps' pins, and the conversations.

using UnityEngine;

public sealed class GameDataSource : MonoBehaviour
{
    [SerializeField] TextAsset cards;
    [SerializeField] TextAsset keywords;
    [SerializeField] TextAsset combatSettings;
    [SerializeField] TextAsset relics;
    [SerializeField] TextAsset decks;
    [SerializeField] TextAsset enemies;
    [SerializeField] TextAsset locations;
    [SerializeField] TextAsset shop;
    [SerializeField] TextAsset dialogue;

    GameData _data;

    public GameData Data
    {
        get
        {
            if (_data != null) return _data;
            _data = GameData.Load(cards.text, keywords.text, combatSettings.text, relics.text, decks.text, enemies.text, locations.text, shop.text, dialogue != null ? dialogue.text : null);
            CardView.Keywords = _data.KeywordIds;
            return _data;
        }
    }
}
