// Combat locations (js/locations.js), from Resources/Data/locations.json: the country they
// belong to and their pin on its map, enemies with their drops, the battle backdrop, the
// terrain theme (fallback field palette and label ink) and tier. Tier 1 (the Forest Realm)
// is open from the start; a higher tier opens once every location in the tiers below is
// cleared (tier 2: the Northern Kingdom and the Fire Nation; tier 3: Old Fort, the finale).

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
        public string Country;   // data/world.json country id
        public string Backdrop;  // battle background: Resources/Backdrops/<Backdrop>.png (null: the procedural field)
        public int Tier;
        public float X, Y;       // its pin, on the country's 1600 x 900 map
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

        // What a locked location is waiting on, for the map's plates.
        public static string UnlockHint(LocationDef loc)
        {
            if (loc.Tier <= 1) return "Open";
            if (loc.Tier == 2) return "Clear the Forest Realm to unlock";
            return "Clear every other location to unlock";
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
                    Country = MiniJson.S(d, "country"),
                    Backdrop = MiniJson.S(d, "backdrop") is string b ? System.IO.Path.GetFileNameWithoutExtension(b) : null,
                    Tier = MiniJson.I(d, "tier", 1),
                    X = MiniJson.F(pos, "x"),
                    Y = MiniJson.F(pos, "y"),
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
