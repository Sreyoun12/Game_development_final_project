#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ExitIsland.Candles.CopiedAsset
{
public static class CrimsonCandleAutoSetup
{
    [MenuItem("Tools/Crimson Candle/Copied Asset/Build Complete Prefab")]
    public static void BuildPrefab()
    {
        string fbxPath = FindAssetPath("CrimsonCandle", "t:Model");
        if (string.IsNullOrEmpty(fbxPath))
        {
            EditorUtility.DisplayDialog("Crimson Candle", "Could not find CrimsonCandle.fbx inside Assets.", "OK");
            return;
        }

        string rootFolder = System.IO.Path.GetDirectoryName(fbxPath).Replace("\\", "/");
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        instance.name = "CrimsonCandle_Lit";

        // Configure URP/Built-in compatible shaders cleanly
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");

        // Load sibling textures
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Candle_Albedo.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Candle_Normal.png");
        Texture2D emission = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Candle_Emission_SSS.png");
        Texture2D maskMap = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Candle_MaskMap_URP.png");
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Flame_Sprite.png");
        Texture2D smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Smoke_SoftParticle.png");
        Texture2D wickAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Wick_Albedo.png");
        Texture2D wickNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Wick_Normal.png");

        // Ensure normal maps are flagged properly
        SetNormalMap(rootFolder + "/Textures/Candle_Normal.png");
        SetNormalMap(rootFolder + "/Textures/Wick_Normal.png");

        // Build Wax Material
        Material waxMat = new Material(litShader) { name = "M_CrimsonWax" };
        AssignBaseMap(waxMat, albedo, Color.white);
        if (normal != null) { waxMat.SetTexture("_BumpMap", normal); waxMat.EnableKeyword("_NORMALMAP"); }
        if (maskMap != null && waxMat.HasProperty("_MaskMap")) waxMat.SetTexture("_MaskMap", maskMap);
        if (emission != null)
        {
            waxMat.EnableKeyword("_EMISSION");
            waxMat.SetTexture("_EmissionMap", emission);
            waxMat.SetColor("_EmissionColor", new Color(1f, 0.34f, 0.08f) * 1.2f);
        }
        AssetDatabase.CreateAsset(waxMat, rootFolder + "/M_CrimsonWax.mat");

        // Build Wick Material
        Material wickMat = new Material(litShader) { name = "M_CharredWick" };
        AssignBaseMap(wickMat, wickAlbedo, Color.white);
        if (wickNormal != null) { wickMat.SetTexture("_BumpMap", wickNormal); wickMat.EnableKeyword("_NORMALMAP"); }
        if (wickMat.HasProperty("_Smoothness")) wickMat.SetFloat("_Smoothness", 0.08f);
        AssetDatabase.CreateAsset(wickMat, rootFolder + "/M_CharredWick.mat");

        Renderer bodyRend = FindRenderer(instance.transform, "CandleBody");
        Renderer poolRend = FindRenderer(instance.transform, "MeltPool");
        Renderer dripsRend = FindRenderer(instance.transform, "WaxDrips");
        Renderer baseRend = FindRenderer(instance.transform, "BasePuddle");
        Renderer wickRend = FindRenderer(instance.transform, "Wick");
        Renderer emberRend = FindRenderer(instance.transform, "WickEmber");

        if (bodyRend != null) bodyRend.sharedMaterial = waxMat;
        if (dripsRend != null) dripsRend.sharedMaterial = waxMat;
        if (baseRend != null) baseRend.sharedMaterial = waxMat;
        if (wickRend != null) wickRend.sharedMaterial = wickMat;

        Material poolMat = new Material(litShader) { name = "M_MeltPool" };
        AssignBaseMap(poolMat, null, new Color(0.91f, 0.23f, 0.04f));
        if (poolMat.HasProperty("_Smoothness")) poolMat.SetFloat("_Smoothness", 0.92f);
        poolMat.EnableKeyword("_EMISSION");
        poolMat.SetColor("_EmissionColor", new Color(1f, 0.42f, 0.08f) * 1.6f);
        AssetDatabase.CreateAsset(poolMat, rootFolder + "/M_MeltPool.mat");
        if (poolRend != null) poolRend.sharedMaterial = poolMat;

        Material emberMat = new Material(litShader) { name = "M_WickEmber" };
        AssignBaseMap(emberMat, null, new Color(0.18f, 0.07f, 0.04f));
        emberMat.EnableKeyword("_EMISSION");
        emberMat.SetColor("_EmissionColor", new Color(1f, 0.28f, 0.02f) * 3.0f);
        AssetDatabase.CreateAsset(emberMat, rootFolder + "/M_WickEmber.mat");
        if (emberRend != null) emberRend.sharedMaterial = emberMat;

        Transform flameAnchor = instance.transform.Find("FlameAnchor");
        Transform smokeAnchor = instance.transform.Find("SmokeAnchor");
        if (flameAnchor == null) { flameAnchor = new GameObject("FlameAnchor").transform; flameAnchor.SetParent(instance.transform, false); flameAnchor.localPosition = new Vector3(0, 2.16f, 0); }
        if (smokeAnchor == null) { smokeAnchor = new GameObject("SmokeAnchor").transform; smokeAnchor.SetParent(instance.transform, false); smokeAnchor.localPosition = new Vector3(0, 2.22f, 0); }

        // Create Flame Billboard Quad
        GameObject flameQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        flameQuad.name = "FlameVisual";
        Object.DestroyImmediate(flameQuad.GetComponent<Collider>());
        flameQuad.transform.SetParent(flameAnchor, false);
        flameQuad.transform.localPosition = new Vector3(0, 0.45f, 0);
        flameQuad.transform.localScale = new Vector3(0.45f, 0.96f, 1f);
        Material flameMat = new Material(particleShader) { name = "M_CandleFlame" };
        AssignBaseMap(flameMat, flameTex, Color.white);
        SetTransparent(flameMat);
        AssetDatabase.CreateAsset(flameMat, rootFolder + "/M_CandleFlame.mat");
        flameQuad.GetComponent<Renderer>().sharedMaterial = flameMat;

        // Create Flickering Point Light
        GameObject lightObj = new GameObject("FlamePointLight");
        lightObj.transform.SetParent(flameAnchor, false);
        lightObj.transform.localPosition = new Vector3(0, 0.36f, 0);
        Light pt = lightObj.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.58f, 0.2f);
        pt.intensity = 2.0f;
        pt.range = 7f;
        pt.shadows = LightShadows.Soft;

        // Create Curling Smoke ParticleSystem
        GameObject smokeObj = new GameObject("SmokeParticles");
        smokeObj.transform.SetParent(smokeAnchor, false);
        ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 5.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startColor = new Color(0.82f, 0.86f, 0.92f, 0.42f);
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.16f;
        noise.frequency = 0.55f;
        noise.scrollSpeed = 0.35f;
        var sizeOL = ps.sizeOverLifetime;
        sizeOL.enabled = true;
        sizeOL.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.6f));
        var colOL = ps.colorOverLifetime;
        colOL.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.82f, 0.86f, 0.92f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.18f), new GradientAlphaKey(0f, 1f) }
        );
        colOL.color = g;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.03f;
        Material smokeMat = new Material(particleShader) { name = "M_CandleSmoke" };
        AssignBaseMap(smokeMat, smokeTex, Color.white);
        SetTransparent(smokeMat);
        AssetDatabase.CreateAsset(smokeMat, rootFolder + "/M_CandleSmoke.mat");
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;

        // Wire up CandleFlameController
        CandleFlameController ctrl = instance.AddComponent<CandleFlameController>();
        ctrl.flamePointLight = pt;
        ctrl.flameTransform = flameQuad.transform;
        ctrl.candleBodyRenderer = bodyRend;
        ctrl.meltPoolRenderer = poolRend;
        ctrl.wickEmberRenderer = emberRend;
        ctrl.smokeParticles = ps;

        string prefabPath = rootFolder + "/CrimsonCandle_Lit.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(instance, prefabPath, InteractionMode.UserAction);
        Selection.activeGameObject = instance;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Crimson Candle Ready", "Created lit & animated prefab at:\n" + prefabPath, "OK");
    }

    static string FindAssetPath(string name, string filter)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " " + filter))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return path;
        }
        return null;
    }

    static Renderer FindRenderer(Transform root, string childName)
    {
        Transform t = root.Find(childName);
        return t != null ? t.GetComponent<Renderer>() : null;
    }

    static void SetNormalMap(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap)
        {
            imp.textureType = TextureImporterType.NormalMap;
            imp.SaveAndReimport();
        }
    }

    static void AssignBaseMap(Material mat, Texture2D tex, Color col)
    {
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
    }

    static void SetTransparent(Material mat)
    {
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
    }
}
}
#endif
