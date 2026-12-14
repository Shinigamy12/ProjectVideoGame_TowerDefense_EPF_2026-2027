using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Tornade : crée une zone à la position de la souris qui regroupe les ennemis en son centre, sans dégâts.
    // Elle part même sans ennemi.
    public class Tornado : Weapon
    {
        [Header("Zone")]
        [Tooltip("Prefab de la zone de tornade, posé à la position de la souris")]
        [SerializeField] private TornadoZone _zonePrefab;
        [Tooltip("Rayon de la zone, en cases (avant le bonus de rayon)")]
        [SerializeField, Range(0.5f, 10f)] private float _radius = 3f;
        [Tooltip("Durée de la tornade, en secondes (avant le bonus de portée)")]
        [SerializeField, Range(0.2f, 10f)] private float _duration = 2f;
        [Tooltip("Vitesse à laquelle les ennemis sont attirés vers le centre, en cases par seconde")]
        [SerializeField, Range(1f, 30f)] private float _pullSpeed = 8f;
        [Tooltip("Layers des cibles attirées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        public float Radius => _radius * (1f + GetBonus(WeaponStat.ExplosionRadius));
        public float Duration => _duration * (1f + GetBonus(WeaponStat.Range));

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;
            if (_zonePrefab == null)
            {
                Debug.LogWarning($"{name} : pas de prefab de zone de tornade.", this);
                return false;
            }

            if (!Attack.TryAttack()) return false;

            aimPoint.y = 0f;
            TornadoZone zone = Instantiate(_zonePrefab, aimPoint, _zonePrefab.transform.rotation);
            zone.Launch(Radius, Duration, _pullSpeed, _targetLayers);
            return true;
        }
    }
}
