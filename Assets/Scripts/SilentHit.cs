// A hit that draws nothing of its own and lands at once (a HitEffect): for cards whose cast
// effect shows the whole attack, like Dragon Blade's (its attack's fx names this, id
// "dragon_blade"), so its hits land when the cast's lead is over, numbers popping one by one.

public sealed class SilentHit : HitEffect { }
