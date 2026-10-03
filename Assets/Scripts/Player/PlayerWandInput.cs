using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWandInput : MonoBehaviour
{
    WandEffect wandEffect;
    WandAnimator wandAnimator;

    InputSystem_Actions inputActions;

    private void Awake()
    {
        inputActions = new InputSystem_Actions();
        wandEffect = GetComponentInChildren<WandEffect>();
        wandAnimator = GetComponentInChildren<WandAnimator>();
    }
    private void OnEnable()
    {
        inputActions.Enable();
        inputActions.Player.MouseLeft.started += OnLeftClickStarted;
        inputActions.Player.MouseRight.started += OnRightClickStarted;

        inputActions.Player.MouseLeft.canceled += OnLeftClickCanceled;
        inputActions.Player.MouseRight.canceled += OnRightClickCanceled;
    }

    private void OnDisable()
    {
        inputActions.Disable();
        inputActions.Player.MouseLeft.started -= OnLeftClickStarted;
        inputActions.Player.MouseRight.started -= OnRightClickStarted;

        inputActions.Player.MouseLeft.canceled -= OnLeftClickCanceled;
        inputActions.Player.MouseRight.canceled -= OnRightClickCanceled;
    }
    private void OnLeftClickStarted(InputAction.CallbackContext context)
    {
        wandEffect.OnLeftClickStarted();
        wandAnimator.OnAnimationLeft();
    }

    private void OnLeftClickCanceled(InputAction.CallbackContext context)
    {
        wandEffect.OnLeftClickCanceled();
    }

    private void OnRightClickStarted(InputAction.CallbackContext context)
    {
        wandEffect.OnRightClickStarted();
        wandAnimator.OnAnimationRight();

    }

    private void OnRightClickCanceled(InputAction.CallbackContext context)
    {
        wandEffect.OnRightClickCanceled();
    }
}
