using UnityEngine;
using TrainSort.Core;
using UnityEngine.UI;
using Duc;

public class AudioToggleButton : MonoBehaviour
{
    public enum AudioType
    {
        Music,
        SFX
    }

    [SerializeField] private AudioType audioType;
    [Header("UI")]
    [SerializeField] private Image onImage;
    [SerializeField] private Image offImage;

    private void OnEnable()
    {
        if (AudioManager.Instance == null) return;

        if (audioType == AudioType.Music)
        {
            AudioManager.Instance.OnMusicEnabledChanged += UpdateUI;
            UpdateUI(AudioManager.Instance.MusicEnabled);
        }
        else
        {
            AudioManager.Instance.OnSFXEnabledChanged += UpdateUI;
            UpdateUI(AudioManager.Instance.SFXEnabled);
        }
    }

    private void OnDisable()
    {
        if (AudioManager.Instance == null) return;

        if (audioType == AudioType.Music)
            AudioManager.Instance.OnMusicEnabledChanged -= UpdateUI;
        else
            AudioManager.Instance.OnSFXEnabledChanged -= UpdateUI;
    }

    public void OnClick()
    {
        if (AudioManager.Instance == null) return;

        if (audioType == AudioType.Music)
            AudioManager.Instance.ToggleMusic();
        else
            AudioManager.Instance.ToggleSFX();
        VibrationManager.Light();
    }

    private void UpdateUI(bool enabled)
    {
        if (onImage != null)
            onImage.gameObject.SetActive(enabled);

        if (offImage != null)
            offImage.gameObject.SetActive(!enabled);
    }
}
