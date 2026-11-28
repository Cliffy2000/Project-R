// World map locations (js/locations.js), from Resources/Data/locations.json: enemies with
// their drops, terrain theme, tier and map position. Tier 1 is open from the start; a
// higher tier opens once every location in the tiers below is cleared.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class WaveDef
    {
        public string Name;
        public int Hp;
        public bool Boss;
        public int DropTokens; // spent in this location's shops
        public int DropGems;   // kept for the whole game
    }

    public sealed class LocationDef
    {
        public string Id, Name, Blurb;
        public int Tier;
        public float X, Y;       // the node, in the 1600 x 900 map space
        public float ArtX, ArtY; // where its landmarks and region color sit (artPos, else the node)
        public List<WaveDef> Waves = new List<WaveDef>();
        public Dictionary<string, object> Theme = new Dictionary<string, object>(); // raw theme keys (see FieldView)
    }

    [NoAutoStaticsCleanup] // built once from read-only data
    public static class Locations
    {
        static List<LocationDef> _all;

        public static List<LocationDef> All => _all ??= Build();

        public static LocationDef Get(string id) => All.Find(l => l.Id == id);

        public static bool IsUnlocked(LocationDef loc, ICollection<string> cleared) =>
            All.TrueForAll(l => l.Tier >= loc.Tier || cleared.Contains(l.Id));

        // What a locked location is waiting on, for the map's info card.
        public static string UnlockHint(LocationDef loc)
        {
            int below = All.FindAll(l => l.Tier < loc.Tier).Count;
            return $"Clear the {(below == 3 ? "first three" : $"other {below}")} locations to unlock";
        }

        static List<LocationDef> Build()
        {
            var list = new List<LocationDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Locations, "locations")))
            {
                var d = MiniJson.O(o);
                var pos = MiniJson.O(MiniJson.Get(d, "pos"));
                var loc = new LocationDef
                {
                    Id = MiniJson.S(d, "id"),
                    Name = MiniJson.S(d, "name"),
                    Blurb = MiniJson.S(d, "blurb"),
                    Tier = MiniJson.I(d, "tier", 1),
                    X = MiniJson.F(pos, "x"),
                    Y = MiniJson.F(pos, "y"),
                    ArtX = MiniJson.F(MiniJson.O(MiniJson.Get(d, "artPos") ?? pos), "x"),
                    ArtY = MiniJson.F(MiniJson.O(MiniJson.Get(d, "artPos") ?? pos), "y"),
                    Theme = MiniJson.O(MiniJson.Get(d, "theme")),
                };
                foreach (var w in MiniJson.A(MiniJson.Get(d, "waves")))
                {
                    var wd = MiniJson.O(w);
                    var drops = MiniJson.O(MiniJson.Get(wd, "drops"));
                    loc.Waves.Add(new WaveDef
                    {
                        Name = MiniJson.S(wd, "name"),
                        Hp = MiniJson.I(wd, "hp"),
                        Boss = MiniJson.B(wd, "boss"),
                        DropTokens = MiniJson.I(drops, "tokens"),
                        DropGems = MiniJson.I(drops, "gems"),
                    });
                }
                list.Add(loc);
            }
            return list;
        }
    }
}
