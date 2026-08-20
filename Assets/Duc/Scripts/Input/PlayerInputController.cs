using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace TrainSort.Core
{
    public class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private PlayerInput playerInput;
        
        private InputAction tapAction;

        private void Awake()
        {
            if (playerInput == null)
            {
                playerInput = GetComponent<PlayerInput>();
            }

            if (playerInput != null)
            {
                playerInput.notificationBehavior = PlayerNotifications.SendMessages;
                playerInput.neverAutoSwitchControlSchemes = true;
            }

            if (playerInput != null && playerInput.actions != null)
            {
                tapAction = playerInput.actions["Tap"];
                if (tapAction != null)
                {
                    tapAction.performed += OnTapInternal;
                }
            }
        }

        private void OnEnable()
        {
            if (tapAction != null)
            {
                tapAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (tapAction != null)
            {
                tapAction.performed -= OnTapInternal;
                tapAction.Disable();
            }
        }

        private void OnTapInternal(InputAction.CallbackContext context)
        {
            // if (EventSystem.current.IsPointerOverGameObject())
            //     return;
                
            if (context.performed)
            {
                Vector2 screenPosition = Vector2.zero;
                
                if (Pointer.current != null)
                {
                    screenPosition = Pointer.current.position.ReadValue();
                }
                else if (Mouse.current != null)
                {
                    screenPosition = Mouse.current.position.ReadValue();
                }
                else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.isInProgress)
                {
                    screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                }

                GridTapHandler gridTapHandler = FindObjectOfType<GridTapHandler>();
                if (gridTapHandler != null)
                {
                    gridTapHandler.HandleTap(screenPosition);
                }
            }
        }

        private void OnTap()
        {
            
        }
    }
}
