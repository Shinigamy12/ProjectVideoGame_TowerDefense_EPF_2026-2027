using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Dégâts de zone des armes : explosions, coups autour de la sorcière… Ne consomme pas le cooldown :
    // l'appelant a déjà fait son TryAttack.
    public static class AreaDamage
    {
        private static readonly Collider[] Hits = new Collider[64];
        private static readonly HashSet<IDamageable> AlreadyHit = new();
        private static readonly List<IDamageable> Targets = new();

        // Inflige les dégâts de l'attaque à chaque cible vivante dans le cercle (distance mesurée au sol).
        // Une cible qui a plusieurs colliders n'est touchée qu'une fois. Renvoie le nombre de cibles touchées.
        public static int DealInRadius(AttackComponent attack, Vector3 center, float radius, LayerMask targetLayers)
        {
            if (attack == null || radius <= 0f) return 0;

            FindTargetsInRadius(center, radius, targetLayers, Targets);
            foreach (IDamageable target in Targets) attack.DealDamage(target);
            return Targets.Count;
        }

        // Y a-t-il au moins une cible vivante dans le cercle ? Pour chercher la cible avant de consommer le cooldown.
        public static bool HasTargetInRadius(Vector3 center, float radius, LayerMask targetLayers)
        {
            FindTargetsInRadius(center, radius, targetLayers, Targets);
            return Targets.Count > 0;
        }

        // Remplit la liste avec les cibles vivantes dans le cercle, sans infliger de dégâts
        // (pour les zones qui filtrent ensuite, comme un cône).
        public static void FindTargetsInRadius(Vector3 center, float radius, LayerMask targetLayers, List<IDamageable> results)
        {
            results.Clear();
            AlreadyHit.Clear();

            // La sphère est plus haute que le cercle : elle trouve les colliders posés au sol, à toute hauteur raisonnable
            int count = Physics.OverlapSphereNonAlloc(center, radius + 2f, Hits, targetLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = Hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !AlreadyHit.Add(target)) continue;

                Vector3 offset = Hits[i].ClosestPoint(center) - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > radius * radius) continue;

                results.Add(target);
            }
        }
    }
}
