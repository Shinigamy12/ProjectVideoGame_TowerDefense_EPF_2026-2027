using _Project.Scripts.Core.Score;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace _Project.Scripts.UI
{
    public class ScoreHud : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Texte du score de la partie")]
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Tooltip("Texte du meilleur score")]
        [SerializeField] private TextMeshProUGUI _highscoreText;

        [Header("Textes (table UI)")]
        [Tooltip("Texte du score, avec {0} à la place du nombre (clé hud.score)")]
        [SerializeField] private LocalizedString _scoreLabel;

        [Tooltip("Texte du record, avec {0} à la place du nombre (clé hud.highscore)")]
        [SerializeField] private LocalizedString _highscoreLabel;

        private ScoreManager _scoreManager;

        private void OnEnable()
        {
            _scoreManager = ScoreManager.Instance;
            if (_scoreManager == null)
            {
                Debug.LogError($"{name} : ScoreHud ne trouve pas de ScoreManager dans la scène", this);
                return;
            }

            UpdateArguments();
            _scoreLabel.StringChanged += OnScoreLabelChanged;
            _highscoreLabel.StringChanged += OnHighscoreLabelChanged;
            _scoreManager.ScoreChanged += OnScoreChanged;
        }

        private void OnDisable()
        {
            if (_scoreManager == null)
            {
                return;
            }

            _scoreLabel.StringChanged -= OnScoreLabelChanged;
            _highscoreLabel.StringChanged -= OnHighscoreLabelChanged;
            _scoreManager.ScoreChanged -= OnScoreChanged;
            _scoreManager = null;
        }

        private void OnScoreChanged(int score)
        {
            UpdateArguments();
            _scoreLabel.RefreshString();
            _highscoreLabel.RefreshString();
        }

        private void UpdateArguments()
        {
            _scoreLabel.Arguments = new object[] { _scoreManager.Score };
            _highscoreLabel.Arguments = new object[] { _scoreManager.Highscore };
        }

        private void OnScoreLabelChanged(string text)
        {
            if (_scoreText != null)
            {
                _scoreText.text = text;
            }
        }

        private void OnHighscoreLabelChanged(string text)
        {
            if (_highscoreText != null)
            {
                _highscoreText.text = text;
            }
        }
    }
}