using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingSceneController : MonoBehaviour
{
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text destinationText;
    [SerializeField] private float minimumDisplayTime = 0.7f;

    private IEnumerator Start()
    {
        string target = SceneLoader.TargetScene;
        destinationText.text = target == SceneLoader.GameScene ? "СОЗДАЁМ МИР" : "ВОЗВРАЩАЕМСЯ В МЕНЮ";

        float startedAt = Time.realtimeSinceStartup;
        AsyncOperation operation = SceneManager.LoadSceneAsync(target);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            float loadProgress = Mathf.Clamp01(operation.progress / 0.9f);
            float timeProgress = Mathf.Clamp01((Time.realtimeSinceStartup - startedAt) / minimumDisplayTime);
            float shownProgress = Mathf.Min(loadProgress, timeProgress);
            progressBar.value = shownProgress;
            progressText.text = $"{Mathf.RoundToInt(shownProgress * 100f):00}%";

            if (operation.progress >= 0.9f && timeProgress >= 1f)
                operation.allowSceneActivation = true;

            yield return null;
        }
    }
}
