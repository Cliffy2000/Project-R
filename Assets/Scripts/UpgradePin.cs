// An upgrade site's pin on a region map (tavern, barracks, arena): a house in lilac. Its
// plate says whether the site has upgrades yet, and the site's name from
// Data/Text/<language>/locations.json. Clicking does nothing yet (the upgrade window
// comes later); hovering lights the halo.

using UnityEngine;

public sealed class UpgradePin : MonoBehaviour
{
    [Tooltip("The site's id (Data/world.json).")]
    [SerializeField] string site;
    [Tooltip("Off for a site with no upgrades yet: its plate says they're coming soon.")]
    [SerializeField] bool hasUpgrades = true;

    [Header("Parts")]
    [SerializeField] LocalizedText status;
    [SerializeField] LocalizedText siteName;

    void OnEnable()
    {
        siteName.Key = $"sites.{site}.name";
        status.Key = hasUpgrades ? "map.upgrades" : "map.upgradesSoon";
    }
}
