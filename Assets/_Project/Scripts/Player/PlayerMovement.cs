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

        // Valeurs provisoires : le plateau n'est pas encore validé (Conventions, section 10).
        [Header("Limites du plateau")]
        [Tooltip("Position X minimale de la sorcière (bord gauche)")]
        [SerializeField, Range(-20f, 0f)] private float _minX = -10f;

        [Tooltip("Position X maximale de la sorcière (bord droit)")]
        [SerializeField, Range(0f, 20f)] private float _maxX = 10f;

        [Tooltip("Position Z minimale de la sorcière (bord bas de l'écran)")]
        [SerializeField, Range(-20f, 0f)] private float _minZ = -6f;

        [Tooltip("Position Z maximale de la sorcière (bord haut de l'écran)")]
        [SerializeField, Range(0f, 20f)] private float _maxZ = 6f;

        private CharacterController _characterController;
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
            Vector3 currentPosition = transform.position;
            Vector3 targetPosition = currentPosition + displacement;

            targetPosition.x = Mathf.Clamp(targetPosition.x, _minX, _maxX);
            targetPosition.z = Mathf.Clamp(targetPosition.z, _minZ, _maxZ);

            return targetPosition - currentPosition;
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 center = new Vector3((_minX + _maxX) / 2f, 0f, (_minZ + _maxZ) / 2f);
            Vector3 size = new Vector3(_maxX - _minX, 0f, _maxZ - _minZ);
            Gizmos.DrawWireCube(center, size);
        }
    }
}