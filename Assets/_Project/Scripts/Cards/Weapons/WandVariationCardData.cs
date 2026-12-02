using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Carte du tirage spécial des variations de la baguette (SCRUM-182). Proposée par WandVariationDraw, jamais par un tirage normal.
    [CreateAssetMenu(fileName = "Card_Variation_", menuName = "Cards/Wand Variation Card")]
    public class WandVariationCardData : CardData
    {
        [Header("Variation")]
        [SerializeField] private WandVariation _variation;

        public WandVariation Variation => _variation;

        // Sécurité si la carte se retrouve dans le pool du CardDrawer : elle n'en sortira pas
        public override CardType Type => CardType.Variation;

        public override bool CanBeDrawn(CardContext context) => false;

        public override void Apply(CardContext context)
        {
            if (context.WeaponInventory == null)
            {
                Debug.LogWarning($"Carte {DisplayName} : pas d'inventaire d'armes dans le contexte", this);
                return;
            }
            context.WeaponInventory.SetWandVariation(_variation);
        }
    }
}
