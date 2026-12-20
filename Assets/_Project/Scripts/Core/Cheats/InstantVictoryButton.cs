using UnityEngine;
using UnityEngine.UI;

namespace _Project.Scripts.Core.Cheats
{
    // Bouton invisible (Image transparente) : victoire immédiate avec le score actuel, même depuis le menu pause.
    public class InstantVictoryButton : MonoBehaviour
    {
        [Tooltip("Bouton invisible qui déclenche la victoire")]
        [SerializeField] private Button _button;

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        private void OnClicked()
        {
            GameManager gameManager = GameManager.Instance;

            if (gameManager == null)
            {
                return;
            }

            // En pause, SetPaused ne fait plus rien après la fin de partie : on reprend d'abord pour fermer le menu
            gameManager.SetPaused(false);
            gameManager.TriggerVictory();
        }
    }
}
