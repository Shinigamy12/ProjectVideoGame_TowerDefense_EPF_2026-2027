using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Core.Score
{
    public static class ScoreSave
    {
        public const int MaxEntries = 5;
        private const string KeyPrefix = "Score.Best";
        private const string NameKeyPrefix = "Score.Name";
        private const string LastNameKey = "Score.LastName";

        // Rang du score qui vient d'entrer dans le tableau (0 = meilleur), pour que l'écran de fin demande le nom
        public static event Action<int> Submitted;

        // Dernier nom saisi, proposé à la partie suivante
        public static string LastName => PlayerPrefs.GetString(LastNameKey, "");

        public static int Highscore => PlayerPrefs.GetInt(KeyPrefix + 0, 0);

        public static List<int> GetBestScores()
        {
            var scores = new List<int>();
            for (int i = 0; i < MaxEntries; i++)
            {
                string key = KeyPrefix + i;
                if (PlayerPrefs.HasKey(key))
                {
                    scores.Add(PlayerPrefs.GetInt(key));
                }
            }
            return scores;
        }

        // Noms dans le même ordre que GetBestScores ; "" pour un score sans nom
        public static List<string> GetBestNames()
        {
            var names = new List<string>();
            int count = GetBestScores().Count;
            for (int i = 0; i < count; i++)
            {
                names.Add(PlayerPrefs.GetString(NameKeyPrefix + i, ""));
            }
            return names;
        }

        public static int Submit(int score, string playerName = "")
        {
            List<int> scores = GetBestScores();
            int rank = scores.FindIndex(best => score > best);
            if (rank < 0)
            {
                rank = scores.Count;
            }

            if (rank >= MaxEntries)
            {
                return -1;
            }

            List<string> names = GetBestNames();
            scores.Insert(rank, score);
            names.Insert(rank, playerName);
            if (scores.Count > MaxEntries)
            {
                scores.RemoveAt(scores.Count - 1);
                names.RemoveAt(names.Count - 1);
            }

            for (int i = 0; i < scores.Count; i++)
            {
                PlayerPrefs.SetInt(KeyPrefix + i, scores[i]);
                PlayerPrefs.SetString(NameKeyPrefix + i, names[i]);
            }
            PlayerPrefs.Save();
            Submitted?.Invoke(rank);
            return rank;
        }

        public static void SetName(int rank, string playerName)
        {
            if (rank < 0 || rank >= GetBestScores().Count)
            {
                return;
            }

            playerName = playerName.Trim();
            PlayerPrefs.SetString(NameKeyPrefix + rank, playerName);
            if (playerName.Length > 0)
            {
                PlayerPrefs.SetString(LastNameKey, playerName);
            }
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            for (int i = 0; i < MaxEntries; i++)
            {
                PlayerPrefs.DeleteKey(KeyPrefix + i);
                PlayerPrefs.DeleteKey(NameKeyPrefix + i);
            }
            PlayerPrefs.Save();
        }
    }
}