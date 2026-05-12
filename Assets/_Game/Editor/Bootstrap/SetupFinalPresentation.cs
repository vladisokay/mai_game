using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupFinalPresentation
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var mainCamera = GameObject.Find("Main Camera");
            if (mainCamera == null)
            {
                throw new IOException("Main Camera was not found in FPS_Arena.unity.");
            }

            var camera = mainCamera.GetComponent<Camera>();
            if (camera == null)
            {
                throw new IOException("Main Camera is missing Camera component.");
            }

            camera.fieldOfView = 88f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 250f;
            camera.backgroundColor = new Color(0.07f, 0.09f, 0.12f, 1f);

            var audioListener = mainCamera.GetComponent<AudioListener>();
            if (audioListener == null)
            {
                mainCamera.AddComponent<AudioListener>();
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.36f, 0.4f, 1f);
            RenderSettings.fog = false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Final presentation setup completed.");
        }
    }
}

