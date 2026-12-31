Angkor Wat Robam Dancer & Baluster Gallery — Unity Hub 3D Package
=================================================================

Package Contents:
- AngkorDancerGallery_color.fbx     Modular FBX 7.4 ASCII (Y-up, +Z forward, 1 Unity unit = 1 meter)
- KhmerDancerMotion.cs   Drop-in Unity C# dance animation script (Apsara, ChounPor, Royal)
- textures/              Dancer PBR PNGs + seamless mossy Angkor stone & baluster PBR maps

Modular Hierarchy:
  - AngkorDancer (35,116 tris)
  - GalleryFloorStep (36 tris)
  - GalleryDoorwayFrame (228 tris)
  - GalleryBackWall (62 tris)
  - GalleryBalusterWindow (5,426 tris)
  Total: 40,868 triangles

Unity Hub (URP / HDRP) Import & Dance Animation Steps:
1. Drag the entire folder into Assets/Models/ inside your Unity project.
2. Set all *_normal.png Texture Type to "Normal map", then click Apply.
3. Uncheck sRGB on all *_roughness.png, *_metallic.png, *_ao.png, and *_height.png maps.
4. Select AngkorDancerGallery_color.fbx -> Model tab: Scale Factor = 1 (1 Unity unit = 1 meter), Read/Write Enabled = ON.
5. Materials tab -> Extract Materials... -> assign URP/Lit or HDRP/Lit shader.
6. Link Albedo, Normal, Occlusion, and Metallic maps (Smoothness = 1 - Roughness).
7. Drag KhmerDancerMotion.cs onto the "AngkorDancer" child object in the Hierarchy and press Play!
