using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    // Oriente le fût d'une défense vers sa cible (SCRUM-95), sur la racine du prefab à côté de DefenseShooter.
    // Le fût est un enfant de Visual : il tourne dans le plan de l'image, donc dans la direction vue à l'écran.
    [RequireComponent(typeof(DefenseShooter))]
    public class DefenseAim : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Fût à orienter : enfant de Visual, sprite dessiné pointé vers la droite, pivot sur son axe")]
        [SerializeField] private SpriteRenderer _barrel;

        [Header("Réglages")]
        [Tooltip("Vitesse de rotation du fût, en degrés par seconde")]
        [SerializeField, Min(1f)] private float _turnSpeed = 360f;

        private DefenseShooter _shooter;
        private float _angle;

        private void Awake()
        {
            _shooter = GetComponent<DefenseShooter>();

            if (_barrel == null)
            {
                Debug.LogError($"{name} : DefenseAim n'a pas de fût", this);
                enabled = false;
                return;
            }

            _angle = _barrel.transform.localEulerAngles.z;
            ApplyAngle();
        }

        // Sans cible, le fût garde sa dernière direction
        private void Update()
        {
            IDamageable target = _shooter.CurrentTarget;
            if (target == null || target as Object == null || !target.IsAlive)
            {
                return;
            }

            // Direction au sol, ramenée dans le plan de l'image (local X = droite de l'écran, local Y = haut de l'écran)
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            Vector3 onImage = _barrel.transform.parent.InverseTransformDirection(toTarget);
            float targetAngle = Mathf.Atan2(onImage.y, onImage.x) * Mathf.Rad2Deg;

            // Time.deltaTime : figé pendant la pause et le choix des cartes
            _angle = Mathf.MoveTowardsAngle(_angle, targetAngle, _turnSpeed * Time.deltaTime);
            ApplyAngle();
        }

        private void ApplyAngle()
        {
            _barrel.transform.localRotation = Quaternion.Euler(0f, 0f, _angle);

            // Pointé vers la gauche, le fût serait à l'envers : on le retourne
            _barrel.flipY = Mathf.Abs(Mathf.DeltaAngle(0f, _angle)) > 90f;
        }
    }
}
