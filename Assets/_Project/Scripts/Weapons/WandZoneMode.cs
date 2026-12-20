using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Variation ombre de la baguette (SCRUM-193) : envoie depuis la sorcière, vers la souris, une zone d'ombre
    // qui avance comme un projectile et blesse les ennemis de son cercle à chaque salve, tant qu'elle est là.
    // La zone est un BlackHole, comme le trou noir du livre, à qui on donne une vitesse.
    public class WandZoneMode : WandVariationMode
    {
        [Header("Zone")]
        [Tooltip("Prefab de la zone (composant BlackHole, visuel d'une case de diamètre)")]
        [SerializeField] private BlackHole _zonePrefab;
        [Tooltip("Rayon de la zone, en cases")]
        [SerializeField, Range(0.3f, 5f)] private float _radius = 1.2f;
        [Tooltip("Durée de vie de la zone, en secondes")]
        [SerializeField, Range(0.5f, 10f)] private float _duration = 2.5f;
        [Tooltip("Délai entre deux salves de dégâts, en secondes (la première part tout de suite). Court : sinon, une zone rapide passe sur des ennemis sans les toucher")]
        [SerializeField, Range(0.1f, 2f)] private float _tickInterval = 0.25f;
        [Tooltip("Vitesse de la zone, en cases par seconde (× bonus de vitesse du tir). Portée = vitesse × durée")]
        [SerializeField, Range(0f, 30f)] private float _speed = 5f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        public override bool TryUse(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            if (_zonePrefab == null)
            {
                Debug.LogError($"[Armes] {name} : aucun prefab de zone pour la variation {Variation}.", this);
                return false;
            }
            if (!attack.IsReady) return false;

            origin.y = 0f;
            Vector3 direction = FlatDirection(origin, aimPoint);
            // Souris juste sous la sorcière : pas de direction, on ne consomme pas le cooldown (comme la baguette)
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!attack.TryAttack()) return false;

            // Une zone par tir (amélioration ProjectileCount), en éventail
            float speed = _speed * (1f + wand.GetBonus(WeaponStat.ProjectileSpeed));
            int count = wand.ProjectileCount;
            for (int i = 0; i < count; i++)
            {
                BlackHole zone = Instantiate(_zonePrefab, origin, _zonePrefab.transform.rotation);
                zone.Launch(attack, _radius, _duration, _tickInterval, _targetLayers);
                zone.SetVelocity(SpreadDirection(direction.normalized, i, count) * speed);
            }
            return true;
        }
    }
}
