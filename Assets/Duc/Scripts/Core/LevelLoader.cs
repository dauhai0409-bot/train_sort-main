using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using System;
using System.Collections;
using System.Text;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Duc;

namespace TrainSort.Core
{
    public class LevelLoader : MonoBehaviour
    {
        [Header("Level Database")]
        [SerializeField] private bool autoLoadLevelsFromResources = true;
        [SerializeField] private string levelsResourceFolder = "Levels";
        [SerializeField] private LevelData[] levelDatabase;

        [Header("Current Level")]
        [SerializeField] private int currentLevelIndex = 0;

        [SerializeField] private RewardManager m_Reward;
        [SerializeField] private Button m_Reward_btn;
        [Header("Interactable Control")]
        [SerializeField] private PlayerInputController playerInputController;
        [SerializeField] private SceneTransition sceneTransition;

        private LevelData currentLevel;
        public LevelData CurrentLevel => currentLevel;

        #region PlayerPrefs Keys
        private const string KEY_LEVEL_COUNT = "LevelCount";
        private const int DEFAULT_LEVEL_COUNT = 0; // Level đầu tiên (index 0) luôn được unlock
        #endregion

        private void Awake()
        {
            EnsureLevelDatabase();
            LoadLevelFromProgress();
        }

        #region Save/Load Progress
        public void SaveLevelCount(int levelCount)
        {
            int clampedCount = Mathf.Max(levelCount, DEFAULT_LEVEL_COUNT);
            
            PlayerPrefs.SetInt(KEY_LEVEL_COUNT, clampedCount);
            PlayerPrefs.Save();
            
            Debug.Log($"[LevelLoader] Saved level count: {clampedCount}");
        }

        public int LoadLevelCount()
        {
            int savedCount = PlayerPrefs.GetInt(KEY_LEVEL_COUNT, DEFAULT_LEVEL_COUNT);
            int clampedCount = Mathf.Max(savedCount, DEFAULT_LEVEL_COUNT);
            
            Debug.Log($"[LevelLoader] Loaded level count: {clampedCount}");
            return clampedCount;
        }

        public void IncrementLevelCount()
        {
            int currentCount = LoadLevelCount();
            int nextCount = currentCount + 1;

            SaveLevelCount(nextCount);
            Debug.Log($"[LevelLoader] Level count incremented: {currentCount} -> {nextCount}");
        }

        private void LoadLevelFromProgress()
        {
            EnsureLevelDatabase();
            
            if (levelDatabase == null || levelDatabase.Length == 0)
            {
                Debug.LogWarning("[LevelLoader] Level database chưa được load, không thể load progress.");
                return;
            }

            int savedLevelCount = LoadLevelCount();
            
            int levelToLoad = Mathf.Max(savedLevelCount, 0);
            
            currentLevelIndex = levelToLoad;
            
            // Load level ngay lập tức nếu GameManager đã sẵn sàng, nếu không thì delay
            if (GameManager.Instance != null)
            {
                LoadLevel(levelToLoad);
            }
            else
            {
                StartCoroutine(DelayedLoadLevel(levelToLoad));
            }
        }

        private IEnumerator DelayedLoadLevel(int levelIndex)
        {
            // Đợi GameManager được khởi tạo
            while (GameManager.Instance == null)
            {
                yield return null;
            }
            
            // Luôn load level từ progress, ghi đè level từ Inspector nếu có
            LoadLevel(levelIndex);
        }

        public void ResetLevelCount()
        {
            SaveLevelCount(DEFAULT_LEVEL_COUNT);
        }
        #endregion

        public void LoadLevel(int levelIndex)
        {
            sceneTransition.transitionAnim.Play("Start_Transition", 0, 0f);;
            EnsureLevelDatabase();
            SetInteractable(true);
            if (levelDatabase == null || levelDatabase.Length == 0)
            {
                return;
            }

            if (levelIndex < 0)
            {
                return;
            }

            int mappedIndex = levelIndex;
            if (mappedIndex >= levelDatabase.Length)
            {
                if (levelDatabase.Length > 9)
                {
                    int loopLength = levelDatabase.Length - 9;
                    mappedIndex = 9 + ((levelIndex - levelDatabase.Length) % loopLength);
                }
                else
                {
                    mappedIndex = levelDatabase.Length - 1;
                }
            }

            currentLevelIndex = levelIndex;
            currentLevel = levelDatabase[mappedIndex];

            if (currentLevel == null)
            {
                return;
            }

            // Dọn dẹp train/node cũ trước khi load level mới
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetCurrentLevelState();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadLevel(currentLevel);
            }

