Khmer_Naga_Buddha_Muchalinda — Unity 3D Import Package
================================================

Folder Contents:
  - Khmer_Naga_Buddha_Muchalinda.fbx (static mesh, Y-up, centered bottom pivot)
  - Textures/ (1024x1024 PBR PNG maps)
      * *_BaseColor.png (sRGB albedo)
      * *_Normal.png (set Texture Type to Normal map in Unity)
      * *_Metallic.png & *_Roughness.png (generic PBR workflows)
      * *_Unity_MetallicSmoothness.png (R=Metallic, A=Smoothness for Unity Standard/URP Lit)

Materials (3 slots):
  1. Mat_NagaBuddha_Body
  2. Mat_NagaBuddha_Ornament
  3. Mat_NagaBuddha_Naga

Quick Unity Setup:
  1. Extract this entire Khmer_Naga_Buddha_Muchalinda folder into your Unity project Assets/ directory.
  2. Select every *_Normal.png texture and set Texture Type to "Normal map", then click Apply.
  3. Select Khmer_Naga_Buddha_Muchalinda.fbx -> Materials tab -> Click "Extract Materials..."
  4. On each extracted material (Standard or URP/Lit), assign:
       - Base Map / Albedo     -> *_BaseColor.png
       - Normal Map            -> *_Normal.png
       - Metallic Map          -> *_Unity_MetallicSmoothness.png (Smoothness = 1.0)

Note: Exported with no cameras, lights, background, or rigging — ready to place directly in scene.