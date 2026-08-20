using UnityEngine;
using UnityEngine.UI;
using System;

namespace TrainSort.Core
{
    public class BoostManager : MonoBehaviour
    {
        private const string KEY_FREEZE_COUNT = "FreezeCount";
        private const string KEY_HAMMER_COUNT = "HammerCount";
        private const string KEY_SHUFFLE_COUNT = "ShuffleCount";

        [Header("Initial Boost Counts")]
        [SerializeField] private int initialFreezeCount = 0;
        [SerializeField] private int initialHammerCount = 0;
        [SerializeField] private int initialShuffleCount = 0;

        [Header("Boost Purchase Settings")]
        [SerializeField] private int freezePurchasePrice = 100; // Giá mua freeze boost bằng coin
        [SerializeField] private int hammerPurchasePrice = 100; // Giá mua hammer boost bằng coin
        [SerializeField] private int shufflePurchasePrice = 100; // Giá mua shuffle boost bằng coin
        [SerializeField] private int boostPurchaseAmount = 1; // Số lượng boost được mua mỗi lần

        [Header("Boost Icon References")]
        [SerializeField] private Image[] boostIcons;

        [Header("Boost Button References")]
        [SerializeField] private Button freezeCountButton;
        [SerializeField] private Button hammerCountButton;
        [SerializeField] private Button shuffleCountButton;

        public event Action<int> OnFreezeCountChanged;
        public event Action<int> OnHammerCountChanged;
        public event Action<int> OnShuffleCountChanged;

        public int FreezeCount { get; private set; }
        public int HammerCount { get; private set; }
        public int ShuffleCount { get; private set; }

        private static BoostManager instance;
        public static BoostManager Instance => instance;

        private Color[] originalIconColors;
        private const int FREEZE_ICON_INDEX = 0;
        private const int HAMMER_ICON_INDEX = 1;
        private const int SHUFFLE_ICON_INDEX = 2;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                LoadBoosts();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            InitializeIconColors();

            if (!PlayerPrefs.HasKey(KEY_FREEZE_COUNT))
            {
                FreezeCount = initialFreezeCount;
                SaveFreezeCount();
                OnFreezeCountChanged?.Invoke(FreezeCount);
            }

            if (!PlayerPrefs.HasKey(KEY_HAMMER_COUNT))
            {
                HammerCount = initialHammerCount;
                SaveHammerCount();
                OnHammerCountChanged?.Invoke(HammerCount);
            }

