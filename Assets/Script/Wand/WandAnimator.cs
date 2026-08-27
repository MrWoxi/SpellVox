using UnityEngine;

public class WandAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] PlayerSpanFireBall playerSpanFireBall;
    string SPAWN = "Spawn";
    private void Awake()
    {
        animator = GetComponent<Animator>();
        playerSpanFireBall = GetComponentInParent<PlayerSpanFireBall>();
    }
    public void OnAnimationSpawn() 
    {
        animator.SetTrigger(SPAWN);
    }
    public void SpawnFireBall()
    {
        playerSpanFireBall.SpawnFireBall();
    }
}
