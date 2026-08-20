using UnityEngine;
using TrainSort.Core;
using Duc;

namespace TrainSort.Audio
{
    [RequireComponent(typeof(TabButton))]
    public class TabButtonSound : MonoBehaviour
    {
        [Header("Sound Settings")]
        [SerializeField] private string soundName = "button_click";

        private TabButton tabButton;
        private bool isInitialized = false;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (isInitialized) return;

            tabButton = GetComponent<TabButton>();
            if (tabButton == null)
            {
                return;
            }

            tabButton.onTabSelected.AddListener(OnTabSelected);
            
            isInitialized = true;
        }

        private void OnTabSelected()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(soundName);
            }
        }

        private void OnDestroy()
        {
            if (tabButton != null && tabButton.onTabSelected != null)
            {
                tabButton.onTabSelected.RemoveListener(OnTabSelected);
            }
        }

        public void SetSoundName(string newSoundName)
        {
            soundName = newSoundName;
        }

        [ContextMenu("Reinitialize")]
        public void Reinitialize()
        {
            if (tabButton != null && tabButton.onTabSelected != null)
            {
                tabButton.onTabSelected.RemoveListener(OnTabSelected);
            }
            
            isInitialized = false;
            Initialize();
        }
    }
}

