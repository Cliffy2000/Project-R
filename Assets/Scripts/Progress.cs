// Which locations are cleared, and from that which are open: tier 0 (the tutorial) is open from the start,
// and a higher tier opens once every location in the tiers below it is cleared. There's no
// save data yet, so it starts from the list set here (handy for testing a later tier) and
// lasts while the game runs. The battle marks a location cleared; the maps redraw on Changed.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class Progress : MonoBehaviour
{
    [SerializeField] GameDataSource data;
    [Tooltip("Locations cleared when the game starts (ids from Data/locations.json), until there's save data.")]
    [SerializeField] List<string> cleared = new();

    public event Action Changed;

    public bool IsCleared(string location) => cleared.Contains(location);

    public bool IsOpen(LocationDef location) =>
        data.Data.LocationList.All(l => l.Tier >= location.Tier || IsCleared(l.Id)) &&
        location.Requires.All(IsCleared);

    public BattlePin.State StateOf(LocationDef location) =>
        IsCleared(location.Id) ? BattlePin.State.Cleared : IsOpen(location) ? BattlePin.State.Open : BattlePin.State.Locked;

    public void Clear(string location)
    {
        if (IsCleared(location)) return;
        cleared.Add(location);
        Changed?.Invoke();
    }

    // Dev mode: exactly these locations cleared, and no others.
    public void SetCleared(params string[] locations)
    {
        cleared = new List<string>(locations);
        Changed?.Invoke();
    }
}
