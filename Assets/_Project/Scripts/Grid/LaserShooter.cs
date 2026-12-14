using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    [RequireComponent(typeof(Defense), typeof(TargetingComponent), typeof(AttackComponent))]
    public class LaserShooter : MonoBehaviour
    {
        [Header("Salve")]
        [Tooltip("Nombre maximum d'ennemis touchés par salve (un laser par ennemi)")]
        [SerializeField, Min(1)] private int _maxTargets = 20;

        [Tooltip("Point de départ des lasers (objet enfant vide). Vide : centre de la défense")]
        [SerializeField] private Transform _firePoint;

        [Header("Visuel")]
        [Tooltip("Rayon affiché pour chaque laser : prefab avec un Line Renderer")]
        [SerializeField] private LineRenderer _beamPrefab;

        [Tooltip("Durée d'affichage d'un laser, en secondes")]
        [SerializeField, Min(0.02f)] private float _beamDuration = 0.15f;

        [Tooltip("Hauteur visée au-dessus des pieds de la cible, en unités")]
        [SerializeField, Min(0f)] private float _targetHeight = 0.5f;

        private readonly List<IDamageable> _targets = new();

        private Defense _defense;
        private TargetingComponent _targeting;
        private AttackComponent _attack;

        private void Awake()
        {
            _defense = GetComponent<Defense>();
            _targeting = GetComponent<TargetingComponent>();
            _attack = GetComponent<AttackComponent>();
        }

        private void Update()
        {
            if (!_attack.IsReady)
            {
                return;
            }

            Transform centralTower = _defense.CentralTower;
            Vector3 point = centralTower != null ? centralTower.position : transform.position;
            _targeting.FindTargetsClosestTo(point, _maxTargets, _targets);

            if (_targets.Count == 0 || !_attack.TryAttack())
            {
                return;
            }

            Vector3 origin = _firePoint != null ? _firePoint.position : transform.position;
            foreach (IDamageable target in _targets)
            {
                Vector3 end = target.transform.position + Vector3.up * _targetHeight;
                _attack.DealDamage(target);
                ShowBeam(origin, end);
            }
        }

        private void ShowBeam(Vector3 start, Vector3 end)
        {
            if (_beamPrefab == null)
            {
                return;
            }

            LineRenderer beam = Instantiate(_beamPrefab);
            beam.positionCount = 2;
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            Destroy(beam.gameObject, _beamDuration);
        }
    }
}