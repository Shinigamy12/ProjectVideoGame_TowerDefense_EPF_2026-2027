using System.Collections;
using System.Collections.Generic;
using _Project.Scripts.Cards.Choice;
using _Project.Scripts.Cards.Defenses;
using _Project.Scripts.Cards.Weapons;
using _Project.Scripts.Core;
using UnityEngine;

namespace _Project.Scripts.Cards.Draw
{
    // Phase de tirage de la boucle de jeu (SCRUM-118) : à chaque entrée en phase DrawCard, enchaîne les tirages
    // de la manche (3 au début de partie, 2 ensuite et 3 avant une vague de boss), attend le choix du joueur après chacun,
    // puis appelle GameManager.EndDrawing() pour passer à la pose.
    public class DrawPhase : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private CardDrawer _drawer;
        [SerializeField] private CardChoiceScreen _choiceScreen;

        [Header("Début de partie (manche 1)")]
        [Tooltip("Tirages de la manche 1, dans l'ordre")]
        [SerializeField] private List<DrawKind> _firstRoundDraws = new() { DrawKind.Weapons, DrawKind.Defenses, DrawKind.Defenses };

        [Header("Manches suivantes")]
        [Tooltip("Nombre de tirages au début de chaque manche après la première")]
        [SerializeField, Range(0, 5)] private int _drawsPerRound = 2;
        [Tooltip("Manches dont la vague a un boss : leur phase de tirage en a plus (SCRUM-80)")]
        [SerializeField] private List<int> _bossRounds = new() { 10, 20 };
        [Tooltip("Nombre de tirages au début d'une manche de boss")]
        [SerializeField, Range(0, 5)] private int _bossRoundDraws = 3;
        [Tooltip("Sorte de cartes des tirages des manches suivantes")]
        [SerializeField] private DrawKind _laterRoundsKind = DrawKind.Any;

        private readonly Queue<DrawKind> _pendingDraws = new();
        private Coroutine _sequence;

        public bool IsDrawing => _sequence != null;
        public int PendingDrawCount => _pendingDraws.Count;

        private void OnEnable()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError($"{name} : DrawPhase a besoin d'un GameManager dans la scène", this);
                return;
            }
            GameManager.Instance.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null) GameManager.Instance.PhaseChanged -= OnPhaseChanged;
            StopSequence();
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            // Sortie de phase en plein enchaînement (raccourci F11, saut de manche) : les tirages restants sont abandonnés
            StopSequence();
            if (phase != GamePhase.DrawCard) return;

            PlanDraws(GameManager.Instance.CurrentRound);
            _sequence = StartCoroutine(RunDraws());
        }

        private void PlanDraws(int round)
        {
            _pendingDraws.Clear();
            if (round <= 1)
            {
                foreach (DrawKind kind in _firstRoundDraws) _pendingDraws.Enqueue(kind);
                return;
            }

            int count = _bossRounds.Contains(round) ? _bossRoundDraws : _drawsPerRound;
            for (int i = 0; i < count; i++) _pendingDraws.Enqueue(_laterRoundsKind);
        }

        private IEnumerator RunDraws()
        {
            // Une image d'attente : tous les abonnés de PhaseChanged ont réagi avant le premier tirage
            yield return null;

            while (_pendingDraws.Count > 0)
            {
                DrawKind kind = _pendingDraws.Dequeue();
                // Un tirage vide n'ouvre pas l'écran de choix : on passe au suivant
                if (Draw(kind).Count == 0)
                {
                    Debug.LogWarning($"[Tirage] Tirage {kind} sauté : aucune carte disponible", this);
                    continue;
                }

                // L'écran se ferme au choix d'une carte. Ce choix peut rouvrir aussitôt l'écran avec les variations
                // de la baguette (WandVariationDraw, sur le même CardPicked) : on attend aussi ce choix-là.
                // Vérifié une image plus tard, pour que tous les abonnés de CardPicked aient réagi.
                do yield return null;
                while (_choiceScreen.IsOpen);
            }

            _sequence = null;
            GameManager.Instance.EndDrawing();
        }

        private IReadOnlyList<CardData> Draw(DrawKind kind) => kind switch
        {
            DrawKind.Weapons => _drawer.Draw<WeaponCardData>(),
            DrawKind.Defenses => _drawer.Draw<BuildingCardData>(),
            _ => _drawer.Draw()
        };

        private void StopSequence()
        {
            if (_sequence != null) StopCoroutine(_sequence);
            _sequence = null;
            _pendingDraws.Clear();
        }

        [ContextMenu("Test : afficher les tirages prévus")]
        private void LogPlannedDraws()
        {
            Debug.Log($"[Tirage] Manche 1 : {string.Join(", ", _firstRoundDraws)}. " +
                      $"Manches suivantes : {_drawsPerRound} tirage(s) {_laterRoundsKind}, {_bossRoundDraws} aux manches de boss ({string.Join(", ", _bossRounds)}). " +
                      $"En cours : {IsDrawing}, tirages restants : {PendingDrawCount}");
        }
    }
}
