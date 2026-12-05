// Copies of a hidden SlashTrail, kept and reused by the sword effects (like Bolt's bolts).

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public sealed class TrailPool
{
    readonly SlashTrail _template;
    readonly ObjectPool<SlashTrail> _pool;
    readonly HashSet<SlashTrail> _out = new();

    public TrailPool(SlashTrail template)
    {
        _template = template;
        _pool = new ObjectPool<SlashTrail>(
            () => Object.Instantiate(_template, _template.transform.parent),
            t => { t.gameObject.SetActive(true); t.transform.SetAsLastSibling(); _out.Add(t); },
            t => { t.Clear(); t.gameObject.SetActive(false); _out.Remove(t); });
    }

    public SlashTrail Get(string name)
    {
        var t = _pool.Get();
        t.name = name;
        return t;
    }

    public void Release(SlashTrail t)
    {
        if (_out.Contains(t)) _pool.Release(t);
    }

    public void ReleaseAll()
    {
        foreach (var t in new List<SlashTrail>(_out)) _pool.Release(t);
    }
}
