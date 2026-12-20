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
        [Tooltip("Nombre de bâtiments donnés par la carte : 1 pour les tours, 2 pour les pièges, 10 pour le mur")]
        [SerializeField, Min(1)] private int _buildingCount = 1;
        [Tooltip("Nombre maximum de ces bâtiments obtenus dans une partie, posés compris : la carte ne sort plus du tirage ensuite. 0 = pas de limite (tour laser : 1)")]
        [SerializeField, Min(0)] private int _maxOwned;

        public int BuildingCount => _buildingCount;

        public GameObject BuildingPrefab => _buildingPrefab;

        public override CardType Type => CardType.Building;

        // Sans inventaire dans le contexte (tirage de test), la limite n'est pas appliquée
        public override bool CanBeDrawn(CardContext context) =>
            _maxOwned == 0 || context.DefenseInventory == null || context.DefenseInventory.GetObtainedCount(this) < _maxOwned;

        public override void Apply(CardContext context)
        {
            if (context.DefenseInventory == null)
            {
                Debug.LogWarning($"Carte {DisplayName} : pas d'inventaire des défenses dans le contexte", this);
                return;
            }
            for (int i = 0; i < _buildingCount; i++)
            {
                context.DefenseInventory.Add(this);
            }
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
