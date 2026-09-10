using UnityEngine;

public class WandAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] WandEffect WandEffect;
    [SerializeField] AudioSource MagikaAudio;

    string RKM = "Right";
    string LKM = "Left";

    private void Awake()
    {
        animator = GetComponent<Animator>();
        WandEffect = GetComponent<WandEffect>();
    }
    public void OnAnimationLeft() 
    {
        animator.SetTrigger(LKM);
    }
    public void AnimationEffectLeft()
    {
        Instantiate(MagikaAudio, transform.position, Quaternion.identity);
        WandEffect.EffectLeft();
    }

    public void OnAnimationRight()
    {
        animator.SetTrigger(RKM);
    }
    public void AnimationEffectRight()
    {
        WandEffect.EffectRight();
    }
}
