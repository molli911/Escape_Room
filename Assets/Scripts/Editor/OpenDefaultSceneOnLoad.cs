using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// After clone/open, Unity often starts on an empty Untitled scene because
/// Library/UserSettings are gitignored. Force-load the playable SampleScene.
/// </summary>
[InitializeOnLoad]
public static class OpenDefaultSceneOnLoad
{
    const string DefaultScenePath = "Assets/Scenes/SampleScene.unity";

    static OpenDefaultSceneOnLoad()
    {
        EditorApplication.delayCall += TryOpenDefaultScene;
    }

    static void TryOpenDefaultScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var active = SceneManager.GetActiveScene();
        var needsDefault = !active.IsValid()
                           || string.IsNullOrEmpty(active.path)
                           || active.name == "Untitled";

        if (!needsDefault)
            return;

        if (!System.IO.File.Exists(DefaultScenePath))
            return;

        EditorSceneManager.OpenScene(DefaultScenePath);
    }
}
