#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    /// <summary>Rebuilds only the Temple_Blockout architecture with P&W Temple Edition assets.</summary>
    public static class ExitIslandPWTempleRebuildEditor
    {
        private const string ScenePath = "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity";
        private const string Pack = "Assets/ExitIsland/Imported/(P&W)Temple_Edition/Prefabs/";
        private const string ReconstructionName = "Temple_PW_Reconstruction";

        [InitializeOnLoadMethod]
        private static void MeasureTemplePrefabBoundsOnce()
        {
            const string key = "ExitIsland.PWTemple.Bounds.20261223.v2";
            if (SessionState.GetBool(key, false)) return;
            SessionState.SetBool(key, true);
            EditorApplication.delayCall += () =>
            {
                string[] paths =
                {
                    "Basic/Platforms/8x8x.25_Floor_A.prefab",
                    "Basic/Platforms/Stairs_Platform_1A.prefab",
                    "Basic/Platforms/Block_Platform_1A.prefab",
                    "Basic/Walls/Basic_Pillar_1A.prefab",
                    "Basic/Walls/Basic_Wall_1A.prefab",
                    "Basic/Beams/Beam_1A.prefab",
                    "High_Detailed/Walls/HD_Wall_1A.prefab",
                    "High_Detailed/Archs/HD_Arch_1A.prefab",
                    "High_Detailed/Archs/HD_Tunnel_1A.prefab",
                    "High_Detailed/Archs/HD_Tunnel_Arch_1A.prefab",
                    "High_Detailed/Rounded_Walls/HD_Rounded_Wall_1A.prefab",
                    "High_Detailed/Platforms/HD_Platform_1A.prefab",
                    "High_Detailed/Platforms/HD_Platform_3B.prefab",
                    "Unique/Structures/Entrance_1A.prefab",
                    "Unique/Structures/Entrance_3A.prefab",
                    "Unique/Structures/Entrance_2A.prefab",
                    "Unique/Structures/Temple_Stairs_Entrance_1A.prefab",
                    "Unique/Unique_Tunnel_1A.prefab"
                };
                foreach (string relative in paths)
                {
                    GameObject stage = PrefabUtility.LoadPrefabContents(Pack + relative);
                    if (stage == null) { Debug.LogWarning("[TempleBounds] Missing " + relative); continue; }
                    stage.transform.position = Vector3.zero;
                    Renderer[] renderers = stage.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length > 0)
                    {
                        Bounds bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                        Debug.Log("[TempleBounds] " + relative + " center=" + bounds.center + " size=" + bounds.size);
                    }
                    PrefabUtility.UnloadPrefabContents(stage);
                }
            };
        }

        [MenuItem("Exit Island/Connect P&W Temple Layout")]
        public static void ConnectTempleLayout() => AlignTemple();

        private static void AlignTemple()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            GameObject temple = null;
            foreach (GameObject top in scene.GetRootGameObjects())
                if (top.name == "Temple_Blockout") { temple = top; break; }
            if (temple == null) throw new System.InvalidOperationException("Temple_Blockout was not found.");
            Transform group = temple.transform.Find(ReconstructionName);
            if (group == null) throw new System.InvalidOperationException("P&W temple group was not found.");

            Place(group, "Temple_Stairs_Entrance_1A", new Vector3(125f, 7.7f, 39.7f), 0f);
            Place(group, "HD_Platform_1A", new Vector3(130f, 7.9f, 47f), 0f);
            Place(group, "HD_Arch_1A", new Vector3(120f, 8f, 43.5f), 0f);
            Place(group, "Entrance_1B", new Vector3(112f, 7.4f, 44.5f), -8f);
            Place(group, "Entrance_2A", new Vector3(138f, 7.3f, 44.5f), 8f);
            Place(group, "HD_Arch_2B", new Vector3(113f, 7.5f, 50.5f), 90f);
            Place(group, "HD_Platform_3B", new Vector3(137f, 7.6f, 50.5f), 8f);
            Place(group, "Unique_Tunnel_1A", new Vector3(125f, 7f, 54f), 0f);

            if (group.Find("Stairs_Platform_1A") == null)
                Add(group, "Basic/Platforms/Stairs_Platform_1A.prefab",
                    new Vector3(125f, 6.3f, 34.5f), new Vector3(0f, -90f, 0f), Vector3.one * 1.15f);
            else
                Place(group, "Stairs_Platform_1A", new Vector3(125f, 6.3f, 34.5f), -90f, 1.15f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Connected P&W temple layout saved, including the entrance stair approach.");
        }

        private static void Place(Transform group, string objectName, Vector3 position, float yaw, float scale = 1f)
        {
            Transform item = group.Find(objectName);
            if (item == null) throw new System.InvalidOperationException("Temple piece missing: " + objectName);
            item.localPosition = position;
            item.localRotation = Quaternion.Euler(0f, yaw, 0f);
            item.localScale = Vector3.one * scale;
        }

        [MenuItem("Exit Island/Rebuild Temple with P&W Temple Edition")]
        public static void Rebuild()
        {
            Scene scene = default;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.path == ScenePath) { scene = loaded; break; }
            }
            if (!scene.IsValid()) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            if (!scene.IsValid()) throw new System.InvalidOperationException("Could not open " + ScenePath);
            EditorSceneManager.SetActiveScene(scene);
            GameObject oldRoot = null;
            foreach (GameObject candidate in scene.GetRootGameObjects())
                if (candidate.name == "Temple_Blockout") { oldRoot = candidate; break; }
            if (oldRoot == null) throw new System.InvalidOperationException("Temple_Blockout was not found.");

            RepairPackMaterials();

            Transform temple = oldRoot.transform;
            Transform previousBuild = temple.Find(ReconstructionName);
            if (previousBuild != null) Object.DestroyImmediate(previousBuild.gameObject);

            // Preserve the gameplay clue GameObject and its component/reference. Remove only
            // direct children of Temple_Blockout, which inspection confirmed are temple parts.
            var oldArchitecture = new List<GameObject>();
            for (int i = 0; i < temple.childCount; i++)
            {
                Transform child = temple.GetChild(i);
                if (child.name != "Altar" && child.name != ReconstructionName)
                    oldArchitecture.Add(child.gameObject);
            }
            foreach (GameObject part in oldArchitecture) Object.DestroyImmediate(part);

            GameObject root = new GameObject(ReconstructionName);
            root.transform.SetParent(temple, false);

            // The authored entrance prefab is the central focal point. Child offsets in the
            // imported prefab remain intact; only its misplaced source-scene root offset is reset.
            Add(root.transform, "Unique/Structures/Temple_Stairs_Entrance_1A.prefab",
                new Vector3(125f, 7.7f, 39.7f), Vector3.zero, Vector3.one);
            Add(root.transform, "High_Detailed/Platforms/HD_Platform_1A.prefab",
                new Vector3(125f, 7.9f, 47.0f), Vector3.zero, Vector3.one * 0.9f);
            Add(root.transform, "High_Detailed/Archs/HD_Arch_1A.prefab",
                new Vector3(125f, 8.1f, 50.6f), Vector3.zero, Vector3.one * 0.82f);

            // Uneven side ruins create depth and frame the approach without blocking its center.
            Add(root.transform, "Unique/Structures/Entrance_1B.prefab",
                new Vector3(108.5f, 7.4f, 49.2f), new Vector3(0f, -12f, 0f), Vector3.one * 0.72f);
            Add(root.transform, "Unique/Structures/Entrance_2A.prefab",
                new Vector3(141.4f, 7.3f, 52.0f), new Vector3(0f, 9f, 0f), Vector3.one * 0.68f);
            Add(root.transform, "High_Detailed/Archs/HD_Arch_2B.prefab",
                new Vector3(111.2f, 7.5f, 58.0f), new Vector3(0f, 90f, 0f), Vector3.one * 0.66f);
            Add(root.transform, "High_Detailed/Platforms/HD_Platform_3B.prefab",
                new Vector3(139.3f, 7.6f, 60.2f), new Vector3(0f, 11f, 0f), Vector3.one * 0.72f);
            Add(root.transform, "Unique/Unique_Tunnel_1A.prefab",
                new Vector3(101.3f, 7.0f, 61.0f), new Vector3(0f, -18f, 0f), Vector3.one * 0.62f);

            // Preserve the clue object's collider and interaction component; replace its blockout
            // appearance with a P&W stone bowl/pedestal beneath the inscription marker.
            Transform altarTransform = temple.Find("Altar");
            GameObject altar = altarTransform != null ? altarTransform.gameObject : null;
            if (altar != null)
            {
                Renderer altarRenderer = altar.GetComponent<Renderer>();
                if (altarRenderer != null) altarRenderer.enabled = false;
                for (int i = altar.transform.childCount - 1; i >= 0; i--)
                    if (altar.transform.GetChild(i).name == "Bowl_1A")
                        Object.DestroyImmediate(altar.transform.GetChild(i).gameObject);
                Add(altar.transform, "High_Detailed/Small_Objects/Bowl_1A.prefab",
                    new Vector3(0f, -0.2f, 0f), Vector3.zero, Vector3.one * 0.85f, false);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("P&W temple rebuilt in ExitIsland_Blockout. Removed old temple child objects: " + oldArchitecture.Count + ".");
        }

        private static void Add(Transform parent, string relativePath, Vector3 position,
            Vector3 euler, Vector3 scale, bool addColliders = true)
        {
            string path = Pack + relativePath;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new System.InvalidOperationException("Missing P&W prefab: " + path);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = prefab.name;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(euler);
            instance.transform.localScale = scale;
            if (addColliders) AddMeshColliders(instance);
        }

        private static void AddMeshColliders(GameObject root)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }

        private static void RepairPackMaterials()
        {
            string materialFolder = "Assets/ExitIsland/Imported/(P&W)Temple_Edition/FBX/Materials/";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null || unlit == null) throw new System.InvalidOperationException("URP shaders were not found.");

            Material walls = AssetDatabase.LoadAssetAtPath<Material>(materialFolder + "Walls_1.mat");
            if (walls != null)
            {
                Texture albedo = AssetDatabase.LoadAssetAtPath<Texture>("Assets/ExitIsland/Imported/(P&W)Temple_Edition/Textures/Walls_1.png");
                Texture normal = AssetDatabase.LoadAssetAtPath<Texture>("Assets/ExitIsland/Imported/(P&W)Temple_Edition/Textures/Walls_1(Bumped).png");
                walls.shader = lit;
                if (albedo != null) { walls.SetTexture("_BaseMap", albedo); walls.SetTexture("_MainTex", albedo); }
                if (normal != null) { walls.SetTexture("_BumpMap", normal); walls.EnableKeyword("_NORMALMAP"); }
                walls.SetColor("_BaseColor", Color.white);
                walls.SetFloat("_Metallic", 0.0f);
                walls.SetFloat("_Smoothness", 0.22f);
                EditorUtility.SetDirty(walls);
            }

            Material unnamed = AssetDatabase.LoadAssetAtPath<Material>(materialFolder + "unnamed.mat");
            if (unnamed != null)
            {
                unnamed.shader = lit;
                Texture baseTexture = unnamed.GetTexture("_MainTex");
                if (baseTexture != null) unnamed.SetTexture("_BaseMap", baseTexture);
                unnamed.SetColor("_BaseColor", unnamed.GetColor("_Color"));
                EditorUtility.SetDirty(unnamed);
            }
            Material transparent = AssetDatabase.LoadAssetAtPath<Material>(materialFolder + "Collider_Transparent.mat");
            if (transparent != null)
            {
                transparent.shader = unlit;
                transparent.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f));
                transparent.SetFloat("_Surface", 1f);
                transparent.SetFloat("_AlphaClip", 0f);
                transparent.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                EditorUtility.SetDirty(transparent);
            }

            string normalPath = "Assets/ExitIsland/Imported/(P&W)Temple_Edition/Textures/Walls_1(Bumped).png";
            TextureImporter importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
