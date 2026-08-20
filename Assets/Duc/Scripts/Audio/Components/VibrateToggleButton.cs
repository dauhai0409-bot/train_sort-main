using UnityEngine;
using UnityEngine.UI;
using Duc;

public class VibrateToggleButton : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image onImage;
    [SerializeField] private Image offImage;

    private void OnEnable()
    {
        if (VibrationManager.Instance == null) return;

        VibrationManager.Instance.OnVibrationEnabledChanged += UpdateUI;
        UpdateUI(VibrationManager.Instance.IsEnabled);
    }

    private void OnDisable()
    {
        if (VibrationManager.Instance == null) return;

        VibrationManager.Instance.OnVibrationEnabledChanged -= UpdateUI;
    }

    public void OnClick()
    {
        if (VibrationManager.Instance == null) return;

        VibrationManager.Instance.ToggleVibration();

        if (VibrationManager.Instance.IsEnabled)
            VibrationManager.Medium();
    }

    private void UpdateUI(bool enabled)
    {
        if (onImage != null)
            onImage.gameObject.SetActive(enabled);

        if (offImage != null)
            offImage.gameObject.SetActive(!enabled);
    }
}
