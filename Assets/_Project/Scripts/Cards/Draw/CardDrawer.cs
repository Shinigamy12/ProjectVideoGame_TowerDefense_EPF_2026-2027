using System;
using System.Collections.Generic;
using _Project.Scripts.Cards.Weapons;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Draw
{
    // Tire les cartes proposées au joueur. Ne décide pas quand tirer : c'est la boucle de jeu (ou un testeur) qui appelle Draw.
    public class CardDrawer : MonoBehaviour
    {
        [Header("Cartes")]
        [Tooltip("Toutes les cartes qui peuvent sortir d'un tirage. Menu ⋮ > « Remplir avec toutes les cartes du projet » pour la remplir automatiquement")]
        [SerializeField] private List<CardData> _cardPool = new();

        [Header("Réglages")]
        [Tooltip("Nombre de cartes proposées à chaque tirage")]
        [SerializeField, Range(1, 5)] private int _cardsPerDraw = 3;

        [Header("État du jeu")]
        // Unity n'affiche pas un champ typé interface : on garde un MonoBehaviour, vérifié dans OnValidate
        [Tooltip("Composant qui implémente IWeaponInventory (inventaire d'armes, ou WeaponInventoryTester pour tester). Sert à écarter les armes déjà possédées. Vide : aucune carte n'est écartée")]
        [SerializeField] private MonoBehaviour _weaponInventory;

        public IReadOnlyList<CardData> CardPool => _cardPool;
        public int CardsPerDraw => _cardsPerDraw;
        // Faux après le tirage des variations (Offer) : il ne se relance pas
        public bool CanReroll => _reroll != null;

        private Func<IReadOnlyList<CardData>> _reroll;

        // Prévient l'interface de choix (SCRUM-29) qu'il y a des cartes à afficher
        public event Action<IReadOnlyList<CardData>> CardsDrawn;

        public IReadOnlyList<CardData> Draw(Predicate<CardData> filter = null)
        {
            return Draw<CardData>(filter);
        }

        // Tirage limité à un type de carte. Exemple : Draw<WeaponCardData>() pour le tirage d'armes du début de partie.
        // filter : condition supplémentaire qu'une carte doit remplir pour pouvoir sortir.
        // Renvoie des CardData et non des T : une carte modèle est remplacée par la carte qu'elle fabrique (SCRUM-127)
        public IReadOnlyList<CardData> Draw<T>(Predicate<T> filter = null) where T : CardData
        {
            return DrawAvoiding(filter, null);
        }

        // Refait le dernier tirage (même type, même filtre) sans les cartes qu'il vient de proposer (SCRUM-167).
        // Le stock de relances est géré par l'écran de choix
        public IReadOnlyList<CardData> Reroll()
        {
            if (_reroll == null)
            {
                Debug.LogWarning("Relance impossible : aucun tirage à relancer", this);
                return Array.Empty<CardData>();
            }
            return _reroll();
        }

        private IReadOnlyList<CardData> DrawAvoiding<T>(Predicate<T> filter, ICollection<T> avoided) where T : CardData
        {
            List<T> picked = PickCards(filter, avoided);
            if (picked.Count < _cardsPerDraw)
            {
                Debug.LogWarning($"Tirage incomplet : {picked.Count} carte(s) sur {_cardsPerDraw}, pas assez de cartes disponibles", this);
            }
            // On retient les cartes du pool et non les cartes fabriquées : une amélioration est recréée à chaque tirage
            _reroll = () => DrawAvoiding(filter, picked);

            CardContext context = CreateContext();
            var drawn = new List<CardData>();
            foreach (T card in picked)
            {
                drawn.Add(card.CreateDrawnCard(context));
            }

            CardsDrawn?.Invoke(drawn);
            return drawn;
        }

        // Propose exactement ces cartes, sans tirage au hasard ni filtre : tirage spécial des variations (SCRUM-182)
        public void Offer(IReadOnlyList<CardData> cards)
        {
            // Ces cartes sont toujours proposées ensemble : rien à relancer
            _reroll = null;
            CardsDrawn?.Invoke(cards);
        }

        // Comme Draw, mais sans prévenir les abonnés ni fabriquer les cartes générées : sert aux tests statistiques.
        // avoided : cartes à ne reprendre que s'il n'y a pas assez d'autres cartes (relance, SCRUM-167)
        public List<T> PickCards<T>(Predicate<T> filter = null, ICollection<T> avoided = null) where T : CardData
        {
            CardContext context = CreateContext();
            var candidates = new List<T>();
            foreach (CardData card in _cardPool)
            {
                // card != null en premier : une référence d'asset supprimé n'est pas vraiment null pour C#, seulement pour Unity
                if (card != null && card is T typedCard && card.CanBeDrawn(context) && (filter == null || filter(typedCard)))
                {
                    candidates.Add(typedCard);
                }
            }

            if (avoided == null || avoided.Count == 0)
            {
                return WeightedPicker.PickDistinct(candidates, card => card.Weight, _cardsPerDraw);
            }

            List<T> picked = WeightedPicker.PickDistinct(candidates.FindAll(card => !avoided.Contains(card)), card => card.Weight, _cardsPerDraw);
            if (picked.Count < _cardsPerDraw)
            {
                picked.AddRange(WeightedPicker.PickDistinct(candidates.FindAll(avoided.Contains), card => card.Weight, _cardsPerDraw - picked.Count));
            }
            return picked;
        }

        private CardContext CreateContext() => new(_weaponInventory as IWeaponInventory, null);

        private void OnValidate()
        {
            if (_weaponInventory != null && _weaponInventory is not IWeaponInventory)
            {
                Debug.LogWarning($"{name} : {_weaponInventory.GetType().Name} n'implémente pas IWeaponInventory", this);
                _weaponInventory = null;
            }
        }

#if UNITY_EDITOR
        // Remplace toute la liste : une carte retirée à la main avant reviendra.
        // Les variations de la baguette sont exclues : elles ont leur propre liste dans WandVariationDraw (SCRUM-182)
        [ContextMenu("Remplir avec toutes les cartes du projet")]
        private void FillPoolWithAllCards()
        {
            UnityEditor.Undo.RecordObject(this, "Remplir le pool de cartes");
            _cardPool.Clear();

            // Le filtre t: trouve aussi les sous-classes, donc toutes les sortes de cartes
            string[] guids = UnityEditor.AssetDatabase.FindAssets($"t:{nameof(CardData)}", new[] { "Assets/_Project" });
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var card = UnityEditor.AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card != null && card is not WandVariationCardData)
                {
                    _cardPool.Add(card);
                }
            }

            _cardPool.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Debug.Log($"Pool de cartes rempli : {_cardPool.Count} cartes", this);
        }
#endif
    }
}
