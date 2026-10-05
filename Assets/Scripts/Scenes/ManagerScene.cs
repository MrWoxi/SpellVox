using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void SceneLoade()
    {
        SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        SceneManager.UnloadSceneAsync("Menu");
    }
}
