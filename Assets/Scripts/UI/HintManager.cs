using UnityEngine;
using WordMatch.Managers;
using WordMatch.Gameplay;

namespace WordMatch.UI
{
    public class HintManager : MonoBehaviour
    {
        public void UseHint()
        {
            AudioManager.Instance?.PlayClickSound();
            GridManager.Instance.RevealRandomLetter();
            ScoreManager.Instance.RegisterHintUsed();
        }
        
        public void UseFirePowerUp()
        {
            AudioManager.Instance?.PlayClickSound();
            for (int i = 0; i < 3; i++)
            {
                GridManager.Instance.RevealRandomLetter();
                ScoreManager.Instance.RegisterHintUsed();
            }
        }
    }
}
