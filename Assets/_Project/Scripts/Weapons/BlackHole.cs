using _Project.Scripts.Core.Combat;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Trou noir du livre magique : zone posée au sol qui blesse tous les ennemis de son cercle
    // à chaque salve, puis disparaît. Le temps suit Time.deltaTime : la pause et le choix des cartes le figent.
    public class BlackHole : MonoBehaviour
    {
        [Header("Visuel")]
        [Tooltip("Vitesse de rotation du visuel, en degrés par seconde (0 = immobile)")]
        [SerializeField, Range(0f, 720f)] private float _spinSpeed = 180f;
        [Tooltip("Objet tourné sur lui-même (l'enfant Visual). Vide : rien ne tourne")]
        [SerializeField] private Transform _spinningVisual;

        private AttackComponent _attack;
        private float _radius;
        private float _lifeLeft;
        private float _tickInterval;
        private float _nextTickIn;
        private LayerMask _targetLayers;
        private bool _isLaunched;
        private Vector3 _velocity;

        public float Radius => _radius;

        // Fait avancer la zone en ligne droite, à plat (zone d'ombre de la baguette, SCRUM-193). Immobile par défaut.
        public void SetVelocity(Vector3 velocity)
        {
            velocity.y = 0f;
            _velocity = velocity;
        }

        // Le visuel du prefab fait une case de diamètre : il est agrandi au diamètre du trou noir.
        // La première salve part tout de suite.
        public void Launch(AttackComponent attack, float radius, float duration, float tickInterval, LayerMask targetLayers)
        {
            _attack = attack;
            _radius = radius;
            _lifeLeft = duration;
            _tickInterval = tickInterval;
            _nextTickIn = 0f;
            _targetLayers = targetLayers;
            _isLaunched = true;
            transform.localScale *= radius * 2f;
        }

        private void Update()
        {
            if (!_isLaunched) return;

            transform.position += _velocity * Time.deltaTime;

            if (_spinningVisual != null && _spinSpeed > 0f)
                _spinningVisual.Rotate(0f, 0f, _spinSpeed * Time.deltaTime, Space.Self);

            _nextTickIn -= Time.deltaTime;
            // Pas de dégâts si l'arme n'existe plus : la sorcière ne peut pas perdre d'arme, mais la scène peut se fermer
            if (_nextTickIn <= 0f && _attack != null)
            {
                AreaDamage.DealInRadius(_attack, transform.position, _radius, _targetLayers);
                _nextTickIn += _tickInterval;
            }

            _lifeLeft -= Time.deltaTime;
            if (_lifeLeft <= 0f) Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.2f, 1f);
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Gizmos.DrawLine(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _radius,
                    transform.position + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * _radius);
            }
        }
    }
}
