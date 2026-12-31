Angkor Wat Golden Apsara Triad — Unity Hub 3D Asset Package
===========================================================

Package Contents:
- ApsaraTriad_gold.fbx         Watertight 3D relief FBX 7.4 (Y-up, +Z forward, 1 unit = 1 meter)
- textures/apsara_albedo.png     Base color / Albedo map (edge-dilated, zero white halo)
- textures/apsara_normal.png     OpenGL tangent-space Normal map
- textures/apsara_roughness.png  Linear Roughness map (invert to Smoothness in Unity)
- textures/apsara_metallic.png   Linear Metallic map
- textures/apsara_ao.png         Ambient Occlusion map (UV1/UV2 ready)
- textures/apsara_height.png     Grayscale displacement / height map

Mesh Stats: 89,168 triangles across 2 object(s)

How to Import into Unity Hub (URP / HDRP):
1. Open your Unity project via Unity Hub.
2. Drag the entire folder into Assets/Models/.
3. Select textures/apsara_normal.png -> Texture Type: Normal map -> Apply.
4. Select apsara_roughness.png, apsara_metallic.png, apsara_ao.png, apsara_height.png -> uncheck sRGB -> Apply.
5. Select ApsaraTriad_gold.fbx -> Model tab: Scale Factor = 1 (1 Unity unit = 1 meter), Apply.
6. Materials tab -> Extract Materials... -> assign URP/Lit or HDRP/Lit shader.
7. Hook up Base Map (albedo), Normal Map (normal), Occlusion (ao), and Metallic.
