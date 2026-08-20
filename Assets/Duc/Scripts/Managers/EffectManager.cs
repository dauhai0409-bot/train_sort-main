using UnityEngine;
using DG.Tweening;

namespace TrainSort.Core
{
    public class EffectManager : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float popupDuration = 0.5f;
        [SerializeField] private float missionPopupDisplayDuration = 3f;

        private static EffectManager instance;
        public static EffectManager Instance => instance;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        public void ShowPanelPopup(GameObject panel, GameObject background = null, float duration = -1f)
        {
            if (panel == null)
                return;

            float animDuration = duration > 0f ? duration : popupDuration;

            if (background != null && !background.activeSelf)
            {
                background.SetActive(true);
            }

            if (!panel.activeSelf)
            {
                panel.SetActive(true);
            }

            Transform panelTransform = panel.transform;
            panelTransform.localScale = Vector3.zero;
            panelTransform.DOScale(Vector3.one, animDuration)
                .SetEase(Ease.OutBack);
        }

        public void HidePanelPopup(GameObject panel, GameObject background = null, float duration = -1f, System.Action onComplete = null)
        {
            if (panel == null)
            {
                if (background != null)
                {
                    background.SetActive(false);
                }
                onComplete?.Invoke();
                return;
            }

            float animDuration = duration > 0f ? duration : popupDuration;

            if (!panel.activeSelf)
            {
                if (background != null)
                {
                    background.SetActive(false);
                }
                onComplete?.Invoke();
                return;
            }

            Transform panelTransform = panel.transform;

            panelTransform.DOScale(Vector3.zero, animDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    panel.SetActive(false);
                    panelTransform.localScale = Vector3.one;
                    
                    if (background != null)
                    {
                        background.SetActive(false);
                    }
                    
                    onComplete?.Invoke();
                });
        }

        public void OpenPanel(GameObject panel)
        {
            ShowPanelPopup(panel);
        }

        public void OpenPanelWithBackground(GameObject panel, GameObject background)
        {
            ShowPanelPopup(panel, background);
        }

        public void ClosePanel(GameObject panel)
        {
            HidePanelPopup(panel);
        }

        public void ClosePanelWithBackground(GameObject panel, GameObject background)
        {
            HidePanelPopup(panel, background);
        }

        public void ShowMissionPopup(GameObject panel, GameObject background = null, float displayDuration = -1f)
        {
            if (panel == null)
                return;

            float showDuration = popupDuration;
            float hideDuration = popupDuration;
            float displayTime = displayDuration > 0f ? displayDuration : missionPopupDisplayDuration;

            if (background != null && !background.activeSelf)
            {
                background.SetActive(true);
            }

            if (!panel.activeSelf)
            {
                panel.SetActive(true);
            }

            Transform panelTransform = panel.transform;
            panelTransform.localScale = Vector3.zero;

            panelTransform.DOScale(Vector3.one, showDuration)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    DOVirtual.DelayedCall(displayTime, () =>
                    {
                        HideMissionPopup(panel, background, hideDuration);
                    });
                });
        }

        public void HideMissionPopup(GameObject panel, GameObject background = null, float duration = -1f)
        {
            if (panel == null)
            {
                if (background != null)
                {
                    background.SetActive(false);
                }
                return;
            }

            float animDuration = duration > 0f ? duration : popupDuration;

            if (!panel.activeSelf)
            {
                if (background != null)
                {
                    background.SetActive(false);
                }
                return;
            }

            Transform panelTransform = panel.transform;

            panelTransform.DOScale(Vector3.zero, animDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    panel.SetActive(false);
                    panelTransform.localScale = Vector3.one;
                    
                    if (background != null)
                    {
                        background.SetActive(false);
                    }
                });
        }
    }
}

