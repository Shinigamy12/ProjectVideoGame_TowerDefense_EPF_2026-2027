using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    public class Defense : MonoBehaviour, IGridOccupant
    {
        [Header("Grille")]
        [Tooltip("Place occupée au sol, en cases (largeur sur X, profondeur sur Z). Tours 3 × 3, pièges 2 × 2, mur 1 × 1")]
        [SerializeField] private Vector2Int _footprint = new Vector2Int(1, 1);

        [Tooltip("Coché : les ennemis ne peuvent pas traverser (mur). Décoché : ils passent (tours, pièges)")]
        [SerializeField] private bool _isBlockingPath;

        public Vector2Int Footprint => _footprint;
        public bool IsBlockingPath => _isBlockingPath;

        private void OnValidate()
        {
            _footprint = Vector2Int.Max(_footprint, Vector2Int.one);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _isBlockingPath ? Color.red : Color.green;
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.05f, 0f), new Vector3(_footprint.x, 0f, _footprint.y));
        }
    }
}