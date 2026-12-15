using _Project.Scripts.Core.Placement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Weapons
{
    // Contrôles des armes de la sorcière (SCRUM-26) : choix de l'arme active (touches 1 à 4, molette)
    // et tir continu de l'arme active vers la souris tant que l'action Attack est maintenue.
    public class WeaponController : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Inventaire d'armes de la sorcière")]
        [SerializeField] private WeaponInventory _inventory;
        [Tooltip("Caméra du jeu, d'où part le rayon de visée")]
        [SerializeField] private Camera _camera;
        // Unity n'affiche pas un champ typé interface : on garde un MonoBehaviour, vérifié dans OnValidate
        [Tooltip("Composant qui implémente IBuildingPlacer (BuildingPlacer). Pendant une pose, le clic gauche pose la défense au lieu de tirer. Vide : on tire toujours")]
        [SerializeField] private MonoBehaviour _buildingPlacer;

        [Header("Contrôles")]
        [Tooltip("Action Gameplay/Attack : tir continu tant qu'elle est maintenue")]
        [SerializeField] private InputActionReference _attackAction;
        [Tooltip("Action Gameplay/Point : position de la souris à l'écran, pour viser")]
        [SerializeField] private InputActionReference _pointAction;
        [Tooltip("Action Gameplay/Previous : arme précédente (molette vers le haut)")]
        [SerializeField] private InputActionReference _previousAction;
        [Tooltip("Action Gameplay/Next : arme suivante (molette vers le bas)")]
        [SerializeField] private InputActionReference _nextAction;
        [Tooltip("Actions Gameplay/Weapon1 à Weapon4, dans l'ordre des emplacements (1 = baguette)")]
        [SerializeField] private InputActionReference[] _slotActions = new InputActionReference[WeaponInventory.SlotCount];

        // La visée se fait sur le plan du sol (Y = 0) et non par un raycast : elle marche aussi hors du plateau
        private static readonly Plane GroundPlane = new(Vector3.up, Vector3.zero);

        private IBuildingPlacer _placer;
        private bool _isWaitingForAttackRelease;

        private void Awake()
        {
            _placer = _buildingPlacer as IBuildingPlacer;
            if (_inventory == null || _camera == null || _attackAction == null || _pointAction == null)
            {
                Debug.LogError($"{name} : WeaponController a besoin de l'inventaire, de la caméra et des actions Attack et Point", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_previousAction != null) _previousAction.action.performed += OnPreviousPerformed;
            if (_nextAction != null) _nextAction.action.performed += OnNextPerformed;
            foreach (InputActionReference slotAction in _slotActions)
            {
                if (slotAction != null) slotAction.action.performed += OnSlotPerformed;
            }
        }

        private void OnDisable()
        {
            if (_previousAction != null) _previousAction.action.performed -= OnPreviousPerformed;
            if (_nextAction != null) _nextAction.action.performed -= OnNextPerformed;
            foreach (InputActionReference slotAction in _slotActions)
            {
                if (slotAction != null) slotAction.action.performed -= OnSlotPerformed;
            }
        }

        private void Update()
        {
            bool isAttackPressed = _attackAction.action.IsPressed();

            // Le clic qui pose une défense arrête la pose : sans cette attente, il tirerait aussi dès la frame suivante
            if (_placer != null && _placer.IsBuilding)
            {
                _isWaitingForAttackRelease = true;
                return;
            }
            if (_isWaitingForAttackRelease)
            {
                _isWaitingForAttackRelease = isAttackPressed;
                return;
            }

            if (!isAttackPressed || IsPointerOverUI()) return;

            Weapon weapon = _inventory.ActiveWeapon;
            if (weapon == null || Time.timeScale <= 0f || !TryGetAimPoint(out Vector3 aimPoint)) return;

            // Aim à chaque image, même pendant le cooldown : un visuel continu suit la souris (SCRUM-193)
            weapon.Aim(aimPoint);
            // IsReady est faux pendant la pause, un tirage et la fin de partie (Time.timeScale à 0)
            if (weapon.IsReady) weapon.TryUse(aimPoint);
        }

        // Point du sol sous la souris. Public : l'arme en main de la sorcière le suit (WitchWeaponHolder, SCRUM-105)
        public bool TryGetAimPoint(out Vector3 aimPoint)
        {
            Ray ray = _camera.ScreenPointToRay(_pointAction.action.ReadValue<Vector2>());
            if (GroundPlane.Raycast(ray, out float distance))
            {
                aimPoint = ray.GetPoint(distance);
                return true;
            }
            aimPoint = default;
            return false;
        }

        private static bool IsPointerOverUI() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // Pas de changement d'arme quand le jeu est figé (pause, tirage, fin de partie)
        private static bool CanSwitchWeapon => Time.timeScale > 0f;

        private void OnPreviousPerformed(InputAction.CallbackContext context)
        {
            if (CanSwitchWeapon) _inventory.SelectNeighbour(-1);
        }

        private void OnNextPerformed(InputAction.CallbackContext context)
        {
            if (CanSwitchWeapon) _inventory.SelectNeighbour(1);
        }

        private void OnSlotPerformed(InputAction.CallbackContext context)
        {
            if (!CanSwitchWeapon) return;

            for (int slot = 0; slot < _slotActions.Length; slot++)
            {
                if (_slotActions[slot] != null && _slotActions[slot].action == context.action)
                {
                    _inventory.SelectSlot(slot);
                    return;
                }
            }
        }

        private void OnValidate()
        {
            if (_buildingPlacer != null && _buildingPlacer is not IBuildingPlacer)
            {
                Debug.LogWarning($"{name} : {_buildingPlacer.GetType().Name} n'implémente pas IBuildingPlacer", this);
                _buildingPlacer = null;
            }
            if (_slotActions.Length != WeaponInventory.SlotCount)
            {
                System.Array.Resize(ref _slotActions, WeaponInventory.SlotCount);
            }
        }
    }
}
