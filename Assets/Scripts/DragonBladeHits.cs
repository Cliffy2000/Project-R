// Dragon Blade's hits (a HitEffect, id "dragon_blade", named by its attack): they draw nothing
// (the cast, DragonBlade, shows the whole attack) and land one after another, a full beat apart
// (DragonBlade.TickGap), starting once the cast's lead is over, so no two numbers pop together.
// The last one is the finishing blow (Finale): its number is the big one, and the cast throws its
// impact (flash, shake, burst) at the same moment.

using UnityEngine;

public sealed class DragonBladeHits : HitEffect
{
    int _count; // hits in the current play

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _count = nth == 0 ? 1 : Mathf.Max(_count, nth + 1);
        return nth * DragonBlade.TickGap;
    }

    // The last hit is the finishing blow.
    public override bool Finale(int nth) => nth == _count - 1;

    // Its hits land after the cut (the cast plays the slash's sound): each only a hit.
    public override string HitSound(int nth) => "blade_hit";
}
