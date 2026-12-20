using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Bâton magique : un gros rayon large, instantané, de la sorcière vers la souris. Touche tous les ennemis
    // dans le rectangle du rayon (pas de projectile). Le coup part même sans ennemi.
    public class MagicStaff : Weapon
    {
        [Header("Rayon")]
        [Tooltip("Longueur du rayon, en cases (avant le bonus de portée)")]
        [SerializeField, Range(1f, 150f)] private float _length = 12f;
        [Tooltip("Largeur du rayon, en cases")]
        [SerializeField, Range(0.2f, 6f)] private float _width = 0.5f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Header("Visuel")]
        [Tooltip("Visuel du rayon (facultatif) : carré d'une case, couché à plat. Il est étiré à la taille du rayon et tourné vers la souris")]
        [SerializeField] private GameObject _beamEffect;
        [Tooltip("Durée d'affichage du visuel, en secondes")]
        [SerializeField, Min(0.05f)] private float _beamEffectDuration = 0.5f;

        // Le rectangle de détection est haut pour trouver les colliders posés au sol, quelle que soit leur hauteur
        private const float DetectionHalfHeight = 2f;

        private readonly Collider[] _hits = new Collider[64];
        private readonly HashSet<IDamageable> _alreadyHit = new();
        private Vector3 _lastDirection = Vector3.right;

        public float Length => _length;
        // Le rayon traverse déjà toute la map : l'amélioration l'élargit au lieu de l'allonger (SCRUM-80)
        public float Width => _width * (1f + GetBonus(WeaponStat.Width));

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;

            Vector3 origin = transform.position;
            origin.y = 0f;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f) _lastDirection = direction.normalized;

            if (!Attack.TryAttack()) return false;

            float length = Length;
            Vector3 center = origin + _lastDirection * (length * 0.5f);
            Quaternion rotation = Quaternion.LookRotation(_lastDirection);
            var halfExtents = new Vector3(Width * 0.5f, DetectionHalfHeight, length * 0.5f);

            _alreadyHit.Clear();
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, rotation, _targetLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !_alreadyHit.Add(target)) continue;
                Attack.DealDamage(target);
            }

            ShowBeam(center, rotation, length);
            return true;
        }

        private void ShowBeam(Vector3 center, Quaternion rotation, float length)
        {
            if (_beamEffect == null) return;

            GameObject effect = Instantiate(_beamEffect, center, rotation * _beamEffect.transform.rotation);
            Vector3 scale = _beamEffect.transform.localScale;
            effect.transform.localScale = new Vector3(scale.x * Width, scale.y, scale.z * length);
            Destroy(effect, _beamEffectDuration);
            if (effect.TryGetComponent(out SpriteFadeOut fade))
            {
                fade.Begin(_beamEffectDuration);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.7f, 0.4f, 1f);
            Vector3 origin = transform.position;
            origin.y = 0f;
            float length = Length;
            Gizmos.matrix = Matrix4x4.TRS(origin + _lastDirection * (length * 0.5f),
                Quaternion.LookRotation(_lastDirection), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(Width, 0.01f, length));
        }
    }
}
