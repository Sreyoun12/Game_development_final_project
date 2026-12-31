#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    public static class LostInAngkorGameplaySetupEditor
    {
        private const string ScenePath = "Assets/Scenes/ExitIsland/ExitIsland_Blockout.unity";

        [MenuItem("Exit Island/Setup Lost in Angkor Three-Diamond Gameplay")]
        public static void SetupGameplay()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("A valid scene must be open before running the three-diamond gameplay setup.");
                return;
            }

            if (scene.path != ScenePath)
            {
                if (scene.isDirty)
                {
                    Debug.LogError("Save the current scene before opening ExitIsland_Blockout for gameplay setup.");
                    return;
                }

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    Debug.LogError("Could not open ExitIsland_Blockout.unity for gameplay setup.");
                    return;
                }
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

            if (!SetupDiamonds(scene, elementManager, gameManager) ||
                !SetupAncientHeart(scene, elementManager, gameManager))
            {
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtility.SetDirty(gameRoot);
            EditorUtility.SetDirty(elementManager);
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(playerInteraction);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Three-diamond gameplay is wired and saved in ExitIsland_Blockout.");
        }

        private static bool SetupDiamonds(
            Scene scene,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            string[] diamondNames =
            {
                "Gem_01_Fire_Ruby (1)",
                "Gem_02_Water_Sapphire",
                "Gem_04_Arcane_Amethyst"
            };
            GameObject[] diamondObjects = new GameObject[TempleElementManager.RequiredDiamondCount];
            for (int i = 0; i < diamondObjects.Length; i++)
            {
                diamondObjects[i] = FindRoot(scene, diamondNames[i]);
                if (diamondObjects[i] == null)
                {
                    Debug.LogError("Required diamond model is missing from the scene: " + diamondNames[i]);
                    return false;
                }
            }

            GameObject collectiblesRoot = FindRoot(scene, "Collectibles");
            if (collectiblesRoot == null)
            {
                collectiblesRoot = new GameObject("Collectibles");
                SceneManager.MoveGameObjectToScene(collectiblesRoot, scene);
                Undo.RegisterCreatedObjectUndo(collectiblesRoot, "Create Collectibles group");
            }

            foreach (GemDiscoveryInteractable legacyGem in FindAllInScene<GemDiscoveryInteractable>(scene))
            {
                Undo.RecordObject(legacyGem, "Disable legacy gem interaction");
                legacyGem.enabled = false;
                EditorUtility.SetDirty(legacyGem);
            }

            foreach (DiamondCollectible existingDiamond in FindAllInScene<DiamondCollectible>(scene))
            {
                if (System.Array.IndexOf(diamondObjects, existingDiamond.gameObject) < 0)
                {
                    Undo.RecordObject(existingDiamond, "Disable extra diamond interaction");
                    existingDiamond.enabled = false;
                    EditorUtility.SetDirty(existingDiamond);
                }
            }

            for (int i = 0; i < diamondObjects.Length; i++)
            {
                GameObject diamondObject = diamondObjects[i];
                diamondObject.transform.SetParent(collectiblesRoot.transform, true);
                DiamondCollectible diamond = diamondObject.GetComponent<DiamondCollectible>();
                if (diamond == null)
                {
                    diamond = Undo.AddComponent<DiamondCollectible>(diamondObject);
                }

                Undo.RecordObject(diamond, "Configure Diamond " + (i + 1));
                diamond.Configure(i, elementManager, gameManager);
                EditorUtility.SetDirty(diamond);
            }

            EditorUtility.SetDirty(collectiblesRoot);
            return true;
        }

        private static bool SetupAncientHeart(
            Scene scene,
            TempleElementManager elementManager,
            LostInAngkorGameManager gameManager)
        {
            GameObject altarObject = FindRoot(scene, "Altar");
            if (altarObject == null)
            {
                altarObject = FindRoot(scene, "Cambodian_Gemstone_Sanctuary");
            }

            if (altarObject == null)
            {
                Debug.LogError("The scene's existing altar or gemstone sanctuary is missing; the Ancient Heart was not created.");
                return false;
            }

            GameObject finalAltarGroup = FindChild(altarObject.transform, "FinalAltar")?.gameObject;
            if (finalAltarGroup == null)
            {
                finalAltarGroup = new GameObject("FinalAltar");
                finalAltarGroup.transform.SetParent(altarObject.transform, false);
                Undo.RegisterCreatedObjectUndo(finalAltarGroup, "Create FinalAltar group");
            }

            GameObject heartObject = FindRoot(scene, "AncientHeart");
            if (heartObject == null)
            {
                heartObject = new GameObject("AncientHeart");
                heartObject.transform.SetParent(finalAltarGroup.transform, false);
                heartObject.transform.localPosition = Vector3.up * 1.4f;
                Undo.RegisterCreatedObjectUndo(heartObject, "Create Ancient Heart interaction");
            }
            else if (heartObject.transform.parent != finalAltarGroup.transform)
            {
                heartObject.transform.SetParent(finalAltarGroup.transform, true);
            }

            SphereCollider trigger = heartObject.GetComponent<SphereCollider>();
            if (trigger == null)
            {
                trigger = Undo.AddComponent<SphereCollider>(heartObject);
            }
            trigger.isTrigger = true;

            GameObject gateRoot = FindRoot(scene, "Bayon_Entrance_Gate");
            TempleGateUnlockController gateway = gateRoot != null
                ? gateRoot.GetComponentInChildren<TempleGateUnlockController>(true)
                : null;
            if (gateway == null)
            {
                Debug.LogError("The existing Bayon entrance gateway is missing its unlock controller.");
                return false;
            }

            Undo.RecordObject(gateway, "Configure final gateway");
            gateway.Configure(elementManager, gateway.transform);

            VictoryAltar victoryAltar = heartObject.GetComponent<VictoryAltar>();
            if (victoryAltar == null)
            {
                victoryAltar = Undo.AddComponent<VictoryAltar>(heartObject);
            }
            Undo.RecordObject(victoryAltar, "Configure final altar");
            victoryAltar.Configure(elementManager, gameManager, gateway);

            AncientHeartInteractable heart = heartObject.GetComponent<AncientHeartInteractable>();
            if (heart == null)
            {
                heart = Undo.AddComponent<AncientHeartInteractable>(heartObject);
            }
            Undo.RecordObject(heart, "Configure Ancient Heart");
            heart.Configure(elementManager, gameManager, victoryAltar, 3f);
            gameManager.ConfigureGateway(gateway);
            EditorUtility.SetDirty(gateway);
            EditorUtility.SetDirty(heart);
            EditorUtility.SetDirty(victoryAltar);
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(finalAltarGroup);
            return true;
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
