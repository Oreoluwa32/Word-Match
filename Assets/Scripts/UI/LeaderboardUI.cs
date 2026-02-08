using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WordMatch.Managers;

namespace WordMatch.UI
{
    public class LeaderboardUI : MonoBehaviour
    {
        [SerializeField] private GameObject entryPrefab;
        [SerializeField] private Transform container;

        private GameMode currentViewMode = GameMode.Normal;

        public void RefreshDisplay()
        {
            // Clear existing
            foreach (Transform child in container)
            {
                Destroy(child.gameObject);
            }

            List<ScoreEntry> scores = currentViewMode == GameMode.Normal 
                ? ScoreManager.Instance.GetScores() 
                : ScoreManager.Instance.GetTimeScores();

            foreach (var entry in scores)
            {
                GameObject go = Instantiate(entryPrefab, container);
                TextMeshProUGUI text = go.GetComponentInChildren<TextMeshProUGUI>();
                if (currentViewMode == GameMode.Normal)
                {
                    text.text = $"{entry.playerName}: {entry.score}";
                }
                else
                {
                    text.text = $"{entry.playerName}: {FormatTime(entry.time)}";
                }
            }
        }

        public void SetViewMode(int modeIndex)
        {
            currentViewMode = (GameMode)modeIndex;
            RefreshDisplay();
        }

        private string FormatTime(float time)
        {
            int minutes = Mathf.FloorToInt(time / 60);
            int seconds = Mathf.FloorToInt(time % 60);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}
