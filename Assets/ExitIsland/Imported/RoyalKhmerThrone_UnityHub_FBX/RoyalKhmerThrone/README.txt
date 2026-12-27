Royal Cambodian Golden Throne — Unity Hub 3D Asset Package
==========================================================

Package Contents:
- RoyalKhmerThrone.fbx   Modular FBX 7.4 ASCII (Y-up, +Z forward, 1 Unity unit = 1 meter)
- textures/            Extracted authentic gilded frieze & royal blue-gold fan PBR PNG maps

Modular Hierarchy:
  - ThroneLowerBase (5,338 tris)
  - ThroneUpperPedestal (5,338 tris)
  - FanInner_L (16,852 tris)
  - FanInner_R (16,852 tris)
  - FanOuter_L (10,864 tris)
  - FanOuter_R (10,864 tris)
  Total: 66,108 triangles

Unity Hub (URP / HDRP) Import Steps:
1. Drag the entire folder into Assets/Models/ inside your Unity project.
2. Set all *_normal.png Texture Type to "Normal map", then click Apply.
3. Uncheck sRGB on all *_roughness.png and *_metallic.png maps, then Apply.
4. Select RoyalKhmerThrone.fbx -> Model tab: Scale Factor = 1 (1 unit = 1 meter).
5. Materials tab -> Extract Materials... -> assign URP/Lit or HDRP/Lit shader.
6. Link Albedo, Normal, and Metallic/Smoothness textures for gleaming gold & satin royal blue.
