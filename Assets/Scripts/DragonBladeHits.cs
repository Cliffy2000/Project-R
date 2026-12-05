// Dragon Blade's hits (a HitEffect, id "dragon_blade", named by its attack): they draw nothing
// (the cast, DragonBlade, shows the whole attack) and land one after another, a full beat apart
// (DragonBlade.TickGap), starting once the cast's lead is over, so no two numbers pop together.

public sealed class DragonBladeHits : HitEffect
{
    public override float LandAt(Combat.Event hit, int nth, float gap) => nth * DragonBlade.TickGap;
}
