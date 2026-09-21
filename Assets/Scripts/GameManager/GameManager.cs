using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public class GameManager : MonoBehaviour
{
    GameObject Player;
    private bool IsDead = false;

    public float TimeRestart = 4f;

    private void Start()
    {
     Player = Object.FindAnyObjectByType<PlayerController>().gameObject;
    }
    public void EndGame()
    {
        if (IsDead) return;

        IsDead = true;

        DisableControl();
        Invoke("Restart", TimeRestart);
    }

    private void DisableControl()
    {
        Player.GetComponent<PlayerController>().enabled = false;
        Player.GetComponent<PlayerWandInput>().enabled = false;
        Player.GetComponent<HpManaBar>().enabled = false;
    }

    private void EnableControl()
    {
        Player.GetComponent<PlayerController>().enabled = true;
        Player.GetComponent<PlayerWandInput>().enabled = true;
        Player.GetComponent<HpManaBar>().enabled = true;
    }

    private void TextIsDead()
    {

    }

    private void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /* private void OnDestroy()
     {
         restartButton.onClick.RemoveListener(Restart);
     }*/
}
