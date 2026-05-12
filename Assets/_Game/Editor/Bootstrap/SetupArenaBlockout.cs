using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupArenaBlockout
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var level = GameObject.Find("Level");
            var player = GameObject.Find("Player");
            var enemy = GameObject.Find("Enemy_Prototype");
            var playerSpawn = GameObject.Find("PlayerSpawn");
            var enemySpawn = GameObject.Find("EnemySpawn_A");

            if (level == null || player == null || enemy == null || playerSpawn == null || enemySpawn == null)
            {
                throw new IOException("Required scene roots or actors are missing in FPS_Arena.unity.");
            }

            var arenaRoot = GetOrCreate("Arena", level.transform);
            arenaRoot.layer = LayerMask.NameToLayer(GameLayers.Environment);

            ClearChildren(arenaRoot.transform);

            CreateFloor(arenaRoot.transform);
            CreateWall(arenaRoot.transform, "Wall_North", new Vector3(0f, 2.5f, 20f), new Vector3(40f, 5f, 1f));
            CreateWall(arenaRoot.transform, "Wall_South", new Vector3(0f, 2.5f, -20f), new Vector3(40f, 5f, 1f));
            CreateWall(arenaRoot.transform, "Wall_East", new Vector3(20f, 2.5f, 0f), new Vector3(1f, 5f, 40f));
            CreateWall(arenaRoot.transform, "Wall_West", new Vector3(-20f, 2.5f, 0f), new Vector3(1f, 5f, 40f));

            CreateBlocker(arenaRoot.transform, "Blocker_Center", new Vector3(0f, 1f, 2f), new Vector3(5f, 2f, 5f));
            CreateBlocker(arenaRoot.transform, "Blocker_NorthWest", new Vector3(-10f, 1.25f, 9f), new Vector3(4f, 2.5f, 4f));
            CreateBlocker(arenaRoot.transform, "Blocker_NorthEast", new Vector3(10f, 1.25f, 10f), new Vector3(4f, 2.5f, 4f));
            CreateBlocker(arenaRoot.transform, "Blocker_SouthWest", new Vector3(-11f, 1f, -8f), new Vector3(6f, 2f, 3f));
            CreateBlocker(arenaRoot.transform, "Blocker_SouthEast", new Vector3(11f, 1f, -10f), new Vector3(6f, 2f, 3f));

            playerSpawn.transform.position = new Vector3(0f, 0f, -13f);
            enemySpawn.transform.position = new Vector3(0f, 0f, 12f);
            player.transform.position = playerSpawn.transform.position;
            enemy.transform.position = new Vector3(0f, 1f, 12f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Arena blockout setup completed.");
        }

        private static void CreateFloor(Transform parent)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.layer = LayerMask.NameToLayer(GameLayers.Environment);
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.layer = LayerMask.NameToLayer(GameLayers.Environment);
        }

        private static void CreateBlocker(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = name;
            blocker.transform.SetParent(parent, false);
            blocker.transform.position = position;
            blocker.transform.localScale = scale;
            blocker.layer = LayerMask.NameToLayer(GameLayers.Environment);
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

        private static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}

