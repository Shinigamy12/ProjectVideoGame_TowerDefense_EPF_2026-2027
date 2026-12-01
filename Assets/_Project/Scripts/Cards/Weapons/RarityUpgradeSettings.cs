using System;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Ce que change une rareté sur une carte d'amélioration, réglé dans WeaponUpgradeCardData (SCRUM-127)
    [Serializable]
    public class RarityUpgradeSettings
    {
        [SerializeField] private CardRarity _rarity;

        [Tooltip("Nom de la rareté affiché sur la carte")]
        [SerializeField] private string _displayName;

        [Tooltip("Bonus de chaque stat : 0.1 = +10 %. Le nombre de projectiles gagne toujours 1")]
        [SerializeField, Range(0.01f, 2f)] private float _bonus;

        [Tooltip("Nombre de stats améliorées. Si l'arme en a moins, toutes ses stats sont améliorées")]
        [SerializeField, Range(1, 5)] private int _statCount;

        [Tooltip("Chance relative de tomber sur cette rareté")]
        [SerializeField, Range(0.1f, 100f)] private float _weight;

        public RarityUpgradeSettings(CardRarity rarity, string displayName, float bonus, int statCount, float weight)
        {
            _rarity = rarity;
            _displayName = displayName;
            _bonus = bonus;
            _statCount = statCount;
            _weight = weight;
        }

        public CardRarity Rarity => _rarity;
        public string DisplayName => _displayName;
        public float Bonus => _bonus;
        public int StatCount => _statCount;
        public float Weight => _weight;
    }
}
