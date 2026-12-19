using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Variation lumière de la baguette (SCRUM-193) : rayon continu de la sorcière vers la souris tant que l'attaque
    // est maintenue. Le visuel suit la souris à chaque image (Aim) ; les dégâts tombent à chaque fin de cooldown
    // (TryUse) sur tous les ennemis que le rayon traverse.
    public class WandBeamMode : WandVariationMode
    {
        [Header("Rayon")]
        [Tooltip("Longueur du rayon, en cases")]
        [SerializeField, Range(1f, 30f)] private float _length = 10f;
        [Tooltip("Largeur du rayon, en cases")]
        [SerializeField, Range(0.1f, 3f)] private float _width = 0.4f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Header("Visuel")]
        [Tooltip("Visuel du rayon (facultatif) : carré d'une case couché à plat, étiré à la taille du rayon et tourné vers la souris")]
        [SerializeField] private GameObject _beamEffect;

        // Le visuel disparaît s'il n'a pas été visé depuis ce délai (attaque relâchée, autre arme, pause)
        private const float HideDelay = 0.1f;
        private const float DetectionHalfHeight = 2f;

        private readonly Collider[] _hits = new Collider[64];
        private readonly HashSet<IDamageable> _alreadyHit = new();
        private GameObject _beam;
        private Vector3 _baseScale;
        private Vector3 _lastDirection = Vector3.right;
        private float _lastAimTime = float.NegativeInfinity;

        public override void Aim(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            UpdateDirection(origin, aimPoint);
            _lastAimTime = Time.unscaledTime;
            ShowBeam(origin, GetLength(wand));
        }

        public override bool TryUse(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            if (!attack.IsReady) return false;
            UpdateDirection(origin, aimPoint);
            if (!attack.TryAttack()) return false;

            origin.y = 0f;
            float length = GetLength(wand);
            Vector3 center = origin + _lastDirection * (length * 0.5f);
            var halfExtents = new Vector3(_width * 0.5f, DetectionHalfHeight, length * 0.5f);

            _alreadyHit.Clear();
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, Quaternion.LookRotation(_lastDirection),
                _targetLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !_alreadyHit.Add(target)) continue;
                attack.DealDamage(target);
            }
            return true;
        }

        // Temps réel : sans lui, le rayon resterait affiché pendant la pause et le choix des cartes
        private void Update()
        {
            if (_beam != null && _beam.activeSelf && Time.unscaledTime - _lastAimTime > HideDelay)
                _beam.SetActive(false);
        }

        private void OnDisable()
        {
            if (_beam != null) _beam.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_beam != null) Destroy(_beam);
        }

        // Le bonus de vitesse du tir allonge le rayon : la lumière n'a pas de projectile (SCRUM-80)
        private float GetLength(Weapon wand) => _length * (1f + wand.GetBonus(WeaponStat.ProjectileSpeed));

        private void UpdateDirection(Vector3 origin, Vector3 aimPoint)
        {
            Vector3 direction = FlatDirection(origin, aimPoint);
            if (direction.sqrMagnitude > 0.01f) _lastDirection = direction.normalized;
        }

        // Un seul visuel, créé au premier tir puis déplacé : pas de création à chaque image
        private void ShowBeam(Vector3 origin, float length)
        {
            if (_beamEffect == null) return;
            if (_beam == null)
            {
                _beam = Instantiate(_beamEffect);
                _baseScale = _beamEffect.transform.localScale;
            }

            origin.y = 0f;
            _beam.transform.SetPositionAndRotation(origin + _lastDirection * (length * 0.5f),
                Quaternion.LookRotation(_lastDirection) * _beamEffect.transform.rotation);
            _beam.transform.localScale = new Vector3(_baseScale.x * _width, _baseScale.y, _baseScale.z * length);
            if (!_beam.activeSelf) _beam.SetActive(true);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.95f, 0.5f);
            Vector3 origin = transform.position;
            origin.y = 0f;
            Gizmos.matrix = Matrix4x4.TRS(origin + _lastDirection * (_length * 0.5f),
                Quaternion.LookRotation(_lastDirection), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_width, 0.01f, _length));
        }
    }
}
