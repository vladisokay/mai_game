using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupPlayerCombat
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var player = GameObject.Find("Player");
            if (player == null)
            {
                throw new IOException("Player was not found in FPS_Arena.unity.");
            }

            var cameraPivot = GameObject.Find("CameraPivot");
            if (cameraPivot == null)
            {
                throw new IOException("CameraPivot was not found in FPS_Arena.unity.");
            }

            var combatOrigin = GetOrCreate("CombatOrigin", cameraPivot.transform);
            combatOrigin.layer = LayerMask.NameToLayer(GameLayers.Player);
            combatOrigin.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            combatOrigin.transform.localRotation = Quaternion.identity;

            var speedTracker = player.GetComponent<PlayerSpeedTracker>();
            if (speedTracker == null)
            {
                throw new IOException("PlayerSpeedTracker is missing on Player.");
            }

            var combatController = player.GetComponent<PlayerCombatController>();
            if (combatController == null)
            {
                combatController = player.AddComponent<PlayerCombatController>();
            }

            AssignReference(combatController, "combatOrigin", combatOrigin.transform);
            AssignReference(combatController, "speedTracker", speedTracker);
            AssignLayerMask(combatController, "hitscanMask", LayerMask.GetMask(GameLayers.Enemy, GameLayers.Environment));
            AssignLayerMask(combatController, "impactMask", LayerMask.GetMask(GameLayers.Enemy, GameLayers.Environment));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Player combat setup completed.");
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

