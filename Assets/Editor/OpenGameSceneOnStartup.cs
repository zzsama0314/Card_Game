namespace Game.EditorTools
{
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class OpenGameSceneOnStartup
{
    private const string SessionKey = "2047.OpenedDefaultScene";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    static OpenGameSceneOnStartup()
    {
        EditorApplication.delayCall += OpenDefaultSceneIfNeeded;
    }

    private static void OpenDefaultSceneIfNeeded()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        SessionState.SetBool(SessionKey, true);
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(activeScene.path))
            return;

        if (!File.Exists(SampleScenePath))
        {
            Debug.LogError($"[Startup] Missing default scene: {SampleScenePath}");
            return;
        }

        EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        Debug.Log("[Startup] Opened SampleScene because the editor started in an empty Untitled scene.");
    }
}
}
