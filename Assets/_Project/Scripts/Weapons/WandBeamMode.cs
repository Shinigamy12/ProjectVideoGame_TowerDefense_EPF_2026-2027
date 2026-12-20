using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Variation lumière de la baguette (SCRUM-193) : rayon continu de la sorcière vers la souris tant que l'attaque
    // est maintenue. Le visuel suit la souris à chaque image (Aim) ; les dégâts tombent à chaque fin de cooldown
    // (TryUse) sur tous les ennemis que le rayon traverse. Amélioration ProjectileCount : plusieurs rayons en éventail,
    // chacun touche ses ennemis (un ennemi traversé par deux rayons est touché deux fois, comme par deux tirs).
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
        private readonly List<GameObject> _beams = new();
        private Vector3 _baseScale;
        private Vector3 _lastDirection = Vector3.right;
        private float _lastAimTime = float.NegativeInfinity;

        public override void Aim(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            UpdateDirection(origin, aimPoint);
            _lastAimTime = Time.unscaledTime;
            ShowBeams(origin, GetLength(wand), wand.ProjectileCount);
        }

        public override bool TryUse(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            if (!attack.IsReady) return false;
            UpdateDirection(origin, aimPoint);
            if (!attack.TryAttack()) return false;

            origin.y = 0f;
            float length = GetLength(wand);
            int beamCount = wand.ProjectileCount;
            for (int i = 0; i < beamCount; i++)
                DamageAlong(attack, origin, SpreadDirection(_lastDirection, i, beamCount), length);
            return true;
        }

        private void DamageAlong(AttackComponent attack, Vector3 origin, Vector3 direction, float length)
        {
            Vector3 center = origin + direction * (length * 0.5f);
            var halfExtents = new Vector3(_width * 0.5f, DetectionHalfHeight, length * 0.5f);

            _alreadyHit.Clear();
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, Quaternion.LookRotation(direction),
                _targetLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !_alreadyHit.Add(target)) continue;
                attack.DealDamage(target);
            }
        }

        // Temps réel : sans lui, le rayon resterait affiché pendant la pause et le choix des cartes
        private void Update()
        {
            if (Time.unscaledTime - _lastAimTime > HideDelay) HideBeams();
        }

        private void OnDisable()
        {
            HideBeams();
        }

        private void OnDestroy()
        {
            foreach (GameObject beam in _beams)
                if (beam != null) Destroy(beam);
        }

        private void HideBeams()
        {
            foreach (GameObject beam in _beams)
                if (beam != null && beam.activeSelf) beam.SetActive(false);
        }

        // Le bonus de vitesse du tir allonge le rayon : la lumière n'a pas de projectile (SCRUM-80)
        private float GetLength(Weapon wand) => _length * (1f + wand.GetBonus(WeaponStat.ProjectileSpeed));

        private void UpdateDirection(Vector3 origin, Vector3 aimPoint)
        {
            Vector3 direction = FlatDirection(origin, aimPoint);
            if (direction.sqrMagnitude > 0.01f) _lastDirection = direction.normalized;
        }

        // Un visuel par rayon, créé la première fois puis déplacé : pas de création à chaque image
        private void ShowBeams(Vector3 origin, float length, int count)
        {
            if (_beamEffect == null) return;
            _baseScale = _beamEffect.transform.localScale;
            while (_beams.Count < count) _beams.Add(Instantiate(_beamEffect));

            origin.y = 0f;
            for (int i = 0; i < count; i++)
            {
                GameObject beam = _beams[i];
                Vector3 direction = SpreadDirection(_lastDirection, i, count);
                beam.transform.SetPositionAndRotation(origin + direction * (length * 0.5f),
                    Quaternion.LookRotation(direction) * _beamEffect.transform.rotation);
                beam.transform.localScale = new Vector3(_baseScale.x * _width, _baseScale.y, _baseScale.z * length);
                if (!beam.activeSelf) beam.SetActive(true);
            }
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
