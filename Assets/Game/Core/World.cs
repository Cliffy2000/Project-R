// The three map scales (js/world.js), from Resources/Data/world.json and upgrades.json:
// the world map has a pin per country; each country's map is a crop of it (Bounds, in
// world coordinates) with its upgrade sites here and its combat locations in
// locations.json (Country, X/Y). Gem upgrades are bought at sites and kept for the game.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace AdvDeck.Core
{
    public sealed class SiteDef
    {
        public string Id, Facility, Country;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _blurb, _blurbZh;
        public string Blurb { get => Lang.Pick(_blurb, _blurbZh); set => _blurb = value; }
        public string BlurbZh { get => _blurbZh; set => _blurbZh = value; }
        public float X, Y;                                     // on the country's 1600 x 900 map
        public List<string> Upgrades = new List<string>();     // upgrade ids offered here (none: more to come)
    }

    public sealed class CountryDef
    {
        public string Id;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _blurb, _blurbZh;
        public string Blurb { get => Lang.Pick(_blurb, _blurbZh); set => _blurb = value; }
        public string BlurbZh { get => _blurbZh; set => _blurbZh = value; }
        public string Map;                                     // Resources/Maps/<Map>.png
        public float PinX, PinY;                               // on the world map
        public Rect Bounds;                                    // the crop, in world-map coordinates
        public List<SiteDef> Sites = new List<SiteDef>();
    }

    public sealed class UpgradeStep
    {
        public int Cost;                                       // gems
        public int StartTokens;                                // extra tokens when a covered combat begins
    }

    public sealed class UpgradeDef
    {
        public string Id;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _text, _textZh;
        public string Text { get => Lang.Pick(_text, _textZh); set => _text = value; }
        public string TextZh { get => _textZh; set => _textZh = value; }
        public string Scope;                                   // "all", or a country id
        public List<UpgradeStep> Levels = new List<UpgradeStep>(); // Levels[i]: the step to level i + 1
    }

    [NoAutoStaticsCleanup] // built once from read-only data
    public static class World
    {
        static List<CountryDef> _countries;
        static List<UpgradeDef> _upgrades;

        public const string WorldMap = "world";
        public static List<CountryDef> Countries => _countries ??= BuildCountries();
        public static List<UpgradeDef> Upgrades => _upgrades ??= BuildUpgrades();

        public static CountryDef Country(string id) => Countries.Find(c => c.Id == id);
        public static UpgradeDef Upgrade(string id) => Upgrades.Find(u => u.Id == id);
        public static List<LocationDef> LocationsIn(string countryId) => Locations.All.FindAll(l => l.Country == countryId);

        public static SiteDef Site(string id)
        {
            foreach (var c in Countries)
            {
                var s = c.Sites.Find(x => x.Id == id);
                if (s != null) return s;
            }
            return null;
        }

        // Owned level of an upgrade (every upgrade starts at 0).
        public static int Level(GameState s, string id) => s.Upgrades.TryGetValue(id, out var n) ? n : 0;

        // The next step to buy, or null at the top level.
        public static UpgradeStep NextStep(GameState s, string id)
        {
            var up = Upgrade(id);
            int level = Level(s, id);
            return up != null && level < up.Levels.Count ? up.Levels[level] : null;
        }

        // Extra tokens a combat at this location starts with, from every owned upgrade that
        // covers it (scope "all", or the location's country).
        public static int StartTokens(GameState s, LocationDef loc)
        {
            int tokens = 0;
            foreach (var up in Upgrades)
            {
                if (up.Scope != "all" && up.Scope != loc.Country) continue;
                int level = Level(s, up.Id);
                for (int i = 0; i < level && i < up.Levels.Count; i++) tokens += up.Levels[i].StartTokens;
            }
            return tokens;
        }

        // A country is open once any of its combat locations is.
        public static bool CountryOpen(GameState s, string countryId) =>
            LocationsIn(countryId).Exists(l => Locations.IsUnlocked(l, s.Cleared));

        static List<CountryDef> BuildCountries()
        {
            var list = new List<CountryDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.World, "countries")))
            {
                var d = MiniJson.O(o);
                var pin = MiniJson.O(MiniJson.Get(d, "pin"));
                var b = MiniJson.O(MiniJson.Get(d, "worldBounds"));
                string id = MiniJson.S(d, "id");
                var c = new CountryDef
                {
                    Id = id,
                    Name = MiniJson.S(d, "name"),
                    NameZh = Lang.ZhOf(d, "name"),
                    Blurb = MiniJson.S(d, "blurb"),
                    BlurbZh = Lang.ZhOf(d, "blurb"),
                    Map = System.IO.Path.GetFileNameWithoutExtension(MiniJson.S(d, "map", id)),
                    PinX = MiniJson.F(pin, "x"),
                    PinY = MiniJson.F(pin, "y"),
                    Bounds = new Rect(MiniJson.F(b, "x"), MiniJson.F(b, "y"), MiniJson.F(b, "w"), MiniJson.F(b, "h")),
                };
                foreach (var so in MiniJson.A(MiniJson.Get(d, "sites")))
                {
                    var sd = MiniJson.O(so);
                    c.Sites.Add(new SiteDef
                    {
                        Id = MiniJson.S(sd, "id"),
                        Name = MiniJson.S(sd, "name"),
                        NameZh = Lang.ZhOf(sd, "name"),
                        Facility = MiniJson.S(sd, "facility"),
                        Blurb = MiniJson.S(sd, "blurb"),
                        BlurbZh = Lang.ZhOf(sd, "blurb"),
                        Country = id,
                        X = MiniJson.F(sd, "x"),
                        Y = MiniJson.F(sd, "y"),
                        Upgrades = new List<string>(MiniJson.Strings(sd, "upgrades")),
                    });
                }
                list.Add(c);
            }
            return list;
        }

        static List<UpgradeDef> BuildUpgrades()
        {
            var list = new List<UpgradeDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Upgrades, "upgrades")))
            {
                var d = MiniJson.O(o);
                var up = new UpgradeDef
                {
                    Id = MiniJson.S(d, "id"),
                    Name = MiniJson.S(d, "name"),
                    NameZh = Lang.ZhOf(d, "name"),
                    Text = MiniJson.S(d, "text"),
                    TextZh = Lang.ZhOf(d, "text"),
                    Scope = MiniJson.S(d, "scope", "all"),
                };
                foreach (var lo in MiniJson.A(MiniJson.Get(d, "levels")))
                {
                    var ld = MiniJson.O(lo);
                    up.Levels.Add(new UpgradeStep { Cost = MiniJson.I(ld, "cost"), StartTokens = MiniJson.I(ld, "startTokens") });
                }
                list.Add(up);
            }
            return list;
        }
    }
}
