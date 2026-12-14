#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout.Editor
{
    [InitializeOnLoad]
    public static class ExitIslandVegetationTestSceneOpener
    {
        static ExitIslandVegetationTestSceneOpener()
        {
            EditorApplication.delayCall += OpenTestScene;
        }

        private static void OpenTestScene()
        {
            const string testScenePath =
                "Assets/ExitIsland/Scenes/ExitIsland_VegetationTest.unity";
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

    public static class ExitIslandVegetationImportEditor
    {
        private const string ImportedFolder = "Assets/ExitIsland/Imported";
        private const string PrefabFolder = "Assets/ExitIsland/Prefabs/Vegetation";
        private const string TestScenePath = "Assets/ExitIsland/Scenes/ExitIsland_VegetationTest.unity";

        [MenuItem("Exit Island/Import and Test Vegetation")]
        public static void ImportAndTestVegetation()
        {
            EnsureFolder("Assets/ExitIsland/Prefabs");
            EnsureFolder(PrefabFolder);
            EnsureFolder(PrefabFolder + "/Terrain");

            ConfigureModelImporters();
            AssetDatabase.Refresh();
            ConfigureNormalMaps();

            CreateTerrainLayers();
            CreateTestPrefabs();

            if (!AssetDatabase.CopyAsset(
                    "Assets/ExitIsland/Scenes/ExitIsland_Blockout.unity",
                    TestScenePath))
            {
                Debug.LogError("Could not copy the blockout scene for vegetation testing.");
                return;
            }

            Scene testScene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!testScene.IsValid())
            {
                Debug.LogError("Could not open the vegetation test scene.");
                return;
            }

            PlaceVegetationTestGroup();
            AddTerrainLayersToTerrain();

            EditorSceneManager.SaveScene(testScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Exit Island vegetation test assets and scene created at " + TestScenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath);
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

        private static void ConfigureModelImporters()
        {
            string[] modelNames =
            {
                "island_tree_02.fbx",
                "pachira_aquatica_01.fbx",
                "fern_02.fbx",
                "boulder_01.fbx"
            };

            foreach (string modelName in modelNames)
            {
                string path = ImportedFolder + "/Models/" + modelName;
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importAnimation = false;
                importer.generateSecondaryUV = false;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureNormalMaps()
        {
            string[] textureFiles = AssetDatabase.FindAssets("t:Texture2D", new[] { ImportedFolder + "/Textures" });
            foreach (string guid in textureFiles)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.ToLowerInvariant().Contains("-nor"))
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
        }

        private static void CreateTerrainLayers()
        {
            TerrainLayer[] layers = new TerrainLayer[5];
            string[] ids =
            {
                "dirt",
                "brown_mud_leaves_01",
                "coast_sand_01",
                "aerial_grass_rock",
                "dark_rock"
            };

            for (int i = 0; i < ids.Length; i++)
            {
                string diffPath = FindTexture(ids[i] + "-diff");
                string norPath = FindTexture(ids[i] + "-nor");
                Texture2D diff = string.IsNullOrEmpty(diffPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                Texture2D nor = string.IsNullOrEmpty(norPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);

                string layerPath = ImportedFolder + "/Textures/" + ids[i] + ".terrainlayer";
                TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (layer == null)
                {
                    layer = new TerrainLayer();
                    AssetDatabase.CreateAsset(layer, layerPath);
                }

                layer.diffuseTexture = diff;
                layer.normalMapTexture = nor;
                layer.tileSize = new Vector2(8f, 8f);
                layer.tileOffset = Vector2.zero;
                EditorUtility.SetDirty(layer);
                layers[i] = layer;
            }
        }

        private static string FindTexture(string contains)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ImportedFolder + "/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.ToLowerInvariant().Contains(contains.ToLowerInvariant()))
                {
                    return path;
                }
            }
            return null;
        }

        private static void CreateTestPrefabs()
        {
            CreateModelPrefab("Island Tree 02", "island_tree_02", true, true);
            CreateModelPrefab("Pachira Aquatica", "pachira_aquatica_01", true, true);
            CreateModelPrefab("Fern 02", "fern_02", false, false);
            CreateModelPrefab("Boulder 01", "boulder_01", true, true);
        }

        private static void CreateModelPrefab(string displayName, string modelId, bool addCollider, bool addLod)
        {
            string modelPath = ImportedFolder + "/Models/" + modelId + ".fbx";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                Debug.LogWarning("Could not find imported model: " + modelPath);
                return;
            }

            GameObject instance = Object.Instantiate(model);
            instance.name = displayName;

            ConfigureImportedMaterials(instance);

            if (addCollider)
            {
                MeshCollider existing = instance.GetComponentInChildren<MeshCollider>();
                if (existing == null)
                {
                    BoxCollider box = instance.AddComponent<BoxCollider>();
                    Renderer renderer = instance.GetComponentInChildren<Renderer>();
                    if (renderer != null)
                    {
                        box.center = renderer.bounds.center - instance.transform.position;
                        box.size = renderer.bounds.size * 0.6f;
                    }
                }
            }

            if (addLod)
            {
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 1)
                {
                    LODGroup lodGroup = instance.GetComponent<LODGroup>();
                    if (lodGroup == null)
                    {
                        lodGroup = instance.AddComponent<LODGroup>();
                    }

                    lodGroup.SetLODs(new[]
                    {
                        new LOD(0.55f, renderers),
                        new LOD(0.18f, renderers),
                        new LOD(0.02f, new Renderer[0])
                    });
                    lodGroup.RecalculateBounds();
                }
            }

            string prefabPath = PrefabFolder + "/" + modelId + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
        }

        private static void ConfigureImportedMaterials(GameObject root)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                return;
            }

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null)
                    {
                        continue;
                    }

                    Material material = new Material(urpLit);
                    material.CopyPropertiesFromMaterial(materials[i]);
                    material.shader = urpLit;
                    string name = materials[i].name.Replace("(Instance)", "").Trim();
                    if (name.ToLowerInvariant().Contains("leaf") ||
                        name.ToLowerInvariant().Contains("leaves") ||
                        name.ToLowerInvariant().Contains("fern"))
                    {
                        material.SetFloat("_Surface", 1f);
                        material.SetFloat("_AlphaClip", 1f);
                        material.SetFloat("_Cutoff", 0.35f);
                        material.EnableKeyword("_ALPHATEST_ON");
                        material.renderQueue = 2450;
                    }
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private static void PlaceVegetationTestGroup()
        {
            GameObject testRoot = new GameObject("VegetationAndTerrainTest");

            PlacePrefab(testRoot, "island_tree_02", new Vector3(125f, 7f, 115f), 1.8f);
            PlacePrefab(testRoot, "island_tree_02", new Vector3(112f, 7f, 118f), 1.35f);
            PlacePrefab(testRoot, "pachira_aquatica_01", new Vector3(138f, 7f, 118f), 1.4f);
            PlacePrefab(testRoot, "pachira_aquatica_01", new Vector3(145f, 7f, 125f), 1.1f);
            PlacePrefab(testRoot, "fern_02", new Vector3(118f, 7f, 125f), 1.3f);
            PlacePrefab(testRoot, "fern_02", new Vector3(132f, 7f, 128f), 1.1f);
            PlacePrefab(testRoot, "boulder_01", new Vector3(105f, 7f, 112f), 1.2f);
        }

        private static void PlacePrefab(GameObject parent, string modelId, Vector3 position, float scale)
        {
            string prefabPath = PrefabFolder + "/" + modelId + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                return;
            }

            instance.name = modelId + "_Test";
            instance.transform.SetParent(parent.transform);
            instance.transform.position = position;
            instance.transform.localScale = Vector3.one * scale;
        }

        private static void AddTerrainLayersToTerrain()
        {
            Terrain terrain = Object.FindObjectOfType<Terrain>();
            if (terrain == null)
            {
                return;
            }

            TerrainLayer[] layers = new TerrainLayer[5];
            string[] ids =
            {
                "dirt",
                "brown_mud_leaves_01",
                "coast_sand_01",
                "aerial_grass_rock",
                "dark_rock"
            };

            for (int i = 0; i < ids.Length; i++)
            {
                layers[i] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(
                    ImportedFolder + "/Textures/" + ids[i] + ".terrainlayer");
            }

            terrain.terrainData.terrainLayers = layers;
            TerrainData data = terrain.terrainData;
            float[,,] alpha = new float[data.alphamapWidth, data.alphamapHeight, 5];
            for (int y = 0; y < data.alphamapHeight; y++)
            {
                for (int x = 0; x < data.alphamapWidth; x++)
                {
                    float wx = x / (float)(data.alphamapWidth - 1) * data.size.x;
                    float wz = y / (float)(data.alphamapHeight - 1) * data.size.z;
                    if (wz < 65f)
                    {
                        alpha[x, y, 2] = 1f;
                    }
                    else if (wz > 190f)
                    {
                        alpha[x, y, 4] = 0.35f;
                        alpha[x, y, 3] = 0.65f;
                    }
                    else
                    {
                        alpha[x, y, 0] = 0.55f;
                        alpha[x, y, 1] = 0.45f;
                    }

                    float sum =
                        alpha[x, y, 0] + alpha[x, y, 1] + alpha[x, y, 2] +
                        alpha[x, y, 3] + alpha[x, y, 4];
                    if (sum > 0f)
                    {
                        for (int l = 0; l < 5; l++)
                        {
                            alpha[x, y, l] /= sum;
                        }
                    }
                }
            }
            data.SetAlphamaps(0, 0, alpha);
        }
    }
}
#endif
