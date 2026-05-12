using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupGameUi
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var uiRoot = GameObject.Find("UI");
            var player = GameObject.Find("Player");
            var waveDirectorObject = GameObject.Find("WaveDirector");
            if (uiRoot == null || player == null || waveDirectorObject == null)
            {
                throw new IOException("UI setup is missing UI root, Player, or WaveDirector.");
            }

            var playerHealth = player.GetComponent<PlayerHealth>();
            var speedTracker = player.GetComponent<PlayerSpeedTracker>();
            var waveDirector = waveDirectorObject.GetComponent<WaveDirector>();
            if (playerHealth == null || speedTracker == null || waveDirector == null)
            {
                throw new IOException("UI setup is missing required gameplay components.");
            }

            var uiController = uiRoot.GetComponent<GameUiController>();
            if (uiController == null)
            {
                uiController = uiRoot.AddComponent<GameUiController>();
            }

            AssignReference(uiController, "playerHealth", playerHealth);
            AssignReference(uiController, "playerSpeedTracker", speedTracker);
            AssignReference(uiController, "waveDirector", waveDirector);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Game UI setup completed.");
        }

        private static void AssignReference(Object target, string propertyName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

