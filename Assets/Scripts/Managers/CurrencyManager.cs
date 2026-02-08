using System;
using UnityEngine;

namespace WordMatch.Managers
{
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; private set; }

        public event Action<int> OnCurrencyChanged;

        private const string COINS_KEY = "PlayerCoins";
        private int currentCoins;

        public int CurrentCoins => currentCoins;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                LoadCurrency();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void LoadCurrency()
        {
            currentCoins = PlayerPrefs.GetInt(COINS_KEY, 100); // Start with 100 coins
            OnCurrencyChanged?.Invoke(currentCoins);
        }

        public void AddCoins(int amount)
        {
            currentCoins += amount;
            PlayerPrefs.SetInt(COINS_KEY, currentCoins);
            OnCurrencyChanged?.Invoke(currentCoins);
        }

        public bool SpendCoins(int amount)
        {
            if (currentCoins >= amount)
            {
                currentCoins -= amount;
                PlayerPrefs.SetInt(COINS_KEY, currentCoins);
                OnCurrencyChanged?.Invoke(currentCoins);
                return true;
            }
            return false;
        }
    }
}