            // Update MenuManager level texts
            if (MenuManager.Instance != null)
            {
                MenuManager.Instance.UpdateLevelTexts();
            }
        }

        public void RewardAndLoadNextLevel(int cooldown)
        {
            SetInteractable(false);

            if (m_Reward != null)
            {
                m_Reward.ResetAllCoins();
                m_Reward.ShowVictoryReward();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("coin_spend");
            }

            StartCoroutine(DelayToLoadNexLevel(cooldown));
        }

        IEnumerator DelayToLoadNexLevel(int cooldown)
        {
            yield return new WaitForSeconds(cooldown);
            sceneTransition.transitionAnim.SetTrigger("end");
            AudioManager.Instance.PlaySFX("mission_popup");
            yield return new WaitForSeconds(2f);
            LoadNextLevel();
            SetInteractable(true);
        }

        public void LoadNextLevel()
        {
            EnsureLevelDatabase();
            if (levelDatabase == null || levelDatabase.Length == 0)
            {
                return;
            }

            int nextIndex = currentLevelIndex + 1;
            LoadLevel(nextIndex);
        }

        public void LoadPreviousLevel()
        {
            EnsureLevelDatabase();
            int prevIndex = currentLevelIndex - 1;
            if (prevIndex < 0)
            {
                return;
            }

            LoadLevel(prevIndex);
        }

        public void ReloadCurrentLevel()
        {
            SaveLevelCount(currentLevelIndex);
            StartCoroutine(DelayToReloadCurrentLevel());
        }

        IEnumerator DelayToReloadCurrentLevel()
        {
            sceneTransition.transitionAnim.SetTrigger("end");
            yield return new WaitForSeconds(2f);
            LoadLevel(currentLevelIndex);
        }

        public int GetLevelCount()
        {
            return levelDatabase != null ? levelDatabase.Length : 0;
        }

        public int GetCurrentLevelIndex()
        {
            return currentLevelIndex;
        }

        private void SetInteractable(bool interactable)
        {
            if (playerInputController == null)
            {
                playerInputController = FindObjectOfType<PlayerInputController>();
            }

            if (playerInputController != null)
            {
                var input = playerInputController.GetComponent<PlayerInput>();
                if (input != null)
                {
                    input.enabled = interactable;
                }
            }

            if (m_Reward_btn != null)
            {
                m_Reward_btn.interactable = interactable;
            }
        }

        private void EnsureLevelDatabase()
        {
            if (!autoLoadLevelsFromResources)
            {
                return;
            }

            if (levelDatabase != null && levelDatabase.Length > 0)
            {
                return;
            }

            LoadLevelDatabaseFromResources();
        }

        private void LoadLevelDatabaseFromResources()
        {
            if (string.IsNullOrEmpty(levelsResourceFolder))
            {
                return;
            }

            LevelData[] loaded = Resources.LoadAll<LevelData>(levelsResourceFolder);
            if (loaded == null || loaded.Length == 0)
            {
                return;
            }

            Array.Sort(loaded, CompareLevelData);
            levelDatabase = loaded;
        }

        private int CompareLevelData(LevelData a, LevelData b)
        {
            if (a == b) return 0;
            if (a == null) return 1;
            if (b == null) return -1;

            int orderA = GetLevelOrderValue(a);
            int orderB = GetLevelOrderValue(b);

            int compareOrder = orderA.CompareTo(orderB);
            if (compareOrder != 0)
            {
                return compareOrder;
            }

            return string.Compare(a.name, b.name, StringComparison.Ordinal);
        }

        private int GetLevelOrderValue(LevelData data)
        {
            if (data == null)
            {
                return int.MaxValue;
            }

            if (TryExtractNumber(data.levelName, out int valueFromLevelName))
            {
                return valueFromLevelName;
            }

            if (TryExtractNumber(data.name, out int valueFromAssetName))
            {
                return valueFromAssetName;
            }

            return int.MaxValue - 1;
        }

        private bool TryExtractNumber(string source, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(source))
            {
                return false;
            }

            StringBuilder digitsBuilder = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (char.IsDigit(c))
                {
                    digitsBuilder.Append(c);
                }
            }

            if (digitsBuilder.Length == 0)
            {
                return false;
            }

            return int.TryParse(digitsBuilder.ToString(), out value);
        }
    }
}

