using UnityEngine;

namespace _Project.Scripts.Enemies
{
    [CreateAssetMenu(fileName = "Enemy_", menuName = "Enemies/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("Identité")]
        [Tooltip("Nom affiché en jeu (le nom du fichier reste en anglais)")]
        [SerializeField] private string _displayName;

        [Tooltip("Prefab à faire apparaître pour ce type (Prefabs/Enemies). Les types ordinaires partagent le même prefab, " +
                 "les ennemis spéciaux ont le leur (sapeur : Enemy_Sapper)")]
        [SerializeField] private Enemy _prefab;

        [Tooltip("Coché pour les boss (nécromancienne, ex de la sorcière) : le gant de l'infini ne les touche pas (SCRUM-192)")]
        [SerializeField] private bool _isBoss;

        [Header("Déplacement")]
        [Tooltip("Vitesse de déplacement, en cases par seconde")]
        [SerializeField, Min(0.1f)] private float _moveSpeed = 1f;

        [Tooltip("Rayon au sol, en cases : deux ennemis gardent au moins la somme de leurs rayons entre eux (SCRUM-196)")]
        [SerializeField, Min(0.05f)] private float _radius = 0.35f;

        [Header("Combat")]
        [Tooltip("Points de vie à l'apparition")]
        [SerializeField, Min(1f)] private float _maxHealth = 10f;

        [Tooltip("Dégâts infligés à chaque attaque. 0 : l'ennemi n'attaque pas (nécromancienne). Sapeur : dégâts de son explosion sur la tour")]
        [SerializeField, Min(0f)] private float _damage;

        [Tooltip("Délai entre deux attaques, en secondes")]
        [SerializeField, Min(0.05f)] private float _cooldown = 1f;

        public string DisplayName => _displayName;
        public Enemy Prefab => _prefab;
        public bool IsBoss => _isBoss;
        public float MoveSpeed => _moveSpeed;
        public float Radius => _radius;
        public float MaxHealth => _maxHealth;
        public float Damage => _damage;
        public float Cooldown => _cooldown;
        public bool CanAttack => _damage > 0f;
    }
}
