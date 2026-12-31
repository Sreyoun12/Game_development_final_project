#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    [InitializeOnLoad]
    internal static class ExitIslandDemoStartup
    {
        static ExitIslandDemoStartup()
        {
            EditorApplication.delayCall += PrepareCleanEditorSession;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += PrepareCleanEditorSession;
        }

        private static void PrepareCleanEditorSession()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("Exit Island demo setup skipped because the open scene has unsaved changes. Run Exit Island > Prepare Five Hour Demo after saving.");
                return;
            }

            const string scenePath = "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity";
            if (SceneManager.GetActiveScene().path == scenePath)
            {
                var player = ExitIslandBlockoutEditor.FindPlayablePlayer();
                var animator = player != null ? player.GetComponentInChildren<Animator>() : null;
                if (animator != null && animator.avatar != null && animator.avatar.isValid &&
                    animator.runtimeAnimatorController != null)
                    return;
            }

            ExitIslandDemoPolishEditor.PrepareDemo();
        }
    }

    public static class ExitIslandDemoPolishEditor
    {
        private const string ScenePath = "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity";
        private const string VegetationPath = "Assets/ExitIsland/Prefabs/Vegetation/";

        [MenuItem("Exit Island/Prepare Five Hour Demo")]
        public static void PrepareDemo()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("Could not open the Exit Island blockout scene.");
                return;
            }

            var player = ExitIslandBlockoutEditor.FindPlayablePlayer();
            if (player == null)
            {
                Debug.LogError("Could not find a playable player in ExitIsland_Blockout.");
                return;
            }

            if (player.GetComponent<CharacterController>() == null ||
                player.GetComponent<PlayerBlockoutController>() == null)
            {
                Debug.LogError("The playable player is incomplete; it needs a CharacterController and PlayerBlockoutController.");
                return;
            }

            SetupPlayerCharacter(player);

            // This is the generated group from this tool, so refresh only that group on rerun.
            var previousFraming = GameObject.Find("Demo_JungleFraming");
            if (previousFraming != null)
                Object.DestroyImmediate(previousFraming);
            PlaceJungleFraming();

            SetupAtmosphere();
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("Exit Island demo setup saved: playable blockout, jungle framing, and atmospheric lighting.");
            ExitIslandBlockoutEditor.ValidateBlockout();
        }

        private static void SetupPlayerCharacter(GameObject player)
        {
            const string modelPath = "Assets/ExitIsland/Imported/Characters/Player/Erika Archer.fbx";
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            Avatar importedAvatar = FindHumanoidAvatar(modelPath);
            if (importer != null && (importedAvatar == null ||
                importer.animationType != ModelImporterAnimationType.Human ||
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel))
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }

            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogWarning("Erika Archer model could not be loaded; keeping the existing player visual.");
                return;
            }

            var character = player.transform.Find("Player_RealisticVisual");
            if (character == null)
            {
                character = new GameObject("Player_RealisticVisual").transform;
                character.SetParent(player.transform, false);
            }

            for (int i = character.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(character.GetChild(i).gameObject);

            var capsule = player.transform.Find("PlayerVisual");
            if (capsule != null) capsule.gameObject.SetActive(false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Erika Archer";
            model.transform.SetParent(character, false);
            model.SetActive(true);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                renderer.enabled = true;
                renderer.forceRenderingOff = false;
                for (var node = renderer.transform; node != null && node != player.transform; node = node.parent)
                    node.gameObject.SetActive(true);
            }
            if (renderers.Length == 0)
            {
                var fallback = player.transform.Find("PlayerVisual");
                if (fallback != null) fallback.gameObject.SetActive(true);
                Debug.LogError("Erika Archer imported without renderers. Re-enabled the visible fallback so the player remains visible.");
                return;
            }
            ConfigureCharacterMaterials(renderers);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                float scale = 1.72f / Mathf.Max(0.01f, bounds.size.y);
                model.transform.localScale = Vector3.one * scale;
                // Imported skinned-mesh bounds can carry a bind-pose world offset in edit mode.
                // Keep the FBX root at the CharacterController origin to avoid burying the model.
                model.transform.localPosition = Vector3.zero;
            }

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                animator.avatar = FindHumanoidAvatar(modelPath);
            if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                Debug.LogWarning("Erika Archer imported without a usable Humanoid Avatar; the model is present but movement animation setup was skipped.");
                return;
            }

            const string animations = "Assets/ExitIsland/Imported/Characters/Player/Animations/";
            string[] animationPaths =
            {
                animations + "idle.fbx", animations + "X Bot@Walking.fbx",
                animations + "X Bot@Running.fbx", animations + "X Bot@Jump.fbx",
                animations + "X Bot@Jumping Down.fbx", animations + "X Bot@Landing.fbx"
            };
            ConfigureAnimationImports(animationPaths);
            var idle = FindClip(animationPaths[0], "idle");
            var walk = FindClip(animationPaths[1], "walk");
            var run = FindClip(animationPaths[2], "run");
            var jump = FindClip(animationPaths[3], "jump");
            var falling = FindClip(animationPaths[4], "jumping down");
            var landing = FindClip(animationPaths[5], "land");
            if (idle == null || walk == null || run == null || jump == null || falling == null || landing == null)
            {
                Debug.LogWarning("One or more imported movement clips are missing; the character model is still assigned.");
                return;
            }

            const string controllerPath = "Assets/ExitIsland/Player/ExitIslandPlayer.controller";
            if (!AssetDatabase.IsValidFolder("Assets/ExitIsland/Player"))
                AssetDatabase.CreateFolder("Assets/ExitIsland", "Player");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            controller.parameters = new AnimatorControllerParameter[0];
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Falling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Landed", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            foreach (var transition in sm.anyStateTransitions)
                sm.RemoveAnyStateTransition(transition);
            foreach (var oldState in sm.states)
            {
                foreach (var transition in oldState.state.transitions)
                    oldState.state.RemoveTransition(transition);
                sm.RemoveState(oldState.state);
                Object.DestroyImmediate(oldState.state, true);
            }
            var locomotion = sm.AddState("Locomotion");
            var jumpState = sm.AddState("Jump");
            var fallingState = sm.AddState("Falling");
            var landState = sm.AddState("Landing");
            sm.defaultState = locomotion;

            BlendTree blend = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
                if (asset is BlendTree existingBlend) { blend = existingBlend; break; }
            if (blend == null)
            {
                blend = new BlendTree();
                AssetDatabase.AddObjectToAsset(blend, controller);
            }
            blend.name = "Idle Walk Run";
            blend.blendType = BlendTreeType.Simple1D;
            blend.blendParameter = "MoveSpeed";
            blend.useAutomaticThresholds = false;
            blend.children = new ChildMotion[0];
            blend.AddChild(idle, 0f);
            blend.AddChild(walk, 0.5f);
            blend.AddChild(run, 1f);
            locomotion.motion = blend;
            jumpState.motion = jump;
            fallingState.motion = falling;
            landState.motion = landing;

            var toJump = sm.AddAnyStateTransition(jumpState);
            toJump.hasExitTime = false;
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            var toFalling = jumpState.AddTransition(fallingState);
            toFalling.hasExitTime = false;
            toFalling.AddCondition(AnimatorConditionMode.If, 0f, "Falling");
            var fallToLand = fallingState.AddTransition(landState);
            fallToLand.hasExitTime = false;
            fallToLand.AddCondition(AnimatorConditionMode.If, 0f, "Landed");
            var toLand = jumpState.AddTransition(landState);
            toLand.hasExitTime = false;
            toLand.AddCondition(AnimatorConditionMode.If, 0f, "Landed");
            var toMove = landState.AddTransition(locomotion);
            toMove.hasExitTime = true;
            toMove.exitTime = 0.9f;
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(controller);
        }

        private static AnimationClip FindClip(string path, string namePart)
        {
            AnimationClip fallback = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(asset is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                if (fallback == null) fallback = clip;
                if (clip.name.ToLowerInvariant().Contains(namePart)) return clip;
            }
            return fallback;
        }

        private static void ConfigureAnimationImports(string[] paths)
        {
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                if (importer.animationType == ModelImporterAnimationType.Human &&
                    importer.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel) continue;

                importer.animationType = ModelImporterAnimationType.Human;
                // The clips use the X Bot hierarchy, which differs from Erika's model.
                // Give each clip its own Humanoid Avatar so Unity can retarget it.
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
        }

        private static Avatar FindHumanoidAvatar(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Avatar avatar && avatar.isValid && avatar.isHuman) return avatar;
            return null;
        }

        private static void ConfigureCharacterMaterials(Renderer[] renderers)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            const string folder = "Assets/ExitIsland/Materials/Character";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/ExitIsland/Materials", "Character");

            foreach (var renderer in renderers)
            {
                var sourceMaterials = renderer.sharedMaterials;
                var convertedMaterials = new Material[sourceMaterials.Length];
                for (int i = 0; i < sourceMaterials.Length; i++)
                {
                    var source = sourceMaterials[i];
                    string label = source != null ? source.name : renderer.name + "_" + i;
                    string safeName = label.Replace(" ", "_").Replace("(", "").Replace(")", "");
                    string path = folder + "/Erika_" + safeName + ".mat";
                    var converted = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (converted == null)
                    {
                        converted = new Material(shader) { name = "Erika_" + safeName };
                        if (source != null)
                        {
                            converted.CopyPropertiesFromMaterial(source);
                            Color baseColor = source.HasProperty("_BaseColor")
                                ? source.GetColor("_BaseColor")
                                : source.HasProperty("_Color") ? source.color : Color.white;
                            converted.SetColor("_BaseColor", baseColor);
                            Texture baseMap = source.HasProperty("_BaseMap")
                                ? source.GetTexture("_BaseMap")
                                : source.HasProperty("_MainTex") ? source.mainTexture : null;
                            if (baseMap != null) converted.SetTexture("_BaseMap", baseMap);
                        }
                        else
                        {
                            converted.SetColor("_BaseColor", i == 0
                                ? new Color(0.52f, 0.34f, 0.24f)
                                : new Color(0.30f, 0.34f, 0.25f));
                        }
                        converted.shader = shader;
                        AssetDatabase.CreateAsset(converted, path);
                    }
                    convertedMaterials[i] = converted;
                }
                renderer.sharedMaterials = convertedMaterials;
            }
        }

        private static void PlaceJungleFraming()
        {
            var terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            var root = new GameObject("Demo_JungleFraming");
            var trees = AssetDatabase.LoadAssetAtPath<GameObject>(VegetationPath + "island_tree_02.prefab");
            var pachira = AssetDatabase.LoadAssetAtPath<GameObject>(VegetationPath + "pachira_aquatica_01.prefab");
            var fern = AssetDatabase.LoadAssetAtPath<GameObject>(VegetationPath + "fern_02.prefab");
            var boulder = AssetDatabase.LoadAssetAtPath<GameObject>(VegetationPath + "boulder_01.prefab");

            // Frame the temple from its flanks and rear while leaving the approach open.
            Add(trees, root.transform, terrain, new Vector3(101, 0, 42), 1.65f, 18);
            Add(pachira, root.transform, terrain, new Vector3(149, 0, 43), 1.5f, -24);
            Add(trees, root.transform, terrain, new Vector3(108, 0, 67), 1.35f, 44);
            Add(trees, root.transform, terrain, new Vector3(143, 0, 69), 1.5f, -35);
            Add(pachira, root.transform, terrain, new Vector3(116, 0, 74), 1.2f, 62);
            Add(pachira, root.transform, terrain, new Vector3(135, 0, 77), 1.3f, -58);

            // Fern and boulder clusters add scale and break up the blockout edges.
            Vector3[] details =
            {
                new Vector3(104, 0, 48), new Vector3(110, 0, 72), new Vector3(140, 0, 73),
                new Vector3(150, 0, 50), new Vector3(98, 0, 60), new Vector3(153, 0, 63),
                new Vector3(58, 0, 148), new Vector3(58, 0, 163), new Vector3(82, 0, 146),
                new Vector3(88, 0, 164), new Vector3(54, 0, 155), new Vector3(94, 0, 148),
                new Vector3(55, 0, 151), new Vector3(56, 0, 159),
                new Vector3(91, 0, 151), new Vector3(91, 0, 159)
            };
            for (int i = 0; i < details.Length; i++)
            {
                bool caveRock = i >= 12;
                bool rock = caveRock || i % 3 == 0;
                Add(rock ? boulder : fern, root.transform, terrain, details[i],
                    caveRock ? 0.65f : rock ? 0.8f : 1.1f, (i * 37) % 360);
            }
        }

        private static void Add(GameObject prefab, Transform parent, Terrain terrain,
            Vector3 position, float scale, float yaw)
        {
            if (prefab == null) return;
            Vector3 world = position;
            world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null) return;
            instance.name = prefab.name + "_Demo";
            instance.transform.SetParent(parent);
            instance.transform.SetPositionAndRotation(world, Quaternion.Euler(0, yaw, 0));
            instance.transform.localScale = Vector3.one * scale;
        }

        private static void SetupAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.16f, 0.20f, 0.17f);
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.26f, 0.31f, 0.30f);
            RenderSettings.ambientEquatorColor = new Color(0.12f, 0.16f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.045f, 0.055f, 0.045f);

            var sun = GameObject.Find("Sun");
            if (sun != null && sun.TryGetComponent(out Light light))
            {
                light.color = new Color(1f, 0.83f, 0.66f);
                light.intensity = 1.5f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.82f;
            }
        }
    }
}
#endif
