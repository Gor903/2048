using System.IO;
using Tilevault.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tilevault.Editor
{
    // The scene holds one object; App builds the rest at runtime, so nothing lives in undiffable YAML.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tilevault/Rebuild Main Scene")]
        public static void RebuildMainScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("App");
            root.AddComponent<App>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AssetDatabase.Refresh();
            Debug.Log($"[Tilevault] Wrote {ScenePath}");
        }

        public static void CI()
        {
            RebuildMainScene();
            EditorApplication.Exit(0);
        }
    }
}
