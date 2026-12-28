#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    public static class LostInAngkorGameplaySetupEditor
    {
        private const string ScenePath = "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity";
        private const string PnWRoot = "Assets/ExitIsland/Imported/(P&W)Temple_Edition/Prefabs/";
        private const string GemRoot = "Assets/ExitIsland/Imported/";

        [MenuItem("Exit Island/Setup Lost in Angkor 4-Gem Gameplay")]
        public static void SetupGameplay()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
            {
                Debug.LogError("Open ExitIsland_Blockout.unity before running the four-gem gameplay setup.");
                return;
            }

            PlayerBlockoutController player = FindInScene<PlayerBlockoutController>(scene);
            if (player == null)
            {
                Debug.LogError("The active scene needs its existing PlayerBlockoutController before setup.");
                return;
            }

            GameObject gameRoot = FindRoot(scene, "LostInAngkor_Gameplay");
            if (gameRoot == null)
            {
                gameRoot = new GameObject("LostInAngkor_Gameplay");
                Undo.RegisterCreatedObjectUndo(gameRoot, "Create Lost in Angkor gameplay");
            }

            TempleElementManager elementManager = FindInScene<TempleElementManager>(scene);
            if (elementManager == null)
            {
                elementManager = Undo.AddComponent<TempleElementManager>(gameRoot);
            }

            LostInAngkorGameManager gameManager = FindInScene<LostInAngkorGameManager>(scene);
            if (gameManager == null)
            {
                gameManager = Undo.AddComponent<LostInAngkorGameManager>(gameRoot);
            }

            PlayerInteraction playerInteraction = player.GetComponent<PlayerInteraction>();
            if (playerInteraction == null)
            {
                playerInteraction = Undo.AddComponent<PlayerInteraction>(player.gameObject);
            }

            Undo.RecordObject(gameManager, "Wire Lost in Angkor gameplay");
            Undo.RecordObject(player, "Wire player gameplay");
            Undo.RecordObject(playerInteraction, "Wire player interaction");
            gameManager.ConfigureReferences(elementManager, player, playerInteraction);
            player.ConfigureGameManager(gameManager);
            playerInteraction.ConfigureGameManager(gameManager);

            DisableLegacyVerticalSliceInteractions(scene);
            SetupTempleAndGems(scene, elementManager, gameManager);
            SetupAncientHeart(scene, elementManager, gameManager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtility.SetDirty(gameRoot);
            EditorUtility.SetDirty(elementManager);
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(playerInteraction);
            Debug.Log("Four-gem gameplay is wired into ExitIsland_Blockout. Save the scene to keep the setup.");
        }

        private static void SetupTempleAndGems(
            Scene scene,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            GameObject lightTemple = FindRoot(scene, "Temple_Blockout");
            if (lightTemple == null)
            {
                lightTemple = CreateTempleSite(scene, "Temple_Blockout", new Vector3(125f, 0f, 42f));
            }

            Transform altar = FindChild(lightTemple.transform, "Altar");
            Vector3 lightGemPosition = altar != null
                ? altar.position + Vector3.up * 1.4f
                : lightTemple.transform.position + Vector3.up * 2f;
            EnsureGem(
                scene,
                lightTemple.transform,
                "Gem_01_Fire_Ruby",
                "Gem_01_Fire_Ruby_Unity_FullSetup_1024/Prefabs/Gem_01_Fire_Ruby.prefab",
                TempleElement.Fire,
                lightGemPosition,
                elementManager,
                gameManager);

            SetupAdditionalTemple(
                scene,
                "TempleOfWisdom_Site",
                "Gem_02_Water_Sapphire",
                "Gem_02_Water_Sapphire_Unity_FullSetup_1024/Prefabs/Gem_02_Water_Sapphire.prefab",
                TempleElement.Water,
                new Vector3(48f, 0f, 82f),
                elementManager,
                gameManager);
            SetupAdditionalTemple(
                scene,
                "TempleOfNature_Site",
                "Gem_03_Earth_Emerald",
                "Gem_03_Earth_Emerald_Unity_FullSetup_1024/Prefabs/Gem_03_Earth_Emerald.prefab",
                TempleElement.Wind,
                new Vector3(202f, 0f, 92f),
                elementManager,
                gameManager);
            SetupAdditionalTemple(
                scene,
                "TempleOfShadows_Site",
                "Gem_04_Arcane_Amethyst",
                "Gem_04_Arcane_Amethyst_Unity_FullSetup_1024/Prefabs/Gem_04_Arcane_Amethyst.prefab",
                TempleElement.Earth,
                new Vector3(74f, 0f, 155f),
                elementManager,
                gameManager);
        }

        private static void SetupAdditionalTemple(
            Scene scene,
            string siteName,
            string gemName,
            string prefabRelativePath,
            TempleElement element,
            Vector3 position,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            GameObject site = FindRoot(scene, siteName);
            if (site == null)
            {
                site = CreateTempleSite(scene, siteName, position);
            }

            Vector3 gemPosition = site.transform.position + Vector3.up * 2f;
            EnsureGem(
                scene,
                site.transform,
                gemName,
                prefabRelativePath,
                element,
                gemPosition,
                elementManager,
                gameManager);
        }

        private static GameObject CreateTempleSite(Scene scene, string name, Vector3 position)
        {
            position.y = SampleGroundHeight(position);
            GameObject site = new GameObject(name);
            SceneManager.MoveGameObjectToScene(site, scene);
            site.transform.position = position;
            Undo.RegisterCreatedObjectUndo(site, "Create " + name);

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "GemPedestal";
            pedestal.transform.SetParent(site.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            pedestal.transform.localScale = new Vector3(1.4f, 0.65f, 1.4f);
            UnityEngine.Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(pedestal, "Create gem pedestal");

            AddTempleArchitecture(site.transform);
            return site;
        }

        private static void AddTempleArchitecture(Transform site)
        {
            GameObject floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PnWRoot + "Basic/Platforms/6x6x.25_Floor_A.prefab");
            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PnWRoot + "Basic/Walls/Basic_Pillar_1A.prefab");
            GameObject archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PnWRoot + "High_Detailed/Archs/HD_Arch_1A.prefab");

            if (floorPrefab != null)
            {
                InstantiateArchitecture(floorPrefab, site, "TempleFloor", new Vector3(0f, 0.12f, 0f), Vector3.zero);
            }

            if (pillarPrefab != null)
            {
                InstantiateArchitecture(pillarPrefab, site, "Pillar_Left", new Vector3(-2.2f, 0.1f, 1.8f), Vector3.zero);
                InstantiateArchitecture(pillarPrefab, site, "Pillar_Right", new Vector3(2.2f, 0.1f, 1.8f), Vector3.zero);
            }

            if (archPrefab != null)
            {
                InstantiateArchitecture(archPrefab, site, "TempleArch", new Vector3(0f, 0.1f, 1.8f), Vector3.zero);
            }
        }

        private static void InstantiateArchitecture(
            GameObject prefab,
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localEulerAngles)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localEulerAngles = localEulerAngles;
            Undo.RegisterCreatedObjectUndo(instance, "Place " + name);
        }

        private static void EnsureGem(
            Scene scene,
            Transform parent,
            string gemName,
            string prefabRelativePath,
            TempleElement element,
            Vector3 position,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            GemDiscoveryInteractable gem = FindGem(scene, element);
            if (gem == null)
            {
                GameObject prefab = EnsureGemPrefab(prefabRelativePath);
                if (prefab == null)
                {
                    Debug.LogError("Could not load imported gem prefab: " + GemRoot + prefabRelativePath);
                    return;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = gemName;
                gem = Undo.AddComponent<GemDiscoveryInteractable>(instance);
            }

            Undo.RecordObject(gem, "Configure " + gemName);
            gem.transform.SetParent(parent, true);
            gem.transform.position = position;
            gem.Configure(elementManager, gameManager, element, 3.25f);
            EditorUtility.SetDirty(gem);
        }

        private static GameObject EnsureGemPrefab(string prefabRelativePath)
        {
            string prefabPath = GemRoot + prefabRelativePath;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                return prefab;
            }

            GameObject previousSelection = Selection.activeGameObject;
            string setupFolder = prefabRelativePath.Substring(0, prefabRelativePath.IndexOf("/Prefabs/", StringComparison.Ordinal));
            switch (setupFolder)
            {
                case "Gem_01_Fire_Ruby_Unity_FullSetup_1024":
                    ElementalGems.Editor.Gem_01_Fire_Ruby_Setup.SetupGem();
                    break;
                case "Gem_02_Water_Sapphire_Unity_FullSetup_1024":
                    ElementalGems.Editor.Gem_02_Water_Sapphire_Setup.SetupGem();
                    break;
                case "Gem_03_Earth_Emerald_Unity_FullSetup_1024":
                    ElementalGems.Editor.Gem_03_Earth_Emerald_Setup.SetupGem();
                    break;
                case "Gem_04_Arcane_Amethyst_Unity_FullSetup_1024":
                    ElementalGems.Editor.Gem_04_Arcane_Amethyst_Setup.SetupGem();
                    break;
                default:
                    throw new InvalidOperationException("Unknown gem setup folder: " + setupFolder);
            }

            GameObject generatedInstance = Selection.activeGameObject;
            string expectedName = prefabRelativePath.Substring(prefabRelativePath.LastIndexOf('/') + 1)
                .Replace(".prefab", string.Empty);
            if (generatedInstance != null &&
                generatedInstance != previousSelection &&
                generatedInstance.name == expectedName &&
                PrefabUtility.IsPartOfPrefabInstance(generatedInstance))
            {
                UnityEngine.Object.DestroyImmediate(generatedInstance);
            }

            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        private static void SetupAncientHeart(
            Scene scene,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            GameObject temple = FindRoot(scene, "Temple_Blockout");
            Transform altar = temple != null ? FindChild(temple.transform, "Altar") : null;
            Vector3 heartPosition = altar != null
                ? altar.position + new Vector3(0f, 1.8f, 6f)
                : new Vector3(125f, SampleGroundHeight(new Vector3(125f, 0f, 48f)) + 2f, 48f);

            GameObject gatewayObject = FindRoot(scene, "Gateway_AncientHeart");
            if (gatewayObject == null)
            {
                gatewayObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gatewayObject.name = "Gateway_AncientHeart";
                SceneManager.MoveGameObjectToScene(gatewayObject, scene);
                gatewayObject.transform.position = heartPosition + Vector3.forward * 4f;
                gatewayObject.transform.localScale = new Vector3(5f, 5f, 0.8f);
                Undo.RegisterCreatedObjectUndo(gatewayObject, "Create Ancient Heart gateway");
            }

            TempleGateUnlockController gateway = gatewayObject.GetComponent<TempleGateUnlockController>();
            if (gateway == null)
            {
                gateway = Undo.AddComponent<TempleGateUnlockController>(gatewayObject);
            }
            Undo.RecordObject(gateway, "Configure Ancient Heart gateway");
            gateway.Configure(elementManager, gatewayObject.transform);

            GameObject heartObject = FindRoot(scene, "AncientHeart");
            if (heartObject == null)
            {
                heartObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                heartObject.name = "AncientHeart";
                SceneManager.MoveGameObjectToScene(heartObject, scene);
                heartObject.transform.position = heartPosition;
                heartObject.transform.localScale = Vector3.one * 1.4f;
                Undo.RegisterCreatedObjectUndo(heartObject, "Create Ancient Heart");
            }

            SphereCollider trigger = heartObject.GetComponent<SphereCollider>();
            if (trigger == null)
            {
                trigger = Undo.AddComponent<SphereCollider>(heartObject);
            }
            trigger.isTrigger = true;

            AncientHeartInteractable heart = heartObject.GetComponent<AncientHeartInteractable>();
            if (heart == null)
            {
                heart = Undo.AddComponent<AncientHeartInteractable>(heartObject);
            }
            Undo.RecordObject(heart, "Configure Ancient Heart");
            heart.Configure(elementManager, gateway, gameManager, 3f);
            gameManager.ConfigureGateway(gateway);
            EditorUtility.SetDirty(gateway);
            EditorUtility.SetDirty(heart);
            EditorUtility.SetDirty(gameManager);
        }

        private static void DisableLegacyVerticalSliceInteractions(Scene scene)
        {
            foreach (IslandProgression progression in FindAllInScene<IslandProgression>(scene))
            {
                progression.enabled = false;
                EditorUtility.SetDirty(progression);
            }

            foreach (TempleClueInteractable clue in FindAllInScene<TempleClueInteractable>(scene))
            {
                clue.enabled = false;
                EditorUtility.SetDirty(clue);
            }

            foreach (CavePuzzleInteractable puzzle in FindAllInScene<CavePuzzleInteractable>(scene))
            {
                puzzle.enabled = false;
                EditorUtility.SetDirty(puzzle);
            }

            foreach (WaterfallRelicInteractable relic in FindAllInScene<WaterfallRelicInteractable>(scene))
            {
                relic.enabled = false;
                EditorUtility.SetDirty(relic);
            }

            foreach (ElementCollectible collectible in FindAllInScene<ElementCollectible>(scene))
            {
                collectible.enabled = false;
                EditorUtility.SetDirty(collectible);
            }
        }

        private static float SampleGroundHeight(Vector3 position)
        {
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain == null)
            {
                return position.y;
            }

            return terrain.SampleHeight(position) + terrain.transform.position.y;
        }

        private static GemDiscoveryInteractable FindGem(Scene scene, TempleElement element)
        {
            foreach (GemDiscoveryInteractable gem in FindAllInScene<GemDiscoveryInteractable>(scene))
            {
                if (gem.Element == element)
                {
                    return gem;
                }
            }

            return null;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null)
                {
                    return component;
                }
            }

            return null;
        }

        private static T[] FindAllInScene<T>(Scene scene) where T : Component
        {
            var found = new System.Collections.Generic.List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                found.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return found.ToArray();
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform child = FindChild(root.transform, name);
                if (child != null)
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        private static Transform FindChild(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = FindChild(parent.GetChild(i), name);
                if (child != null)
                {
                    return child;
                }
            }

            return null;
        }
    }
}
#endif
