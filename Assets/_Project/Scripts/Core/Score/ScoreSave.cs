using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Core.Score
{
    public static class ScoreSave
    {
        public const int MaxEntries = 5;
        private const string KeyPrefix = "Score.Best";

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

        public static int Submit(int score)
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

            scores.Insert(rank, score);
            if (scores.Count > MaxEntries)
            {
                scores.RemoveAt(scores.Count - 1);
            }

            for (int i = 0; i < scores.Count; i++)
            {
                PlayerPrefs.SetInt(KeyPrefix + i, scores[i]);
            }
            PlayerPrefs.Save();
            return rank;
        }

        public static void Clear()
        {
            for (int i = 0; i < MaxEntries; i++)
            {
                PlayerPrefs.DeleteKey(KeyPrefix + i);
            }
            PlayerPrefs.Save();
        }
    }
}