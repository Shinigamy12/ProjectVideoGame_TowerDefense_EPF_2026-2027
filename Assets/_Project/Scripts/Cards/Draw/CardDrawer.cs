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
            List<T> picked = PickCards(filter);
            if (picked.Count < _cardsPerDraw)
            {
                Debug.LogWarning($"Tirage incomplet : {picked.Count} carte(s) sur {_cardsPerDraw}, pas assez de cartes disponibles", this);
            }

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
            CardsDrawn?.Invoke(cards);
        }

        // Comme Draw, mais sans prévenir les abonnés ni fabriquer les cartes générées : sert aux tests statistiques
        public List<T> PickCards<T>(Predicate<T> filter = null) where T : CardData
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

            return WeightedPicker.PickDistinct(candidates, card => card.Weight, _cardsPerDraw);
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
