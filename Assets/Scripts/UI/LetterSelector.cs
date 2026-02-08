using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordMatch.Managers;
using WordMatch.Gameplay;
using WordMatch.Data;
using TMPro;
using System.Text;
using UnityEngine.InputSystem;

namespace WordMatch.UI
{
    public class LetterSelector : MonoBehaviour
    {
        [SerializeField] private GameObject letterPrefab;
        [SerializeField] private Transform wheelCenter;
        [SerializeField] private float wheelRadius = 150f;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private TextMeshProUGUI currentWordText;

        [SerializeField] private Color correctColor = Color.green;
        [SerializeField] private Color wrongColor = Color.red;
        [SerializeField] private float feedbackDuration = 0.5f;
        [SerializeField] private int pointsPerSegment = 10;
        [SerializeField] private float curveIntensity = 0.5f;

        private List<LetterButton> spawnedButtons = new List<LetterButton>();
        private List<LetterButton> selectedButtons = new List<LetterButton>();
        private StringBuilder currentWord = new StringBuilder();
        private bool isProcessingSelection = false;

        private void Start()
        {
            lineRenderer.useWorldSpace = false;
            lineRenderer.alignment = LineAlignment.TransformZ;
            lineRenderer.positionCount = 0;
            currentWordText.text = "";
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelLoaded += SetupWheel;
                if (GameManager.Instance.CurrentState == GameState.Playing)
                {
                    SetupWheel(GameManager.Instance.CurrentLevel);
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelLoaded -= SetupWheel;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing || isProcessingSelection)
            {
                return;
            }

            bool isPressed = Pointer.current != null && Pointer.current.press.isPressed;

            if (selectedButtons.Count > 0 && isPressed)
            {
                UpdateBezierLine();
            }
            else if (selectedButtons.Count > 0 && !isPressed)
            {
                FinishSelection();
            }
        }

        private void SetupWheel(LevelData levelData)
        {
            ClearWheel();
            string letters = levelData.letters;
            if (string.IsNullOrEmpty(letters)) return;
            
            int count = letters.Length;

            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2 / count;
                Vector3 pos = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * wheelRadius;
                
                GameObject go = Instantiate(letterPrefab, wheelCenter);
                go.transform.localPosition = pos;
                
                LetterButton btn = go.GetComponent<LetterButton>();
                btn.Setup(letters[i]);
                btn.OnSelect += HandleLetterSelect;
                spawnedButtons.Add(btn);
            }
        }

        private void ClearWheel()
        {
            foreach (var btn in spawnedButtons)
            {
                Destroy(btn.gameObject);
            }
            spawnedButtons.Clear();
            ResetSelection();
        }

        private void HandleLetterSelect(LetterButton btn)
        {
            if (btn.IsSelected)
            {
                // If it's the second to last button, we might want to "undo" the last selection
                if (selectedButtons.Count > 1 && selectedButtons[selectedButtons.Count - 2] == btn)
                {
                    selectedButtons[selectedButtons.Count - 1].Deselect();
                    selectedButtons.RemoveAt(selectedButtons.Count - 1);
                    currentWord.Remove(currentWord.Length - 1, 1);
                    UpdateWordDisplay();
                }
                return;
            }

            btn.Select();
            selectedButtons.Add(btn);
            currentWord.Append(btn.Letter);
            UpdateWordDisplay();
        }

        private void UpdateWordDisplay()
        {
            currentWordText.text = currentWord.ToString().ToUpper();
        }

        private void UpdateBezierLine()
        {
            List<Vector3> points = new List<Vector3>();
            RectTransform lineRect = lineRenderer.GetComponent<RectTransform>();
            
            // Force local space and reset Z to ensure it's on the Canvas plane
            lineRenderer.useWorldSpace = false;
            lineRenderer.transform.localPosition = new Vector3(lineRenderer.transform.localPosition.x, lineRenderer.transform.localPosition.y, 0);

            // Get the camera associated with the canvas
            Canvas canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;

            // Add points between selected buttons
            for (int i = 0; i < selectedButtons.Count - 1; i++)
            {
                // Convert world position of button to local position of LineRenderer
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, selectedButtons[i].transform.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    lineRect,
                    screenPos,
                    uiCamera,
                    out Vector2 startLocal
                );
                
                Vector2 nextScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, selectedButtons[i + 1].transform.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    lineRect,
                    nextScreenPos,
                    uiCamera,
                    out Vector2 endLocal
                );

