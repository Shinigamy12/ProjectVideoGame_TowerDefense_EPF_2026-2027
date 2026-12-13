using System;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Un groupe d'ennemis invoqués d'un même type, à chaque invocation (EnemySummoner, SCRUM-194)
    [Serializable]
    public class SummonGroup
    {
        [Tooltip("Type d'ennemi invoqué. Son champ Prefab doit être rempli")]
        [SerializeField] private EnemyData _type;

        [Tooltip("Nombre minimum d'ennemis de ce type à chaque invocation")]
        [SerializeField, Min(1)] private int _minCount = 1;

        [Tooltip("Nombre maximum d'ennemis de ce type à chaque invocation (égal au minimum : nombre fixe)")]
        [SerializeField, Min(1)] private int _maxCount = 1;

        public SummonGroup(EnemyData type, int minCount, int maxCount)
        {
            _type = type;
            _minCount = minCount;
            _maxCount = maxCount;
        }

        public EnemyData Type => _type;
        public int MinCount => _minCount;
        public int MaxCount => Mathf.Max(_minCount, _maxCount);
    }
}
