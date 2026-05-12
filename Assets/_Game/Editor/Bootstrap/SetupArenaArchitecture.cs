using System.IO;
using MaiGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupArenaArchitecture
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            EnsureFolders();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var gameRoot = GetOrCreateRoot("GameRoot", null);
            var systemsRoot = GetOrCreateRoot("Systems", gameRoot.transform);
            var levelRoot = GetOrCreateRoot("Level", gameRoot.transform);
            var spawnRoot = GetOrCreateRoot("Spawns", gameRoot.transform);
            var uiRoot = GetOrCreateRoot("UI", gameRoot.transform);
            var markersRoot = GetOrCreateRoot("Markers", gameRoot.transform);
            var playerSpawn = GetOrCreateRoot("PlayerSpawn", markersRoot.transform);

            playerSpawn.transform.SetPositionAndRotation(new Vector3(0f, 0f, -6f), Quaternion.identity);
            playerSpawn.layer = LayerMask.NameToLayer(GameLayers.Player);

            levelRoot.layer = LayerMask.NameToLayer(GameLayers.Environment);

            var bootstrap = gameRoot.GetComponent<PrototypeSceneBootstrap>();
            if (bootstrap == null)
            {
                bootstrap = gameRoot.AddComponent<PrototypeSceneBootstrap>();
            }

            AssignReference(bootstrap, "systemsRoot", systemsRoot.transform);
            AssignReference(bootstrap, "levelRoot", levelRoot.transform);
            AssignReference(bootstrap, "spawnRoot", spawnRoot.transform);
            AssignReference(bootstrap, "uiRoot", uiRoot.transform);
            AssignReference(bootstrap, "playerSpawn", playerSpawn.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Arena architecture setup completed.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Game/Art");
            EnsureFolder("Assets/_Game/Audio");
            EnsureFolder("Assets/_Game/Materials");
            EnsureFolder("Assets/_Game/Prefabs");
            EnsureFolder("Assets/_Game/Scripts");
            EnsureFolder("Assets/_Game/Scripts/Core");
            EnsureFolder("Assets/_Game/Scripts/Player");
            EnsureFolder("Assets/_Game/Scripts/Combat");
            EnsureFolder("Assets/_Game/Scripts/Enemies");
            EnsureFolder("Assets/_Game/Scripts/Spawning");
            EnsureFolder("Assets/_Game/Scripts/UI");
            EnsureFolder("Assets/_Game/Settings");
        }

        private static void EnsureFolder(string assetPath)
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

        private static GameObject GetOrCreateRoot(string name, Transform parent)
        {
            var existing = parent == null ? GameObject.Find(name) : parent.Find(name)?.gameObject;
            if (existing != null)
            {
                if (existing.transform.parent != parent)
                {
                    existing.transform.SetParent(parent, false);
                }

                return existing;
            }

            var created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created;
        }

        private static void AssignReference(Object target, string propertyName, Transform value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

