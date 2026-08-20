using UnityEngine;
using UnityEngine.UI;
using TrainSort.Core;
using Duc;

namespace TrainSort.Audio
{
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        [Header("Sound Settings")]
        [SerializeField] private string soundName = "button_click";
        [SerializeField] private bool playSoundWhenDisabled = false;

        private Button button;
        private bool isInitialized = false;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (isInitialized) return;

            button = GetComponent<Button>();
            if (button == null)
            {
                return;
            }

            button.onClick.AddListener(OnButtonClicked);
            isInitialized = true;
        }

        private void OnButtonClicked()
        {
            VibrationManager.Medium();
            if (!playSoundWhenDisabled && !button.interactable)
            {
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(soundName);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OnButtonClicked);
            }
        }

        public void SetSoundName(string newSoundName)
        {
            soundName = newSoundName;
        }

        [ContextMenu("Reinitialize")]
        public void Reinitialize()
        {
            isInitialized = false;
            Initialize();
        }
    }
}

