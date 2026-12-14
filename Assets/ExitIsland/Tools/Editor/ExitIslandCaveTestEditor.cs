#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    [InitializeOnLoad]
    public static class ExitIslandCaveTestSceneOpener
    {
        static ExitIslandCaveTestSceneOpener()
        {
            EditorApplication.delayCall += OpenCaveTestScene;
        }

        private static void OpenCaveTestScene()
        {
            const string testScenePath = "Assets/ExitIsland/Scenes/ExitIsland_CaveTest.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(testScenePath) == null)
            {
                return;
            }

            if (SceneManager.GetActiveScene().path != testScenePath)
            {
                EditorSceneManager.OpenScene(testScenePath, OpenSceneMode.Single);
            }
        }
    }

    public static class ExitIslandCaveTestEditor
    {
        private const string SourceScene = "Assets/ExitIsland/Scenes/ExitIsland_TempleTest.unity";
        private const string TestScene = "Assets/ExitIsland/Scenes/ExitIsland_CaveTest.unity";
        private const string PrefabFolder = "Assets/ExitIsland/Prefabs/Cave";

        [MenuItem("Exit Island/Create Cave Test Improvement")]
        public static void CreateCaveTest()
        {
            EnsureFolder("Assets/ExitIsland/Prefabs");
            EnsureFolder(PrefabFolder);

            if (!AssetDatabase.CopyAsset(SourceScene, TestScene))
            {
                Debug.LogError("Could not copy the temple test scene.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("Could not open the cave test scene.");
                return;
            }

            GameObject existing = GameObject.Find("Cave_Blockout_Explorable");
            if (existing != null)
            {
                existing.SetActive(false);
            }

            Material rock = CreateMaterial("Cave_Rock", new Color(0.20f, 0.19f, 0.16f), 0.03f, 0.82f);
            Material wetRock = CreateMaterial("Cave_WetRock", new Color(0.12f, 0.15f, 0.14f), 0.18f, 0.35f);
            Material moss = CreateMaterial("Cave_Moss", new Color(0.14f, 0.23f, 0.12f), 0.02f, 0.42f);

            GameObject cave = new GameObject("Cave_CustomModularTest");

            CreateBox(cave, "InteriorFloor", new Vector3(70f, 11.8f, 155f), new Vector3(58f, 0.8f, 16f), wetRock);
            CreateBox(cave, "SouthWall", new Vector3(70f, 14.5f, 147.5f), new Vector3(58f, 5.5f, 1.2f), rock);
            CreateBox(cave, "NorthWall", new Vector3(70f, 14.5f, 162.5f), new Vector3(58f, 5.5f, 1.2f), rock);
            CreateBox(cave, "Ceiling", new Vector3(70f, 17.8f, 155f), new Vector3(58f, 1f, 16f), rock);

            CreateEntrance(cave, rock, moss);
            CreateInteriorDetails(cave, rock, wetRock, moss);

            string prefabPath = PrefabFolder + "/Cave_Modular_Test.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                AssetDatabase.DeleteAsset(prefabPath);
            }

            PrefabUtility.SaveAsPrefabAsset(cave, prefabPath);
            PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));

            Object.DestroyImmediate(cave);

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Exit Island cave test improvement created at " + TestScene);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene);
        }

        private static void CreateEntrance(GameObject cave, Material rock, Material moss)
        {
            CreateBox(cave, "EntranceLeftRock", new Vector3(44f, 14.5f, 147.4f), new Vector3(5f, 6f, 4f), rock);
            CreateBox(cave, "EntranceRightRock", new Vector3(44f, 14.5f, 162.6f), new Vector3(5f, 6f, 4f), rock);
            CreateBox(cave, "EntranceLintel", new Vector3(44f, 17.5f, 155f), new Vector3(5f, 2f, 18f), rock);

            CreateBox(cave, "EntranceMossLeft", new Vector3(43.5f, 16.8f, 149f), new Vector3(3f, 0.12f, 3f), moss);
            CreateBox(cave, "EntranceMossRight", new Vector3(43.5f, 16.8f, 161f), new Vector3(3f, 0.12f, 3f), moss);

            for (int i = 0; i < 7; i++)
            {
                float x = 47f + i * 1.8f;
                CreateBox(
                    cave,
                    "EntranceDebris_" + i,
                    new Vector3(x, 12.4f, i % 2 == 0 ? 149.5f : 160.5f),
                    new Vector3(1.2f, 0.8f, 1.2f),
                    rock);
            }
        }

        private static void CreateInteriorDetails(GameObject cave, Material rock, Material wetRock, Material moss)
        {
            CreateBox(cave, "InnerPartition", new Vector3(92f, 14f, 155f), new Vector3(1.2f, 5f, 10f), rock);
            CreateBox(cave, "PuzzlePedestal", new Vector3(99f, 12.8f, 155f), new Vector3(2f, 2f, 2f), wetRock);
            CreateBox(cave, "PuzzleMarker", new Vector3(99f, 14.1f, 155f), new Vector3(0.8f, 0.15f, 0.8f),
                CreateMaterial("Cave_PuzzleGlow", new Color(0.35f, 0.75f, 0.75f), 0.1f, 0.25f));

            for (int i = 0; i < 5; i++)
            {
                float z = 150.5f + i * 2.25f;
                CreateBox(
                    cave,
                    "WallRubble_" + i,
                    new Vector3(88f - i * 8f, 12.7f, z),
                    new Vector3(1.8f, 1f, 1.8f),
                    rock);
            }

            for (int i = 0; i < 6; i++)
            {
                float x = 55f + i * 7f;
                CreateBox(
                    cave,
                    "Stalactite_" + i,
                    new Vector3(x, 16.9f - (i % 2) * 0.5f, 155f),
                    new Vector3(0.6f, 1.7f, 0.6f),
                    wetRock);
            }

            CreateBox(cave, "MossFloorStrip", new Vector3(78f, 12.25f, 148.8f), new Vector3(18f, 0.08f, 1.2f), moss);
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

        private static void CreateBox(GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform);
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
        {
            string folder = "Assets/ExitIsland/Materials";
            string path = folder + "/" + name + ".mat";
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

            Material material = new Material(shader)
            {
                name = name,
                color = color
            };
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
#endif
