using System;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Input;
using _Project.Scripts.Core.Placement;
using UnityEngine;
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

        [Tooltip("Image d'une case de l'empreinte, posée à plat sous l'aperçu et teintée case par case (Sprites/Grid_Cell). Vide : pas de cases affichées")]
        [SerializeField] private Sprite _cellSprite;

        [Tooltip("Couleur du cercle de portée affiché autour de l'aperçu (défenses qui tirent)")]
        [SerializeField] private Color _rangeColor = new Color(1f, 1f, 1f, 0.8f);

        // Au-dessus du sol de la map (-100), sous les défenses et les ennemis (0)
        private const int CellSortingOrder = -50;
        private const float CellHeight = 0.03f;
        // Portée qui couvre tout le plateau (tour laser) : le cercle sortirait de l'écran, il n'est pas affiché
        private const float UnlimitedRange = 100f;
        private const int RangeTextureSize = 256;
        private const int RangeRingPixels = 3;

        private GameObject _defensePrefab;
        private Vector2Int _footprint;
        private GameObject _preview;
        private SpriteRenderer[] _previewRenderers;
        private SpriteRenderer[] _footprintCells;
        private Vector2Int _currentAnchor;
        private bool _canPlaceCurrent;
        private int _startFrame;
        private Sprite _rangeSprite;
        private GameObject _rangeIndicator;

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
                if (_rangeIndicator != null) _rangeIndicator.SetActive(false);
                UpdateFootprintCells(false);
                _canPlaceCurrent = false;
                return;
            }

            _currentAnchor = _grid.GetCenteredAnchor(_pointer.HoveredCell, _footprint);
            _canPlaceCurrent = _grid.CanPlace(_currentAnchor, _footprint);

            _preview.SetActive(true);
            _preview.transform.position = _grid.GetFootprintCenter(_currentAnchor, _footprint);
            if (_rangeIndicator != null)
            {
                _rangeIndicator.SetActive(true);
                _rangeIndicator.transform.position = _preview.transform.position + Vector3.up * CellHeight;
            }

            Color color = _canPlaceCurrent ? _validColor : _invalidColor;
            foreach (SpriteRenderer spriteRenderer in _previewRenderers)
            {
                spriteRenderer.color = color;
            }

            UpdateFootprintCells(true);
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

            if (InteractiveUi.IsPointerOver(_pointer.ScreenPosition))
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
            CreateFootprintCells();
            CreateRangeIndicator();
        }

        // Cercle de la portée de tir (BuildingData.Range), posé à plat au sol, centré sur l'empreinte
        private void CreateRangeIndicator()
        {
            float range = _defensePrefab.TryGetComponent(out Defense defense) && defense.Data != null ? defense.Data.Range : 0f;
            if (range <= 0f || range >= UnlimitedRange)
            {
                return;
            }

            if (_rangeSprite == null)
            {
                _rangeSprite = CreateRangeSprite();
            }

            _rangeIndicator = new GameObject("Portée (aperçu)");
            _rangeIndicator.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _rangeIndicator.transform.localScale = Vector3.one * (range * 2f);
            SpriteRenderer rangeRenderer = _rangeIndicator.AddComponent<SpriteRenderer>();
            rangeRenderer.sprite = _rangeSprite;
            rangeRenderer.color = _rangeColor;
            rangeRenderer.sortingOrder = CellSortingOrder;
            _rangeIndicator.SetActive(false);
        }

        // Anneau blanc sur un disque presque transparent, d'une unité de diamètre : agrandi au diamètre de la portée.
        // Dessiné par le code : pas d'asset à créer ni à relier dans les scènes
        private static Sprite CreateRangeSprite()
        {
            var texture = new Texture2D(RangeTextureSize, RangeTextureSize, TextureFormat.RGBA32, false);
            float center = (RangeTextureSize - 1) / 2f;
            float outer = RangeTextureSize / 2f;
            for (int y = 0; y < RangeTextureSize; y++)
            {
                for (int x = 0; x < RangeTextureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = distance > outer ? 0f : distance > outer - RangeRingPixels ? 1f : 0.12f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, RangeTextureSize, RangeTextureSize), new Vector2(0.5f, 0.5f), RangeTextureSize);
        }

        // Cases de l'empreinte (SCRUM-95) : hors de l'aperçu, pour que la teinte de l'aperçu ne les recolore pas
        private void CreateFootprintCells()
        {
            if (_cellSprite == null)
            {
                _footprintCells = null;
                return;
            }

            _footprintCells = new SpriteRenderer[_footprint.x * _footprint.y];
            for (int i = 0; i < _footprintCells.Length; i++)
            {
                GameObject cell = new GameObject("Case de pose (aperçu)");
                cell.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                SpriteRenderer cellRenderer = cell.AddComponent<SpriteRenderer>();
                cellRenderer.sprite = _cellSprite;
                cellRenderer.sortingOrder = CellSortingOrder;
                cell.SetActive(false);
                _footprintCells[i] = cellRenderer;
            }
        }

        // Verte si la case est constructible et libre, rouge sinon : on voit quelle case empêche la pose
        private void UpdateFootprintCells(bool isVisible)
        {
            if (_footprintCells == null)
            {
                return;
            }

            for (int x = 0; x < _footprint.x; x++)
            {
                for (int z = 0; z < _footprint.y; z++)
                {
                    SpriteRenderer cellRenderer = _footprintCells[x * _footprint.y + z];
                    cellRenderer.gameObject.SetActive(isVisible);
                    if (!isVisible)
                    {
                        continue;
                    }

                    Vector2Int cell = _currentAnchor + new Vector2Int(x, z);
                    cellRenderer.transform.position = _grid.CellToWorld(cell) + Vector3.up * CellHeight;
                    cellRenderer.color = _grid.IsBuildable(cell) ? _validColor : _invalidColor;
                }
            }
        }

        private void EndBuilding()
        {
            if (_preview != null)
            {
                Destroy(_preview);
            }

            if (_footprintCells != null)
            {
                foreach (SpriteRenderer cellRenderer in _footprintCells)
                {
                    Destroy(cellRenderer.gameObject);
                }
            }

            if (_rangeIndicator != null)
            {
                Destroy(_rangeIndicator);
            }

            _preview = null;
            _rangeIndicator = null;
            _previewRenderers = null;
            _footprintCells = null;
            _defensePrefab = null;
            _canPlaceCurrent = false;
        }
    }
}