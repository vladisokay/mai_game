using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupEnemyCore
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var level = GameObject.Find("Level");
            var spawns = GameObject.Find("Spawns");
            if (level == null || spawns == null)
            {
                throw new IOException("Level or Spawns root not found in FPS_Arena.unity.");
            }

            var enemyRoot = GetOrCreate("Enemies", level.transform);
            enemyRoot.layer = LayerMask.NameToLayer(GameLayers.Enemy);

            var enemy = GameObject.Find("Enemy_Prototype");
            if (enemy == null)
            {
                enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                enemy.name = "Enemy_Prototype";
                enemy.transform.SetParent(enemyRoot.transform, false);
                enemy.transform.position = new Vector3(0f, 1f, 8f);
            }
            else
            {
                enemy.transform.SetParent(enemyRoot.transform, false);
            }

            enemy.layer = LayerMask.NameToLayer(GameLayers.Enemy);

            var collider = enemy.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider = enemy.AddComponent<CapsuleCollider>();
            }

            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = new Vector3(0f, 1f, 0f);

            var rigidbody = enemy.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                Object.DestroyImmediate(rigidbody);
            }

            var motor = enemy.GetComponent<EnemyMotor>();
            if (motor == null)
            {
                motor = enemy.AddComponent<EnemyMotor>();
            }

            var combat = enemy.GetComponent<EnemyCombatController>();
            if (combat == null)
            {
                combat = enemy.AddComponent<EnemyCombatController>();
            }

            var health = enemy.GetComponent<EnemyHealth>();
            if (health == null)
            {
                health = enemy.AddComponent<EnemyHealth>();
            }

            var player = GameObject.Find("Player");
            if (player == null)
            {
                throw new IOException("Player was not found in FPS_Arena.unity.");
            }

            var playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth == null)
            {
                playerHealth = player.AddComponent<PlayerHealth>();
            }

            AssignReference(motor, "target", player.transform);
            AssignReference(motor, "combatController", combat);
            AssignReference(motor, "health", health);
            AssignLayerMask(motor, "wallMask", LayerMask.GetMask(GameLayers.Environment));

            AssignReference(combat, "enemyMotor", motor);
            AssignReference(combat, "targetHealth", playerHealth);
            AssignReference(health, "enemyMotor", motor);

            var enemySpawn = GetOrCreate("EnemySpawn_A", spawns.transform);
            enemySpawn.transform.position = new Vector3(0f, 0f, 8f);
            enemySpawn.layer = LayerMask.NameToLayer(GameLayers.Enemy);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Enemy core setup completed.");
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

        private static void AssignReference(Object target, string propertyName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignLayerMask(Object target, string propertyName, int maskValue)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.intValue = maskValue;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

