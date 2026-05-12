using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupPlayerViewmodel
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var player = GameObject.Find("Player");
            var mainCamera = GameObject.Find("Main Camera");
            if (player == null || mainCamera == null)
            {
                throw new IOException("Player or Main Camera was not found in FPS_Arena.unity.");
            }

            var playerMotor = player.GetComponent<FpsPlayerMotor>();
            var playerCombat = player.GetComponent<PlayerCombatController>();
            if (playerMotor == null || playerCombat == null)
            {
                throw new IOException("Player is missing FpsPlayerMotor or PlayerCombatController.");
            }

            var viewmodelRoot = GetOrCreate("PlayerViewModel", mainCamera.transform);
            viewmodelRoot.layer = LayerMask.NameToLayer(GameLayers.PlayerViewModel);
            viewmodelRoot.transform.localPosition = new Vector3(0f, -0.32f, 0.52f);
            viewmodelRoot.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);

            var leftHand = BuildHand(viewmodelRoot.transform, "LeftHand", new Vector3(-0.16f, -0.05f, 0.03f), new Vector3(0.16f, 0.34f, 0.16f));
            var rightHand = BuildHand(viewmodelRoot.transform, "RightHand", new Vector3(0.16f, -0.07f, 0.02f), new Vector3(0.16f, 0.34f, 0.16f));

            var animator = viewmodelRoot.GetComponent<PlayerViewmodelAnimator>();
            if (animator == null)
            {
                animator = viewmodelRoot.AddComponent<PlayerViewmodelAnimator>();
            }

            AssignReference(animator, "playerMotor", playerMotor);
            AssignReference(animator, "playerCombatController", playerCombat);
            AssignReference(animator, "viewmodelRoot", viewmodelRoot.transform);
            AssignReference(animator, "leftHand", leftHand.transform);
            AssignReference(animator, "rightHand", rightHand.transform);
            AssignReference(playerCombat, "viewmodelAnimator", animator);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Player viewmodel setup completed.");
        }

        private static GameObject BuildHand(Transform parent, string name, Vector3 localPosition, Vector3 localScale)
        {
            var hand = parent.Find(name)?.gameObject;
            if (hand == null)
            {
                hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hand.name = name;
                hand.transform.SetParent(parent, false);
            }

            hand.layer = LayerMask.NameToLayer(GameLayers.PlayerViewModel);
            hand.transform.localPosition = localPosition;
            hand.transform.localScale = localScale;

            var collider = hand.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            return hand;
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

