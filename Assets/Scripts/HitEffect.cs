// A hit's visual effect, for BattleFx to play. Make one by subclassing this (an arrow that
// flies, a bolt from the sky...), put it on an object under the battle's Effects layer, and
// list it in BattleFx's Effects. BattleFx picks it for a hit by name: an attack's "fx" in
// Data/cards.json, else the hit's damage keyword (so an effect named "arrow" is every arrow
// hit's unless a card names another). A hit with no effect lands at once.
//
// The effect decides how long the hit takes to land (Travel): the damage number, the
// enemy's flinch and the health bar's drop all wait for it.

using UnityEngine;

public abstract class HitEffect : MonoBehaviour
{
    [Tooltip("The name an attack's fx uses, or a damage keyword's id (arrow, lightning) to be that keyword's default.")]
    [SerializeField] string id;

    public string Id => id;

    // Seconds from the hit starting until it lands.
    public virtual float Travel => 0f;

    // One hit, from the attacker (the card's owner) to the enemy: points in this effect's
    // parent's space. hit is the Combat event (its card, damage and keyword).
    public abstract void Play(Vector2 from, Vector2 to, Combat.Event hit);
}
