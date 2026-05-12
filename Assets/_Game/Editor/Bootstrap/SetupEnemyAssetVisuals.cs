using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaiGame.EditorTools.Bootstrap
{
    public static class SetupEnemyAssetVisuals
    {
        private const string ScenePath = "Assets/_Game/Scenes/FPS_Arena.unity";
        private const string ModelPath = "Assets/_Game/Art/Enemies/AnimatedRobot/Robot.fbx";
        private const string ControllerPath = "Assets/_Game/Art/Enemies/AnimatedRobot/RobotEnemy.controller";
        private const string MaterialFolder = "Assets/_Game/Materials";
        private const string BodyMaterialPath = "Assets/_Game/Materials/Enemy_RobotBody.mat";
        private const string AccentMaterialPath = "Assets/_Game/Materials/Enemy_RobotAccent.mat";

        public static void Execute()
        {
            ConfigureModelImport();
            EnsureMaterialFolder();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var enemy = FindSceneObject("Enemy_Prototype");
            if (enemy == null)
            {
                throw new IOException("Enemy_Prototype was not found.");
            }

            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelPrefab == null)
            {
                throw new IOException($"Model prefab not found at '{ModelPath}'.");
            }

            var animationClips = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
                .OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__"))
                .ToArray();

            var controller = BuildController(animationClips);
            ReplacePrimitiveVisuals(enemy);

            var visualRoot = GetOrCreate("ImportedVisualRoot", enemy.transform);
            visualRoot.layer = LayerMask.NameToLayer(GameLayers.Enemy);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

            ClearChildren(visualRoot.transform);

            var instance = PrefabUtility.InstantiatePrefab(modelPrefab, scene) as GameObject;
            if (instance == null)
            {
                throw new IOException("Failed to instantiate imported Robot.fbx.");
            }

            instance.name = "RobotModel";
            instance.transform.SetParent(visualRoot.transform, false);
            instance.layer = LayerMask.NameToLayer(GameLayers.Enemy);
            SetLayerRecursively(instance.transform, LayerMask.NameToLayer(GameLayers.Enemy));

            var animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = controller;

            ApplyRobotMaterials(instance.transform);
            FitImportedModelToEnemy(instance.transform);

            var binder = enemy.GetComponentInChildren<EnemyAssetVisualBinder>(true);
            if (binder == null)
            {
                binder = visualRoot.AddComponent<EnemyAssetVisualBinder>();
            }

            AssignReference(binder, "enemyMotor", enemy.GetComponent<EnemyMotor>());
            AssignReference(binder, "enemyHealth", enemy.GetComponent<EnemyHealth>());
            AssignReference(binder, "animator", animator);
            AssignReference(binder, "modelRoot", instance.transform);
            AssignVector3(binder, "modelLocalOffset", instance.transform.localPosition);
            AssignFloat(binder, "scaleMultiplier", instance.transform.localScale.x);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at '{ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Enemy asset visuals setup completed. Imported clips: {string.Join(", ", animationClips.Select(x => x.name))}");
        }

        private static void ConfigureModelImport()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                throw new IOException($"Model importer not found at '{ModelPath}'.");
            }

            importer.globalScale = 1f;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            importer.importConstraints = false;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            ConfigureClipLooping(importer);
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildController(AnimationClip[] clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            while (controller.layers.Length > 1)
            {
                controller.RemoveLayer(controller.layers.Length - 1);
            }

            var stateMachine = controller.layers[0].stateMachine;
            for (var i = stateMachine.states.Length - 1; i >= 0; i--)
            {
                stateMachine.RemoveState(stateMachine.states[i].state);
            }

            EnsureParameter(controller, "MoveSpeed", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "IsRecovering", AnimatorControllerParameterType.Bool);

            var idleClip = FindClip(clips, "idle") ?? clips.FirstOrDefault();
            var moveClip = FindClip(clips, "walk", "run", "move") ?? clips.Skip(1).FirstOrDefault() ?? idleClip;

            if (idleClip == null)
            {
                throw new IOException("No animation clips found in Robot.fbx.");
            }

            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            stateMachine.defaultState = idleState;

            if (moveClip != null && moveClip != idleClip)
            {
                var moveState = stateMachine.AddState("Move");
                moveState.motion = moveClip;

                var toMove = idleState.AddTransition(moveState);
                toMove.hasExitTime = false;
                toMove.duration = 0.1f;
                toMove.AddCondition(AnimatorConditionMode.Greater, 0.2f, "MoveSpeed");

                var toIdle = moveState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.1f;
                toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "MoveSpeed");
            }

            controller.layers[0].defaultWeight = 1f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip FindClip(AnimationClip[] clips, params string[] tokens)
        {
            return clips.FirstOrDefault(clip =>
            {
                var lower = clip.name.ToLowerInvariant();
                return tokens.Any(token => lower.Contains(token));
            });
        }

        private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            if (controller.parameters.Any(parameter => parameter.name == name))
            {
                return;
            }

            controller.AddParameter(name, type);
        }

        private static void ReplacePrimitiveVisuals(GameObject enemy)
        {
            var oldVisualRoot = enemy.transform.Find("VisualRoot");
            if (oldVisualRoot != null)
            {
                Object.DestroyImmediate(oldVisualRoot.gameObject);
            }
        }

        private static void FitImportedModelToEnemy(Transform modelRoot)
        {
            var renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                modelRoot.localPosition = Vector3.zero;
                modelRoot.localScale = Vector3.one;
                return;
            }

            var combinedBounds = CalculateModelLocalBounds(modelRoot, renderers);
            var currentHeight = Mathf.Max(0.01f, combinedBounds.size.y);
            var targetHeight = 1.75f;
            var scale = targetHeight / currentHeight;
            var scaledCenter = combinedBounds.center * scale;
            var scaledExtents = combinedBounds.extents * scale;
            var scaledMin = scaledCenter - scaledExtents;

            modelRoot.localScale = Vector3.one * scale;
            modelRoot.localPosition = new Vector3(
                -scaledCenter.x,
                -scaledMin.y,
                -scaledCenter.z);
        }

        private static Bounds CalculateModelLocalBounds(Transform modelRoot, Renderer[] renderers)
        {
            var combinedBounds = TransformRendererBoundsToLocal(modelRoot, renderers[0]);
            for (var i = 1; i < renderers.Length; i++)
            {
                combinedBounds.Encapsulate(TransformRendererBoundsToLocal(modelRoot, renderers[i]));
            }

            return combinedBounds;
        }

        private static Bounds TransformRendererBoundsToLocal(Transform modelRoot, Renderer renderer)
        {
            var localBounds = renderer.localBounds;
            var matrix = modelRoot.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            var corners = new[]
            {
                new Vector3(localBounds.min.x, localBounds.min.y, localBounds.min.z),
                new Vector3(localBounds.min.x, localBounds.min.y, localBounds.max.z),
                new Vector3(localBounds.min.x, localBounds.max.y, localBounds.min.z),
                new Vector3(localBounds.min.x, localBounds.max.y, localBounds.max.z),
                new Vector3(localBounds.max.x, localBounds.min.y, localBounds.min.z),
                new Vector3(localBounds.max.x, localBounds.min.y, localBounds.max.z),
                new Vector3(localBounds.max.x, localBounds.max.y, localBounds.min.z),
                new Vector3(localBounds.max.x, localBounds.max.y, localBounds.max.z)
            };

            var transformed = matrix.MultiplyPoint3x4(corners[0]);
            var bounds = new Bounds(transformed, Vector3.zero);
            for (var i = 1; i < corners.Length; i++)
            {
                bounds.Encapsulate(matrix.MultiplyPoint3x4(corners[i]));
            }

            return bounds;
        }

        private static void ApplyRobotMaterials(Transform modelRoot)
        {
            var bodyMaterial = GetOrCreateMaterial(BodyMaterialPath, new Color(0.56f, 0.61f, 0.67f), new Color(0.05f, 0.06f, 0.07f), 0.08f);
            var accentMaterial = GetOrCreateMaterial(AccentMaterialPath, new Color(0.3f, 0.96f, 1f), new Color(0.12f, 0.42f, 0.48f), 0.48f);

            var renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                var lowerName = renderer.name.ToLowerInvariant();
                var material = lowerName.Contains("eye") || lowerName.Contains("visor") || lowerName.Contains("screen")
                    ? accentMaterial
                    : bodyMaterial;

                var materials = new Material[renderer.sharedMaterials.Length > 0 ? renderer.sharedMaterials.Length : 1];
                for (var index = 0; index < materials.Length; index++)
                {
                    materials[index] = material;
                }

                renderer.sharedMaterials = materials;
            }
        }

        private static Material GetOrCreateMaterial(string path, Color albedo, Color emission, float metallic)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", albedo);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", albedo);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.42f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigureClipLooping(ModelImporter importer)
        {
            var defaultClips = importer.defaultClipAnimations;
            if (defaultClips == null || defaultClips.Length == 0)
            {
                return;
            }

            var configured = new ModelImporterClipAnimation[defaultClips.Length];
            for (var i = 0; i < defaultClips.Length; i++)
            {
                var clip = defaultClips[i];
                var name = clip.name.ToLowerInvariant();
                var shouldLoop = name.Contains("idle") || name.Contains("walk") || name.Contains("run") || name.Contains("standing");

                clip.loopTime = shouldLoop;
                clip.loopPose = shouldLoop;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalOrientation = true;
                configured[i] = clip;
            }

            importer.clipAnimations = configured;
        }

        private static void EnsureMaterialFolder()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Game", "Materials");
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

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (var i = 0; i < root.childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i), layer);
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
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

        private static void AssignReference(Object target, string propertyName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignVector3(Object target, string propertyName, Vector3 value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.vector3Value = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignFloat(Object target, string propertyName, float value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.floatValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

