using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using TMPro;
using System.Collections;
using UnityEngine.UI;

namespace TrainSort.Core
{
    public partial class UIManager : MonoBehaviour
    {
        private static UIManager instance;
        public static UIManager Instance => instance;

        [Header("UI References - Level Info")]
        [SerializeField] private Text levelNameText;
        [SerializeField] private TextMeshProUGUI trainCountText;
        [SerializeField] private TextMeshProUGUI maxTrainCountText;
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private Image timeFillImage;
        [SerializeField] private Slider timeFreezeSlider;
        [SerializeField] private GameObject freezePanel;
        [SerializeField] private GameObject freezePanelBackground;
        [SerializeField] private TextMeshProUGUI freezeCountText;
        [SerializeField] private TextMeshProUGUI hammerCountText;
        [SerializeField] private TextMeshProUGUI shuffleCountText;

        [Header("UI References - Game Panels")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject winPanelBackground;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private GameObject losePanelBackground;
        [SerializeField] private GameObject keepPlayingPanel;
        [SerializeField] private GameObject keepPlayingPanelBackground;
        [SerializeField] private GameObject missionPopupPanel;
        [SerializeField] private GameObject missionPopupBackground;
        [SerializeField] private GameObject buyIceBoostPanel;
        [SerializeField] private GameObject buyIceBoostBackground;
        [SerializeField] private GameObject buyHammerBoostPanel;
        [SerializeField] private GameObject buyHammerBoostBackground;
        [SerializeField] private GameObject buyShuffleBoostPanel;
        [SerializeField] private GameObject buyShuffleBoostBackground;

        [Header("UI References - Warning Popups")]
        [SerializeField] private GameObject warningPopup;

        [Header("Settings")]
        [SerializeField] private float updateInterval = 0.1f;
        [Header("Time Warning Settings")]
        [Tooltip("Ngưỡng thời gian (giây) sẽ phát cảnh báo âm thanh")]
        [SerializeField] private float timeWarningThreshold = 10f;
        [Tooltip("Khoảng lặp lại âm cảnh báo (giây)")]
        [SerializeField] private float timeWarningInterval = 1f;

        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private BoostManager boostManager;
        [SerializeField] private TrainGrid trainGrid;
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private EffectManager effectManager;
        [SerializeField] private CoinManager coinManager;

        [Header("Keep Playing Settings")]
        [SerializeField] private int coinCostForTime = 50;
        [SerializeField] private float additionalTimeAmount = 30f;

        private float lastUpdateTime;
        private int currentTrainCount = 0;
        [SerializeField] private int maxTrainCount = 0;
        private bool gameEnded = false;
        private bool keepPlayingPanelShown = false;

        private bool missionPopupQueued = false;
        private bool missionPopupShowing = false;

        private bool timeWarningPlayed = false;
        private Coroutine timeWarningCoroutine;

        private string lastLevelName = string.Empty;
        private string lastTimeString = string.Empty;
        private string lastTrainCountString = string.Empty;
        private string lastMaxTrainCountString = string.Empty;
        private string lastFreezeCountString = string.Empty;
        private string lastHammerCountString = string.Empty;
        private string lastShuffleCountString = string.Empty;

        #region Initialization
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }

            CacheReferences();
        }

        private void CacheReferences()
        {
            if (gameManager == null)
                gameManager = GameManager.Instance;

            if (timeManager == null)
                timeManager = TimeManager.Instance;

            if (boostManager == null)
                boostManager = BoostManager.Instance;

            if (trainGrid == null)
                trainGrid = FindObjectOfType<TrainGrid>();

            if (levelLoader == null)
                levelLoader = FindObjectOfType<LevelLoader>();

            if (effectManager == null)
                effectManager = EffectManager.Instance;

            if (coinManager == null)
                coinManager = CoinManager.Instance;

        }

        private void Start()
        {
            SubscribeToEvents();
            InitializePanels();
            InitializeGameState();
            QueueMissionPopup(); 
            StartCoroutine(DelayedUpdateUI());
        }

