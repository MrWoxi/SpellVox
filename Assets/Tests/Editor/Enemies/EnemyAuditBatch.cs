using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Unity -batchmode -projectPath <project> -executeMethod EnemyAuditBatch.Run
// Do not use -quit or -nographics: the play check verifies real GPU particles.
[InitializeOnLoad]
public static class EnemyAuditBatch
{
    private const string Active = "EnemyAuditBatch.Active";
    static EnemyAuditBatch()
    {
        EditorApplication.update += () =>
        {
            if (SessionState.GetBool(Active, false) && EditorApplication.timeSinceStartup >
                SessionState.GetFloat(Active + ".deadline", float.MaxValue)) EditorApplication.Exit(2);
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.SetBool(Active, false);
                string path = "Temp/EnemyVerification/play-checks.txt";
                bool passed = File.Exists(path) && File.ReadAllText(path).StartsWith("PASS:");
                EditorApplication.Exit(passed ? 0 : 1);
            };
        };
    }

    public static void Run()
    {
        if (!UnityEngine.Application.isBatchMode)
            throw new InvalidOperationException("This entry point is for an isolated batch editor only.");
        EnemyChecks.Run();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Active, true);
        SessionState.SetFloat(Active + ".deadline", (float)EditorApplication.timeSinceStartup + 180);
        EnemyPlayChecks.Run();
    }
}
