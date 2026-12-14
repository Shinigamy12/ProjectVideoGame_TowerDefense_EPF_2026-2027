using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Weapons;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    [RequireComponent(typeof(Defense), typeof(AttackComponent))]
    public class BombTrap : MonoBehaviour
    {
        [Header("Bombe")]
        [Tooltip("Visuel de la bombe (objet enfant), affiché quand elle est prête")]
        [SerializeField] private GameObject _bombVisual;

        [Tooltip("Layers des ennemis qui déclenchent la bombe et subissent l'explosion (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Tooltip("Hauteur de la zone de déclenchement au-dessus du sol, en unités")]
        [SerializeField, Min(0.1f)] private float _zoneHeight = 2f;

        [Header("Explosion")]
        [Tooltip("Rayon de l'explosion, en cases, autour du centre du piège")]
        [SerializeField, Min(0.1f)] private float _explosionRadius = 2f;

        [Tooltip("Visuel de l'explosion (facultatif), d'une case de diamètre : il est agrandi au diamètre de l'explosion")]
        [SerializeField] private GameObject _explosionEffect;

        [Tooltip("Durée d'affichage du visuel de l'explosion, en secondes")]
        [SerializeField, Min(0.05f)] private float _explosionEffectDuration = 0.3f;

        private readonly Collider[] _hits = new Collider[32];

        private Defense _defense;
        private AttackComponent _attack;
        private bool _isArmed;

        private void Awake()
        {
            _defense = GetComponent<Defense>();
            _attack = GetComponent<AttackComponent>();
        }

        private void Update()
        {
            if (!_isArmed)
            {
                if (_attack.IsReady)
                {
                    SetArmed(true);
                }
                return;
            }

            if (!HasLivingTargetOnZone() || !_attack.TryAttack())
            {
                return;
            }

            Explode();
            SetArmed(false);
        }

        private bool HasLivingTargetOnZone()
        {
            Vector2Int footprint = _defense.Footprint;
            Vector3 halfExtents = new Vector3(footprint.x / 2f, _zoneHeight / 2f, footprint.y / 2f);
            Vector3 center = transform.position + Vector3.up * halfExtents.y;

            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, Quaternion.identity, _targetLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target is { IsAlive: true })
                {
                    return true;
                }
            }
            return false;
        }

        private void Explode()
        {
            Vector3 center = transform.position;
            center.y = 0f;
            AreaDamage.DealInRadius(_attack, center, _explosionRadius, _targetLayers);

            if (_explosionEffect != null)
            {
                GameObject effect = Instantiate(_explosionEffect, center, _explosionEffect.transform.rotation);
                effect.transform.localScale = _explosionEffect.transform.localScale * (_explosionRadius * 2f);
                Destroy(effect, _explosionEffectDuration);
            }
        }

        private void SetArmed(bool isArmed)
        {
            _isArmed = isArmed;
            if (_bombVisual != null)
            {
                _bombVisual.SetActive(isArmed);
            }
        }
    }
}