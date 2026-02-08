using System;
using System.Collections.Generic;
using UnityEngine;
using WordMatch.Data;

namespace WordMatch.Managers
{
    public enum GameMode
    {
        Normal,
        TimeRush
    }

    public enum GameState
    {
        Start,
        Playing,
        Win,
        Lose,
        Paused
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public event Action<GameState> OnStateChanged;
        public event Action<LevelData> OnLevelLoaded;
        public event Action<string> OnLevelCompleted; // Passes acknowledgment message
        public event Action<float> OnTimerUpdated;

        [SerializeField] private LevelData[] levels;
        private List<LevelData> filteredLevels = new List<LevelData>();
        private int currentLevelIndex = 0;
        private GameDifficulty currentDifficulty;
        private GameMode currentMode;
        private GameState currentState;
        private float timeRemaining;
        private float timeTaken;

        private readonly string[] acknowledgmentWords = { "Fabulous!", "Amazing!", "Beautiful!", "Excellent!", "Fantastic!" };

        public GameState CurrentState => currentState;
        public LevelData CurrentLevel => filteredLevels[currentLevelIndex];
        public GameDifficulty CurrentDifficulty => currentDifficulty;
        public GameMode CurrentMode => currentMode;
        public float TimeRemaining => timeRemaining;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                if (levels == null || levels.Length == 0)
                {
                    levels = Resources.LoadAll<LevelData>("");
                    Debug.Log($"Loaded {levels.Length} levels from Resources.");
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            ChangeState(GameState.Start);
        }

        public void ChangeState(GameState newState)
        {
            currentState = newState;
            OnStateChanged?.Invoke(currentState);

            if (newState == GameState.Playing)
            {
                LoadLevel(currentLevelIndex);
            }
        }

        public void StartGame(GameDifficulty difficulty, GameMode mode = GameMode.Normal)
        {
            currentDifficulty = difficulty;
            currentMode = mode;
            currentLevelIndex = 0;
            
            // Filter levels based on difficulty
            filteredLevels.Clear();
            foreach (var level in levels)
            {
                if (level.difficulty == currentDifficulty)
                {
                    filteredLevels.Add(level);
                }
            }

            if (filteredLevels.Count == 0)
            {
                Debug.LogError($"No levels found for difficulty: {difficulty}");
                return;
            }

            if (currentMode == GameMode.TimeRush)
            {
                timeTaken = 0;
                switch (currentDifficulty)
                {
                    case GameDifficulty.Easy: timeRemaining = 180f; break;
                    case GameDifficulty.Medium: timeRemaining = 120f; break;
                    case GameDifficulty.Hard: timeRemaining = 60f; break;
                }
            }

            ScoreManager.Instance.StartTrackingDifficulty();
            ChangeState(GameState.Playing);
        }

        private void Update()
        {
            if (currentState == GameState.Playing && currentMode == GameMode.TimeRush)
            {
                timeRemaining -= Time.deltaTime;
                timeTaken += Time.deltaTime;
                OnTimerUpdated?.Invoke(timeRemaining);

                if (timeRemaining <= 0)
                {
                    timeRemaining = 0;
                    ChangeState(GameState.Lose);
                }
            }
        }

        public void RestartLevel()
        {
            LoadLevel(currentLevelIndex);
            ChangeState(GameState.Playing);
        }

        public void NextLevel()
        {
            currentLevelIndex++;
            if (currentLevelIndex < filteredLevels.Count)
            {
                LoadLevel(currentLevelIndex);
                ChangeState(GameState.Playing);
            }
            else
            {
                ChangeState(GameState.Start);
            }
        }

        private void LoadLevel(int index)
        {
            if (filteredLevels != null && filteredLevels.Count > 0 && index < filteredLevels.Count)
            {
                Debug.Log($"Loading Level: {filteredLevels[index].name} (Difficulty: {currentDifficulty})");
                OnLevelLoaded?.Invoke(filteredLevels[index]);
            }
            else
            {
                Debug.LogError("No levels found for the current difficulty!");
            }
        }

        public void WinGame()
        {
            bool isLastLevel = currentLevelIndex >= filteredLevels.Count - 1;
            string message;

            if (isLastLevel)
            {
                string playerName = ScoreManager.Instance.GetPlayerName();
                if (currentMode == GameMode.TimeRush)
                {
                    ScoreManager.Instance.AddTimeScore(playerName, timeTaken);
                    message = $"{currentDifficulty} Levels Completed!\nTime: {FormatTime(timeTaken)}";
                }
                else
                {
                    int finalScore = ScoreManager.Instance.CalculateFinalScore();
                    bool isHighScore = ScoreManager.Instance.AddScore(playerName, finalScore);
                    string scoreMsg = isHighScore ? "\nNEW HIGH SCORE!" : "";
                    message = $"{currentDifficulty} Levels Completed!\nScore: {finalScore}{scoreMsg}";
                }
            }
            else
            {
                message = acknowledgmentWords[UnityEngine.Random.Range(0, acknowledgmentWords.Length)];
            }

            OnLevelCompleted?.Invoke(message);
        }

        private string FormatTime(float time)
        {
            int minutes = Mathf.FloorToInt(time / 60);
            int seconds = Mathf.FloorToInt(time % 60);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}
