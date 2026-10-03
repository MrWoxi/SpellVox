using UnityEngine;

public class WandAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] AudioSource MagicAudioPrefab;

    const string RightTrigger = "Right";
    const string LeftTrigger = "Left";

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    public void OnAnimationLeft()
    {
        animator.SetTrigger(LeftTrigger);
    }

    public void OnAnimationRight()
    {
        animator.SetTrigger(RightTrigger);
    }
}
