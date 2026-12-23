#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    /// <summary>Rebuilds the temple architecture only, using the imported P&W Temple Edition pack.</summary>
    public static class ExitIslandCompleteTempleReconstructionEditor
    {
        private const string ScenePath = "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity";
        private const string Pack = "Assets/ExitIsland/Imported/(P&W)Temple_Edition/Prefabs/";

        [MenuItem("Exit Island/Rebuild Complete Temple Complex")]
        public static void Reconstruct()
        {
            // Reload the last saved target scene before this pass to drop only the failed,
            // unsaved partial hierarchy from the earlier reconstruction attempt.
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("Cannot open " + ScenePath);
            EditorSceneManager.SetActiveScene(scene);

            GameObject templeRoot = null;
            foreach (GameObject candidate in scene.GetRootGameObjects())
                if (candidate.name == "Temple_Blockout") { templeRoot = candidate; break; }
            if (templeRoot == null) throw new InvalidOperationException("Temple_Blockout is missing.");

            TempleClueInteractable clue = templeRoot.GetComponentInChildren<TempleClueInteractable>(true);
            Transform altar = clue != null ? clue.transform : null;
            if (altar == null)
                throw new InvalidOperationException("The existing altar clue object was not found.");

            // Detach the clue first so removing the old temple group cannot destroy it.
            Vector3 altarPosition = altar.position;
            Quaternion altarRotation = altar.rotation;
            altar.SetParent(templeRoot.transform, true);
            altar.position = altarPosition;
            altar.rotation = altarRotation;

            Transform oldArchitecture = templeRoot.transform.Find("Temple_PW_Reconstruction");
            if (oldArchitecture != null) UnityEngine.Object.DestroyImmediate(oldArchitecture.gameObject);

            GameObject complex = new GameObject("Temple_PW_Reconstruction");
            complex.transform.SetParent(templeRoot.transform, false);
            Transform entrance = Group(complex.transform, "Entrance");
            Transform courtyard = Group(complex.transform, "OuterCourtyard");
            Transform galleries = Group(complex.transform, "InnerGalleries");
            Transform sanctuary = Group(complex.transform, "CentralSanctuary");
            Transform rear = Group(complex.transform, "RearChamber");
            Transform lighting = Group(complex.transform, "Lighting");

            // A 16-unit wide modular stair run rises from the player's approach to the courtyard.
            Add(entrance, "Basic/Platforms/Stairs_Platform_1A.prefab",
                new Vector3(125f, 7f, 22.5f), -90f);
            Add(entrance, "Unique/Structures/Temple_Stairs_Entrance_1A.prefab",
                new Vector3(125f, 7f, 30f), 0f);

            // Continuous 32 by 32 stone courtyard at the former temple platform elevation.
            for (int row = 0; row < 4; row++)
                for (int column = 0; column < 4; column++)
                    Add(courtyard, "Basic/Platforms/8x8x.25_Floor_A.prefab",
                        new Vector3(113f + column * 8f, 8.75f, 34f + row * 8f), 0f);

            // Reuse the clue GameObject and its collider, placing it on the courtyard's central axis.
            altar.SetParent(courtyard, true);
            altar.position = new Vector3(125f, 9.6f, 42f);
            Add(courtyard, "High_Detailed/Platforms/HD_Platform_1A.prefab",
                new Vector3(130f, 7.9f, 49.92f), 0f);

            // Connected outer walls. The two side openings are framed as intentional passages.
            for (int i = 0; i < 8; i++)
            {
                float z = 32.1f + i * 4.2f;
                if (i != 3)
                {
                    Add(courtyard, "High_Detailed/Walls/HD_Wall_1A.prefab",
                        new Vector3(109f, 11f, z), 90f);
                    Add(courtyard, "High_Detailed/Walls/HD_Wall_1A.prefab",
                        new Vector3(141f, 11f, z), 90f);
                }
            }
            Add(courtyard, "High_Detailed/Archs/HD_Arch_1A.prefab",
                new Vector3(109f, 11.73f, 44.7f), 90f, 0.78f);
            Add(courtyard, "High_Detailed/Archs/HD_Arch_1A.prefab",
                new Vector3(141f, 11.73f, 44.7f), 90f, 0.78f);

            // Front return walls meet the entrance frame; the rear wall leaves an eight-unit
            // doorway for the sacred passage.
            Add(courtyard, "High_Detailed/Walls/HD_Wall_1A.prefab", new Vector3(111f, 11f, 30f), 0f);
            Add(courtyard, "High_Detailed/Walls/HD_Wall_1A.prefab", new Vector3(139f, 11f, 30f), 0f);
            Add(courtyard, "Basic/Walls/Basic_Pillar_1A.prefab", new Vector3(114f, 11.3f, 30f), 0f);
            Add(courtyard, "Basic/Walls/Basic_Pillar_1A.prefab", new Vector3(136f, 11.3f, 30f), 0f);
            for (int x = 0; x < 8; x++)
            {
                float worldX = 111f + x * 4f;
                if (worldX >= 121f && worldX <= 129f) continue;
                Add(courtyard, "High_Detailed/Walls/HD_Wall_1A.prefab",
                    new Vector3(worldX, 11f, 62f), 0f);
            }

            // Galleries on both sides: repeated stone arches carry a continuous slab roof.
            foreach (float x in new[] { 113f, 137f })
            {
                foreach (float z in new[] { 34f, 42f, 50f, 58f })
                {
                    Add(galleries, "High_Detailed/Archs/HD_Arch_1A.prefab",
                        new Vector3(x, 12.5f, z), 0f);
                    Add(galleries, "Basic/Platforms/8x8x.25_Floor_A.prefab",
                        new Vector3(x, 15.85f, z), 0f);
                }
            }

            // Raised central sanctuary with its own integrated stair and supported entrance.
            Add(sanctuary, "Unique/Structures/Entrance_2A.prefab",
                new Vector3(125f, 11f, 51.76f), 0f);

            // A covered passage crosses the courtyard's rear opening and leads to a separate
            // chamber with a continuous floor and a complete stone enclosure.
            Add(rear, "Unique/Unique_Tunnel_1A.prefab",
                new Vector3(125f, 11.5f, 60.5f), 0f);
            for (int row = 0; row < 2; row++)
                for (int column = 0; column < 2; column++)
                    Add(rear, "Basic/Platforms/8x8x.25_Floor_A.prefab",
                        new Vector3(121f + column * 8f, 8.75f, 66f + row * 8f), 0f);
            Add(rear, "High_Detailed/Archs/HD_Arch_1A.prefab",
                new Vector3(125f, 12.5f, 63f), 0f);
            foreach (float x in new[] { 117f, 133f })
                foreach (float z in new[] { 68f, 72f, 76f })
                    Add(rear, "High_Detailed/Walls/HD_Wall_1A.prefab",
                        new Vector3(x, 11f, z), 90f);
            foreach (float x in new[] { 119f, 125f, 131f })
                foreach (float z in new[] { 64f, 76f })
                    Add(rear, "High_Detailed/Archs/HD_Arch_1A.prefab",
                        new Vector3(x, 12.5f, z), 0f);
            foreach (float x in new[] { 119f, 123f, 127f, 131f })
                Add(rear, "High_Detailed/Walls/HD_Wall_1A.prefab",
                    new Vector3(x, 11f, 78f), 0f);

            // Warm points inside the covered galleries support the existing dark island lighting.
            foreach (Vector3 position in new[]
            {
                new Vector3(113f, 13.8f, 38f), new Vector3(137f, 13.8f, 38f),
                new Vector3(113f, 13.8f, 54f), new Vector3(137f, 13.8f, 54f),
                new Vector3(125f, 14.5f, 68f)
            })
            {
                GameObject glow = new GameObject("Temple_WarmLight");
                glow.transform.SetParent(lighting, false);
                glow.transform.localPosition = position;
                Light point = glow.AddComponent<Light>();
                point.type = LightType.Point;
                point.color = new Color(1f, 0.58f, 0.32f);
                point.intensity = 1.8f;
                point.range = 9f;
                point.shadows = LightShadows.Soft;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Complete P&W temple reconstruction saved. Clue object retained; cave, terrain, river, and player untouched.");
        }

        private static Transform Group(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static GameObject Add(Transform parent, string relativePath, Vector3 position,
            float yaw, float uniformScale = 1f)
        {
            string path = Pack + relativePath;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("Missing P&W prefab: " + path);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = prefab.transform.localScale * uniformScale;
            EnsureMeshColliders(instance);
            return instance;
        }

        private static void EnsureMeshColliders(GameObject root)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }
    }
}
#endif
