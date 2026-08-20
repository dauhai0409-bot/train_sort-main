using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

namespace Duc
{
    [RequireComponent(typeof(Image))]
    public class TabButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
    {
        public TabGroup tabGroup;

        public Image background;
        
        [Header("Tab Icon")]
        [SerializeField] public Image tabIcon;
        
        [Header("Tab Image")]
        [SerializeField] public Image tabImage;

        public UnityEvent onTabSelected;
        public UnityEvent onTabDeSelected;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (tabGroup == null)
            {
                return;
            }
            
            if (background == null)
            {
                background = GetComponent<Image>();
            }
            
            tabGroup.OnTabSelected(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (tabGroup == null) return;
            
            if (background == null)
            {
                background = GetComponent<Image>();
            }
            
            tabGroup.OnTabEnter(this);
        }
        
        public void OnPointerExit(PointerEventData eventData)
        {
            if (tabGroup == null) return;
            
            if (background == null)
            {
                background = GetComponent<Image>();
            }
            
            tabGroup.OnTabExit(this);
        }

        private void Awake()
        {
            if (background == null)
            {
                background = GetComponent<Image>();
            }
            
            if (background != null)
            {
                background.raycastTarget = true;
            }
            
            if (tabGroup == null)
            {
                tabGroup = GetComponentInParent<TabGroup>();
                if (tabGroup == null)
                {
                    tabGroup = FindObjectOfType<TabGroup>();
                }
            }
        }

        private void Start()
        {
            if (background == null)
            {
                background = GetComponent<Image>();
            }
            
            if (tabGroup != null)
            {
                tabGroup.Subscribe(this);
            }
        }

        public void Select()
        {
            if (onTabSelected != null)
            {
                onTabSelected.Invoke();
            }
        }
        
        public void DeSelect()
        {
            if (onTabDeSelected != null)
            {
                onTabDeSelected.Invoke();
            }
        }
    }
}