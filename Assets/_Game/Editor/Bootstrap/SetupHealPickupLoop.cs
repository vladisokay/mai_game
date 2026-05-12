using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupHealPickupLoop
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";
        private const string MaterialsFolder = "Assets/_Game/Materials";
        private const string PickupCoreMaterialPath = MaterialsFolder + "/Pickup_HealCore.mat";
        private const string PickupCrossMaterialPath = MaterialsFolder + "/Pickup_HealCross.mat";
        private const string PickupHaloMaterialPath = MaterialsFolder + "/Pickup_HealHalo.mat";

        public static void Execute()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var spawns = GameObject.Find("Spawns");
            var systems = GameObject.Find("Systems");
            var waveDirectorObject = GameObject.Find("WaveDirector");
            if (spawns == null || systems == null || waveDirectorObject == null)
            {
                throw new IOException("Heal pickup setup is missing Spawns, Systems, or WaveDirector.");
            }

            var pickupRoot = GetOrCreate("Pickups", systems.transform);
            var pickupTemplate = BuildPickupTemplate(pickupRoot.transform);
            pickupTemplate.SetActive(false);

            BuildMarker(spawns.transform, "HealPickupSpawn_A", new Vector3(0f, 0f, -2f));
            BuildMarker(spawns.transform, "HealPickupSpawn_B", new Vector3(-8f, 0f, 4f));
            BuildMarker(spawns.transform, "HealPickupSpawn_C", new Vector3(8f, 0f, 5f));
            BuildMarker(spawns.transform, "HealPickupSpawn_D", new Vector3(0f, 0f, 11f));
            BuildMarker(spawns.transform, "EnemySpawn_A", new Vector3(0f, 0f, 8f));
            BuildMarker(spawns.transform, "EnemySpawn_B", new Vector3(-6f, 0f, 11f));
            BuildMarker(spawns.transform, "EnemySpawn_C", new Vector3(6f, 0f, 11f));

            var waveDirector = waveDirectorObject.GetComponent<WaveDirector>();
            if (waveDirector == null)
            {
                throw new IOException("WaveDirector component not found.");
            }

            AssignReference(waveDirector, "pickupTemplate", pickupTemplate.transform);
            AssignReference(waveDirector, "pickupRoot", pickupRoot.transform);
            AssignLayerMask(waveDirector, "enemySpawnBlockerMask", LayerMask.GetMask(GameLayers.Environment));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Heal pickup loop setup completed.");
        }

        private static GameObject BuildPickupTemplate(Transform parent)
        {
            var pickup = parent.Find("HealthPickup_Template")?.gameObject;
            if (pickup == null)
            {
                pickup = new GameObject("HealthPickup_Template");
                pickup.transform.SetParent(parent, false);
            }

            pickup.layer = LayerMask.NameToLayer(GameLayers.Player);
            pickup.transform.localPosition = Vector3.zero;

            var collider = pickup.GetComponent<SphereCollider>();
            if (collider == null)
            {
                collider = pickup.AddComponent<SphereCollider>();
            }

            collider.isTrigger = true;
            collider.radius = 0.7f;

            var script = pickup.GetComponent<HealthPickup>();
            if (script == null)
            {
                script = pickup.AddComponent<HealthPickup>();
            }

            var visualRoot = GetOrCreate("Visual", pickup.transform);
            visualRoot.transform.localPosition = Vector3.up * 1.2f;

            var core = BuildPrimitive(visualRoot.transform, PrimitiveType.Cube, "Core", new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.3f, 0.3f), Vector3.zero);
            var barVertical = BuildPrimitive(visualRoot.transform, PrimitiveType.Cube, "Cross_Vertical", new Vector3(0f, 0f, 0f), new Vector3(0.16f, 0.78f, 0.16f), Vector3.zero);
            var barHorizontal = BuildPrimitive(visualRoot.transform, PrimitiveType.Cube, "Cross_Horizontal", new Vector3(0f, 0f, 0f), new Vector3(0.78f, 0.16f, 0.16f), Vector3.zero);
            var barDepth = BuildPrimitive(visualRoot.transform, PrimitiveType.Cube, "Cross_Depth", new Vector3(0f, 0f, 0f), new Vector3(0.16f, 0.16f, 0.78f), Vector3.zero);
            var halo = BuildPrimitive(visualRoot.transform, PrimitiveType.Cylinder, "Halo", new Vector3(0f, -0.34f, 0f), new Vector3(0.82f, 0.035f, 0.82f), Vector3.zero);
            var coreMaterial = GetOrCreatePickupMaterial(PickupCoreMaterialPath, new Color(0.08f, 0.82f, 0.28f), 0.75f);
            var crossMaterial = GetOrCreatePickupMaterial(PickupCrossMaterialPath, new Color(0.42f, 1f, 0.56f), 1.4f);
            var haloMaterial = GetOrCreatePickupMaterial(PickupHaloMaterialPath, new Color(0.12f, 0.46f, 0.18f), 0.18f);

            AssignReference(script, "visualRoot", visualRoot.transform);
            ApplyPickupMaterial(core, coreMaterial);
            ApplyPickupMaterial(barVertical, crossMaterial);
            ApplyPickupMaterial(barHorizontal, crossMaterial);
            ApplyPickupMaterial(barDepth, crossMaterial);
            ApplyPickupMaterial(halo, haloMaterial);

            return pickup;
        }

        private static GameObject BuildPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 localScale, Vector3 localEulerAngles)
        {
            var part = parent.Find(name)?.gameObject;
            if (part == null)
            {
                part = GameObject.CreatePrimitive(type);
                part.name = name;
                part.transform.SetParent(parent, false);
            }

            part.layer = LayerMask.NameToLayer(GameLayers.PlayerViewModel);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(localEulerAngles);
            part.transform.localScale = localScale;

            var partCollider = part.GetComponent<Collider>();
            if (partCollider != null)
            {
                Object.DestroyImmediate(partCollider);
            }

            return part;
        }

        private static Material GetOrCreatePickupMaterial(string assetPath, Color color, float emissionStrength)
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Game", "Materials");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emissionStrength);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplyPickupMaterial(GameObject target, Material material)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null || material == null)
            {
                return;
            }

            renderer.sharedMaterial = material;
        }

        private static void BuildMarker(Transform parent, string name, Vector3 position)
        {
            var marker = GetOrCreate(name, parent);
            marker.layer = LayerMask.NameToLayer(GameLayers.Player);
            marker.transform.position = position;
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

