using UnityEngine;

public class DamagePlayer : MonoBehaviour
{
    public float damage = 10f;

    private void OnCollisionEnter(Collision collision)
    {
        HpManaBar hpManaBar = collision.gameObject.GetComponent<HpManaBar>();
        if(hpManaBar != null)
        {
            hpManaBar.CurrentHp -= damage;
        }
    }
}
