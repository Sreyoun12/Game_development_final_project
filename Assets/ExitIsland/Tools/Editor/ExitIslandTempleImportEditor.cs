#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    [InitializeOnLoad]
    public static class ExitIslandTempleTestSceneOpener
    {
        static ExitIslandTempleTestSceneOpener()
        {
            EditorApplication.delayCall += OpenTempleTestScene;
        }

        private static void OpenTempleTestScene()
        {
            const string testScenePath =
                "Assets/ExitIsland/Scenes/ExitIsland_TempleTest.unity";
            SceneAsset testScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(testScenePath);
            if (testScene == null)
            {
                return;
            }

            if (SceneManager.GetActiveScene().path != testScenePath)
            {
                EditorSceneManager.OpenScene(testScenePath, OpenSceneMode.Single);
            }
        }
    }

    public static class ExitIslandTempleImportEditor
    {
        private const string SourceScene = "Assets/ExitIsland/Scenes/ExitIsland_VegetationTest.unity";
        private const string TestScene = "Assets/ExitIsland/Scenes/ExitIsland_TempleTest.unity";
        private const string PrefabFolder = "Assets/ExitIsland/Prefabs/Temple";

        [MenuItem("Exit Island/Create Temple Test Improvement")]
        public static void CreateTempleTest()
        {
            EnsureFolder("Assets/ExitIsland/Prefabs");
            EnsureFolder(PrefabFolder);

            if (!AssetDatabase.CopyAsset(SourceScene, TestScene))
            {
                Debug.LogError("Could not copy the vegetation test scene.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("Could not open the temple test scene.");
                return;
            }

            GameObject existing = GameObject.Find("Temple_Blockout");
            if (existing != null)
            {
                existing.SetActive(false);
            }

            Material sandstone = CreateMaterial("Temple_Sandstone", new Color(0.62f, 0.56f, 0.42f), 0.08f, 0.62f);
            Material agedSandstone = CreateMaterial("Temple_AgedSandstone", new Color(0.42f, 0.39f, 0.31f), 0.06f, 0.55f);
            Material moss = CreateMaterial("Temple_Moss", new Color(0.20f, 0.30f, 0.16f), 0.02f, 0.45f);

            GameObject temple = new GameObject("Temple_CustomModularTest");

            CreateBox(temple, "Platform", new Vector3(125f, 8f, 40f), new Vector3(34f, 2f, 24f), sandstone);
            CreateBox(temple, "Sanctuary", new Vector3(125f, 13f, 42f), new Vector3(15f, 8f, 13f), sandstone);
            CreateBox(temple, "RoofTierOne", new Vector3(125f, 18f, 42f), new Vector3(12f, 2f, 10f), agedSandstone);
            CreateBox(temple, "RoofTierTwo", new Vector3(125f, 20.2f, 42f), new Vector3(8f, 2f, 7f), agedSandstone);
            CreateBox(temple, "CentralRoofCore", new Vector3(125f, 22f, 42f), new Vector3(4.8f, 2f, 4.8f), agedSandstone);
            CreateBox(temple, "Altar", new Vector3(125f, 9.6f, 38f), new Vector3(5f, 1.2f, 4f), agedSandstone);

            for (int i = 0; i < 6; i++)
            {
                float x = 112f + i * 5f;
                CreateBox(temple, "Pillar_" + i, new Vector3(x, 12f, 31f), new Vector3(1.4f, 6f, 1.4f), sandstone);
                CreateBox(temple, "PillarCap_" + i, new Vector3(x, 15.2f, 31f), new Vector3(2.2f, 0.5f, 2.2f), agedSandstone);
            }

            for (int i = 0; i < 8; i++)
            {
                CreateBox(
                    temple,
                    "ApproachStep_" + i,
                    new Vector3(125f, 7.2f - i * 0.32f, 28f - i * 1.3f),
                    new Vector3(12f - i * 0.35f, 0.35f, 1.5f),
                    sandstone);
            }

            CreateBox(temple, "Lintel", new Vector3(125f, 16f, 34.8f), new Vector3(7f, 1.2f, 0.7f), agedSandstone);
            CreateBox(temple, "LintelReliefLeft", new Vector3(122f, 16f, 34.25f), new Vector3(1.1f, 0.8f, 0.12f), moss);
            CreateBox(temple, "LintelReliefRight", new Vector3(128f, 16f, 34.25f), new Vector3(1.1f, 0.8f, 0.12f), moss);

            CreateBox(temple, "WestRuins", new Vector3(103f, 8f, 57f), new Vector3(8f, 4f, 5f), sandstone);
            CreateBox(temple, "EastRuins", new Vector3(147f, 8f, 57f), new Vector3(8f, 4f, 5f), sandstone);

            CreateColumns(temple, "WestShrine", new Vector3(103f, 8f, 57f), moss);
            CreateColumns(temple, "EastShrine", new Vector3(147f, 8f, 57f), moss);

            CreateMossPatch(temple, "MossRoofOne", new Vector3(125f, 19.1f, 42f), new Vector3(10f, 0.08f, 8f), moss);
            CreateMossPatch(temple, "MossSanctuary", new Vector3(125f, 17.1f, 47f), new Vector3(8f, 0.08f, 2f), moss);

            CreatePrefab(temple);
            Object.DestroyImmediate(temple);

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Exit Island temple test improvement created at " + TestScene);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene);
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

        private static void CreateColumns(GameObject parent, string name, Vector3 basePosition, Material moss)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent.transform);

            Vector3[] offsets =
            {
                new Vector3(-2.2f, 0f, -1.5f),
                new Vector3(2.2f, 0f, -1.5f),
                new Vector3(-2.2f, 0f, 1.5f),
                new Vector3(2.2f, 0f, 1.5f)
            };

            foreach (Vector3 offset in offsets)
            {
                CreateBox(group, name + "_Column", basePosition + offset + new Vector3(0f, 1f, 0f), new Vector3(1f, 3.5f, 1f),
                    CreateStoneFallback());
            }

            CreateBox(group, name + "_Lintel", basePosition + new Vector3(0f, 3.2f, 0f), new Vector3(6f, 0.7f, 3f),
                CreateStoneFallback());
            CreateBox(group, name + "_Moss", basePosition + new Vector3(0f, 3.55f, 0f), new Vector3(5f, 0.08f, 2.2f), moss);
        }

        private static Material CreateStoneFallback()
        {
            return AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/ExitIsland/Materials/Temple_Sandstone.mat");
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

        private static void CreateMossPatch(GameObject parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            CreateBox(parent, name, position, scale, material);
        }

        private static void CreatePrefab(GameObject root)
        {
            string prefabPath = PrefabFolder + "/KhmerTemple_Modular_Test.prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                AssetDatabase.DeleteAsset(prefabPath);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            GameObject prefabInstance = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) as GameObject;
            if (prefabInstance == null)
            {
                return;
            }

            prefabInstance.name = "KhmerTemple_Modular_Test";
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
