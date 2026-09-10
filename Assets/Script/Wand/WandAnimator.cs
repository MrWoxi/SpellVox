using UnityEngine;

public class WandAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] PlayerSpanFireBall playerSpanFireBall;
    [SerializeField] AudioSource MagikaAudio;

    string SPAWN = "Spawn";
    string BOOM = "Boom";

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
        Instantiate(MagikaAudio, transform.position, Quaternion.identity);
        playerSpanFireBall.SpawnFireBall();
    }

    public void OnAnimationBoom()
    {
        animator.SetTrigger(BOOM);
    }
    public void BoomFireBall()
    {
        playerSpanFireBall.BoomFireBall();
    }
}
