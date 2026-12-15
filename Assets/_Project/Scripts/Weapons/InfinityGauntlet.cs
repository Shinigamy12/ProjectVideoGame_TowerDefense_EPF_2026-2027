using System.Collections.Generic;
using _Project.Scripts.Enemies;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Gant de l'infini : tue la moitié des ennemis en vie (arrondi au supérieur), choisis au hasard, sauf les boss.
    // La souris ne sert pas à viser. Le coup part même sans ennemi.
    public class InfinityGauntlet : Weapon
    {
        [Header("Claquement")]
        [Tooltip("Part des ennemis tués, arrondie au supérieur (0,5 = la moitié)")]
        [SerializeField, Range(0.05f, 1f)] private float _killFraction = 0.5f;
        [Tooltip("Rayon de recherche des ennemis autour de la sorcière, en cases. 120 couvre tout le plateau (92 × 60)")]
        [SerializeField, Min(1f)] private float _searchRadius = 120f;
        [Tooltip("Layers des cibles (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        // Agrandi au besoin : une vague peut compter plusieurs centaines d'ennemis
        private Collider[] _hits = new Collider[512];
        private readonly HashSet<Enemy> _seen = new HashSet<Enemy>();
        private readonly List<Enemy> _candidates = new List<Enemy>();

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;
            if (!Attack.TryAttack()) return false;

            FindCandidates();
            int killCount = Mathf.CeilToInt(_candidates.Count * _killFraction);

            // Tirage sans remise (Fisher-Yates partiel) : les killCount premiers de la liste sont les victimes
            for (int i = 0; i < killCount; i++)
            {
                int pick = Random.Range(i, _candidates.Count);
                (_candidates[i], _candidates[pick]) = (_candidates[pick], _candidates[i]);
                // Tué par des dégâts égaux à ses PV : Died part normalement (vague, score, animation de mort)
                _candidates[i].Health.TakeDamage(_candidates[i].Health.CurrentHealth);
            }

            return true;
        }

        private void FindCandidates()
        {
            _seen.Clear();
            _candidates.Clear();

            Vector3 center = transform.position;
            int count = Physics.OverlapSphereNonAlloc(center, _searchRadius, _hits, _targetLayers, QueryTriggerInteraction.Ignore);
            while (count == _hits.Length)
            {
                _hits = new Collider[_hits.Length * 2];
                count = Physics.OverlapSphereNonAlloc(center, _searchRadius, _hits, _targetLayers, QueryTriggerInteraction.Ignore);
            }

            for (int i = 0; i < count; i++)
            {
                Enemy enemy = _hits[i].GetComponentInParent<Enemy>();
                if (enemy == null || !_seen.Add(enemy)) continue;
                if (enemy.Health == null || !enemy.Health.IsAlive) continue;
                if (enemy.Data != null && enemy.Data.IsBoss) continue;

                _candidates.Add(enemy);
            }
        }
    }
}
