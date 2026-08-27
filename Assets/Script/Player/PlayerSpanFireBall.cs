using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows;

public class PlayerSpanFireBall : MonoBehaviour
{
    InputSystem_Actions action;
    [SerializeField] GameObject prefabe;
    DataFireBall dataFireball;
    [SerializeField] float AddPositionSpawn = 1f;
    [SerializeField] Camera mainCamera;
    [SerializeField] WandAnimator animatorWand;


    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
        action = new InputSystem_Actions();
        if(animatorWand == null) animatorWand = GetComponentInChildren<WandAnimator>();
    }

    private void OnEnable()
    {
        action.Enable();
        action.Player.Attack.performed += OnSpawnFireBall;

    }

    private void OnDisable()
    {
        action.Disable();
        action.Player.Move.performed -= OnSpawnFireBall;

    }
    private void OnSpawnFireBall(InputAction.CallbackContext context)
    {
        animatorWand.OnAnimationSpawn();
    }

    public void SpawnFireBall()
    {
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        Vector3 spawnPosition = ray.origin + ray.direction.normalized * AddPositionSpawn;

        GameObject fireBall = Instantiate(prefabe, spawnPosition, Quaternion.identity);
        dataFireball = fireBall.GetComponent<DataFireBall>();

        Vector3 direction = ray.direction.normalized;
        fireBall.GetComponent<Rigidbody>().linearVelocity = direction * dataFireball.Speed;
    }

}
