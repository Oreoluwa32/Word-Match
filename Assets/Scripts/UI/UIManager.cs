using UnityEngine;
using WordMatch.Managers;

namespace WordMatch.UI
{
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject nameEntryPanel;
        [SerializeField] private GameObject difficultyPanel;
        [SerializeField] private GameObject gamePanel;
        [SerializeField] private GameObject leaderboardPanel;
        [SerializeField] private GameObject acknowledgmentOverlay;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMPro.TextMeshProUGUI acknowledgmentText;
        [SerializeField] private TMPro.TextMeshProUGUI timerText;
        [SerializeField] private TMPro.TextMeshProUGUI gameOverText;
        [SerializeField] private TMPro.TMP_InputField nameInputField;
        [SerializeField] private LeaderboardUI leaderboardUI;

        private GameMode selectedMode;

        [SerializeField] private float fadeDuration = 0.3f;
        [SerializeField] private float overlayDuration = 2.0f;
        private GameObject activePanel;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnLevelCompleted += ShowAcknowledgment;
                GameManager.Instance.OnTimerUpdated += UpdateTimerUI;
            }
            
            // Initial state: hide everything except start panel
            HideAllImmediate();
            ShowPanel(startPanel);
        }

        private void HideAllImmediate()
        {
            HidePanelImmediate(startPanel);
            if (nameEntryPanel != null) HidePanelImmediate(nameEntryPanel);
            HidePanelImmediate(difficultyPanel);
            HidePanelImmediate(gamePanel);
            if (leaderboardPanel != null) HidePanelImmediate(leaderboardPanel);
            if (acknowledgmentOverlay != null) HidePanelImmediate(acknowledgmentOverlay);
            if (gameOverPanel != null) HidePanelImmediate(gameOverPanel);
        }

        private void HidePanelImmediate(GameObject panel)
        {
            CanvasGroup cg = panel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 0;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }
            panel.SetActive(false);
        }

        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Start:
                    ShowPanel(startPanel);
                    if (timerText != null) timerText.gameObject.SetActive(false);
                    break;
                case GameState.Playing:
                    ShowPanel(gamePanel);
                    if (timerText != null) timerText.gameObject.SetActive(GameManager.Instance.CurrentMode == GameMode.TimeRush);
                    break;
                case GameState.Lose:
                    if (gameOverPanel != null)
                    {
                        if (gameOverText != null) gameOverText.text = "FAILED!";
                        ShowPanel(gameOverPanel);
                    }
                    break;
            }
        }

        private void UpdateTimerUI(float timeRemaining)
        {
            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(timeRemaining / 60);
                int seconds = Mathf.FloorToInt(timeRemaining % 60);
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }
        }

        private void ShowAcknowledgment(string message)
        {
            if (acknowledgmentOverlay != null && acknowledgmentText != null)
            {
                acknowledgmentText.text = message;
                StartCoroutine(HandleAcknowledgmentFlow());
            }
        }

        private System.Collections.IEnumerator HandleAcknowledgmentFlow()
        {
            // Show overlay
            yield return StartCoroutine(FadePanel(acknowledgmentOverlay, true));
            
            // Wait
            yield return new WaitForSeconds(overlayDuration);
            
            // Hide overlay
            yield return StartCoroutine(FadePanel(acknowledgmentOverlay, false));
            
            // Trigger next level transition
            GameManager.Instance.NextLevel();
        }

        private void ShowPanel(GameObject panelToShow)
        {
            if (activePanel == panelToShow) return;
            
            // Fade out the previous active panel
            if (activePanel != null)
            {
                StartCoroutine(FadePanel(activePanel, false));
            }
            else
            {
                // Safety: Hide all except target if none were active
                if (startPanel != panelToShow) StartCoroutine(FadePanel(startPanel, false));
                if (difficultyPanel != panelToShow) StartCoroutine(FadePanel(difficultyPanel, false));
                if (gamePanel != panelToShow) StartCoroutine(FadePanel(gamePanel, false));
            }

            // Fade in the target panel
            activePanel = panelToShow;
            StartCoroutine(FadePanel(panelToShow, true));
        }

        private System.Collections.IEnumerator FadePanel(GameObject panel, bool show)
        {
            CanvasGroup cg = panel.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                panel.SetActive(show);
                yield break;
            }

            if (show) panel.SetActive(true);

            float startAlpha = cg.alpha;
            float targetAlpha = show ? 1 : 0;
            float elapsed = 0;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            cg.alpha = targetAlpha;
            cg.interactable = show;
            cg.blocksRaycasts = show;
            
            if (!show) panel.SetActive(false);
        }

        public void OnPlayClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            selectedMode = GameMode.Normal;
            ProceedToNameEntry();
        }

        public void OnTimeRushClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            selectedMode = GameMode.TimeRush;
            ProceedToNameEntry();
        }

        private void ProceedToNameEntry()
        {
            if (nameEntryPanel != null)
            {
                ShowPanel(nameEntryPanel);
            }
            else
            {
                ShowPanel(difficultyPanel);
            }
        }

        public void OnNameSubmitted()
        {
            AudioManager.Instance?.PlayClickSound();
            string playerName = nameInputField != null ? nameInputField.text : "Player";
            if (string.IsNullOrEmpty(playerName)) playerName = "Player";
            
            ScoreManager.Instance.SetPlayerName(playerName);
            ShowPanel(difficultyPanel);
        }

        public void OnDifficultySelected(int difficultyIndex)
        {
            AudioManager.Instance?.PlayClickSound();
            GameManager.Instance.StartGame((WordMatch.Data.GameDifficulty)difficultyIndex, selectedMode);
        }

        public void OnRestartClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            GameManager.Instance.StartGame(GameManager.Instance.CurrentDifficulty, GameManager.Instance.CurrentMode);
        }

        public void OnNextLevelClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            GameManager.Instance.NextLevel();
        }

        public void OnHomeClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            GameManager.Instance.ChangeState(GameState.Start);
        }

        public void OnBackToStartClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            GameManager.Instance.ChangeState(GameState.Start);
        }

        public void OnLeaderboardClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            if (leaderboardPanel != null)
            {
                if (leaderboardUI != null) leaderboardUI.RefreshDisplay();
                ShowPanel(leaderboardPanel);
            }
        }

        public void OnCloseLeaderboardClicked()
        {
            AudioManager.Instance?.PlayClickSound();
            ShowPanel(startPanel);
        }
    }
}
