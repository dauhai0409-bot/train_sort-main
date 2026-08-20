using System.Collections.Generic;
using UnityEngine;
using TrainSort.Data;
using System.Collections;

namespace TrainSort.Core
{
    public class TutorialManager : MonoBehaviour
    {
        private static TutorialManager _instance;
        public static TutorialManager Instance => _instance;

        [System.Serializable]
        public class TutorialConfig
        {
            public string id;
            public List<GameObject> tutorialObjects = new List<GameObject>();
            public List<LevelData> targetLevelAssets = new List<LevelData>();
            public bool showOnce = true;
            public bool playSound = false; 
            [HideInInspector] public bool hasShown = false;
        }

        [Header("Tutorial Settings")]
        [SerializeField] private List<TutorialConfig> tutorials = new List<TutorialConfig>();
        private List<TutorialConfig> currentTutorials = new List<TutorialConfig>();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            HideAllTutorials();
        }

        public void ShowTutorialForLevel(int levelIndex)
        {
            ShowTutorialForLevelInternal(levelIndex, null);
        }

        public void ShowTutorialForLevel(LevelData levelData, int levelIndex = -1)
        {
            ShowTutorialForLevelInternal(levelIndex, levelData);
        }

        private void ShowTutorialForLevelInternal(int levelIndex, LevelData levelData)
        {
            if (tutorials == null || tutorials.Count == 0)
            {
                return;
            }

            HideCurrentTutorials();

            currentTutorials.Clear();
            bool anyTutorialShown = false;

            foreach (var tut in tutorials)
            {
                if (!HasTutorialObjects(tut))
                    continue;

                if (tut.showOnce && tut.hasShown)
                    continue;

                if (IsMatchTutorialConfig(tut, levelIndex, levelData))
                {
                    SetTutorialObjectsActive(tut, true);
                    tut.hasShown = true;
                    currentTutorials.Add(tut);

                    if (HasAnyActiveObject(tut))
                    {
                        anyTutorialShown = true;
                    }

                    if (tut.playSound && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("tutorial_boost");
                    }
                }
            }
        }

        private bool IsMatchTutorialConfig(TutorialConfig config, int levelIndex, LevelData levelData)
        {
            if (config == null)
            {
                return false;
            }

            bool match = levelData != null &&
                         config.targetLevelAssets != null &&
                         config.targetLevelAssets.Count > 0 &&
                         config.targetLevelAssets.Contains(levelData);
            return match;
        }

        public void HideCurrentTutorials()
        {
            foreach (var tut in currentTutorials)
            {
                if (tut != null)
                {
                    SetTutorialObjectsActive(tut, false);
                }
            }
            currentTutorials.Clear();
        }

        public void HideAllTutorials()
        {
            if (tutorials == null)
                return;

            foreach (var tut in tutorials)
            {
                SetTutorialObjectsActive(tut, false);
            }
            currentTutorials.Clear();
        }

        private static bool HasTutorialObjects(TutorialConfig config)
        {
            return config != null &&
                   config.tutorialObjects != null &&
                   config.tutorialObjects.Count > 0;
        }

        private static void SetTutorialObjectsActive(TutorialConfig config, bool isActive)
        {
            if (!HasTutorialObjects(config))
                return;

            foreach (var obj in config.tutorialObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(isActive);
                }
            }
        }

        private static bool HasAnyActiveObject(TutorialConfig config)
        {
            if (!HasTutorialObjects(config))
                return false;

            foreach (var obj in config.tutorialObjects)
            {
                if (obj != null && obj.activeSelf)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsLevelOne(int levelIndex, LevelData levelData)
        {
            if (levelIndex == 0 || levelIndex == 1)
                return true;

            if (levelIndex < 0 && levelData != null && !string.IsNullOrEmpty(levelData.levelName))
            {
                string name = levelData.levelName.ToLowerInvariant();
                if (name.Contains("level 1"))
                    return true;
            }

            return false;
        }

        public void ShowTutorialForLevelWithDelay(LevelData levelData, float delay)
        {
            StopAllCoroutines();
            StartCoroutine(ShowTutorialDelayCoroutine(levelData, delay));
        }

        private IEnumerator ShowTutorialDelayCoroutine(LevelData levelData, float delay)
        {
            yield return new WaitForSeconds(delay);
            ShowTutorialForLevel(levelData);
        }
    }
}


