using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Project.Scripts.Cards.Defenses
{
    [CreateAssetMenu(fileName = "Card_Building_", menuName = "Cards/Building Card")]
    public class BuildingCardData : CardData
    {
        [Header("Bâtiment")]
        [Tooltip("Prefab posé sur la grille. Sa racine doit avoir un composant qui implémente IGridOccupant")]
        [SerializeField] private GameObject _buildingPrefab;

        public GameObject BuildingPrefab => _buildingPrefab;

        public override CardType Type => CardType.Building;

        public override void Apply(CardContext context)
        {
            if (context.DefenseInventory == null)
            {
                Debug.LogWarning($"Carte {DisplayName} : pas d'inventaire des défenses dans le contexte", this);
                return;
            }
            context.DefenseInventory.Add(this);
        }

        // Unity ne sait pas afficher un champ typé interface dans l'inspector : on garde un GameObject
        // et on vérifie ici qu'il implémente bien le contrat de la grille.
        private void OnValidate()
        {
            if (_buildingPrefab != null && _buildingPrefab.GetComponent<IGridOccupant>() == null)
            {
                Debug.LogWarning($"{name} : le prefab {_buildingPrefab.name} n'a pas de composant IGridOccupant", this);
            }
        }
    }
}
