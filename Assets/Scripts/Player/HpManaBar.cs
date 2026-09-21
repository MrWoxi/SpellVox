using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class HpManaBar : MonoBehaviour
{
    public float MaxHp = 100;
    public float MaxMana = 1000;
    public float currentHp;
    public float currentMana;
    public float RegenSpeedManaInSekond = 20;
    private float timer = 0;

    public Image HpBar;
    public Image ManaBar;

    private void Start()
    {
        currentHp = MaxHp;
        currentMana = MaxMana;
    }

    public float CurrentMana
    {
        get => currentMana;
        set
        {
            if (value < 0) { currentMana = 0; }
            else if (value > MaxMana) { currentMana = MaxMana; }
            else { currentMana = value; }
            AppDateMana();
        }

        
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
    private void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;
        if (timer >= 1) 
        {
            timer = 0;
            CurrentMana += RegenSpeedManaInSekond;
        }

        if (currentHp < 0)
        {
            AnimationIsDead();
        }
    }

    private void AppDateMana()
    {
        if (ManaBar == null) return;
        ManaBar.fillAmount = currentMana / MaxMana;

    }

    private void AppDateHp()
    {
        if (HpBar == null) return;
        HpBar.fillAmount = currentHp / MaxHp;

    }
    private void AnimationIsDead()
    {

        GameManager gameManager = Object.FindAnyObjectByType<GameManager>();
        if(gameManager == null) return;

        gameManager.EndGame();
    }

    
}

