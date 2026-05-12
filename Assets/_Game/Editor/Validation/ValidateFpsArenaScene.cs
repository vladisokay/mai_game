using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Validation
{
    public static class ValidateFpsArenaScene
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var errors = new List<string>();

            var bootstrap = Object.FindFirstObjectByType<PrototypeSceneBootstrap>();
            Require(bootstrap != null, errors, "PrototypeSceneBootstrap is missing.");

            var player = GameObject.Find("Player");
            var mainCamera = Camera.main;
            var waveDirector = Object.FindFirstObjectByType<WaveDirector>();
            var gameUiController = Object.FindFirstObjectByType<GameUiController>();
            var audioController = Object.FindFirstObjectByType<GameAudioController>();
            var healthPickup = FindSceneObject("HealthPickup_Template");
            var enemyTemplate = FindSceneObject("Enemy_Prototype");

            Require(player != null, errors, "Player is missing.");
            Require(mainCamera != null, errors, "Main Camera is missing.");
            Require(waveDirector != null, errors, "WaveDirector is missing.");
            Require(gameUiController != null, errors, "GameUiController is missing.");
            Require(audioController != null, errors, "GameAudioController is missing.");
            Require(healthPickup != null, errors, "HealthPickup_Template is missing.");
            Require(enemyTemplate != null, errors, "Enemy_Prototype is missing.");

            if (bootstrap != null)
            {
                Require(bootstrap.SystemsRoot != null, errors, "PrototypeSceneBootstrap.systemsRoot is missing.");
                Require(bootstrap.LevelRoot != null, errors, "PrototypeSceneBootstrap.levelRoot is missing.");
                Require(bootstrap.SpawnRoot != null, errors, "PrototypeSceneBootstrap.spawnRoot is missing.");
                Require(bootstrap.UIRoot != null, errors, "PrototypeSceneBootstrap.uiRoot is missing.");
                Require(bootstrap.PlayerSpawn != null, errors, "PrototypeSceneBootstrap.playerSpawn is missing.");
            }

            if (player != null)
            {
                Require(player.GetComponent<FpsPlayerMotor>() != null, errors, "Player is missing FpsPlayerMotor.");
                Require(player.GetComponent<FpsPlayerLook>() != null, errors, "Player is missing FpsPlayerLook.");
                Require(player.GetComponent<PlayerSpeedTracker>() != null, errors, "Player is missing PlayerSpeedTracker.");
                Require(player.GetComponent<PlayerCombatController>() != null, errors, "Player is missing PlayerCombatController.");
                Require(player.GetComponent<PlayerHealth>() != null, errors, "Player is missing PlayerHealth.");
            }

            if (enemyTemplate != null)
            {
                Require(!enemyTemplate.activeSelf, errors, "Enemy_Prototype should stay disabled as runtime template.");
                Require(enemyTemplate.GetComponent<EnemyMotor>() != null, errors, "Enemy_Prototype is missing EnemyMotor.");
                Require(enemyTemplate.GetComponent<EnemyHealth>() != null, errors, "Enemy_Prototype is missing EnemyHealth.");
                Require(enemyTemplate.GetComponent<EnemyCombatController>() != null, errors, "Enemy_Prototype is missing EnemyCombatController.");
                Require(enemyTemplate.GetComponentInChildren<EnemyAssetVisualBinder>(true) != null, errors, "Enemy_Prototype is missing EnemyAssetVisualBinder.");
            }

            if (healthPickup != null)
            {
                Require(!healthPickup.activeSelf, errors, "HealthPickup_Template should stay disabled as runtime template.");
                Require(healthPickup.GetComponent<HealthPickup>() != null, errors, "HealthPickup_Template is missing HealthPickup.");
                Require(healthPickup.GetComponent<SphereCollider>() != null, errors, "HealthPickup_Template is missing SphereCollider.");
            }

            if (waveDirector != null)
            {
                Require(HasObjectReference(waveDirector, "sceneBootstrap"), errors, "WaveDirector.sceneBootstrap is missing.");
                Require(HasObjectReference(waveDirector, "playerMotor"), errors, "WaveDirector.playerMotor is missing.");
                Require(HasObjectReference(waveDirector, "playerLook"), errors, "WaveDirector.playerLook is missing.");
                Require(HasObjectReference(waveDirector, "playerHealth"), errors, "WaveDirector.playerHealth is missing.");
                Require(HasObjectReference(waveDirector, "enemyTemplate"), errors, "WaveDirector.enemyTemplate is missing.");
                Require(HasObjectReference(waveDirector, "enemyRoot"), errors, "WaveDirector.enemyRoot is missing.");
                Require(HasObjectReference(waveDirector, "pickupTemplate"), errors, "WaveDirector.pickupTemplate is missing.");
                Require(HasObjectReference(waveDirector, "pickupRoot"), errors, "WaveDirector.pickupRoot is missing.");
            }

            var enemySpawnCount = CountNamedChildren(bootstrap != null ? bootstrap.SpawnRoot : null, "EnemySpawn_");
            var pickupSpawnCount = CountNamedChildren(bootstrap != null ? bootstrap.SpawnRoot : null, "HealPickupSpawn_");
            Require(enemySpawnCount >= 3, errors, $"Expected at least 3 EnemySpawn_ markers, found {enemySpawnCount}.");
            Require(pickupSpawnCount >= 4, errors, $"Expected at least 4 HealPickupSpawn_ markers, found {pickupSpawnCount}.");

            if (errors.Count > 0)
            {
                throw new IOException("FPS_Arena validation failed:\n - " + string.Join("\n - ", errors));
            }

            Debug.Log($"FPS_Arena validation passed. Scene: {scene.path}, EnemySpawns: {enemySpawnCount}, HealSpawns: {pickupSpawnCount}");
        }

        private static int CountNamedChildren(Transform root, string prefix)
        {
            if (root == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < root.childCount; i++)
            {
                if (root.GetChild(i).name.StartsWith(prefix))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasObjectReference(Object target, string propertyName)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            return property != null && property.objectReferenceValue != null;
        }

        private static GameObject FindSceneObject(string name)
        {
            var objects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (var i = 0; i < objects.Length; i++)
            {
                var candidate = objects[i];
                if (candidate == null || candidate.name != name)
                {
                    continue;
                }

                if (!candidate.scene.IsValid())
                {
                    continue;
                }

                return candidate;
            }

            return null;
        }

        private static void Require(bool condition, List<string> errors, string message)
        {
            if (!condition)
            {
                errors.Add(message);
            }
        }
    }
}