                AddBezierSegment(points, new Vector3(startLocal.x, startLocal.y, 0), new Vector3(endLocal.x, endLocal.y, 0));
            }

            // Add segment to mouse/pointer position
            if (selectedButtons.Count > 0 && Pointer.current != null)
            {
                Vector2 lastButtonScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, selectedButtons[selectedButtons.Count - 1].transform.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    lineRect,
                    lastButtonScreenPos,
                    uiCamera,
                    out Vector2 startLocal
                );
                
                Vector2 pointerPos = Pointer.current.position.ReadValue();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    lineRect, 
                    pointerPos, 
                    uiCamera, 
                    out Vector2 endLocal
                );
                
                AddBezierSegment(points, new Vector3(startLocal.x, startLocal.y, 0), new Vector3(endLocal.x, endLocal.y, 0));
            }

            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPositions(points.ToArray());
            
            // Adjust width based on canvas scale to avoid massive lines
            // Use a more conservative width for UI
            float scaleFactor = (canvas != null && canvas.scaleFactor > 0) ? canvas.scaleFactor : 1f;
            float baseWidth = 15f; 
            
            lineRenderer.startWidth = baseWidth / scaleFactor;
            lineRenderer.endWidth = (baseWidth * 0.6f) / scaleFactor;
        }

        private void AddBezierSegment(List<Vector3> points, Vector3 start, Vector3 end)
        {
            // Calculate direction from the line's local space relative to the wheel center
            Vector3 localWheelCenter = lineRenderer.transform.InverseTransformPoint(wheelCenter.position);
            Vector3 midPoint = (start + end) / 2f;
            Vector3 direction = (midPoint - localWheelCenter).normalized;
            Vector3 controlPoint = midPoint + direction * (Vector3.Distance(start, end) * curveIntensity);

            for (int i = 0; i <= pointsPerSegment; i++)
            {
                float t = i / (float)pointsPerSegment;
                Vector3 point = Mathf.Pow(1 - t, 2) * start + 
                                2 * (1 - t) * t * controlPoint + 
                                Mathf.Pow(t, 2) * end;
                
                if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], point) > 0.01f)
                {
                    points.Add(point);
                }
            }
        }

        private void FinishSelection()
        {
            isProcessingSelection = true;
            string finalWord = currentWord.ToString();
            lineRenderer.positionCount = 0; // Clear the selection line immediately
            
            if (GridManager.Instance.CheckWord(finalWord))
            {
                StartCoroutine(ShowFeedback(correctColor));
            }
            else
            {
                StartCoroutine(ShowFeedback(wrongColor));
            }
        }

        private System.Collections.IEnumerator ShowFeedback(Color color)
        {
            currentWordText.color = color;
            
            bool isCorrect = color == correctColor;
            float elapsed = 0;
            Vector3 originalPos = currentWordText.transform.localPosition;
            Vector3 originalScale = Vector3.one;

            if (isCorrect)
            {
                // Pop effect for correct word
                while (elapsed < feedbackDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / feedbackDuration;
                    float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
                    currentWordText.transform.localScale = originalScale * scale;
                    yield return null;
                }
            }
            else
            {
                // Shake effect for wrong word
                while (elapsed < feedbackDuration)
                {
                    elapsed += Time.deltaTime;
                    float strength = 10f * (1f - (elapsed / feedbackDuration));
                    currentWordText.transform.localPosition = originalPos + (Vector3)(Random.insideUnitCircle * strength);
                    yield return null;
                }
            }

            currentWordText.transform.localPosition = originalPos;
            currentWordText.transform.localScale = originalScale;
            currentWordText.color = Color.white;
            ResetSelection();
        }

        private void ResetSelection()
        {
            foreach (var btn in selectedButtons)
            {
                btn.Deselect();
            }
            selectedButtons.Clear();
            currentWord.Clear();
            lineRenderer.positionCount = 0;
            currentWordText.text = "";
            currentWordText.color = Color.white;
            isProcessingSelection = false;
        }
    }
}
