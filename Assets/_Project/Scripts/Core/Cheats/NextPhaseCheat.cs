using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Core.Cheats
{
    // Raccourci de test : passe à la phase suivante avec les appels normaux du GameManager (SCRUM-140)
    public class NextPhaseCheat : MonoBehaviour
    {
        [Tooltip("Touche de passage à la phase suivante (F11)")]
        [SerializeField] private InputActionReference _nextPhaseAction;

        private void OnEnable() => _nextPhaseAction.action.performed += OnNextPhasePerformed;

        private void OnDisable() => _nextPhaseAction.action.performed -= OnNextPhasePerformed;

        private void OnNextPhasePerformed(InputAction.CallbackContext context)
        {
            GameManager gameManager = GameManager.Instance;
            // Pendant un choix de carte, le jeu est figé : le choix reste obligatoire
            if (gameManager == null || gameManager.IsPaused || gameManager.IsGameplayFrozen) return;

            switch (gameManager.CurrentPhase)
            {
                case GamePhase.DrawCard:
                    gameManager.EndDrawing();
                    break;
                case GamePhase.PlacementDefense:
                    gameManager.StartWave();
                    break;
                // Les ennemis encore en vie restent sur le plateau
                case GamePhase.WaveDefense:
                    gameManager.EndWave();
                    break;
            }
        }
    }
}
