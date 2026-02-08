using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

namespace WordMatch.UI
{
    public class LetterButton : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        public event Action<LetterButton> OnSelect;

        [SerializeField] private TextMeshProUGUI letterText;
        [SerializeField] private Image selectionImage;

        private char letter;
        private bool isSelected = false;

        public char Letter => letter;
        public bool IsSelected => isSelected;

        public void Setup(char letter)
        {
            this.letter = letter;
            letterText.text = letter.ToString().ToUpper();
            Deselect();
        }

        public void Select()
        {
            if (isSelected) return;
            isSelected = true;
            selectionImage.enabled = true;
            Managers.AudioManager.Instance?.PlayClickSound();
            StopAllCoroutines();
            StartCoroutine(AnimateScale(1.2f));
        }

        public void Deselect()
        {
            isSelected = false;
            selectionImage.enabled = false;
            StopAllCoroutines();
            StartCoroutine(AnimateScale(1.0f));
        }

        private System.Collections.IEnumerator AnimateScale(float targetScale)
        {
            float duration = 0.15f;
            Vector3 startScale = transform.localScale;
            Vector3 target = Vector3.one * targetScale;
            float elapsed = 0;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(startScale, target, elapsed / duration);
                yield return null;
            }
            transform.localScale = target;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnSelect?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // The new input system way to check if the pointer is currently pressed
            if (eventData.pointerPress != null || eventData.dragging)
            {
                OnSelect?.Invoke(this);
            }
        }
    }
}
