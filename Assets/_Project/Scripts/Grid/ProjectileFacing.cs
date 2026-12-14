using UnityEngine;

namespace _Project.Scripts.Grid
{
    // Tourne le visuel d'un projectile dans le sens de son déplacement (SCRUM-95), par exemple la flèche de la tour d'archer.
    // Sur la racine du projectile. Le visuel est un enfant penché vers la caméra : il tourne dans le plan de l'image.
    public class ProjectileFacing : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Visuel à orienter : enfant penché vers la caméra, sprite dessiné pointé vers la droite")]
        [SerializeField] private Transform _visual;

        private Quaternion _baseRotation;
        private Vector3 _lastPosition;

        private void Awake()
        {
            if (_visual == null)
            {
                Debug.LogError($"{name} : ProjectileFacing n'a pas de visuel", this);
                enabled = false;
                return;
            }

            _baseRotation = _visual.localRotation;
            _lastPosition = transform.position;
        }

        // LateUpdate : après le déplacement du projectile dans son Update
        private void LateUpdate()
        {
            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            moved.y = 0f;
            if (moved.sqrMagnitude < 0.000001f)
            {
                return;
            }

            // Direction au sol ramenée dans le plan de l'image (local X = droite de l'écran, local Y = haut de l'écran)
            Vector3 onImage = Quaternion.Inverse(transform.rotation * _baseRotation) * moved;
            float angle = Mathf.Atan2(onImage.y, onImage.x) * Mathf.Rad2Deg;
            _visual.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
