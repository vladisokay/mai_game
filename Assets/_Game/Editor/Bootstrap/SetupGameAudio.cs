using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupGameAudio
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var systems = GameObject.Find("Systems");
            if (systems == null)
            {
                throw new IOException("Audio setup is missing Systems root.");
            }

            var gameAudio = systems.transform.Find("GameAudio")?.gameObject;
            if (gameAudio == null)
            {
                gameAudio = new GameObject("GameAudio");
                gameAudio.transform.SetParent(systems.transform, false);
            }

            var audioController = gameAudio.GetComponent<GameAudioController>();
            if (audioController == null)
            {
                audioController = gameAudio.AddComponent<GameAudioController>();
            }

            var playerSource = GetOrCreateSource(gameAudio.transform, "PlayerSfxSource");
            var uiSource = GetOrCreateSource(gameAudio.transform, "UiSfxSource");

            AssignReference(audioController, "playerSource", playerSource);
            AssignReference(audioController, "uiSource", uiSource);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Game audio setup completed.");
        }

        private static AudioSource GetOrCreateSource(Transform parent, string name)
        {
            var child = parent.Find(name);
            GameObject sourceObject;
            if (child != null)
            {
                sourceObject = child.gameObject;
            }
            else
            {
                sourceObject = new GameObject(name);
                sourceObject.transform.SetParent(parent, false);
            }

            var source = sourceObject.GetComponent<AudioSource>();
            if (source == null)
            {
                source = sourceObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 18f;

            return source;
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

