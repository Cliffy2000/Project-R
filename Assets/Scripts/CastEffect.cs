// What playing a card looks like on the one casting it, for BattleFx to play: a visual
// effect (a rune glowing, a gust) or a character animation (the elf drawing her bow, the
// mage raising her mace). Make one by subclassing this, put it on an object under the
// battle's Effects layer, and list it in BattleFx's Casts. BattleFx picks it by name: the
// card's "cast" in Data/cards.json, else the card's owner (elf, mage), else none.
//
// Lead is how long it plays before the card's hits start (a bow is drawn before the arrow
// flies); the hits wait for it. Length is how long it plays in all; the next card waits for it.

using UnityEngine;

public abstract class CastEffect : MonoBehaviour
{
    [Tooltip("The name a card's cast uses, or an owner (elf, mage) to be that character's default.")]
    [SerializeField] string id;

    public string Id => id;

    // Seconds before the card's hits start.
    public virtual float Lead => 0f;

    // Seconds it plays in all (at least Lead); given how many hits its card's play has.
    public virtual float Length => Lead;
    public virtual float LengthWith(int hits) => Length;

    // Seconds after it starts that it strikes the enemy (the enemy flinches then), for a cast that
    // strikes though its card deals nothing (Iai Slash); below 0: it doesn't.
    public virtual float StrikeAt => -1f;

    // caster: the party member's standee. play is the Combat event (its card). at: the card's
    // hit points (from the caster to the enemy), in this effect's parent's space.
    public abstract void Play(RectTransform caster, Combat.Event play, HitEffect.Place at);
    // The same, told how many hits its card's play has (for a cast that waits them out).
    public virtual void Play(RectTransform caster, Combat.Event play, HitEffect.Place at, int hits) => Play(caster, play, at);
}
