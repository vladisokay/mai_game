using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupWaveLoop
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var systems = GameObject.Find("Systems");
            var spawns = GameObject.Find("Spawns");
            var bootstrapRoot = GameObject.Find("GameRoot");
            var player = GameObject.Find("Player");
            var enemyRoot = GameObject.Find("Enemies");
            var enemyTemplate = GameObject.Find("Enemy_Prototype");

            if (systems == null || spawns == null || bootstrapRoot == null || player == null || enemyRoot == null || enemyTemplate == null)
            {
                throw new IOException("Wave loop setup is missing required scene objects.");
            }

            var bootstrap = bootstrapRoot.GetComponent<PrototypeSceneBootstrap>();
            var playerMotor = player.GetComponent<FpsPlayerMotor>();
            var playerLook = player.GetComponent<FpsPlayerLook>();
            var playerHealth = player.GetComponent<PlayerHealth>();

            if (bootstrap == null || playerMotor == null || playerLook == null || playerHealth == null)
            {
                throw new IOException("Wave loop setup is missing required gameplay components.");
            }

            enemyTemplate.SetActive(false);

            CreateOrMoveSpawn(spawns.transform, "EnemySpawn_B", new Vector3(-10f, 0f, 10f));
            CreateOrMoveSpawn(spawns.transform, "EnemySpawn_C", new Vector3(10f, 0f, 10f));

            var loopObject = GetOrCreate("WaveDirector", systems.transform);
            var director = loopObject.GetComponent<WaveDirector>();
            if (director == null)
            {
                director = loopObject.AddComponent<WaveDirector>();
            }

            AssignReference(director, "sceneBootstrap", bootstrap);
            AssignReference(director, "playerMotor", playerMotor);
            AssignReference(director, "playerLook", playerLook);
            AssignReference(director, "playerHealth", playerHealth);
            AssignReference(director, "enemyTemplate", enemyTemplate.transform);
            AssignReference(director, "enemyRoot", enemyRoot.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Wave loop setup completed.");
        }

        private static GameObject GetOrCreate(string name, Transform parent)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created;
        }

        private static void CreateOrMoveSpawn(Transform parent, string name, Vector3 position)
        {
            var spawn = GetOrCreate(name, parent);
            spawn.layer = LayerMask.NameToLayer(GameLayers.Enemy);
            spawn.transform.position = position;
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

