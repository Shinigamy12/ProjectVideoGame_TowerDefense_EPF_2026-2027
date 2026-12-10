using System;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Placement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Grid
{
    public class BuildingPlacer : MonoBehaviour, IBuildingPlacer
    {
        [Header("Références")]
        [Tooltip("Grille du plateau")]
        [SerializeField] private GridComponent _grid;

        [Tooltip("Repère la case visée par la souris")]
        [SerializeField] private GridPointer _pointer;

        [Tooltip("Action BuildConfirm de GameInputActions : poser la défense")]
        [SerializeField] private InputActionReference _confirmAction;

        [Tooltip("Action BuildCancel de GameInputActions : annuler la pose")]
        [SerializeField] private InputActionReference _cancelAction;

        [Tooltip("Tour centrale, transmise aux défenses posées (les tours visent l'ennemi le plus proche d'elle)")]
        [SerializeField] private Transform _centralTower;
        
        [Header("Aperçu")]
        [Tooltip("Couleur de l'aperçu quand la pose est possible")]
        [SerializeField] private Color _validColor = new Color(0.4f, 1f, 0.4f, 0.6f);

        [Tooltip("Couleur de l'aperçu quand la pose est impossible")]
        [SerializeField] private Color _invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

        private GameObject _defensePrefab;
        private Vector2Int _footprint;
        private GameObject _preview;
        private SpriteRenderer[] _previewRenderers;
        private Vector2Int _currentAnchor;
        private bool _canPlaceCurrent;
        private int _startFrame;

        public bool IsBuilding => _defensePrefab != null;

        public event Action<GameObject> DefenseBuilt;
        public event Action BuildCancelled;

        private void Awake()
        {
            if (_grid == null || _pointer == null || _confirmAction == null || _cancelAction == null)
            {
                Debug.LogError($"{name} : BuildingPlacer a besoin de la grille, du GridPointer et des actions BuildConfirm et BuildCancel", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _confirmAction.action.performed += OnConfirmPerformed;
            _cancelAction.action.performed += OnCancelPerformed;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PhaseChanged += OnPhaseChanged;
            }
        }

        private void OnDisable()
        {
            _confirmAction.action.performed -= OnConfirmPerformed;
            _cancelAction.action.performed -= OnCancelPerformed;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PhaseChanged -= OnPhaseChanged;
            }

            if (IsBuilding)
            {
                CancelBuilding();
            }
        }

        public void StartBuilding(GameObject defensePrefab)
        {
            if (defensePrefab == null || defensePrefab.GetComponent<IGridOccupant>() == null)
            {
                Debug.LogWarning($"{name} : StartBuilding a reçu un prefab vide ou sans composant IGridOccupant", this);
                return;
            }

            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.PlacementDefense)
            {
                Debug.LogWarning($"{name} : la pose n'est possible que pendant la phase PlacementDefense", this);
                return;
            }

            if (IsBuilding)
            {
                EndBuilding();
            }

            _defensePrefab = defensePrefab;
            _footprint = defensePrefab.GetComponent<IGridOccupant>().Footprint;
            _startFrame = Time.frameCount;
            CreatePreview();
        }

        public void CancelBuilding()
        {
            if (!IsBuilding)
            {
                return;
            }

            EndBuilding();
            BuildCancelled?.Invoke();
        }

        private void Update()
        {
            if (!IsBuilding)
            {
                return;
            }

            if (!_pointer.HasHoveredCell)
            {
                _preview.SetActive(false);
                _canPlaceCurrent = false;
                return;
            }

            _currentAnchor = _grid.GetCenteredAnchor(_pointer.HoveredCell, _footprint);
            _canPlaceCurrent = _grid.CanPlace(_currentAnchor, _footprint);

            _preview.SetActive(true);
            _preview.transform.position = _grid.GetFootprintCenter(_currentAnchor, _footprint);

            Color color = _canPlaceCurrent ? _validColor : _invalidColor;
            foreach (SpriteRenderer spriteRenderer in _previewRenderers)
            {
                spriteRenderer.color = color;
            }
        }

        private void OnConfirmPerformed(InputAction.CallbackContext context)
        {
            if (!IsBuilding || !_canPlaceCurrent || Time.frameCount == _startFrame)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector3 position = _grid.GetFootprintCenter(_currentAnchor, _footprint);
            GameObject defense = Instantiate(_defensePrefab, position, Quaternion.identity);

            if (defense.TryGetComponent(out Defense placedDefense))
            {
                placedDefense.SetCentralTower(_centralTower);
            }
            
            if (!_grid.TryOccupy(_currentAnchor, defense.GetComponent<IGridOccupant>()))
            {
                Destroy(defense);
                return;
            }

            EndBuilding();
            DefenseBuilt?.Invoke(defense);
        }

        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            CancelBuilding();
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.PlacementDefense)
            {
                CancelBuilding();
            }
        }

        private void CreatePreview()
        {
            _preview = Instantiate(_defensePrefab);
            _preview.name = $"{_defensePrefab.name} (aperçu)";

            foreach (Collider previewCollider in _preview.GetComponentsInChildren<Collider>())
            {
                previewCollider.enabled = false;
            }

            foreach (MonoBehaviour behaviour in _preview.GetComponentsInChildren<MonoBehaviour>())
            {
                behaviour.enabled = false;
            }

            _previewRenderers = _preview.GetComponentsInChildren<SpriteRenderer>();
            _preview.SetActive(false);
        }

        private void EndBuilding()
        {
            if (_preview != null)
            {
                Destroy(_preview);
            }

            _preview = null;
            _previewRenderers = null;
            _defensePrefab = null;
            _canPlaceCurrent = false;
        }
    }
}