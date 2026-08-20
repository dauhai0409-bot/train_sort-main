using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DG.Tweening;

namespace Duc
{
    public class TabGroup : MonoBehaviour
    {
        public List<TabButton> tabButtons;
        public List<GameObject> objectsToSwap;
        
        [Header("Tab Colors")]
        [SerializeField] private Color tabIdleColor = Color.white;
        [SerializeField] private Color tabHoverColor = Color.gray;
        [SerializeField] private Color tabActiveColor = Color.yellow;
        
        [Header("Tab Image Colors")]
        [SerializeField] private Color tabImageIdleColor = Color.white;
        [SerializeField] private Color tabImageHoverColor = Color.white;
        [SerializeField] private Color tabImageActiveColor = Color.white;
        
        [Header("Tab Icon Animation")]
        [SerializeField] private float tabIconSelectedScale = 1.5f;
        [SerializeField] private float tabIconNormalScale = 1f;
        [SerializeField] private float tabIconAnimationDuration = 0.3f;
        [SerializeField] private Ease tabIconEase = Ease.OutBack;
        [SerializeField] private bool useUnscaledTime = true;
        
        public TabButton selectedTab;

        public void Subscribe(TabButton button)
        {
            if (tabButtons == null)
            {
                tabButtons = new List<TabButton>();
            }

            tabButtons.Add(button);
        }

        private void Start()
        {
            if (selectedTab != null)
            {
                int initialIndex = GetTabIndex(selectedTab);
                ShowPanel(initialIndex);
                selectedTab.Select();
                ResetTabs();
                if (selectedTab.background != null)
                {
                    selectedTab.background.color = tabActiveColor;
                }
                SetTabImageState(selectedTab, true);
                AnimateTabIcon(selectedTab, true);
            }
            else
            {
                if (objectsToSwap != null && objectsToSwap.Count > 0)
                {
                    ShowPanel(0);
                }
            }
        }

        public void OnTabEnter(TabButton button)
        {
            ResetTabs();
            if (button.background != null)
            {
                button.background.color = tabHoverColor;
            }
            if (button.tabImage != null)
            {
                button.tabImage.color = tabImageHoverColor;
            }
        }

        public void OnTabExit(TabButton button)
        {
            ResetTabs();
        }

        public void OnTabSelected(TabButton button)
        {
            if (button == null)
            {
                Debug.LogWarning("[TabGroup] OnTabSelected called with null button.");
                return;
            }

            if (button.background == null)
            {
                Debug.LogWarning($"[TabGroup] Button {button.gameObject.name} has no background Image component.");
                return;
            }

            if (objectsToSwap == null || objectsToSwap.Count == 0)
            {
                Debug.LogWarning("[TabGroup] No objects to swap. Please assign panels in objectsToSwap list.");
                // Vẫn cho phép thay đổi màu tab dù không có panel
            }

            if (selectedTab != null)
            {
                selectedTab.DeSelect();
                AnimateTabIcon(selectedTab, false);
            }

            selectedTab = button;
            selectedTab.Select();
            ResetTabs();
            if (button.background != null)
            {
                button.background.color = tabActiveColor;
            }
            SetTabImageState(button, true);
            AnimateTabIcon(button, true);
            
            // Tìm index của button và hiển thị panel tương ứng
            int index = GetTabIndex(button);
            ShowPanel(index);
        }

        private int GetTabIndex(TabButton button)
        {
            if (button == null) return -1;
            
            // Tìm index của button trong tabButtons list
            int index = tabButtons != null ? tabButtons.IndexOf(button) : -1;
            
            // Nếu không tìm thấy trong list, dùng GetSiblingIndex làm fallback
            if (index < 0)
            {
                index = button.transform.GetSiblingIndex();
            }
            
            return index;
        }

        private void ShowPanel(int visibleIndex)
        {
            if (objectsToSwap == null || objectsToSwap.Count == 0)
            {
                return;
            }

            visibleIndex = Mathf.Clamp(visibleIndex, 0, objectsToSwap.Count - 1);

            // Tắt tất cả panel, chỉ bật panel được chọn
            for (int i = 0; i < objectsToSwap.Count; i++)
            {
                GameObject panel = objectsToSwap[i];
                if (panel != null)
                {
                    panel.SetActive(i == visibleIndex);
                }
            }
        }

        public void ResetTabs()
        {
            if (tabButtons == null) return;
            
            foreach (TabButton button in tabButtons)
            {
                if (button == null) continue;
                
                if (selectedTab != null && button == selectedTab)
                {
                    continue;
                }

                if (button.background != null)
                {
                    button.background.color = tabIdleColor;
                }
                
                SetTabImageState(button, false);
            }
        }
        
        /// <summary>
        /// Tắt/bật và đổi màu Image của tab button
        /// </summary>
        private void SetTabImageState(TabButton button, bool isSelected)
        {
            if (button == null || button.tabImage == null) return;
            
            if (isSelected)
            {
                button.tabImage.gameObject.SetActive(true);
                button.tabImage.color = tabImageActiveColor;
            }
            else
            {
                button.tabImage.gameObject.SetActive(false);
                button.tabImage.color = tabImageIdleColor;
            }
        }
        
        /// <summary>
        /// Animate tab icon: chỉ scale khi selected, về scale ban đầu khi deselected
        /// </summary>
        private void AnimateTabIcon(TabButton button, bool isSelected)
        {
            if (button == null || button.tabIcon == null)
            {
                return;
            }
            
            RectTransform iconRect = button.tabIcon.GetComponent<RectTransform>();
            if (iconRect == null)
            {
                return;
            }
            
            // Kill tween hiện tại
            DOTween.Kill(iconRect);
            
            float targetScale = isSelected ? tabIconSelectedScale : tabIconNormalScale;
            
            // Animate scale
            iconRect.DOScale(targetScale, tabIconAnimationDuration)
                .SetEase(tabIconEase)
                .SetUpdate(useUnscaledTime);
        }
    }
}
