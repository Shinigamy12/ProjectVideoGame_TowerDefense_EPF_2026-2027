using System;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Core.Combat
{
    // Gère la cadence et les dégâts d'une attaque, quelle que soit l'arme.
    // Le choix des cibles reste à l'utilisateur : vérifier IsReady, trouver la ou les cibles,
    // puis appeler TryAttack() et, s'il réussit, DealDamage() sur chaque cible.
    public class AttackComponent : MonoBehaviour
    {
        [Header("Attaque")]
        [Tooltip("Dégâts infligés à chaque cible touchée")]
        [SerializeField, Min(0f)] private float _damage = 1f;
        [Tooltip("Délai entre deux attaques, en secondes")]
        [SerializeField, Min(0.05f)] private float _cooldown = 1f;

        private float _nextAttackTime;

        public float Damage => _damage;
        public float Cooldown => _cooldown;
        // Time.time est figé quand le jeu l'est : sans le test de timeScale, une attaque déjà prête partirait une fois
        // pendant la pause, un tirage ou la fin de partie
        public bool IsReady => Time.timeScale > 0f && Time.time >= _nextAttackTime;
        // Secondes avant la prochaine attaque possible, 0 si elle est prête (affichage du cooldown, SCRUM-80)
        public float CooldownRemaining => Mathf.Max(0f, _nextAttackTime - Time.time);

        public event Action Attacked;

        public bool TryAttack()
        {
            if (!IsReady) return false;

            _nextAttackTime = Time.time + _cooldown;
            Attacked?.Invoke();
            return true;
        }

        public void DealDamage(IDamageable target)
        {
            if (target == null || !target.IsAlive) return;

            target.TakeDamage(_damage);
        }

        // Remplace les dégâts, par exemple après une amélioration d'arme.
        // L'appelant garde les dégâts de base : les bonus s'additionnent sur la base, pas sur la valeur actuelle.
        public void SetDamage(float damage)
        {
            if (damage < 0f) return;
            _damage = damage;
        }
        
        public void SetCooldown(float cooldown)
        {
            if (cooldown < 0.05f) return;
            _cooldown = cooldown;
        }
    }
}
