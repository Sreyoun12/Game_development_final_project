#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ExitIsland.Blockout.Editor
{
    public static class ExitIslandBlockoutEditor
    {
        private const string BlockoutFolder = "Assets/ExitIsland";

        [MenuItem("Exit Island/Create First Milestone Blockout")]
        public static void CreateFirstMilestone()
        {
            EnsureFolder(BlockoutFolder);
            EnsureFolder(BlockoutFolder + "/Scenes");
            EnsureFolder(BlockoutFolder + "/Terrain");
            EnsureFolder(BlockoutFolder + "/Prefabs");
            EnsureFolder(BlockoutFolder + "/Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "ExitIsland_Blockout";

            CreateLighting();
            CreateTerrain();
            CreateOceanAndWater();
            CreateMajorLandmarks();
            CreateTemple();
            CreateCave();
            CreateRouteMarkers();
            CreatePlayer();
            ConfigureGameplaySystems();
            CreateValidationCamera();

            string scenePath = BlockoutFolder + "/Scenes/ExitIsland_Blockout.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Exit Island first-milestone blockout created at " + scenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        }

        [MenuItem("Exit Island/Apply Phase 2 Major Landmarks %#p")]
        public static void ApplyPhaseTwoBlockoutMenu()
        {
            ApplyPhaseTwoBlockout("Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity");
        }

        public static void ApplyPhaseTwoBlockout(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (scene.IsValid() == false)
            {
                Debug.LogError("Could not open the Exit Island blockout scene.");
                return;
            }

            GameObject existingLandmarks = GameObject.Find("Phase2_MajorLandmarks");
            if (existingLandmarks != null)
            {
                UnityEngine.Object.DestroyImmediate(existingLandmarks);
            }
            GameObject existingRoute = GameObject.Find("NaturalExplorationRoute");
            if (existingRoute != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRoute);
            }

            CreateMajorLandmarks();
            CreateRouteMarkers();
            ConfigureGameplaySystems();

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Exit Island Phase 2 major landmarks and route polish applied.");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        }

        [MenuItem("Exit Island/Validate Playable Blockout")]
        public static void ValidateBlockout()
        {
            int terrainCount = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).Length;
            int characterCount = UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Length;
            int colliderCount = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
            string[] requiredNames =
            {
                "Temple_Blockout",
                "Cave_Blockout_Explorable",
                "Pond",
                "River",
                "WaterfallPool",
                "WaterfallFace",
                "NaturalExplorationRoute"
            };

            foreach (string requiredName in requiredNames)
            {
                if (GameObject.Find(requiredName) == null)
                {
                    Debug.LogError("Validation failed: required object is missing: " + requiredName);
                    return;
                }
            }

            GameObject cave = GameObject.Find("Cave_Blockout_Explorable");
            Transform caveFloor = cave.transform.Find("CaveFloor");
            Transform caveCeiling = cave.transform.Find("CaveCeiling");
            Transform caveNorthWall = cave.transform.Find("CaveNorthWall");
            Transform caveSouthWall = cave.transform.Find("CaveSouthWall");

            if (caveFloor == null || caveCeiling == null || caveNorthWall == null || caveSouthWall == null)
            {
                Debug.LogError("Validation failed: cave structure is incomplete.");
                return;
            }

            float caveClearance = caveCeiling.position.y - (caveFloor.position.y + 0.4f);
            if (caveClearance < 1.8f)
            {
                Debug.LogError($"Validation failed: cave clearance is only {caveClearance:F1}m.");
                return;
            }

            if (terrainCount == 0)
            {
                Debug.LogError("Validation failed: no Terrain is present.");
                return;
            }

            if (characterCount == 0)
            {
                Debug.LogError("Validation failed: no CharacterController player is present.");
                return;
            }

            if (colliderCount < 20)
            {
                Debug.LogWarning("Validation warning: fewer than 20 colliders are present; inspect cave and temple boundaries.");
            }

            GameObject player = FindPlayablePlayer();
            GameObject puzzle = GameObject.Find("PuzzleMarker");
            if (player == null || player.GetComponent<CharacterController>() == null ||
                player.GetComponent<ExitIsland.Blockout.PlayerBlockoutController>() == null)
            {
                Debug.LogError("Validation failed: playable player with CharacterController and PlayerBlockoutController is missing.");
                return;
            }
            if (player.GetComponent<ExitIsland.Blockout.PlayerInteraction>() == null)
            {
                Debug.LogError("Validation failed: player interaction system is missing.");
                return;
            }
            if (player.GetComponent<ExitIsland.Blockout.IslandProgression>() == null)
            {
                Debug.LogError("Validation failed: island progression system is missing.");
                return;
            }
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            if (playerCamera == null ||
                playerCamera.GetComponent<ExitIsland.Blockout.PlayerCameraController>() == null)
            {
                Debug.LogError("Validation failed: third-person camera system is missing.");
                return;
            }
            if (puzzle == null || puzzle.GetComponent<ExitIsland.Blockout.CavePuzzleInteractable>() == null)
            {
                Debug.LogError("Validation failed: cave puzzle interaction is missing.");
                return;
            }
            GameObject altar = GameObject.Find("Altar");
            GameObject waterfallRelic = GameObject.Find("WaterfallRelic");
            if (altar == null || altar.GetComponent<ExitIsland.Blockout.TempleClueInteractable>() == null ||
                waterfallRelic == null ||
                waterfallRelic.GetComponent<ExitIsland.Blockout.WaterfallRelicInteractable>() == null)
            {
                Debug.LogError("Validation failed: vertical-slice clue or waterfall relic is missing.");
                return;
            }

            Debug.Log($"Exit Island blockout validation passed: terrain={terrainCount}, player={characterCount}, colliders={colliderCount}");
        }

        private static void ConfigureGameplaySystems()
        {
            GameObject player = FindPlayablePlayer();
            ExitIsland.Blockout.IslandProgression progression = null;
            if (player != null)
            {
                progression = player.GetComponent<ExitIsland.Blockout.IslandProgression>();
                if (progression == null)
                {
                    progression = player.AddComponent<ExitIsland.Blockout.IslandProgression>();
                }

                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null)
                {
                    controller.height = 1.8f;
                    controller.radius = 0.35f;
                    controller.center = new Vector3(0f, 0.9f, 0f);
                    controller.slopeLimit = 45f;
                    controller.stepOffset = 0.35f;
                    controller.skinWidth = 0.08f;
                    controller.minMoveDistance = 0f;
                }

                if (player.GetComponent<ExitIsland.Blockout.PlayerInteraction>() == null)
                {
                    player.AddComponent<ExitIsland.Blockout.PlayerInteraction>();
                }

                Camera playerCamera = player.GetComponentInChildren<Camera>();
                if (playerCamera != null &&
                    playerCamera.GetComponent<ExitIsland.Blockout.PlayerCameraController>() == null)
                {
                    playerCamera.gameObject.AddComponent<ExitIsland.Blockout.PlayerCameraController>();
                }
            }

            ConfigureTempleEntrance();
            ConfigureShortcutTerrain();

            GameObject altar = GameObject.Find("Altar");
            if (altar != null && progression != null)
            {
                ExitIsland.Blockout.TempleClueInteractable clue =
                    altar.GetComponent<ExitIsland.Blockout.TempleClueInteractable>();
                if (clue == null)
                {
                    clue = altar.AddComponent<ExitIsland.Blockout.TempleClueInteractable>();
                }

                Renderer altarRenderer = altar.GetComponent<Renderer>();
                if (altarRenderer != null)
                {
                    altarRenderer.sharedMaterial = CreateMaterial(
                        "Blockout_TempleClue",
                        new Color(0.82f, 0.58f, 0.2f),
                        0.15f,
                        0.65f);
                }
                clue.Configure(progression);
            }

            GameObject puzzle = GameObject.Find("PuzzleMarker");
            if (puzzle != null)
            {
                puzzle.transform.position = new Vector3(84f, 13.2f, 155f);
                Transform divider = puzzle.transform.parent != null
                    ? puzzle.transform.parent.Find("CaveChamberDivider")
                    : null;
                GameObject gate = divider != null ? divider.gameObject : GameObject.Find("CaveChamberDivider");
                if (gate != null)
                {
                    gate.transform.localScale = new Vector3(1.2f, 5f, 16f);
                }

                ExitIsland.Blockout.CavePuzzleInteractable cavePuzzle =
                    puzzle.GetComponent<ExitIsland.Blockout.CavePuzzleInteractable>();
                if (cavePuzzle == null)
                {
                    cavePuzzle = puzzle.AddComponent<ExitIsland.Blockout.CavePuzzleInteractable>();
                }
                cavePuzzle.Configure(progression, gate);
            }

            GameObject relicObject = GameObject.Find("WaterfallRelic");
            if (relicObject == null)
            {
                relicObject = GameObject.Find("Checkpoint_Waterfall");
            }
            if (relicObject != null && progression != null)
            {
                relicObject.name = "WaterfallRelic";
                relicObject.transform.position = new Vector3(125f, 10.7f, 190f);
                relicObject.transform.localScale = new Vector3(0.9f, 1.4f, 0.9f);

                BoxCollider relicCollider = relicObject.GetComponent<BoxCollider>();
                if (relicCollider == null)
                {
                    relicCollider = relicObject.AddComponent<BoxCollider>();
                }
                relicCollider.size = new Vector3(1.2f, 1.8f, 1.2f);

                Renderer relicRenderer = relicObject.GetComponent<Renderer>();
                if (relicRenderer != null)
                {
                    relicRenderer.sharedMaterial = CreateMaterial(
                        "Blockout_WaterfallRelic",
                        new Color(0.16f, 0.48f, 0.74f),
                        0.2f,
                        0.75f);
                }

                ExitIsland.Blockout.WaterfallRelicInteractable relic =
                    relicObject.GetComponent<ExitIsland.Blockout.WaterfallRelicInteractable>();
                if (relic == null)
                {
                    relic = relicObject.AddComponent<ExitIsland.Blockout.WaterfallRelicInteractable>();
                }
                relic.Configure(progression);
            }
        }

        internal static GameObject FindPlayablePlayer()
        {
            ExitIsland.Blockout.PlayerBlockoutController playerController =
                UnityEngine.Object.FindFirstObjectByType<ExitIsland.Blockout.PlayerBlockoutController>();
            return playerController != null
                ? playerController.gameObject
                : GameObject.Find("Player_Blockout");
        }

        private static void ConfigureTempleEntrance()
        {
            GameObject temple = GameObject.Find("Temple_Blockout");
            if (temple == null)
            {
                return;
            }

            Transform rearWall = temple.transform.Find("SanctuaryRearWall");
            if (rearWall == null)
            {
                rearWall = temple.transform.Find("Sanctuary");
            }
            if (rearWall != null)
            {
                rearWall.name = "SanctuaryRearWall";
                rearWall.position = new Vector3(125f, 13f, 48.5f);
                rearWall.localScale = new Vector3(15f, 8f, 1f);
            }

            ConfigureTempleSideWall(temple.transform, "SanctuaryWestWall", "Pillar_0",
                new Vector3(117.5f, 13f, 42f));
            ConfigureTempleSideWall(temple.transform, "SanctuaryEastWall", "Pillar_5",
                new Vector3(132.5f, 13f, 42f));

            Transform roof = temple.transform.Find("RoofTierOne");
            if (roof != null)
            {
                roof.localScale = new Vector3(15f, 2f, 13f);
            }

            Transform altar = temple.transform.Find("Altar");
            if (altar != null)
            {
                altar.position = new Vector3(125f, 9.6f, 42f);
            }
        }

        private static void ConfigureTempleSideWall(Transform temple, string wallName, string fallbackName, Vector3 position)
        {
            Transform wall = temple.Find(wallName);
            if (wall == null)
            {
                wall = temple.Find(fallbackName);
            }
            if (wall == null)
            {
                return;
            }

            wall.name = wallName;
            wall.position = position;
            wall.localScale = new Vector3(1f, 8f, 13f);
        }

        private static void ConfigureShortcutTerrain()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                return;
            }

            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            bool changed = false;

            for (int z = 0; z < resolution; z++)
            {
                float worldZ = terrain.transform.position.z + z / (resolution - 1f) * data.size.z;
                for (int x = 0; x < resolution; x++)
                {
                    float worldX = terrain.transform.position.x + x / (resolution - 1f) * data.size.x;
                    float meters = heights[z, x] * data.size.y;
                    float adjustedMeters = FlattenPath(
                        worldX,
                        worldZ,
                        100f,
                        155f,
                        125f,
                        190f,
                        6f,
                        9.5f,
                        meters);

                    if (Mathf.Abs(adjustedMeters - meters) > 0.02f)
                    {
                        heights[z, x] = adjustedMeters / data.size.y;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                data.SetHeights(0, 0, heights);
                EditorUtility.SetDirty(data);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void CreateLighting()
        {
            GameObject sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2f;
            sun.color = new Color(1f, 0.91f, 0.78f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunObject.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            GameObject volumeObject = new GameObject("Environment Volume");
            var volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;

            var existingProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(
                "Assets/Settings/SampleSceneProfile.asset");
            if (existingProfile != null)
            {
                volume.profile = existingProfile;
            }
        }

        private static void CreateTerrain()
        {
            TerrainData terrainData = new TerrainData();
            terrainData.name = "ExitIsland_BlockoutTerrain";
            terrainData.heightmapResolution = 257;
            terrainData.size = new Vector3(250f, 45f, 250f);
            terrainData.baseMapResolution = 256;
            terrainData.SetDetailResolution(128, 8);

            float[,] heights = new float[257, 257];
            for (int z = 0; z < 257; z++)
            {
                for (int x = 0; x < 257; x++)
                {
                    float wx = x / 256f * 250f;
                    float wz = z / 256f * 250f;

                    float dx = (wx - 125f) / 112f;
                    float dz = (wz - 125f) / 112f;
                    float radial = Mathf.Sqrt(dx * dx + dz * dz);
                    float meters;

                    if (radial > 1f)
                    {
                        meters = 1.2f;
                    }
                    else
                    {
                        float noise = (Mathf.PerlinNoise(wx * 0.035f, wz * 0.035f) - 0.5f) * 3f;
                        meters = Mathf.Lerp(1.6f, 7f, Mathf.Clamp01(1f - radial));
                        meters += noise;

                        meters += Gaussian(wx, wz, 58f, 172f, 45f, 18f);
                        meters += Gaussian(wx, wz, 155f, 205f, 38f, 28f);
                        meters += Gaussian(wx, wz, 42f, 125f, 32f, 16f);
                        meters += Gaussian(wx, wz, 125f, 215f, 30f, 20f);
                    }

                    meters = FlattenCircle(wx, wz, 125f, 40f, 20f, 7f, meters);
                    meters = FlattenCircle(wx, wz, 125f, 145f, 16f, 5f, meters);
                    meters = FlattenCircle(wx, wz, 125f, 190f, 14f, 10f, meters);
                    meters = FlattenCircle(wx, wz, 55f, 155f, 24f, 12f, meters);
                    meters = FlattenPath(wx, wz, 125f, 40f, 125f, 145f, 5f, 7f, meters);
                    meters = FlattenPath(wx, wz, 125f, 145f, 125f, 190f, 5f, 9f, meters);
                    meters = FlattenPath(wx, wz, 125f, 145f, 55f, 155f, 5f, 9f, meters);
                    meters = FlattenPath(wx, wz, 100f, 155f, 125f, 190f, 6f, 9.5f, meters);
                    meters = FlattenPath(wx, wz, 125f, 145f, 125f, 15f, 7f, 4.5f, meters);

                    heights[z, x] = Mathf.Clamp01(meters / 45f);
                }
            }

            terrainData.SetHeights(0, 0, heights);
            AssetDatabase.CreateAsset(terrainData, BlockoutFolder + "/Terrain/ExitIsland_BlockoutTerrain.asset");

            Terrain terrain = Terrain.CreateTerrainGameObject(terrainData).GetComponent<Terrain>();
            terrain.name = "ExitIsland_Terrain";
            terrain.transform.position = Vector3.zero;
            terrain.drawInstanced = false;
        }

        private static float Gaussian(float x, float z, float cx, float cz, float radius, float height)
        {
            float dx = (x - cx) / radius;
            float dz = (z - cz) / radius;
            return height * Mathf.Exp(-(dx * dx + dz * dz));
        }

        private static float FlattenCircle(float x, float z, float cx, float cz, float radius, float target, float current)
        {
            float distance = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
            if (distance >= radius)
            {
                return current;
            }

            float blend = Mathf.SmoothStep(0f, 1f, distance / radius);
            return Mathf.Lerp(target, current, blend);
        }

        private static float FlattenPath(float px, float pz, float ax, float az, float bx, float bz, float width, float target, float current)
        {
            Vector2 a = new Vector2(ax, az);
            Vector2 b = new Vector2(bx, bz);
            Vector2 p = new Vector2(px, pz);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
            Vector2 closest = a + ab * t;
            float distance = Vector2.Distance(p, closest);

            if (distance < width)
            {
                float blend = Mathf.SmoothStep(1f, 0f, distance / width);
                return Mathf.Lerp(current, target, blend);
            }

            return current;
        }

        private static void CreateOceanAndWater()
        {
            Material water = CreateMaterial("Blockout_Water", new Color(0.08f, 0.42f, 0.55f), 0.25f, 0.15f);

            CreateBox("Ocean", new Vector3(125f, 0.8f, 125f), new Vector3(390f, 1f, 390f), water, false);
            CreateBox("Pond", new Vector3(125f, 4.8f, 145f), new Vector3(26f, 0.35f, 18f), water, false);
            CreateBox("WaterfallPool", new Vector3(125f, 9.8f, 190f), new Vector3(20f, 0.35f, 16f), water, false);
            CreateBox("River", new Vector3(125f, 5.2f, 125f), new Vector3(7f, 0.25f, 138f), water, false);

            CreateBox("WaterfallFace", new Vector3(125f, 23f, 203f), new Vector3(14f, 26f, 1f), water, false);
        }

        private static void CreateMajorLandmarks()
        {
            Material rock = CreateMaterial("Blockout_Rock", new Color(0.22f, 0.21f, 0.18f), 0.05f, 0.85f);
            Material clay = CreateMaterial("Blockout_Riverbank", new Color(0.30f, 0.24f, 0.16f), 0.03f, 0.65f);
            Material cliff = CreateMaterial("Blockout_Cliff", new Color(0.28f, 0.26f, 0.21f), 0.04f, 0.8f);
            GameObject landmarks = new GameObject("Phase2_MajorLandmarks");

            CreateChildBox(landmarks, "WestMountainFoot", new Vector3(20f, 17f, 155f), new Vector3(34f, 12f, 55f), cliff);
            CreateChildBox(landmarks, "NorthCliffFoot", new Vector3(125f, 24f, 214f), new Vector3(58f, 26f, 20f), cliff);
            CreateChildBox(landmarks, "WaterfallRockLeft", new Vector3(114f, 20f, 200f), new Vector3(9f, 20f, 10f), rock);
            CreateChildBox(landmarks, "WaterfallRockRight", new Vector3(136f, 20f, 200f), new Vector3(9f, 20f, 10f), rock);
            CreateChildBox(landmarks, "WaterfallUpperShelf", new Vector3(125f, 31f, 204f), new Vector3(24f, 3f, 12f), rock);
            CreateChildBox(landmarks, "WaterfallPoolLip", new Vector3(125f, 10.5f, 198f), new Vector3(23f, 2f, 5f), rock);

            CreateChildBox(landmarks, "RiverWestBank", new Vector3(121.5f, 6f, 125f), new Vector3(3f, 2f, 70f), clay);
            CreateChildBox(landmarks, "RiverEastBank", new Vector3(128.5f, 6f, 125f), new Vector3(3f, 2f, 70f), clay);
            CreateChildBox(landmarks, "PondWestBank", new Vector3(111f, 6f, 145f), new Vector3(3f, 2f, 22f), clay);
            CreateChildBox(landmarks, "PondEastBank", new Vector3(139f, 6f, 145f), new Vector3(3f, 2f, 22f), clay);

            CreateChildBox(landmarks, "CaveOverhangLeft", new Vector3(44f, 18.5f, 155f), new Vector3(12f, 4f, 25f), rock);
            CreateChildBox(landmarks, "CaveOverhangRight", new Vector3(96f, 18.5f, 155f), new Vector3(12f, 4f, 25f), rock);

            GameObject templeSightline = CreateBox(
                "TempleSightline_Marker",
                new Vector3(125f, 9.5f, 105f),
                new Vector3(1.2f, 1.2f, 1.2f),
                CreateMaterial("Blockout_TempleSightline", new Color(0.82f, 0.64f, 0.18f), 0.1f, 0.4f),
                false);
            templeSightline.transform.SetParent(landmarks.transform);
        }

        private static void CreateTemple()
        {
            Material stone = CreateMaterial("Blockout_TempleStone", new Color(0.48f, 0.44f, 0.35f), 0.05f, 0.7f);
            Material darkStone = CreateMaterial("Blockout_TempleDarkStone", new Color(0.32f, 0.30f, 0.24f), 0.05f, 0.7f);

            GameObject temple = new GameObject("Temple_Blockout");

            CreateChildBox(temple, "TemplePlatform", new Vector3(125f, 8f, 40f), new Vector3(34f, 2f, 24f), stone);
            CreateChildBox(temple, "Sanctuary", new Vector3(125f, 13f, 42f), new Vector3(15f, 8f, 13f), stone);
            CreateChildBox(temple, "RoofTierOne", new Vector3(125f, 18f, 42f), new Vector3(12f, 2f, 10f), darkStone);
            CreateChildBox(temple, "RoofTierTwo", new Vector3(125f, 20.2f, 42f), new Vector3(8f, 2f, 7f), darkStone);
            CreateChildBox(temple, "Altar", new Vector3(125f, 9.6f, 38f), new Vector3(5f, 1.2f, 4f), darkStone);

            for (int i = 0; i < 6; i++)
            {
                float x = 112f + i * 5f;
                CreateChildBox(temple, "Pillar_" + i, new Vector3(x, 12f, 31f), new Vector3(1.4f, 6f, 1.4f), stone);
            }

            for (int i = 0; i < 8; i++)
            {
                CreateChildBox(temple, "ApproachStep_" + i,
                    new Vector3(125f, 7.2f - i * 0.32f, 28f - i * 1.3f),
                    new Vector3(12f - i * 0.35f, 0.35f, 1.5f),
                    stone);
            }

            CreateChildBox(temple, "LintelCarving", new Vector3(125f, 16f, 34.8f), new Vector3(7f, 1.2f, 0.7f), darkStone);

            CreateChildBox(temple, "WestRuins", new Vector3(103f, 8f, 57f), new Vector3(8f, 4f, 5f), stone);
            CreateChildBox(temple, "EastRuins", new Vector3(147f, 8f, 57f), new Vector3(8f, 4f, 5f), stone);
        }

        private static void CreateCave()
        {
            Material rock = CreateMaterial("Blockout_Rock", new Color(0.22f, 0.21f, 0.18f), 0.05f, 0.85f);
            GameObject cave = new GameObject("Cave_Blockout_Explorable");

            CreateChildBox(cave, "CaveFloor", new Vector3(70f, 11.8f, 155f), new Vector3(58f, 0.8f, 16f), rock);
            CreateChildBox(cave, "CaveSouthWall", new Vector3(70f, 14.5f, 147.5f), new Vector3(58f, 5.5f, 1.2f), rock);
            CreateChildBox(cave, "CaveNorthWall", new Vector3(70f, 14.5f, 162.5f), new Vector3(58f, 5.5f, 1.2f), rock);
            CreateChildBox(cave, "CaveCeiling", new Vector3(70f, 17.8f, 155f), new Vector3(58f, 1f, 16f), rock);

            for (int i = 0; i < 8; i++)
            {
                float x = 43f + i * 7f;
                CreateChildBox(cave, "EntranceRubble_" + i,
                    new Vector3(x, 13f, i % 2 == 0 ? 149f : 161f),
                    new Vector3(2.5f, 2f, 2.5f),
                    rock);
            }

            CreateChildBox(cave, "CaveChamberDivider", new Vector3(92f, 14f, 155f), new Vector3(1.2f, 5f, 10f), rock);
            CreateChildBox(cave, "PuzzleMarker", new Vector3(99f, 12.8f, 155f), new Vector3(2f, 2f, 2f),
                CreateMaterial("Blockout_CavePuzzle", new Color(0.35f, 0.75f, 0.75f), 0.1f, 0.5f));
        }

        private static void CreateRouteMarkers()
        {
            Material marker = CreateMaterial("Blockout_RouteMarker", new Color(0.18f, 0.65f, 0.28f), 0.2f, 0.5f);
            GameObject route = new GameObject("NaturalExplorationRoute");

            CreateRouteSegment(route, "TempleToPond", new Vector3(125f, 8f, 70f), new Vector3(125f, 8f, 145f), marker);
            CreateRouteSegment(route, "PondToWaterfall", new Vector3(125f, 6f, 145f), new Vector3(125f, 11f, 190f), marker);
            CreateRouteSegment(route, "PondToCave", new Vector3(125f, 6f, 145f), new Vector3(55f, 12.5f, 155f), marker);
            CreateRouteSegment(route, "CaveToWaterfallShortcut", new Vector3(100f, 12f, 155f), new Vector3(125f, 11f, 190f), marker);
            CreateRouteSegment(route, "BeachToTemple", new Vector3(125f, 4f, 15f), new Vector3(125f, 8f, 35f), marker);

            CreateCheckpoint(route, "Checkpoint_Beach", new Vector3(125f, 5f, 15f), marker);
            CreateCheckpoint(route, "Checkpoint_Temple", new Vector3(125f, 9f, 40f), marker);
            CreateCheckpoint(route, "Checkpoint_Pond", new Vector3(125f, 7f, 145f), marker);
            CreateCheckpoint(route, "Checkpoint_CaveEntrance", new Vector3(55f, 13f, 155f), marker);
            CreateCheckpoint(route, "Checkpoint_Waterfall", new Vector3(125f, 12f, 190f), marker);
        }

        private static void CreateRouteSegment(GameObject parent, string name, Vector3 start, Vector3 end, Material material)
        {
            Vector3 midpoint = (start + end) * 0.5f;
            Vector3 direction = end - start;
            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            segment.name = name;
            segment.transform.SetParent(parent.transform);
            segment.transform.position = midpoint;
            segment.transform.localScale = new Vector3(0.45f, direction.magnitude * 0.5f, 0.45f);
            segment.transform.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            segment.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(segment.GetComponent<Collider>());
        }

        private static void CreateCheckpoint(GameObject parent, string name, Vector3 position, Material material)
        {
            GameObject checkpoint = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            checkpoint.name = name;
            checkpoint.transform.SetParent(parent.transform);
            checkpoint.transform.position = position;
            checkpoint.transform.localScale = new Vector3(1.5f, 0.15f, 1.5f);
            checkpoint.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(checkpoint.GetComponent<Collider>());
        }

        private static void CreatePlayer()
        {
            GameObject player = new GameObject("Player_Blockout");
            player.transform.position = new Vector3(125f, 9.5f, 18f);

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.skinWidth = 0.035f;
            controller.stepOffset = 0.55f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            player.AddComponent<ExitIsland.Blockout.PlayerBlockoutController>();

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PlayerVisual";
            body.transform.SetParent(player.transform);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            Material playerMaterial = CreateMaterial("Blockout_Player", new Color(0.15f, 0.25f, 0.8f), 0.2f, 0.4f);
            body.GetComponent<Renderer>().sharedMaterial = playerMaterial;

            GameObject cameraObject = new GameObject("PlayerCamera");
            cameraObject.transform.SetParent(player.transform);
            cameraObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500f;
            camera.fieldOfView = 75f;
            camera.tag = "MainCamera";
            cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        }

        private static void CreateValidationCamera()
        {
            GameObject cameraObject = new GameObject("BlockoutValidationCamera");
            cameraObject.transform.position = new Vector3(125f, 45f, -40f);
            cameraObject.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.farClipPlane = 500f;
            camera.fieldOfView = 55f;
            cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camera.enabled = false;
        }

        private static void CreateChildBox(GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = CreateBox(name, position, scale, material, true);
            box.transform.SetParent(parent.transform);
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;

            if (!collider)
            {
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            }

            if (material != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = material;
            }

            return box;
        }

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = BlockoutFolder + "/Materials/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
#endif
