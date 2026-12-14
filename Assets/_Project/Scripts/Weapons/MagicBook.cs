using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Livre magique : crée un trou noir à la position de la souris. Le trou noir reste quelques secondes
    // et blesse à intervalles réguliers tous les ennemis de sa zone. Il part même sans ennemi.
    public class MagicBook : Weapon
    {
        [Header("Trou noir")]
        [Tooltip("Prefab du trou noir, posé à la position de la souris")]
        [SerializeField] private BlackHole _blackHolePrefab;
        [Tooltip("Rayon du trou noir, en cases (avant le bonus de rayon)")]
        [SerializeField, Range(0.5f, 8f)] private float _radius = 2f;
        [Tooltip("Durée de vie du trou noir, en secondes")]
        [SerializeField, Range(0.2f, 10f)] private float _duration = 3f;
        [Tooltip("Délai entre deux salves de dégâts, en secondes. Chaque salve inflige les dégâts de l'Attaque")]
        [SerializeField, Range(0.1f, 2f)] private float _tickInterval = 0.5f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        public float Radius => _radius * (1f + GetBonus(WeaponStat.ExplosionRadius));

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;
            if (_blackHolePrefab == null)
            {
                Debug.LogWarning($"{name} : pas de prefab de trou noir.", this);
                return false;
            }

            if (!Attack.TryAttack()) return false;

            aimPoint.y = 0f;
            BlackHole blackHole = Instantiate(_blackHolePrefab, aimPoint, _blackHolePrefab.transform.rotation);
            blackHole.Launch(Attack, Radius, _duration, _tickInterval, _targetLayers);
            return true;
        }
    }
}