        private void SubscribeToEvents()
        {
            if (timeManager != null)
            {
                timeManager.OnTimeChanged += OnTimeChanged;
                timeManager.OnTimeUp += OnTimeUp;
                timeManager.OnTimeFreezeChanged += OnTimeFreezeChanged;
            }

            if (boostManager != null)
            {
                boostManager.OnFreezeCountChanged += OnFreezeCountChanged;
                boostManager.OnHammerCountChanged += OnHammerCountChanged;
                boostManager.OnShuffleCountChanged += OnShuffleCountChanged;
            }
        }

        private void InitializePanels()
        {
            InitializePanel(winPanel, winPanelBackground);
            InitializePanel(losePanel, losePanelBackground);
            InitializePanel(missionPopupPanel, missionPopupBackground);
            InitializePanel(keepPlayingPanel, keepPlayingPanelBackground);

            if (timeFreezeSlider != null)
                timeFreezeSlider.gameObject.SetActive(false);

            if (freezePanel != null)
                freezePanel.SetActive(false);

            if (freezePanelBackground != null)
                freezePanelBackground.SetActive(false);
        }

        private void InitializeGameState()
        {
            gameEnded = false;
            currentTrainCount = 0;
            lastTrainCountString = string.Empty;

            UpdateLevelName();

            if (boostManager != null)
            {
                UpdateFreezeCountDisplay(boostManager.FreezeCount);
                UpdateHammerCountDisplay(boostManager.HammerCount);
                UpdateShuffleCountDisplay(boostManager.ShuffleCount);
            }
        }

        private IEnumerator DelayedUpdateUI()
        {
            yield return null;
            UpdateAllUI();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();

            if (instance == this)
                instance = null;
        }

        private void UnsubscribeFromEvents()
        {
            if (timeManager != null)
            {
                timeManager.OnTimeChanged -= OnTimeChanged;
                timeManager.OnTimeUp -= OnTimeUp;
                timeManager.OnTimeFreezeChanged -= OnTimeFreezeChanged;
            }

            if (boostManager != null)
            {
                boostManager.OnFreezeCountChanged -= OnFreezeCountChanged;
                boostManager.OnHammerCountChanged -= OnHammerCountChanged;
                boostManager.OnShuffleCountChanged -= OnShuffleCountChanged;
            }
        }
        #endregion

        #region Update Loop
        private void Update()
        {
            if (updateInterval > 0f)
            {
                if (Time.time - lastUpdateTime < updateInterval)
                    return;

                lastUpdateTime = Time.time;
            }

            UpdateTrainCount();
        }
        #endregion

        #region Public API
        public void UpdateLevelName()
        {
            string levelName = "-";

            if (gameManager != null && gameManager.CurrentLevelData != null)
            {
                int levelNumber = GetLevelNumber(gameManager.CurrentLevelData);
                levelName = "LEVEL " + levelNumber.ToString();

                // count placements excluding Rock trains
                maxTrainCount = 0;
                var placements = gameManager.CurrentLevelData.trainPlacements;
                if (placements != null)
                {
                    for (int i = 0; i < placements.Count; i++)
                    {
                        var p = placements[i];
                        if (p != null && p.specialType != TrainSort.Train.SpecialTrains.TrainSpecialType.Rock)
                            maxTrainCount++;
                    }
                }

                ResetGameState();
            }

            if (levelName != lastLevelName)
            {
                lastLevelName = levelName;
                SetText(levelNameText, levelName);
            }
        }

        public void ShowMissionPopup()
        {
            missionPopupQueued = false;
            missionPopupShowing = true;
            SetTrainGridContentActive(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("mission_popup");
            }

            if (missionPopupPanel != null && effectManager != null)
            {
                effectManager.ShowMissionPopup(missionPopupPanel, missionPopupBackground);
            }

            StartCoroutine(WaitMissionPopupHidden());
        }

        public void QueueMissionPopup()
        {
            if (missionPopupQueued)
                return;

            missionPopupQueued = true;
            StartCoroutine(ShowMissionPopupWhenReady());
        }

        public void OnTrainEnteredTunnel(int count = 1)
        {
            if (count <= 0)
                return;

            currentTrainCount = Mathf.Clamp(currentTrainCount + count, 0, maxTrainCount);
            UpdateTrainCount();
        }

