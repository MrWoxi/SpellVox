using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows;

public class PlayerSpawnFireBall : MonoBehaviour
{
    InputSystem_Actions action;

    [SerializeField] WandAnimator animatorWand;

    private void Awake()
    {
        action = new InputSystem_Actions();
        animatorWand = GetComponentInChildren<WandAnimator>();
    }
    private void OnEnable()
    {
        action.Enable();
        action.Player.MouseLeft.performed += OnLeftClick;
        action.Player.MouseRight.performed += OnRightClick;


    }

    private void OnDisable()
    {
        action.Disable();
        action.Player.MouseLeft.performed -= OnLeftClick;
        action.Player.MouseRight.performed -= OnRightClick;

    }
    private void OnLeftClick(InputAction.CallbackContext context)
    {
        animatorWand.OnAnimationLeft();
    }

    private void OnRightClick(InputAction.CallbackContext context)
    {
        animatorWand.OnAnimationRight();
    }

    

}
