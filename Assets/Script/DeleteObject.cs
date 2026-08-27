using UnityEngine;

public class DeleteObject : MonoBehaviour
{
    float Timer = 0;
    public float MaxTime = 10;

    private void FixedUpdate()
    {
        Timer += Time.fixedDeltaTime;
        if( Timer > MaxTime) { Destroy(gameObject); }
    }
}