using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace WordMatch.Managers
{
    [System.Serializable]
    public class ScoreEntry
    {
        public string playerName;
        public int score;
        public float time; // Used for Time Rush
    }

    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private const string LEADERBOARD_KEY = "LocalLeaderboard";
        private const string TIMERUSH_LEADERBOARD_KEY = "TimeRushLeaderboard";
        private const int MAX_ENTRIES = 10;

        private string currentPlayerName;
        private float difficultyStartTime;
        private int hintsUsedInDifficulty;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void SetPlayerName(string name)
        {
            currentPlayerName = name;
        }

        public string GetPlayerName() => currentPlayerName;

        public void StartTrackingDifficulty()
        {
            difficultyStartTime = Time.time;
            hintsUsedInDifficulty = 0;
        }

        public void RegisterHintUsed()
        {
            hintsUsedInDifficulty++;
        }

        public int CalculateFinalScore()
        {
            float totalTime = Time.time - difficultyStartTime;
            
            // Base score for completing a difficulty
            int baseScore = 5000;
            
            // Deduct 10 points per second
            int timePenalty = Mathf.FloorToInt(totalTime * 10);
            
            // Deduct 100 points per hint
            int hintPenalty = hintsUsedInDifficulty * 100;
            
            int finalScore = Mathf.Max(0, baseScore - timePenalty - hintPenalty);
            return finalScore;
        }

        public bool AddScore(string name, int score)
        {
            List<ScoreEntry> scores = GetScores();
            bool isHighScore = scores.Count == 0 || score > scores[0].score;
            
            scores.Add(new ScoreEntry { playerName = name, score = score });
            
            // Sort by score descending and take top MAX_ENTRIES
            scores = scores.OrderByDescending(s => s.score).Take(MAX_ENTRIES).ToList();
            
            SaveScores(scores);
            return isHighScore;
        }

        public List<ScoreEntry> GetScores()
        {
            return GetScoresFromKey(LEADERBOARD_KEY);
        }

        public List<ScoreEntry> GetTimeScores()
        {
            return GetScoresFromKey(TIMERUSH_LEADERBOARD_KEY);
        }

        private List<ScoreEntry> GetScoresFromKey(string key)
        {
            string json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json))
            {
                return new List<ScoreEntry>();
            }
            
            LeaderboardWrapper wrapper = JsonUtility.FromJson<LeaderboardWrapper>(json);
            return wrapper.scores;
        }

        public void AddTimeScore(string name, float time)
        {
            List<ScoreEntry> scores = GetTimeScores();
            scores.Add(new ScoreEntry { playerName = name, time = time });
            
            // Sort by time ascending and take top MAX_ENTRIES
            scores = scores.OrderBy(s => s.time).Take(MAX_ENTRIES).ToList();
            
            SaveScores(scores, TIMERUSH_LEADERBOARD_KEY);
        }

        private void SaveScores(List<ScoreEntry> scores, string key = LEADERBOARD_KEY)
        {
            LeaderboardWrapper wrapper = new LeaderboardWrapper { scores = scores };
            string json = JsonUtility.ToJson(wrapper);
            PlayerPrefs.SetString(key, json);
        }

        [System.Serializable]
        private class LeaderboardWrapper
        {
            public List<ScoreEntry> scores;
        }
    }
}
