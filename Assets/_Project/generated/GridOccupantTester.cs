using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    // Défense factice pour tester la grille : en mode Play, clic droit sur le composant > Poser ici / Retirer
    public class GridOccupantTester : MonoBehaviour, IGridOccupant
    {
        [Header("Références")]
        [Tooltip("Grille du plateau")]
        [SerializeField] private GridComponent _grid;

        [Header("Réglages")]
        [Tooltip("Empreinte en cases (largeur sur X, profondeur sur Z)")]
        [SerializeField] private Vector2Int _footprint = new Vector2Int(3, 3);

        [Tooltip("Coché : bloque les ennemis au sol (mur). Décoché : les laisse passer (piège)")]
        [SerializeField] private bool _isBlockingPath = true;

        public Vector2Int Footprint => _footprint;
        public bool IsBlockingPath => _isBlockingPath;

        [ContextMenu("Poser ici")]
        private void PlaceHere()
        {
            Vector2Int centerCell = _grid.WorldToCell(transform.position);
            Vector2Int anchor = _grid.GetCenteredAnchor(centerCell, _footprint);

            if (_grid.TryOccupy(anchor, this))
            {
                transform.position = _grid.GetFootprintCenter(anchor, _footprint);
                Debug.Log($"{name} posé, coin {anchor}, empreinte {_footprint}");
            }
            else
            {
                Debug.Log($"{name} : pose impossible avec le coin {anchor} (case bloquée, occupée, hors plateau, ou déjà posé)");
            }
        }

        [ContextMenu("Retirer")]
        private void Remove()
        {
            _grid.Free(this);
            Debug.Log($"{name} retiré");
        }

        [ContextMenu("Tester la case sous moi")]
        private void TestCellBelow()
        {
            Vector2Int cell = _grid.WorldToCell(transform.position);
            Debug.Log($"Case {cell} : constructible = {_grid.IsBuildable(cell)}, franchissable = {_grid.IsWalkable(cell)}");
        }
    }
}
