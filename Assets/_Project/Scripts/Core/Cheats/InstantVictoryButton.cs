using UnityEngine;
using UnityEngine.UI;

namespace _Project.Scripts.Core.Cheats
{
    // Bouton du menu pause : victoire immédiate avec le score actuel. Visible dans l'éditeur hors mode Play (couleur de l'Image), invisible en jeu.
    public class InstantVictoryButton : MonoBehaviour
    {
        [Tooltip("Bouton invisible qui déclenche la victoire")]
        [SerializeField] private Button _button;

        [Tooltip("Image du bouton : sa couleur sert à le voir dans l'éditeur, elle devient transparente en jeu")]
        [SerializeField] private Image _image;

        private void Awake()
        {
            _image.color = Color.clear;
        }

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

            // SetPaused ne fait plus rien après la fin de partie : on reprend d'abord pour fermer le menu pause
            gameManager.SetPaused(false);
            gameManager.TriggerVictory();
        }
    }
}
