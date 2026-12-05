// What a hit looks like, for BattleFx to play: a projectile (an arrow, a bolt), or something
// every hit shows (the damage number). Make one by subclassing this, put it on an object
// under the battle's Effects layer, and list it in BattleFx: under Effects to be picked by
// name (an attack's "fx" in Data/cards.json, else the hit's damage keyword, so an effect
// named "arrow" is every arrow hit's unless a card names another), or under Every Hit to
// play on all hits. A hit with no picked effect lands at once.
//
// Launch plays as the hit starts; Land as it lands, Travel seconds later (the picked
// effect decides Travel). The enemy's flinch and the health bar's drop come with the landing.
// An effect that plays a card's hits as one piece (Blade Dance's combo) overrides LandAt to
// time each hit itself, and gets each hit's number (nth: 0 for the card's first) at Launch.

using UnityEngine;

public abstract class HitEffect : MonoBehaviour
{
    // Where a hit happens, in the effect's parent's space: from the attacker's chest to the
    // enemy's body, the top of the enemy's head (for things that rise from it), and the enemy's
    // height (head to feet).
    public struct Place
    {
        public Vector2 From, To, Head;
        public float Size;
        public bool Finale; // the card's finishing hit (its picked effect says so: Finale)
        public bool LeadUp; // a hit before its card's finishing hit
    }

    [Tooltip("The name an attack's fx uses, or a damage keyword's id (arrow, lightning) to be that keyword's default.")]
    [SerializeField] string id;

    public string Id => id;

    // Seconds from the hit starting until it lands (only the picked effect's counts).
    public virtual float Travel => 0f;

    // When the nth hit of a card's play lands, in seconds after its first hit starts (hits start
    // gap seconds apart).
    public virtual float LandAt(Combat.Event hit, int nth, float gap) => nth * gap + Travel;

    // Whether the nth hit is the card's finishing blow, shown bigger (Dragon Blade's last hit).
    // Asked as the hit lands, when every hit of the play is known.
    public virtual bool Finale(int nth) => false;

    // The nth hit's sound, if this effect picks it (null: the card's, else its keyword's).
    public virtual string HitSound(int nth) => null;

    // hit is the Combat event: its card, damage and keyword.
    public virtual void Launch(Place at, Combat.Event hit) { }
    public virtual void Launch(Place at, Combat.Event hit, int nth) => Launch(at, hit);
    public virtual void Land(Place at, Combat.Event hit) { }
}
