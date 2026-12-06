using UnityEngine;

namespace _Project.Scripts.Grid
{
    [CreateAssetMenu(fileName = "Building_", menuName = "Buildings/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [Header("Grille")]
        [Tooltip("Place occupée au sol, en cases (largeur sur X, profondeur sur Z). Tours 3 × 3, pièges 2 × 2, mur 1 × 1")]
        [SerializeField] private Vector2Int _footprint = new Vector2Int(1, 1);

        [Tooltip("Coché : les ennemis ne peuvent pas traverser (mur). Décoché : ils passent (tours, pièges)")]
        [SerializeField] private bool _isBlockingPath;

        [Header("Combat")]
        [Tooltip("Points de vie. 0 : le bâtiment n'a pas de PV et ne peut pas être attaqué (seuls les murs en ont)")]
        [SerializeField, Min(0f)] private float _maxHealth;

        [Tooltip("Dégâts infligés à chaque tir. 0 : le bâtiment ne tire pas")]
        [SerializeField, Min(0f)] private float _damage;

        [Tooltip("Délai entre deux tirs, en secondes")]
        [SerializeField, Min(0.05f)] private float _cooldown = 1f;

        [Tooltip("Portée de tir, en cases")]
        [SerializeField, Min(0f)] private float _range;

        public Vector2Int Footprint => _footprint;
        public bool IsBlockingPath => _isBlockingPath;
        public float MaxHealth => _maxHealth;
        public float Damage => _damage;
        public float Cooldown => _cooldown;
        public float Range => _range;
        public bool HasHealth => _maxHealth >= 1f;

        private void OnValidate()
        {
            _footprint = Vector2Int.Max(_footprint, Vector2Int.one);
        }
    }
}