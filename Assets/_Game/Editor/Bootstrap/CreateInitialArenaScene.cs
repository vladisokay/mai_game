using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class CreateInitialArenaScene
    {
        private const string SceneDirectory = "Assets/_Game/Scenes";
        private const string ScenePath = SceneDirectory + "/FPS_Arena.unity";

        public static void Execute()
        {
            EnsureDirectory(SceneDirectory);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMainCamera();
            CreateDirectionalLight();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Initial arena scene created at {ScenePath}");
        }

        private static void CreateMainCamera()
        {
            var cameraRoot = new GameObject("Main Camera");
            cameraRoot.tag = "MainCamera";
            cameraRoot.transform.position = new Vector3(0f, 1.6f, -8f);
            cameraRoot.transform.rotation = Quaternion.Euler(8f, 0f, 0f);

            var camera = cameraRoot.AddComponent<Camera>();
            camera.fieldOfView = 90f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 500f;

            cameraRoot.AddComponent<AudioListener>();
        }

        private static void CreateDirectionalLight()
        {
            var lightRoot = new GameObject("Directional Light");
            lightRoot.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var light = lightRoot.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
        }

        private static void EnsureDirectory(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            var parts = assetPath.Split('/');
            var current = parts[0];

            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var existingScenes = EditorBuildSettings.scenes;
            foreach (var existing in existingScenes)
            {
                if (existing.path == scenePath)
                {
                    return;
                }
            }

            var updatedScenes = new EditorBuildSettingsScene[existingScenes.Length + 1];
            for (var i = 0; i < existingScenes.Length; i++)
            {
                updatedScenes[i] = existingScenes[i];
            }

            updatedScenes[existingScenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updatedScenes;
        }
    }
}