        public void UpdateAllUI()
        {
            UpdateLevelName();
            UpdateTrainCount();
            UpdateTimeDisplay();
        }

        public void ResetGameState()
        {
            gameEnded = false;
            keepPlayingPanelShown = false;
            currentTrainCount = 0;
            lastTrainCountString = string.Empty;
            missionPopupQueued = false;
            missionPopupShowing = false;

            ResetPanel(winPanel, winPanelBackground);
            ResetPanel(losePanel, losePanelBackground);
            ResetPanel(keepPlayingPanel, keepPlayingPanelBackground);
            
            if (freezePanel != null)
                freezePanel.SetActive(false);
            if (freezePanelBackground != null)
                freezePanelBackground.SetActive(false);

            UpdateTrainCount();
        }

        public void LoadNextLevel()
        {
            if (levelLoader != null)
            {
                levelLoader.LoadNextLevel();
            }
            else
            {
                LevelLoader foundLoader = FindObjectOfType<LevelLoader>();
                if (foundLoader != null)
                {
                    levelLoader = foundLoader;
                    levelLoader.LoadNextLevel();
                }
            }
        }

        public LevelData CurrentLevelData => gameManager != null ? gameManager.CurrentLevelData : null;

        public void ShowBombWarningPopup(bool show)
        {
            if (warningPopup != null)
            {
                warningPopup.SetActive(show);
            }
        }
        #endregion

        #region Helper Methods
        private void InitializePanel(GameObject panel, GameObject background = null)
        {
            if (panel != null)
            {
                panel.SetActive(false);
                if (panel.transform != null)
                    panel.transform.localScale = Vector3.zero;
            }

            if (background != null)
                background.SetActive(false);
        }

        private void ResetPanel(GameObject panel, GameObject background = null)
        {
            if (panel != null)
            {
                panel.SetActive(false);
                if (panel.transform != null)
                    panel.transform.localScale = Vector3.zero;
            }

            if (background != null)
                background.SetActive(false);
        }

        private int GetLevelNumber(LevelData levelData)
        {
            if (levelData == null)
                return 0;

            if (!string.IsNullOrEmpty(levelData.levelName))
            {
                var regex = new System.Text.RegularExpressions.Regex(@"\d+");
                var match = regex.Match(levelData.levelName);
                if (match.Success && int.TryParse(match.Value, out int number))
                    return number;
            }

            if (!string.IsNullOrEmpty(levelData.name))
            {
                var regex = new System.Text.RegularExpressions.Regex(@"\d+");
                var match = regex.Match(levelData.name);
                if (match.Success && int.TryParse(match.Value, out int number))
                    return number;
            }

            return 1;
        }

        private void SetText(TextMeshProUGUI textComponent, string text)
        {
            if (textComponent != null)
                textComponent.text = text;
        }

        private void SetText(Text textComponent, string text)
        {
            if (textComponent != null)
                textComponent.text = text;
        }

        private IEnumerator ShowMissionPopupWhenReady()
        {
            while (missionPopupPanel == null && missionPopupBackground == null)
            {
                yield return null;
            }

            yield return null;

            if (!missionPopupQueued)
                yield break;

            ShowMissionPopup();
        }

        private IEnumerator WaitMissionPopupHidden()
        {
            if (missionPopupPanel == null)
            {
                missionPopupShowing = false;
                SetTrainGridContentActive(true);
                yield break;
            }

            while (missionPopupPanel.activeInHierarchy)
            {
                yield return null;
            }

            missionPopupShowing = false;
            SetTrainGridContentActive(true);
        }

        private void SetTrainGridContentActive(bool isActive)
        {
            if (trainGrid != null)
            {
                trainGrid.SetContentActive(isActive);
            }
        }

        public void CheckAndShowBuyIceBoostPanel(int remainingIceCount)
        {
            if (remainingIceCount > 0)
                return;

            if (buyIceBoostPanel == null)
                return;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("panel_open");
            }

