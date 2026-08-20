using UnityEngine;
using System;
using UnityEngine.UI;

namespace TrainSort.Core
{
    public class CoinManager : MonoBehaviour
    {
        #region Singleton
        private static CoinManager instance;
        public static CoinManager Instance => instance;
        #endregion

        #region Constants
        private const string COIN_PREFS_KEY = "PlayerCoins";
        private const int DEFAULT_COIN_AMOUNT = 100;
        #endregion

        #region Events
        public event Action<int> OnCoinChanged;
        public event Action<int> OnCoinAdded;
        public event Action<int> OnCoinSpent;
        #endregion

        #region UI References
        [Header("UI References")]
        [SerializeField] private Text coinText;
        #endregion

        #region Private Fields
        private int currentCoins;
        private string lastCoinString = string.Empty;
        #endregion

        #region Properties
        public int CurrentCoins
        {
            get => currentCoins;
            private set
            {
                if (currentCoins != value)
                {
                    currentCoins = value;
                    SaveCoins();
                    UpdateCoinText();
                    OnCoinChanged?.Invoke(currentCoins);
                }
            }
        }
        #endregion

        #region Initialization
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                // DontDestroyOnLoad(gameObject);
                LoadCoins();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            UpdateCoinText();
        }
        #endregion

        #region Public Methods
        public void AddCoins(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentCoins += amount;
            OnCoinAdded?.Invoke(amount);
        }

        public bool SpendCoins(int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            if (CurrentCoins < amount)
            {
                return false;
            }

            CurrentCoins -= amount;
            OnCoinSpent?.Invoke(amount);

            // // Play coin spend sound on successful spend only
            // if (AudioManager.Instance != null)
            // {
            //     AudioManager.Instance.PlaySFX("coin_spend");
            // }
            return true;
        }

        public bool HasEnoughCoins(int amount)
        {
            return CurrentCoins >= amount;
        }

        public void SetCoins(int amount)
        {
            if (amount < 0)
            {
                Debug.LogWarning($"[CoinManager] Số coin không thể âm. Giá trị nhận được: {amount}");
                amount = 0;
            }

            CurrentCoins = amount;
            Debug.Log($"[CoinManager] Đã đặt coin về: {CurrentCoins}");
        }

        public void ResetCoins()
        {
            SetCoins(DEFAULT_COIN_AMOUNT);
        }
        #endregion

        #region Save/Load
        private void SaveCoins()
        {
            PlayerPrefs.SetInt(COIN_PREFS_KEY, currentCoins);
            PlayerPrefs.Save();
        }

        private void LoadCoins()
        {
            if (PlayerPrefs.HasKey(COIN_PREFS_KEY))
            {
                currentCoins = PlayerPrefs.GetInt(COIN_PREFS_KEY, DEFAULT_COIN_AMOUNT);
            }
            else
            {
                currentCoins = DEFAULT_COIN_AMOUNT;
                SaveCoins();
            }

            Debug.Log($"[CoinManager] Đã load coin: {currentCoins}");
        }
        #endregion

        #region UI Update
        /// Cập nhật text hiển thị số coin
        /// </summary>
        private void UpdateCoinText()
        {
            if (coinText == null)
                return;

            string coinStr = currentCoins.ToString();

            if (coinStr != lastCoinString)
            {
                lastCoinString = coinStr;
                coinText.text = coinStr;
            }
        }

        public void SetCoinText(Text text)
        {
            coinText = text;
            UpdateCoinText();
        }
        #endregion

        #region Cleanup
        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
        #endregion
    }
}

