using _Project.Scripts.Grid;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        // En dessous de cette vitesse (cases par seconde), on considère la sorcière immobile.
        private const float MinMovingSpeed = 0.05f;

        [Header("Contrôles")]
        [Tooltip("Action Gameplay/Move du fichier GameInputActions")]
        [SerializeField] private InputActionReference _moveAction;

        [Header("Déplacement")]
        [Tooltip("Vitesse de la sorcière, en cases par seconde")]
        [SerializeField, Range(0.5f, 10f)] private float _moveSpeed = 4f;

        [Header("Collisions")]
        [Tooltip("Layers que la sorcière traverse sans être bloquée (ennemis, murs, tour centrale)")]
        // Valeur par défaut écrite avec les numéros des layers (Conventions §8 : Enemy 6, Wall 7, Tower 8),
        // car LayerMask.GetMask ne peut pas être appelé dans l'initialisation d'un champ.
        // Elle s'applique aussi au prefab Witch existant tant que le champ n'y a pas été enregistré.
        [SerializeField] private LayerMask _passThroughLayers = (1 << 6) | (1 << 7) | (1 << 8);

        [Header("Limites de déplacement")]
        [Tooltip("Grille de la scène : la sorcière reste sur le plateau (bordure cachée comprise)")]
        [SerializeField] private GridComponent _grid;

        [Tooltip("Distance minimale entre la sorcière et le bord du plateau, en cases")]
        [SerializeField, Range(0f, 5f)] private float _boardEdgeMargin = 0.5f;

        [Tooltip("Caméra du jeu : la sorcière reste dans la partie du sol visible à l'écran")]
        [SerializeField] private Camera _camera;

        [Tooltip("Marge à gauche et à droite de l'écran, en cases (demi-largeur du sprite)")]
        [SerializeField, Range(0f, 5f)] private float _screenSideMargin = 0.8f;

        [Tooltip("Marge en bas de l'écran, en cases")]
        [SerializeField, Range(0f, 5f)] private float _screenBottomMargin = 0.2f;

        [Tooltip("Marge en haut de l'écran, en cases : hauteur du sprite, pour que la tête reste visible")]
        [SerializeField, Range(0f, 5f)] private float _screenTopMargin = 2.9f;

        private CharacterController _characterController;
        private int _testCornerIndex;
        private Vector2 _moveInput;
        private Vector3 _moveDirection;
        private bool _isMoving;

        public bool IsMoving => _isMoving;

        // Direction demandée par le joueur (plan XZ, longueur 0 à 1), même si un obstacle bloque.
        public Vector3 MoveDirection => _moveDirection;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            ApplyPassThroughLayers();

            // Le prefab ne peut pas garder la grille ni la caméra de la scène : à brancher dans chaque scène.
            if (_grid == null || _camera == null)
            {
                Debug.LogWarning("[PlayerMovement] Grid ou Camera non renseigné dans l'inspector : " +
                                 "la sorcière n'est limitée que par ce qui est branché.", this);
            }
        }

        // Permet de cocher ou décocher un layer dans l'inspector en mode Play.
        private void OnValidate()
        {
            if (_characterController != null)
            {
                ApplyPassThroughLayers();
            }
        }

        // Les colliders des ennemis, murs et tour ne sont pas touchés : ils servent au ciblage (OverlapSphere).
        // On retire seulement leurs layers des collisions du CharacterController de la sorcière.
        private void ApplyPassThroughLayers()
        {
            _characterController.excludeLayers = _passThroughLayers;
        }

        private void Update()
        {
            _moveInput = _moveAction.action.ReadValue<Vector2>();

            Move();
            UpdateIsMoving();
        }

        private void Move()
        {
            // Le plateau est dans le plan XZ : le haut de l'écran correspond à +Z.
            Vector3 direction = new Vector3(_moveInput.x, 0f, _moveInput.y);

            // Limité à 1 pour que la diagonale ne soit pas plus rapide,
            // tout en gardant un déplacement lent quand le stick est à mi-course.
            _moveDirection = Vector3.ClampMagnitude(direction, 1f);

            Vector3 displacement = _moveDirection * (_moveSpeed * Time.deltaTime);
            displacement = ClampToBoard(displacement);

            // Move() ignore les layers de _passThroughLayers : la sorcière traverse ennemis, murs et tour.
            _characterController.Move(displacement);
        }

        private Vector3 ClampToBoard(Vector3 displacement)
        {
            if (!TryGetBounds(out Rect bounds))
            {
                return displacement;
            }

            Vector3 currentPosition = transform.position;
            Vector3 targetPosition = currentPosition + displacement;

            targetPosition.x = Mathf.Clamp(targetPosition.x, bounds.xMin, bounds.xMax);
            targetPosition.z = Mathf.Clamp(targetPosition.z, bounds.yMin, bounds.yMax);

            return targetPosition - currentPosition;
        }

        // Zone autorisée dans le plan XZ (Rect.y = axe Z) : plateau de la grille ∩ sol visible.
        // Recalculée à chaque appel : suit un changement de résolution ou de caméra.
        private bool TryGetBounds(out Rect bounds)
        {
            bool hasGrid = TryGetGridBounds(out Rect gridBounds);
            bool hasCamera = TryGetCameraBounds(out Rect cameraBounds);

            if (hasGrid && hasCamera)
            {
                bounds = Rect.MinMaxRect(
                    Mathf.Max(gridBounds.xMin, cameraBounds.xMin),
                    Mathf.Max(gridBounds.yMin, cameraBounds.yMin),
                    Mathf.Min(gridBounds.xMax, cameraBounds.xMax),
                    Mathf.Min(gridBounds.yMax, cameraBounds.yMax));
                return true;
            }

            bounds = hasGrid ? gridBounds : cameraBounds;
            return hasGrid || hasCamera;
        }

        private bool TryGetGridBounds(out Rect bounds)
        {
            bounds = default;
            if (_grid == null)
            {
                return false;
            }

            Vector3 center = _grid.transform.position;
            // Plateau entier et non zone constructible : quand la caméra voit la bordure cachée,
            // la sorcière doit pouvoir y aller (retour de test de SCRUM-211).
            float halfWidth = _grid.Width / 2f - _boardEdgeMargin;
            float halfHeight = _grid.Height / 2f - _boardEdgeMargin;
            bounds = Rect.MinMaxRect(center.x - halfWidth, center.z - halfHeight,
                center.x + halfWidth, center.z + halfHeight);
            return true;
        }

        // La caméra n'est tournée qu'autour de X : la partie du sol vue est un rectangle aligné sur les axes,
        // donné par le milieu des quatre bords de l'écran (marges comprises) projetés sur le sol.
        private bool TryGetCameraBounds(out Rect bounds)
        {
            bounds = default;
            if (_camera == null)
            {
                return false;
            }

            // Taille de l'écran en cases (caméra orthographique) pour convertir les marges en fraction d'écran.
            float screenHeight = 2f * _camera.orthographicSize;
            float screenWidth = screenHeight * _camera.aspect;
            float side = _screenSideMargin / screenWidth;
            float bottom = _screenBottomMargin / screenHeight;
            float top = _screenTopMargin / screenHeight;

            if (!TryGetGroundPoint(new Vector2(side, 0.5f), out Vector3 left)
                || !TryGetGroundPoint(new Vector2(1f - side, 0.5f), out Vector3 right)
                || !TryGetGroundPoint(new Vector2(0.5f, bottom), out Vector3 down)
                || !TryGetGroundPoint(new Vector2(0.5f, 1f - top), out Vector3 up))
            {
                return false;
            }

            bounds = Rect.MinMaxRect(left.x, down.z, right.x, up.z);
            return true;
        }

        // Point du sol (Y = 0) sous un point de l'écran donné en coordonnées viewport (0 à 1).
        private bool TryGetGroundPoint(Vector2 viewportPoint, out Vector3 groundPoint)
        {
            Ray ray = _camera.ViewportPointToRay(viewportPoint);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float distance))
            {
                groundPoint = ray.GetPoint(distance);
                return true;
            }

            groundPoint = default;
            return false;
        }

        private void UpdateIsMoving()
        {
            // velocity = déplacement réel du dernier Move(), collisions et limites comprises.
            Vector3 velocity = _characterController.velocity;
            velocity.y = 0f;
            _isMoving = velocity.magnitude > MinMovingSpeed;
        }

        [ContextMenu("Test : afficher les layers traversés")]
        private void LogPassThroughLayers()
        {
            var layerNames = new System.Collections.Generic.List<string>();
            for (int layer = 0; layer < 32; layer++)
            {
                if ((_passThroughLayers.value & (1 << layer)) != 0)
                {
                    layerNames.Add($"{LayerMask.LayerToName(layer)} ({layer})");
                }
            }

            CharacterController controller = GetComponent<CharacterController>();
            Debug.Log($"[PlayerMovement] Layers traversés : {string.Join(", ", layerNames)}. " +
                      $"Exclude Layers du CharacterController : {controller.excludeLayers.value}.", this);
        }

        [ContextMenu("Test : afficher les limites")]
        private void LogBounds()
        {
            string Describe(bool found, Rect rect) => found
                ? $"X {rect.xMin:0.##} à {rect.xMax:0.##}, Z {rect.yMin:0.##} à {rect.yMax:0.##}"
                : "non branché";

            Debug.Log($"[PlayerMovement] Grille : {Describe(TryGetGridBounds(out Rect grid), grid)}. " +
                      $"Caméra : {Describe(TryGetCameraBounds(out Rect view), view)}. " +
                      $"Zone autorisée : {Describe(TryGetBounds(out Rect bounds), bounds)}.", this);
        }

        // Place la sorcière à un coin de la zone autorisée, puis au suivant à chaque appel (mode Play).
        [ContextMenu("Test : aller au coin suivant")]
        private void TeleportToNextCorner()
        {
            if (!Application.isPlaying || !TryGetBounds(out Rect bounds))
            {
                Debug.LogWarning("[PlayerMovement] Test à lancer en mode Play, avec Grid ou Camera branché.", this);
                return;
            }

            Vector2[] corners =
            {
                new(bounds.xMin, bounds.yMax), new(bounds.xMax, bounds.yMax),
                new(bounds.xMax, bounds.yMin), new(bounds.xMin, bounds.yMin)
            };
            Vector2 corner = corners[_testCornerIndex];
            _testCornerIndex = (_testCornerIndex + 1) % corners.Length;

            // Un CharacterController actif écrase une position écrite directement : on le coupe le temps du déplacement.
            _characterController.enabled = false;
            transform.position = new Vector3(corner.x, transform.position.y, corner.y);
            _characterController.enabled = true;
        }

        // Jaune : zone autorisée. Cyan : plateau de la grille (marge comprise). Blanc : sol visible (marges comprises).
        private void OnDrawGizmosSelected()
        {
            if (TryGetGridBounds(out Rect grid))
            {
                DrawRect(grid, Color.cyan, 0.04f);
            }

            if (TryGetCameraBounds(out Rect view))
            {
                DrawRect(view, Color.white, 0.05f);
            }

            if (TryGetBounds(out Rect bounds))
            {
                DrawRect(bounds, Color.yellow, 0.06f);
            }
        }

        private static void DrawRect(Rect rect, Color color, float height)
        {
            Gizmos.color = color;
            Gizmos.DrawWireCube(new Vector3(rect.center.x, height, rect.center.y),
                new Vector3(rect.width, 0f, rect.height));
        }
    }
}