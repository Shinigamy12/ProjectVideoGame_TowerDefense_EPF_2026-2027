using System;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Un groupe d'ennemis du même type dans une vague (SCRUM-140)
    [Serializable]
    public class WaveGroup
    {
        [SerializeField] private EnemyData _enemy;

        [SerializeField, Min(1)] private int _count = 1;

        [Tooltip("Délai après le début de la vague avant le premier ennemi du groupe, en secondes")]
        [SerializeField, Min(0f)] private float _startDelay;

        [Tooltip("Délai entre deux ennemis du groupe, en secondes. 0 : tout le groupe arrive en même temps")]
        [SerializeField, Min(0f)] private float _spawnInterval = 1f;

        [Tooltip("Coché : tout le groupe arrive du même endroit du bord (serpents). Décoché : chaque ennemi arrive d'un endroit différent (gobelins)")]
        [SerializeField] private bool _isGrouped = true;

        public EnemyData Enemy => _enemy;
        public int Count => _count;
        public float StartDelay => _startDelay;
        public float SpawnInterval => _spawnInterval;
        public bool IsGrouped => _isGrouped;

        // Moment où apparaît le dernier ennemi du groupe, depuis le début de la vague
        public float LastSpawnTime => _startDelay + (_count - 1) * _spawnInterval;
    }
}
