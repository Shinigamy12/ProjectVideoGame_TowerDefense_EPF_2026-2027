using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using _Project.Scripts.Core.Score;

namespace _Project.Scripts.UI
{
    // Tableau des meilleurs scores de l'écran titre, sur son panneau dans la scène MainMenu.
    // Lit ScoreSave à l'affichage (pas de partie en cours dans le menu) et quand la langue change (format des nombres).
    public class HighscoreBoard : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Texte du score de chaque ligne, du meilleur au moins bon (ScoreSave.MaxEntries lignes)")]
        [SerializeField] private TextMeshProUGUI[] _scoreTexts;

        [Tooltip("Lignes du tableau, cachées quand aucun score n'est enregistré")]
        [SerializeField] private GameObject _rows;

        [Tooltip("Message affiché quand aucun score n'est enregistré")]
        [SerializeField] private GameObject _emptyMessage;

        [Header("Réglages")]
        [Tooltip("Texte d'une place vide du tableau")]
        [SerializeField] private string _emptyEntry = "—";

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            Refresh();
        }

        public void Refresh()
        {
            List<int> scores = ScoreSave.GetBestScores();
            List<string> names = ScoreSave.GetBestNames();
            bool hasScores = scores.Count > 0;
            _rows.SetActive(hasScores);
            _emptyMessage.SetActive(!hasScores);

            // Séparateur des milliers de la langue choisie : 12 345 en français, 12,345 en anglais
            CultureInfo culture = LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.CultureInfo
                : CultureInfo.CurrentCulture;
            for (int i = 0; i < _scoreTexts.Length; i++)
            {
                _scoreTexts[i].text = i < scores.Count ? FormatEntry(names[i], scores[i].ToString("N0", culture)) : _emptyEntry;
            }
        }

        // Nom à gauche en plus petit, score à droite, sur la même ligne (line-height 0 : la seconde ligne remonte sur la première).
        // noparse : un nom avec des chevrons ne devient pas une balise.
        private static string FormatEntry(string playerName, string score)
        {
            if (string.IsNullOrEmpty(playerName))
            {
                return score;
            }

            return $"<align=left><size=70%><noparse>{playerName}</noparse></size><line-height=0>\n</line-height><align=right>{score}";
        }
    }
}
