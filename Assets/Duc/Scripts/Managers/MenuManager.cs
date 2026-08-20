using UnityEngine;
using UnityEngine.UI;

namespace TrainSort.Core
{
    public class MenuManager : MonoBehaviour
    {
        private static MenuManager instance;
        public static MenuManager Instance => instance;

        [Header("UI References - Level Text")]
        [SerializeField] private Text currentLevelText;
        [SerializeField] private Text nextLevelText;
        [SerializeField] private Text nextNextLevelText;

        [SerializeField] private string lockedText = "Locked";
        [SerializeField] private bool showLockedText = true;

        private LevelLoader levelLoader;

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
        }

        private void Start()
        {
            levelLoader = FindObjectOfType<LevelLoader>();
            UpdateLevelTexts();
        }

        public void UpdateLevelTexts()
        {
            if (levelLoader == null)
            {
                levelLoader = FindObjectOfType<LevelLoader>();
            }

            if (levelLoader == null)
            {
                return;
            }

            int currentLevelIndex = levelLoader.GetCurrentLevelIndex();
            int totalLevels = levelLoader.GetLevelCount();

            int currentLevelNumber = currentLevelIndex + 1; 
            SetLevelText(currentLevelText, currentLevelNumber);

            int nextLevelNumber = currentLevelNumber + 1;
            SetLevelText(nextLevelText, nextLevelNumber);

            int nextNextLevelNumber = currentLevelNumber + 2;
            SetLevelText(nextNextLevelText, nextNextLevelNumber);
        }

        private void SetLevelText(Text textComponent, int levelNumber)
        {
            if (textComponent == null)
                return;

            textComponent.text = levelNumber.ToString();
        }

        private void SetLevelTextLocked(Text textComponent)
        {
            if (textComponent == null)
                return;

            if (showLockedText)
            {
                textComponent.text = lockedText;
            }
            else
            {
                textComponent.text = "";
            }
        }
    }
}