            if (!PlayerPrefs.HasKey(KEY_SHUFFLE_COUNT))
            {
                ShuffleCount = initialShuffleCount;
                SaveShuffleCount();
                OnShuffleCountChanged?.Invoke(ShuffleCount);
            }

            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinChanged += OnCoinChanged;
            }

            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
        }

        private void OnCoinChanged(int newCoinAmount)
        {
            UpdateBoostButtonInteractable();
        }

        public void SetFreezeCount(int count)
        {
            FreezeCount = Mathf.Max(0, count);
            SaveFreezeCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnFreezeCountChanged?.Invoke(FreezeCount);
        }

        public void AddFreezeCount(int amount)
        {
            FreezeCount = Mathf.Max(0, FreezeCount + amount);
            SaveFreezeCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnFreezeCountChanged?.Invoke(FreezeCount);
        }

        public bool CanUseFreeze()
        {
            return FreezeCount > 0;
        }

        public bool UseFreeze()
        {
            if (!CanUseFreeze())
                return false;

            FreezeCount--;
            SaveFreezeCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnFreezeCountChanged?.Invoke(FreezeCount);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("freeze_activate");
            }

            return true;
        }

        public void SetHammerCount(int count)
        {
            HammerCount = Mathf.Max(0, count);
            SaveHammerCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnHammerCountChanged?.Invoke(HammerCount);
        }

        public void AddHammerCount(int amount)
        {
            HammerCount = Mathf.Max(0, HammerCount + amount);
            SaveHammerCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnHammerCountChanged?.Invoke(HammerCount);
        }

        public bool CanUseHammer()
        {
            return HammerCount > 0;
        }

        public bool UseHammer()
        {
            if (!CanUseHammer())
                return false;

            HammerCount--;
            SaveHammerCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnHammerCountChanged?.Invoke(HammerCount);

            return true;
        }

        public void SetShuffleCount(int count)
        {
            ShuffleCount = Mathf.Max(0, count);
            SaveShuffleCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnShuffleCountChanged?.Invoke(ShuffleCount);
        }

        public void AddShuffleCount(int amount)
        {
            ShuffleCount = Mathf.Max(0, ShuffleCount + amount);
            SaveShuffleCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnShuffleCountChanged?.Invoke(ShuffleCount);
        }

        public bool CanUseShuffle()
        {
            return ShuffleCount > 0;
        }

        public bool UseShuffle()
        {
            if (!CanUseShuffle())
                return false;

            ShuffleCount--;
            SaveShuffleCount();
            UpdateBoostIconColors();
            UpdateBoostButtonInteractable();
            OnShuffleCountChanged?.Invoke(ShuffleCount);

            return true;
        }

        private void SaveFreezeCount()
        {
            PlayerPrefs.SetInt(KEY_FREEZE_COUNT, FreezeCount);
            PlayerPrefs.Save();
        }

        private void SaveHammerCount()
        {
            PlayerPrefs.SetInt(KEY_HAMMER_COUNT, HammerCount);
            PlayerPrefs.Save();
        }

        private void SaveShuffleCount()
        {
            PlayerPrefs.SetInt(KEY_SHUFFLE_COUNT, ShuffleCount);
            PlayerPrefs.Save();
        }

        private void LoadFreezeCount()
        {
            if (PlayerPrefs.HasKey(KEY_FREEZE_COUNT))
            {
                FreezeCount = PlayerPrefs.GetInt(KEY_FREEZE_COUNT, initialFreezeCount);
            }
            else
            {
                FreezeCount = initialFreezeCount;
            }
            OnFreezeCountChanged?.Invoke(FreezeCount);
        }

        private void LoadHammerCount()
        {
            if (PlayerPrefs.HasKey(KEY_HAMMER_COUNT))
            {
                HammerCount = PlayerPrefs.GetInt(KEY_HAMMER_COUNT, initialHammerCount);
            }
            else
            {
                HammerCount = initialHammerCount;
            }
            OnHammerCountChanged?.Invoke(HammerCount);
        }

        private void LoadShuffleCount()
        {
            if (PlayerPrefs.HasKey(KEY_SHUFFLE_COUNT))
            {
                ShuffleCount = PlayerPrefs.GetInt(KEY_SHUFFLE_COUNT, initialShuffleCount);
            }
            else
            {
                ShuffleCount = initialShuffleCount;
            }
            OnShuffleCountChanged?.Invoke(ShuffleCount);
        }

        private void LoadBoosts()
        {
            LoadFreezeCount();
            LoadHammerCount();
            LoadShuffleCount();
        }

        private void InitializeIconColors()
        {
            if (boostIcons == null || boostIcons.Length == 0)
                return;

            originalIconColors = new Color[boostIcons.Length];

            for (int i = 0; i < boostIcons.Length; i++)
            {
                if (boostIcons[i] != null)
                {
                    originalIconColors[i] = boostIcons[i].color;
                }
            }
        }

        private void UpdateBoostIconColors()
        {
            if (boostIcons == null || boostIcons.Length == 0)
                return;

            if (boostIcons.Length > FREEZE_ICON_INDEX && boostIcons[FREEZE_ICON_INDEX] != null)
            {
                if (FreezeCount <= 0)
                {
                    boostIcons[FREEZE_ICON_INDEX].color = Color.grey;
                }
                else
                {
                    if (originalIconColors != null && originalIconColors.Length > FREEZE_ICON_INDEX)
                    {
                        boostIcons[FREEZE_ICON_INDEX].color = originalIconColors[FREEZE_ICON_INDEX];
                    }
                    else
                    {
                        boostIcons[FREEZE_ICON_INDEX].color = Color.white;
                    }
                }
            }

            if (boostIcons.Length > HAMMER_ICON_INDEX && boostIcons[HAMMER_ICON_INDEX] != null)
            {
                if (HammerCount <= 0)
                {
                    boostIcons[HAMMER_ICON_INDEX].color = Color.grey;
                }
                else
                {
                    if (originalIconColors != null && originalIconColors.Length > HAMMER_ICON_INDEX)
                    {
                        boostIcons[HAMMER_ICON_INDEX].color = originalIconColors[HAMMER_ICON_INDEX];
                    }
                    else
                    {
                        boostIcons[HAMMER_ICON_INDEX].color = Color.white;
                    }
                }
            }

            if (boostIcons.Length > SHUFFLE_ICON_INDEX && boostIcons[SHUFFLE_ICON_INDEX] != null)
            {
                if (ShuffleCount <= 0)
                {
                    boostIcons[SHUFFLE_ICON_INDEX].color = Color.grey;
                }
                else
                {
                    if (originalIconColors != null && originalIconColors.Length > SHUFFLE_ICON_INDEX)
                    {
                        boostIcons[SHUFFLE_ICON_INDEX].color = originalIconColors[SHUFFLE_ICON_INDEX];
                    }
                    else
                    {
                        boostIcons[SHUFFLE_ICON_INDEX].color = Color.white;
                    }
                }
            }
        }

        private void UpdateBoostButtonInteractable()
        {
            if (freezeCountButton != null)
            {
                freezeCountButton.interactable = true;
            }

            if (hammerCountButton != null)
            {
                hammerCountButton.interactable = true;
            }

            if (shuffleCountButton != null)
            {
                shuffleCountButton.interactable = true;
            }
        }

        public void OnBuyFreezeButtonClicked()
        {
            bool success = BuyFreezeWithCoin();
        }

        public void OnFreezeCountButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("button_click");
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.CheckAndShowBuyIceBoostPanel(FreezeCount);
            }
        }

        public void OnBuyHammerButtonClicked()
        {
            bool success = BuyHammerWithCoin();
        }

        public void OnHammerCountButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("button_click");
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.CheckAndShowBuyHammerBoostPanel(HammerCount);
            }
        }

        public void OnBuyShuffleButtonClicked()
        {
            bool success = BuyShuffleWithCoin();
        }

        public void OnShuffleCountButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("button_click");
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.CheckAndShowBuyShuffleBoostPanel(ShuffleCount);
            }
        }

        public bool BuyFreezeWithCoin()
        {
            if (FreezeCount > 0)
            {
                return false;
            }

            if (CoinManager.Instance == null)
            {
                return false;
            }

            int currentCoins = CoinManager.Instance.CurrentCoins;
            if (!CoinManager.Instance.HasEnoughCoins(freezePurchasePrice))
            {
                return false;
            }

            if (CoinManager.Instance.SpendCoins(freezePurchasePrice))
            {
                AddFreezeCount(boostPurchaseAmount);
                return true;
            }

            return false;
        }

        public bool BuyHammerWithCoin()
        {
            if (HammerCount > 0)
            {
                return false;
            }

            if (CoinManager.Instance == null)
            {
                return false;
            }

            int currentCoins = CoinManager.Instance.CurrentCoins;
            if (!CoinManager.Instance.HasEnoughCoins(hammerPurchasePrice))
            {
                return false;
            }

            if (CoinManager.Instance.SpendCoins(hammerPurchasePrice))
            {
                AddHammerCount(boostPurchaseAmount);
                return true;
            }

            return false;
        }

        public bool BuyShuffleWithCoin()
        {
            if (ShuffleCount > 0)
            {
                return false;
            }

            if (CoinManager.Instance == null)
            {
                return false;
            }

            if (!CoinManager.Instance.HasEnoughCoins(shufflePurchasePrice))
            {
                return false;
            }

            if (CoinManager.Instance.SpendCoins(shufflePurchasePrice))
            {
                AddShuffleCount(boostPurchaseAmount);
                return true;
            }

            return false;
        }

        public bool CanBuyFreeze()
        {
            if (FreezeCount > 0)
                return false;

            if (CoinManager.Instance == null)
                return false;

            return CoinManager.Instance.HasEnoughCoins(freezePurchasePrice);
        }

        public bool CanBuyHammer()
        {
            if (HammerCount > 0)
                return false;

            if (CoinManager.Instance == null)
                return false;

            return CoinManager.Instance.HasEnoughCoins(hammerPurchasePrice);
        }

        public bool CanBuyShuffle()
        {
            if (ShuffleCount > 0)
                return false;

            if (CoinManager.Instance == null)
                return false;

            return CoinManager.Instance.HasEnoughCoins(shufflePurchasePrice);
        }

        public int GetFreezePurchasePrice() => freezePurchasePrice;
        public int GetHammerPurchasePrice() => hammerPurchasePrice;
        public int GetShufflePurchasePrice() => shufflePurchasePrice;
        public int GetBoostPurchaseAmount() => boostPurchaseAmount;

        public void ResetAllBoosts()
        {
            SetFreezeCount(initialFreezeCount);
            SetHammerCount(initialHammerCount);
            SetShuffleCount(initialShuffleCount);
        }

        private void OnDestroy()
        {
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinChanged -= OnCoinChanged;
            }

            if (instance == this)
            {
                instance = null;
            }
        }
    }
}

