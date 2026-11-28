// Loads the shared game data: the same JSON files the web demo uses
// (adv-balatro-game-demo/data/*.json), copied to Assets/Game/Resources/Data/.
// After editing the web data, copy the files over again.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // read-only data, loaded once
    public static class GameData
    {
        static Dictionary<string, object> _cards, _decks, _keywords, _locations;

        static Dictionary<string, object> Load(string name)
        {
            var asset = Resources.Load<TextAsset>($"Data/{name}");
            if (asset == null) throw new System.IO.FileNotFoundException($"Missing Resources/Data/{name}.json");
            return MiniJson.O(MiniJson.Parse(asset.text));
        }

        public static Dictionary<string, object> Cards => _cards ??= Load("cards");
        public static Dictionary<string, object> Decks => _decks ??= Load("decks");
        public static Dictionary<string, object> Keywords => _keywords ??= Load("keywords");
        public static Dictionary<string, object> Locations => _locations ??= Load("locations");
    }
}
