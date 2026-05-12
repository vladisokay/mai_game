using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupArenaVisuals
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";
        private const string MaterialsFolder = "Assets/_Game/Materials";

        public static void Execute()
        {
            EnsureFolder("Assets/_Game", "Materials");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var floorMaterial = GetOrCreateMaterial("Arena_Floor.mat", new Color(0.18f, 0.2f, 0.23f), 0f);
            var wallMaterial = GetOrCreateMaterial("Arena_Wall.mat", new Color(0.32f, 0.34f, 0.39f), 0f);
            var blockerMaterial = GetOrCreateMaterial("Arena_Blocker.mat", new Color(0.54f, 0.39f, 0.2f), 0f);
            var enemyMaterial = GetOrCreateMaterial("Enemy_Body.mat", new Color(0.92f, 0.24f, 0.18f), 0.15f);
            var enemyAccentMaterial = GetOrCreateMaterial("Enemy_Accent.mat", new Color(0.98f, 0.76f, 0.31f), 0.9f);
            var handsMaterial = GetOrCreateMaterial("Viewmodel_Hands.mat", new Color(0.84f, 0.77f, 0.68f), 0f);

            ApplyArenaMaterials(floorMaterial, wallMaterial, blockerMaterial);
            ApplyViewmodelMaterials(handsMaterial);
            SetupEnemyVisuals(enemyMaterial, enemyAccentMaterial);
            TuneDirectionalLight();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Arena visuals setup completed.");
        }

        private static void ApplyArenaMaterials(Material floorMaterial, Material wallMaterial, Material blockerMaterial)
        {
            AssignMaterial("Floor", floorMaterial);
            AssignMaterial("Wall_North", wallMaterial);
            AssignMaterial("Wall_South", wallMaterial);
            AssignMaterial("Wall_East", wallMaterial);
            AssignMaterial("Wall_West", wallMaterial);
            AssignMaterial("Blocker_Center", blockerMaterial);
            AssignMaterial("Blocker_NorthWest", blockerMaterial);
            AssignMaterial("Blocker_NorthEast", blockerMaterial);
            AssignMaterial("Blocker_SouthWest", blockerMaterial);
            AssignMaterial("Blocker_SouthEast", blockerMaterial);
        }

        private static void ApplyViewmodelMaterials(Material handsMaterial)
        {
            AssignMaterial("LeftHand", handsMaterial);
            AssignMaterial("RightHand", handsMaterial);
        }

        private static void SetupEnemyVisuals(Material enemyMaterial, Material enemyAccentMaterial)
        {
            var enemy = FindSceneObject("Enemy_Prototype");
            if (enemy == null)
            {
                throw new IOException("Enemy_Prototype was not found.");
            }

            enemy.layer = LayerMask.NameToLayer(GameLayers.Enemy);

            var rootRenderer = enemy.GetComponent<Renderer>();
            if (rootRenderer != null)
            {
                Object.DestroyImmediate(rootRenderer);
            }

            var rootFilter = enemy.GetComponent<MeshFilter>();
            if (rootFilter != null)
            {
                Object.DestroyImmediate(rootFilter);
            }

            var visualRoot = GetOrCreate("VisualRoot", enemy.transform);
            visualRoot.layer = LayerMask.NameToLayer(GameLayers.Enemy);
            visualRoot.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

            var torso = BuildPart(visualRoot.transform, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1f, 0f), new Vector3(0.7f, 0.95f, 0.52f), enemyMaterial);
            var head = BuildPart(visualRoot.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.98f, 0.06f), new Vector3(0.48f, 0.46f, 0.48f), enemyAccentMaterial);
            var leftArm = BuildPart(visualRoot.transform, PrimitiveType.Cube, "LeftArm", new Vector3(-0.52f, 1.15f, 0f), new Vector3(0.22f, 0.82f, 0.22f), enemyMaterial);
            var rightArm = BuildPart(visualRoot.transform, PrimitiveType.Cube, "RightArm", new Vector3(0.52f, 1.15f, 0f), new Vector3(0.22f, 0.82f, 0.22f), enemyMaterial);
            var leftLeg = BuildPart(visualRoot.transform, PrimitiveType.Cube, "LeftLeg", new Vector3(-0.2f, 0.38f, 0f), new Vector3(0.24f, 0.76f, 0.24f), enemyMaterial);
            var rightLeg = BuildPart(visualRoot.transform, PrimitiveType.Cube, "RightLeg", new Vector3(0.2f, 0.38f, 0f), new Vector3(0.24f, 0.76f, 0.24f), enemyMaterial);
            var faceplate = BuildPart(visualRoot.transform, PrimitiveType.Cube, "Faceplate", new Vector3(0f, 1.97f, 0.26f), new Vector3(0.24f, 0.08f, 0.06f), enemyAccentMaterial);

            var visualController = enemy.GetComponentInChildren<EnemyVisualController>(true);
            if (visualController == null)
            {
                visualController = visualRoot.AddComponent<EnemyVisualController>();
            }

            AssignReference(visualController, "enemyMotor", enemy.GetComponent<EnemyMotor>());
            AssignReference(visualController, "enemyHealth", enemy.GetComponent<EnemyHealth>());
            AssignReference(visualController, "visualRoot", visualRoot.transform);
            AssignReference(visualController, "torso", torso.transform);
            AssignReference(visualController, "head", head.transform);
            AssignReference(visualController, "leftArm", leftArm.transform);
            AssignReference(visualController, "rightArm", rightArm.transform);
            AssignReference(visualController, "leftLeg", leftLeg.transform);
            AssignReference(visualController, "rightLeg", rightLeg.transform);
            AssignArrayReferences(visualController, "bodyRenderers", new[]
            {
                torso.GetComponent<Renderer>(),
                head.GetComponent<Renderer>(),
                leftArm.GetComponent<Renderer>(),
                rightArm.GetComponent<Renderer>(),
                leftLeg.GetComponent<Renderer>(),
                rightLeg.GetComponent<Renderer>(),
                faceplate.GetComponent<Renderer>()
            });
            AssignReference(enemy.GetComponent<EnemyHealth>(), "visualController", visualController);
        }

        private static GameObject BuildPart(Transform parent, PrimitiveType primitiveType, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            var part = parent.Find(name)?.gameObject;
            if (part == null)
            {
                part = GameObject.CreatePrimitive(primitiveType);
                part.name = name;
                part.transform.SetParent(parent, false);
            }

            part.layer = LayerMask.NameToLayer(GameLayers.Enemy);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = localScale;

            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            return part;
        }

        private static void TuneDirectionalLight()
        {
            var light = GameObject.Find("Directional Light");
            if (light == null)
            {
                return;
            }

            var directional = light.GetComponent<Light>();
            if (directional == null)
            {
                return;
            }

            directional.color = new Color(1f, 0.96f, 0.9f);
            directional.intensity = 1.35f;
            light.transform.rotation = Quaternion.Euler(42f, -26f, 0f);
        }

        private static void AssignMaterial(string objectName, Material material)
        {
            var sceneObject = GameObject.Find(objectName);
            if (sceneObject == null)
            {
                return;
            }

            var renderer = sceneObject.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private static Material GetOrCreateMaterial(string fileName, Color color, float emission)
        {
            var path = $"{MaterialsFolder}/{fileName}";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(GetPreferredShader());
                AssetDatabase.CreateAsset(material, path);
            }

            ApplyColor(material, color);
            ApplyEmission(material, color * emission);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Shader GetPreferredShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Diffuse");
        }

        private static void ApplyColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private static void ApplyEmission(Material material, Color emissionColor)
        {
            if (!material.HasProperty("_EmissionColor"))
            {
                return;
            }

            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor);
        }

        private static GameObject FindSceneObject(string name)
        {
            var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (var i = 0; i < allObjects.Length; i++)
            {
                var candidate = allObjects[i];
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

        private static void EnsureFolder(string parent, string name)
        {
            var fullPath = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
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

        private static void AssignArrayReferences(Object target, string propertyName, Object[] values)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.arraySize = values.Length;

            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

