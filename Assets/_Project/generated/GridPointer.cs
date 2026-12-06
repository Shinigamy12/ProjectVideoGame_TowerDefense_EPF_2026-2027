using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Grid
{
    /// <summary>
    /// Repère la case du plateau visée par la souris, avec un rayon lancé depuis la caméra sur le sol.
    /// </summary>
    public class GridPointer : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Grille du plateau")]
        [SerializeField] private GridComponent _grid;

        [Tooltip("Caméra du jeu, d'où part le rayon")]
        [SerializeField] private Camera _camera;

        [Tooltip("Action Point de GameInputActions : position de la souris à l'écran")]
        [SerializeField] private InputActionReference _pointAction;

        [Header("Réglages")]
        [Tooltip("Layers que le rayon peut toucher : seulement Ground")]
        [SerializeField] private LayerMask _groundLayers;

        [Tooltip("Distance maximale du rayon, en unités")]
        [SerializeField, Range(10f, 1000f)] private float _maxDistance = 500f;

        private bool _hasHoveredCell;
        private Vector2Int _hoveredCell;

        // false quand la souris ne vise pas le plateau (hors de l'écran, au-delà du sol…)
        public bool HasHoveredCell => _hasHoveredCell;
        public Vector2Int HoveredCell => _hoveredCell;

        private void Awake()
        {
            if (_grid == null || _camera == null || _pointAction == null)
            {
                Debug.LogError($"{name} : GridPointer a besoin de la grille, de la caméra et de l'action Point", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Vector2 screenPosition = _pointAction.action.ReadValue<Vector2>();
            Ray ray = _camera.ScreenPointToRay(screenPosition);

            if (Physics.Raycast(ray, out RaycastHit hit, _maxDistance, _groundLayers))
            {
                _hoveredCell = _grid.WorldToCell(hit.point);
                _hasHoveredCell = _grid.IsInside(_hoveredCell);
            }
            else
            {
                _hasHoveredCell = false;
            }
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || !_hasHoveredCell || _grid == null)
            {
                return;
            }

            Gizmos.color = _grid.IsBuildable(_hoveredCell) ? Color.green : Color.red;
            Gizmos.DrawCube(_grid.CellToWorld(_hoveredCell) + new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0f, 1f));
        }
    }
}
