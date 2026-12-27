#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class TempleDoorAutoSetup
{
    [MenuItem("Tools/Khmer Temple Door/Build Complete Prefab")]
    public static void BuildPrefab()
    {
        string fbxPath = null;
        foreach (string guid in AssetDatabase.FindAssets("KhmerTempleDoor t:Model"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) { fbxPath = p; break; }
        }
        if (string.IsNullOrEmpty(fbxPath))
        {
            EditorUtility.DisplayDialog("Khmer Temple Door", "Could not find KhmerTempleDoor.fbx inside Assets.", "OK");
            return;
        }

        string rootFolder = System.IO.Path.GetDirectoryName(fbxPath).Replace("\\", "/");
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        instance.name = "KhmerTempleDoor_Animated";

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");

        SetNormalMap(rootFolder + "/Textures/Door_Normal.png");
        SetNormalMap(rootFolder + "/Textures/Sandstone_Side_Normal.png");

        Material carvedMat = new Material(litShader) { name = "M_KhmerCarvedSandstone" };
        AssignBaseMap(carvedMat, AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Door_Albedo.png"));
        Texture2D doorNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Door_Normal.png");
        if (doorNorm != null) { carvedMat.SetTexture("_BumpMap", doorNorm); carvedMat.SetFloat("_BumpScale", 1.35f); carvedMat.EnableKeyword("_NORMALMAP"); }
        Texture2D maskMap = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Door_MaskMap_URP.png");
        if (maskMap != null && carvedMat.HasProperty("_MaskMap")) carvedMat.SetTexture("_MaskMap", maskMap);
        if (carvedMat.HasProperty("_Smoothness")) carvedMat.SetFloat("_Smoothness", 0.2f);
        AssetDatabase.CreateAsset(carvedMat, rootFolder + "/M_KhmerCarvedSandstone.mat");

        Material sideMat = new Material(litShader) { name = "M_KhmerSandstoneBlock" };
        AssignBaseMap(sideMat, AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Sandstone_Side_Albedo.png"));
        Texture2D sideNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Sandstone_Side_Normal.png");
        if (sideNorm != null) { sideMat.SetTexture("_BumpMap", sideNorm); sideMat.EnableKeyword("_NORMALMAP"); }
        if (sideMat.HasProperty("_Smoothness")) sideMat.SetFloat("_Smoothness", 0.16f);
        AssetDatabase.CreateAsset(sideMat, rootFolder + "/M_KhmerSandstoneBlock.mat");

        foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "SteppedDoorFrame" || r.name == "LeftDoorRelief" || r.name == "RightDoorReliefAndRosettes")
                r.sharedMaterial = carvedMat;
            else
                r.sharedMaterial = sideMat;
        }

        Transform leftPivot = instance.transform.Find("LeftDoorPivot");
        Transform rightPivot = instance.transform.Find("RightDoorPivot");
        Transform torchAnchor = instance.transform.Find("TorchLightAnchor");
        Transform smokeAnchor = instance.transform.Find("IncenseSmokeAnchor");
        if (torchAnchor == null) { torchAnchor = new GameObject("TorchLightAnchor").transform; torchAnchor.SetParent(instance.transform, false); torchAnchor.localPosition = new Vector3(0.05f, 0.92f, 0.92f); }
        if (smokeAnchor == null) { smokeAnchor = new GameObject("IncenseSmokeAnchor").transform; smokeAnchor.SetParent(instance.transform, false); smokeAnchor.localPosition = new Vector3(0f, 0.24f, 0.32f); }

        GameObject lightObj = new GameObject("TempleTorchLight");
        lightObj.transform.SetParent(torchAnchor, false);
        Light pt = lightObj.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.58f, 0.24f);
        pt.intensity = 3.2f;
        pt.range = 8f;
        pt.shadows = LightShadows.Soft;

        GameObject smokeObj = new GameObject("IncenseSmoke");
        smokeObj.transform.SetParent(smokeAnchor, false);
        ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
        main.startColor = new Color(0.86f, 0.82f, 0.78f, 0.26f);
        main.gravityModifier = -0.02f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.22f;
        noise.frequency = 0.42f;
        Material smokeMat = new Material(particleShader) { name = "M_IncenseSmoke" };
        AssignBaseMap(smokeMat, AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "/Textures/Smoke_SoftParticle.png"));
        if (smokeMat.HasProperty("_Surface")) smokeMat.SetFloat("_Surface", 1f);
        smokeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        smokeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        smokeMat.SetInt("_ZWrite", 0);
        smokeMat.renderQueue = 3000;
        AssetDatabase.CreateAsset(smokeMat, rootFolder + "/M_IncenseSmoke.mat");
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;

        TempleDoorAtmosphere ctrl = instance.AddComponent<TempleDoorAtmosphere>();
        ctrl.leftDoorPivot = leftPivot;
        ctrl.rightDoorPivot = rightPivot;
        ctrl.torchLight = pt;
        ctrl.incenseSmoke = ps;

        string prefabPath = rootFolder + "/KhmerTempleDoor_Animated.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(instance, prefabPath, InteractionMode.UserAction);
        Selection.activeGameObject = instance;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Khmer Temple Door Ready", "Created animated prefab at:\n" + prefabPath + "\n\nPress Play and hit 'E' to open/close the doors!", "OK");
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

    static void AssignBaseMap(Material mat, Texture2D tex)
    {
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
    }
}
#endif
