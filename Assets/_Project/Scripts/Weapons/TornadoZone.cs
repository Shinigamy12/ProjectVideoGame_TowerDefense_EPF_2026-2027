using System.Collections.Generic;
using _Project.Scripts.Enemies;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Zone de la tornade : tant qu'elle existe, attire vers son centre tous les ennemis de son cercle
    // (y compris ceux qui attaquent la tour ou un mur), sans dégâts. Une fois la tornade finie, ils reprennent leur chemin.
    // Le temps suit Time.deltaTime : la pause et le choix des cartes la figent.
    public class TornadoZone : MonoBehaviour
    {
        [Header("Visuel")]
        [Tooltip("Vitesse de rotation du visuel, en degrés par seconde (0 = immobile)")]
        [SerializeField, Range(0f, 1440f)] private float _spinSpeed = 540f;
        [Tooltip("Objet tourné sur lui-même (l'enfant Visual). Vide : rien ne tourne")]
        [SerializeField] private Transform _spinningVisual;

        private readonly Collider[] _hits = new Collider[128];
        private readonly HashSet<EnemyMovement> _pulled = new HashSet<EnemyMovement>();
        private float _radius;
        private float _lifeLeft;
        private float _pullSpeed;
        private LayerMask _targetLayers;
        private bool _isLaunched;

        // Le visuel du prefab fait une case de diamètre : il est agrandi au diamètre de la zone
        public void Launch(float radius, float duration, float pullSpeed, LayerMask targetLayers)
        {
            _radius = radius;
            _lifeLeft = duration;
            _pullSpeed = pullSpeed;
            _targetLayers = targetLayers;
            _isLaunched = true;
            transform.localScale *= radius * 2f;
        }

        private void Update()
        {
            if (!_isLaunched) return;

            float deltaTime = Time.deltaTime;
            if (_spinningVisual != null && _spinSpeed > 0f)
                _spinningVisual.Rotate(0f, 0f, _spinSpeed * deltaTime, Space.Self);

            PullEnemies(_pullSpeed * deltaTime);

            _lifeLeft -= deltaTime;
            if (_lifeLeft <= 0f) Destroy(gameObject);
        }

        private void PullEnemies(float maxDistance)
        {
            if (maxDistance <= 0f) return;

            Vector3 center = transform.position;
            // Sphère plus haute que le rayon pour trouver les colliders quelle que soit leur hauteur,
            // puis distance mesurée au sol jusqu'au centre de l'ennemi
            int count = Physics.OverlapSphereNonAlloc(center, _radius + 2f, _hits, _targetLayers, QueryTriggerInteraction.Ignore);
            _pulled.Clear();
            for (int i = 0; i < count; i++)
            {
                EnemyMovement enemy = _hits[i].GetComponentInParent<EnemyMovement>();
                // Un ennemi mort a son EnemyMovement coupé (animation de mort) : il n'est pas déplacé
                if (enemy == null || !enemy.isActiveAndEnabled || !_pulled.Add(enemy)) continue;

                Vector3 offset = enemy.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > _radius * _radius) continue;

                enemy.PullTowards(center, maxDistance);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.7f, 0.9f, 1f);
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
