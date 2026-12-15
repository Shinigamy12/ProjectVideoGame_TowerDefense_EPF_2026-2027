using _Project.Scripts.Weapons;
using UnityEngine;

namespace _Project.Scripts.Player
{
    // Arme en main de la sorcière (SCRUM-105), sur la racine du prefab Witch.
    // Affiche le dessin de l'arme active (Weapon.Icon) dans sa main et le tourne vers la souris, dans le plan de l'image.
    public class WitchWeaponHolder : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Vide : cherché sur la sorcière, sinon dans la scène (il est ajouté dans la scène, pas dans le prefab)")]
        [SerializeField] private WeaponInventory _inventory;

        [Tooltip("Donne le point visé par la souris. Vide : cherché comme l'inventaire")]
        [SerializeField] private WeaponController _controller;

        [Tooltip("Sprite de la sorcière : l'arme change de main quand il est retourné (flipX)")]
        [SerializeField] private SpriteRenderer _body;

        [Tooltip("Sprite de l'arme, enfant de Visual")]
        [SerializeField] private SpriteRenderer _weapon;

        [Header("Réglages")]
        [Tooltip("Position de la main dans le plan du sprite, sorcière tournée vers la droite (en unités)")]
        [SerializeField] private Vector2 _handPosition = new Vector2(0.18f, 0.85f);

        private float _angle;

        private void Awake()
        {
            _weapon.sortingOrder = _body.sortingOrder + 1;
            _weapon.enabled = false;

            if (_inventory == null && !TryGetComponent(out _inventory))
            {
                _inventory = FindAnyObjectByType<WeaponInventory>();
            }
            if (_controller == null && !TryGetComponent(out _controller))
            {
                _controller = FindAnyObjectByType<WeaponController>();
            }

            // Scène sans armes (tests du plateau) : la sorcière a les mains vides
            if (_inventory == null || _controller == null)
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_inventory != null)
            {
                _inventory.ActiveWeaponChanged += OnActiveWeaponChanged;
            }
        }

        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.ActiveWeaponChanged -= OnActiveWeaponChanged;
            }
        }

        // Start : la baguette est créée dans l'Awake de l'inventaire, sans event
        private void Start()
        {
            Show(_inventory.ActiveWeapon);
        }

        private void OnActiveWeaponChanged(int slot, Weapon weapon)
        {
            Show(weapon);
        }

        private void Show(Weapon weapon)
        {
            _weapon.sprite = weapon != null ? weapon.Icon : null;
            _weapon.enabled = _weapon.sprite != null;
        }

        // LateUpdate : après le retournement du sprite par WitchAnimator
        private void LateUpdate()
        {
            float side = _body.flipX ? -1f : 1f;
            _weapon.transform.localPosition = new Vector3(_handPosition.x * side, _handPosition.y, -0.01f);

            if (_controller.TryGetAimPoint(out Vector3 aimPoint))
            {
                // Direction au sol, ramenée dans le plan de l'image (local X = droite de l'écran, local Y = haut de l'écran)
                Vector3 toAim = aimPoint - _weapon.transform.position;
                toAim.y = 0f;
                if (toAim.sqrMagnitude > 0.0001f)
                {
                    Vector3 onImage = _weapon.transform.parent.InverseTransformDirection(toAim);
                    _angle = Mathf.Atan2(onImage.y, onImage.x) * Mathf.Rad2Deg;
                }
            }

            _weapon.transform.localRotation = Quaternion.Euler(0f, 0f, _angle);
            // Pointée vers la gauche, l'arme serait à l'envers : on la retourne
            _weapon.flipY = Mathf.Abs(Mathf.DeltaAngle(0f, _angle)) > 90f;
        }
    }
}
