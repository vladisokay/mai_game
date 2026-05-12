using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupPlayerCore
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var playerSpawn = GameObject.Find("PlayerSpawn");
            if (playerSpawn == null)
            {
                throw new IOException("PlayerSpawn was not found in FPS_Arena.unity.");
            }

            var gameRoot = GameObject.Find("GameRoot");
            if (gameRoot == null)
            {
                throw new IOException("GameRoot was not found in FPS_Arena.unity.");
            }

            var playerRoot = GetOrCreate("Player", gameRoot.transform);
            playerRoot.layer = LayerMask.NameToLayer(GameLayers.Player);
            playerRoot.transform.SetPositionAndRotation(playerSpawn.transform.position, playerSpawn.transform.rotation);

            var cameraPivot = GetOrCreate("CameraPivot", playerRoot.transform);
            cameraPivot.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            cameraPivot.transform.localRotation = Quaternion.identity;

            var mainCamera = Camera.main != null ? Camera.main.gameObject : GameObject.Find("Main Camera");
            if (mainCamera == null)
            {
                mainCamera = new GameObject("Main Camera");
                mainCamera.tag = "MainCamera";
            }

            mainCamera.transform.SetParent(cameraPivot.transform, false);
            mainCamera.transform.localPosition = Vector3.zero;
            mainCamera.transform.localRotation = Quaternion.identity;
            mainCamera.layer = LayerMask.NameToLayer(GameLayers.Player);

            var cameraComponent = mainCamera.GetComponent<Camera>();
            if (cameraComponent == null)
            {
                cameraComponent = mainCamera.AddComponent<Camera>();
            }

            cameraComponent.fieldOfView = 95f;
            cameraComponent.nearClipPlane = 0.03f;
            cameraComponent.farClipPlane = 500f;

            if (mainCamera.GetComponent<AudioListener>() == null)
            {
                mainCamera.AddComponent<AudioListener>();
            }

            var controller = playerRoot.GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = playerRoot.AddComponent<CharacterController>();
            }

            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            controller.minMoveDistance = 0f;
            controller.skinWidth = 0.03f;

            var speedTracker = playerRoot.GetComponent<PlayerSpeedTracker>();
            if (speedTracker == null)
            {
                speedTracker = playerRoot.AddComponent<PlayerSpeedTracker>();
            }

            var look = playerRoot.GetComponent<FpsPlayerLook>();
            if (look == null)
            {
                look = playerRoot.AddComponent<FpsPlayerLook>();
            }

            var motor = playerRoot.GetComponent<FpsPlayerMotor>();
            if (motor == null)
            {
                motor = playerRoot.AddComponent<FpsPlayerMotor>();
            }

            AssignReference(look, "cameraPivot", cameraPivot.transform);
            AssignReference(motor, "cameraPivot", cameraPivot.transform);
            AssignReference(motor, "speedTracker", speedTracker);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Player core setup completed.");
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
    }
}

