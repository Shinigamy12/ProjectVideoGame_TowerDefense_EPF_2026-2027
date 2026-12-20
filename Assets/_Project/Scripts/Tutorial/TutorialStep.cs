using System;
using UnityEngine;
using _Project.Scripts.Core;

namespace _Project.Scripts.Tutorial
{
    // Une étape du tutoriel : quand elle apparaît, ce qu'elle affiche et ce qui la termine
    [Serializable]
    public class TutorialStep
    {
        [Tooltip("Clé du texte dans la table de localisation UI")]
        public string MessageKey;

        public TutorialStepKind Kind = TutorialStepKind.Explanation;
        public TutorialMessagePosition Position = TutorialMessagePosition.Center;

        [Header("Quand l'afficher")]
        [Tooltip("Manche de l'étape (0 = n'importe laquelle). Une étape d'une manche passée est sautée")]
        [Min(0)] public int Round;

        [Tooltip("Coché : l'étape attend la phase choisie, et elle est sautée si cette phase est déjà finie")]
        public bool WaitForPhase;
        public GamePhase Phase = GamePhase.DrawCard;

        [Tooltip("Coché : l'étape attend que l'écran de choix des cartes soit ouvert")]
        public bool WaitForCardScreen;

        [Header("Ce qui la termine (étape Objectif)")]
        public TutorialGoal Goal = TutorialGoal.CardPicked;

        [Tooltip("Phase à atteindre, pour le but « ReachPhase »")]
        public GamePhase GoalPhase = GamePhase.WaveDefense;
    }
}
