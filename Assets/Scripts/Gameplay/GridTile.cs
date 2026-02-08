using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordMatch.Gameplay
{
    public class GridTile : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI letterText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Color hiddenColor = Color.white;
        [SerializeField] private Color revealedColor = Color.green;

        private char correctLetter;
        private bool isRevealed = false;

        public bool IsRevealed => isRevealed;
        public char Letter => correctLetter;

        public void Setup(char letter)
        {
            correctLetter = letter;
            letterText.text = "";
            backgroundImage.color = hiddenColor;
            isRevealed = false;
        }

        public void Reveal()
        {
            if (isRevealed) return;
            isRevealed = true;
            letterText.text = correctLetter.ToString().ToUpper();
            backgroundImage.color = revealedColor;
            
            StartCoroutine(RevealAnimation());
        }

        private System.Collections.IEnumerator RevealAnimation()
        {
            float duration = 0.4f;
            Vector3 originalScale = Vector3.one;
            
            // Animation curve feel: Quick pop and bounce
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // Elastic out effect
                float bounce = Mathf.Sin(t * Mathf.PI * 1.5f) * Mathf.Exp(-t * 3) + 1;
                transform.localScale = originalScale * bounce;
                
                yield return null;
            }
            
            transform.localScale = originalScale;
        }
    }
}
