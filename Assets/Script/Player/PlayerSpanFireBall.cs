using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows;

public class PlayerSpanFireBall : MonoBehaviour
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
        action.Player.Attack.performed += OnLeftClick;
        action.Player.Boom.performed += OnRightClick;


    }

    private void OnDisable()
    {
        action.Disable();
        action.Player.Attack.performed -= OnLeftClick;
        action.Player.Boom.performed -= OnRightClick;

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
