using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class EnemyHpBar : MonoBehaviour
{
    public float MaxHp = 100;
    public float currentHp;

    public Image HpBar;

    public Renderer monsterRenderer;
    private void Awake()
    {
        HpBar = GetComponentInChildren<Image>();
    }
    private void Start()
    {
        currentHp = MaxHp;
    }

    
    public float CurrentHp
    {
        get => currentHp;
        set
        {
            if (value <= 0) 
            { 
                currentHp = 0;
                AnimationIsDead();
            }
            else if (value > MaxHp) { currentHp = MaxHp; }
            else { currentHp = value; }
            AppDateHp();
        }
    }
   

    

    private void AppDateHp()
    {
        if (HpBar == null) return;
        HpBar.fillAmount = currentHp / MaxHp;

    }
    private void AnimationIsDead()
    {
        monsterRenderer.material.color = Color.black;
        Destroy(GetComponent<EnemyAi>());
        Destroy(GetComponent<DamagePlayer>());
        Destroy(GetComponent<EnemyHpBar>());

    }


}