            if (effectManager != null)
            {
                effectManager.OpenPanelWithBackground(buyIceBoostPanel, buyIceBoostBackground);
            }
            else
            {
                buyIceBoostPanel.SetActive(true);
                if (buyIceBoostBackground != null)
                    buyIceBoostBackground.SetActive(true);
            }
        }

        public void BuyIceBoostWithCoin()
        {
            if (CoinManager.Instance == null || boostManager == null)
                return;

            int price = Mathf.Max(0, boostManager.GetFreezePurchasePrice());
            int amount = Mathf.Max(1, boostManager.GetBoostPurchaseAmount());

            if (!CoinManager.Instance.HasEnoughCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            if (!CoinManager.Instance.SpendCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            boostManager.AddFreezeCount(amount);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("boost_purchase");
            }

            if (buyIceBoostPanel != null)
            {
                if (effectManager != null)
                {
                    effectManager.ClosePanelWithBackground(buyIceBoostPanel, buyIceBoostBackground);
                }
                else
                {
                    buyIceBoostPanel.SetActive(false);
                    if (buyIceBoostBackground != null)
                        buyIceBoostBackground.SetActive(false);
                }
            }
        }

        public void CheckAndShowBuyHammerBoostPanel(int remainingHammerCount)
        {
            if (remainingHammerCount > 0)
                return;

            if (buyHammerBoostPanel == null)
                return;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("panel_open");
            }

            if (effectManager != null)
            {
                effectManager.OpenPanelWithBackground(buyHammerBoostPanel, buyHammerBoostBackground);
            }
            else
            {
                buyHammerBoostPanel.SetActive(true);
                if (buyHammerBoostBackground != null)
                    buyHammerBoostBackground.SetActive(true);
            }
        }

        public void BuyHammerBoostWithCoin()
        {
            if (CoinManager.Instance == null || boostManager == null)
                return;

            int price = Mathf.Max(0, boostManager.GetHammerPurchasePrice());
            int amount = Mathf.Max(1, boostManager.GetBoostPurchaseAmount());

            if (!CoinManager.Instance.HasEnoughCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            if (!CoinManager.Instance.SpendCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            boostManager.AddHammerCount(amount);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("boost_purchase");
            }

            if (buyHammerBoostPanel != null)
            {
                if (effectManager != null)
                {
                    effectManager.ClosePanelWithBackground(buyHammerBoostPanel, buyHammerBoostBackground);
                }
                else
                {
                    buyHammerBoostPanel.SetActive(false);
                    if (buyHammerBoostBackground != null)
                        buyHammerBoostBackground.SetActive(false);
                }
            }
        }

        public void CheckAndShowBuyShuffleBoostPanel(int remainingShuffleCount)
        {
            if (remainingShuffleCount > 0)
                return;

            if (buyShuffleBoostPanel == null)
                return;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("panel_open");
            }

            if (effectManager != null)
            {
                effectManager.OpenPanelWithBackground(buyShuffleBoostPanel, buyShuffleBoostBackground);
            }
            else
            {
                buyShuffleBoostPanel.SetActive(true);
                if (buyShuffleBoostBackground != null)
                    buyShuffleBoostBackground.SetActive(true);
            }
        }

        public void BuyShuffleBoostWithCoin()
        {
            if (CoinManager.Instance == null || boostManager == null)
                return;

            int price = Mathf.Max(0, boostManager.GetShufflePurchasePrice());
            int amount = Mathf.Max(1, boostManager.GetBoostPurchaseAmount());

            if (!CoinManager.Instance.HasEnoughCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            if (!CoinManager.Instance.SpendCoins(price))
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("boost_denied");
                }
                return;
            }

            boostManager.AddShuffleCount(amount);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("boost_purchase");
            }

            if (buyShuffleBoostPanel != null)
            {
                if (effectManager != null)
                {
                    effectManager.ClosePanelWithBackground(buyShuffleBoostPanel, buyShuffleBoostBackground);
                }
                else
                {
                    buyShuffleBoostPanel.SetActive(false);
                    if (buyShuffleBoostBackground != null)
                        buyShuffleBoostBackground.SetActive(false);
                }
            }
        }
        #endregion
    }
}
