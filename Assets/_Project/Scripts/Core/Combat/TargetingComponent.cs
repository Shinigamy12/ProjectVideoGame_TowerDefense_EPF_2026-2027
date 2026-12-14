using _Project.Scripts.Core.Health;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace _Project.Scripts.Core.Combat
{
    public class TargetingComponent : MonoBehaviour
    {
        [Header("Ciblage")] 
        [Tooltip("Layer ciblé (Enemy, Wall, Tower)")] 
        [SerializeField] private LayerMask _targetLayers;

        [Tooltip("Portée max de ciblage")] 
        [SerializeField, Min(0.1f)] private float _targetRange = 5f;

        public float TargetRange => _targetRange;
        
        public void SetRange(float range)
        {
            if (range < 0.1f) return;
            _targetRange = range;
        }

        public IDamageable FindClosestTarget()
        {
            return FindTargetClosestTo(transform.position);
        }

        public IDamageable FindTargetClosestTo(Vector3 point)
        {
            var colliders = Physics.OverlapSphere(transform.position, _targetRange, _targetLayers);
            IDamageable bestTarget = null;
            var bestSqrDistance = float.MaxValue;

            foreach (var hit in colliders)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target is { IsAlive: true })
                {
                    var offset = target.transform.position - point;
                    offset.y = 0f;
                    var sqrDistance = offset.sqrMagnitude;
                    if (sqrDistance < bestSqrDistance)
                    {
                        bestSqrDistance = sqrDistance;
                        bestTarget = target;
                    }
                }
            }
            return bestTarget;
        }
        
        public void FindTargetsClosestTo(Vector3 point, int maxCount, List<IDamageable> results)
        {
            results.Clear();
            if (maxCount <= 0)
            {
                return;
            }

            var colliders = Physics.OverlapSphere(transform.position, _targetRange, _targetLayers);
            foreach (var hit in colliders)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target is { IsAlive: true } && !results.Contains(target))
                {
                    results.Add(target);
                }
            }

            results.Sort((a, b) => GroundSqrDistance(a, point).CompareTo(GroundSqrDistance(b, point)));
            if (results.Count > maxCount)
            {
                results.RemoveRange(maxCount, results.Count - maxCount);
            }
        }

        private static float GroundSqrDistance(IDamageable target, Vector3 point)
        {
            var offset = target.transform.position - point;
            offset.y = 0f;
            return offset.sqrMagnitude;
        }
        
        // Sert à afficher la portée uniquement dans l'éditeur
        #if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Handles.color = Color.red;
            Handles.DrawWireDisc(transform.position, Vector3.up, _targetRange);
        }
        #endif
    }
}