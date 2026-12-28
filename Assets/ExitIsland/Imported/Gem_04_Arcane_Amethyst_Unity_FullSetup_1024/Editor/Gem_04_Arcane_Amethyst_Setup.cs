#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ElementalGems.Editor
{
    /// <summary>
    /// One-click Unity Editor setup for Amethyst of Void (Arcane Amethyst).
    /// Automatically configures texture import settings, builds PBR materials,
    /// wires the FBX hierarchy, and saves a ready-to-use Prefab.
    /// </summary>
    public static class Gem_04_Arcane_Amethyst_Setup
    {
        private const string RootPath = "Assets/ExitIsland/Imported/Gem_04_Arcane_Amethyst_Unity_FullSetup_1024";
        private const string FbxPath = RootPath + "/Models/Gem_04_Arcane_Amethyst.fbx";
        private const string TexPath = RootPath + "/Textures";
        private const string MatPath = RootPath + "/Materials";
        private const string PrefabPath = RootPath + "/Prefabs";

        [MenuItem("Tools/Elemental Gems/Setup Arcane Amethyst (Gem_04_Arcane_Amethyst)")]
        public static void SetupGem()
        {
            if (!File.Exists(FbxPath))
            {
                Debug.LogError("[ElementalGems] Could not find FBX at: " + FbxPath + ". Make sure you extracted the ZIP into " + RootPath);
                return;
            }

            EnsureFolder(MatPath);
            EnsureFolder(PrefabPath);

            // 1. Configure FBX import settings (1:1 meters, Y-up)
            var modelImporter = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                modelImporter.globalScale = 1.0f;
                modelImporter.useFileScale = true;
                modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                modelImporter.SaveAndReimport();
            }

            // 2. Configure texture color spaces & normal map types
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Albedo.png", isNormal: false, isSrgb: true);
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Normal.png", isNormal: true, isSrgb: false);
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Emission.png", isNormal: false, isSrgb: true);
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_AO.png", isNormal: false, isSrgb: false);
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_MetallicSmoothness.png", isNormal: false, isSrgb: false);

            ConfigureTexture(TexPath + "/OrnateGold_Albedo.png", isNormal: false, isSrgb: true);
            ConfigureTexture(TexPath + "/OrnateGold_Normal.png", isNormal: true, isSrgb: false);
            ConfigureTexture(TexPath + "/OrnateGold_AO.png", isNormal: false, isSrgb: false);
            ConfigureTexture(TexPath + "/OrnateGold_MetallicSmoothness.png", isNormal: false, isSrgb: false);
            ConfigureTexture(TexPath + "/Gem_04_Arcane_Amethyst_Ribbon_Albedo.png", isNormal: false, isSrgb: true, clamp: true);

            AssetDatabase.Refresh();

            // 3. Create PBR Materials matched to active render pipeline (URP / HDRP / Built-in)
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("HDRP/Lit")
                ?? Shader.Find("Standard");

            Material crystalMat = CreateOrLoadMaterial(MatPath + "/M_Gem_04_Arcane_Amethyst_Crystal.mat", litShader);
            AssignCrystalMaterial(crystalMat);

            Material goldMat = CreateOrLoadMaterial(MatPath + "/M_OrnateGold.mat", litShader);
            AssignGoldMaterial(goldMat);

            Material ribbonMat = CreateOrLoadMaterial(MatPath + "/M_Gem_04_Arcane_Amethyst_Ribbon.mat", litShader);
            AssignRibbonMaterial(ribbonMat);

            // 4. Instantiate FBX, assign materials, add animator script, and save Prefab
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            instance.name = "Gem_04_Arcane_Amethyst";

            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.Contains("MainCrystal") || n.Contains("InnerCore") || n.Contains("InsetGem"))
                {
                    r.sharedMaterial = crystalMat;
                }
                else if (n.Contains("Gold") || n.Contains("Bezel") || n.Contains("Flange"))
                {
                    r.sharedMaterial = goldMat;
                }
                else if (n.Contains("EnergyRibbon"))
                {
                    r.sharedMaterial = ribbonMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // Attach floating / glowing runtime script
            if (instance.GetComponent<ElementalGems.Arcane.ElementalGemAnimator>() == null)
            {
                instance.AddComponent<ElementalGems.Arcane.ElementalGemAnimator>();
            }

            // Add trigger sphere collider for easy pickup / interaction in game
            var col = instance.GetComponent<SphereCollider>();
            if (col == null) col = instance.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.83f, 0f);
            col.radius = 0.88f;
            col.isTrigger = true;

            string prefabFile = PrefabPath + "/Gem_04_Arcane_Amethyst.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(instance, prefabFile, InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = instance;
            Debug.Log("[ElementalGems] Ready! Created Prefab at: " + prefabFile);
        }

        private static void AssignCrystalMaterial(Material mat)
        {
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Normal.png");
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_AO.png");
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_Emission.png");
            var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Crystal_MetallicSmoothness.png");

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", ao);
            if (mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metal);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1.0f);
            if (mat.HasProperty("_GlossMapScale")) mat.SetFloat("_GlossMapScale", 1.0f);
            if (mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", emission);
                mat.SetColor("_EmissionColor", Color.white * 1.45f);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        private static void AssignGoldMaterial(Material mat)
        {
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/OrnateGold_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/OrnateGold_Normal.png");
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/OrnateGold_AO.png");
            var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/OrnateGold_MetallicSmoothness.png");

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", ao);
            if (mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metal);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.96f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1.0f);
            if (mat.HasProperty("_GlossMapScale")) mat.SetFloat("_GlossMapScale", 1.0f);
        }

        private static void AssignRibbonMaterial(Material mat)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "/Gem_04_Arcane_Amethyst_Ribbon_Albedo.png");
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * 1.6f);
                mat.EnableKeyword("_EMISSION");
            }
            // URP transparent additive settings
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        private static void ConfigureTexture(string path, bool isNormal, bool isSrgb, bool clamp = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal && isSrgb;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        private static Material CreateOrLoadMaterial(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
