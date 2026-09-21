using UnityEngine;

public class WandAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] WandEffect wandEffect;
    [SerializeField] AudioSource MagicAudioPrefab;

    const string RightTrigger = "Right";
    const string LeftTrigger = "Left";

    public HpManaBar hpManaBar;
    public float ManaForOneProcastLeft = 100;
    public float ManaForOneProcastRight = 20;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        wandEffect = GetComponent<WandEffect>();
    }
    public void OnAnimationLeft()
    {
        if (hpManaBar == null) return;
        if (hpManaBar.CurrentMana < ManaForOneProcastLeft) return;

        hpManaBar.CurrentMana -= ManaForOneProcastLeft;

        animator.SetTrigger(LeftTrigger);
    }
    public void AnimationEffectLeft()
    {
        Instantiate(MagicAudioPrefab, transform.position, Quaternion.identity);
        wandEffect.EffectLeft();
    }

    public void OnAnimationRight()
    {
        if (hpManaBar == null) return;
        if (hpManaBar.CurrentMana < ManaForOneProcastRight) return;

        hpManaBar.CurrentMana -= ManaForOneProcastRight;
        animator.SetTrigger(RightTrigger);
    }
    public void AnimationEffectRight()
    {
        wandEffect.EffectRight();
    }
}
