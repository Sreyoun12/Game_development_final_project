Khmer Classical Dance Duo — Unity Hub 3D Asset Package
======================================================

Package Contents:
- KhmerDanceDuo_color.fbx            Watertight 3D sculpted relief FBX 7.4 (Y-up, +Z forward, 1 unit = 1 meter)
- textures/dance_duo_albedo.png     Base Color / Albedo map (edge-dilated, zero black halo)
- textures/dance_duo_normal.png     OpenGL tangent-space Normal map
- textures/dance_duo_roughness.png  Linear Roughness map (invert to Smoothness in Unity)
- textures/dance_duo_metallic.png   Linear Metallic map (highlights crowns, jewelry & gold embroidery)
- textures/dance_duo_ao.png         Ambient Occlusion map (UV1/UV2 ready)
- textures/dance_duo_height.png     Grayscale displacement / height map

Mesh Stats: 52,644 triangles across 2 object(s)

How to Import into Unity Hub (URP / HDRP):
1. Open your Unity project via Unity Hub.
2. Drag the entire folder into Assets/Models/.
3. Select textures/dance_duo_normal.png -> Texture Type: Normal map -> Apply.
4. Select roughness, metallic, ao, and height PNGs -> uncheck sRGB (Color Texture) -> Apply.
5. Select KhmerDanceDuo_color.fbx -> Model tab: Scale Factor = 1 (1 Unity unit = 1 meter), Apply.
6. Materials tab -> Extract Materials... -> assign URP/Lit or HDRP/Lit shader.
7. Assign Albedo, Normal, Occlusion, and Metallic maps (Smoothness = 1 - Roughness).
