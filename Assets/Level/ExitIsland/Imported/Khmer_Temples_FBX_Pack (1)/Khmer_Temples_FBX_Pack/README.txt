Khmer Temples 3D Environment Pack (FBX 7.4 ASCII)
=================================================

Contents:
  - PrasatTao_Khmer_Lion.fbx    Standalone Khmer Guardian Lion (Prasat Tao / Sambor Prei Kuk)
  - AngkorWat_Sanctuary.fbx     Standalone Angkor Wat 5-tower sanctuary
  - Bayon_Temple_Section.fbx    Standalone Bayon Temple diorama (baked foliage instances)
  - Khmer_Temples_Combined.fbx  Both temples arranged side-by-side in one scene
  - textures/                   Shared PBR albedo, normal, roughness & alpha-cutout PNGs

Scale & Axes:
  - Unit scale: 1 unit = 1 meter (UnitScaleFactor = 100)
  - Orientation: Y-Up, +Z Front, Right-Handed

Import Tips:
  - Keep the .fbx files and the textures/ folder in the same directory so importers
    auto-resolve relative texture paths.
  - In Unity: Import the folder into Assets/. For Bayon foliage materials
    (Mat_Jungle_Foliage, Mat_Jungle_Fern), enable Alpha Clipping / Cutout.
  - In Blender: File -> Import -> FBX (.fbx). Roughness maps are included in textures/
    (*_roughness.png) for connecting to Principled BSDF Roughness if desired.
  - In Unreal Engine: Import the FBX files with Convert Scene enabled; assign the
    included *_normal.png and *_roughness.png maps to matching materials.

Exported Textures (53):
  - textures/Mat_KhmerLion_Plinth_albedo.png
  - textures/Mat_KhmerLion_Plinth_normal.png
  - textures/Mat_KhmerLion_Plinth_roughness.png
  - textures/Mat_KhmerLion_Sandstone_albedo.png
  - textures/Mat_KhmerLion_Sandstone_normal.png
  - textures/Mat_KhmerLion_Sandstone_roughness.png
  - textures/Mat_Angkor_TerraceFloor_albedo.png
  - textures/Mat_Angkor_TerraceFloor_normal.png
  - textures/Mat_Angkor_TerraceFloor_roughness.png
  - textures/Mat_Angkor_StriatedPlinth_albedo.png
  - textures/Mat_Angkor_StriatedPlinth_normal.png
  - textures/Mat_Angkor_StriatedPlinth_roughness.png
  - textures/Mat_Angkor_SandstoneCharcoal_albedo.png
  - textures/Mat_Angkor_SandstoneCharcoal_normal.png
  - textures/Mat_Angkor_SandstoneCharcoal_roughness.png
  - textures/Mat_Angkor_SandstoneBuff_albedo.png
  - textures/Mat_Angkor_SandstoneBuff_normal.png
  - textures/Mat_Angkor_SandstoneBuff_roughness.png
  - textures/Mat_Angkor_LacyCarving_albedo.png
  - textures/Mat_Angkor_LacyCarving_normal.png
  - textures/Mat_Angkor_LacyCarving_roughness.png
  - textures/Mat_Angkor_RibbedRoof_albedo.png
  - textures/Mat_Angkor_RibbedRoof_normal.png
  - textures/Mat_Angkor_RibbedRoof_roughness.png
  - textures/Mat_Jungle_Soil_albedo.png
  - textures/Mat_Jungle_Soil_normal.png
  - textures/Mat_Jungle_Soil_roughness.png
  - textures/Mat_Laterite_Foundation_albedo.png
  - textures/Mat_Laterite_Foundation_normal.png
  - textures/Mat_Laterite_Foundation_roughness.png
  - textures/Mat_Courtyard_Flagstone_albedo.png
  - textures/Mat_Courtyard_Flagstone_normal.png
  - textures/Mat_Courtyard_Flagstone_roughness.png
  - textures/Mat_Sandstone_MossyDark_albedo.png
  - textures/Mat_Sandstone_MossyDark_normal.png
  - textures/Mat_Sandstone_MossyDark_roughness.png
  - textures/Mat_Sandstone_CarvedRelief_albedo.png
  - textures/Mat_Sandstone_CarvedRelief_normal.png
  - textures/Mat_Sandstone_CarvedRelief_roughness.png
  - textures/Mat_Sandstone_WarmWeathered_albedo.png
  - textures/Mat_Sandstone_WarmWeathered_normal.png
  - textures/Mat_Sandstone_WarmWeathered_roughness.png
  - textures/Mat_Sandstone_BayonFace_albedo.png
  - textures/Mat_Sandstone_BayonFace_normal.png
  - textures/Mat_Sandstone_BayonFace_roughness.png
  - textures/Mat_Spung_Bark_albedo.png
  - textures/Mat_Spung_Bark_normal.png
  - textures/Mat_Spung_Bark_roughness.png
  - textures/Mat_Jungle_Foliage_albedo.png
  - textures/Mat_Jungle_Fern_albedo.png
  - textures/Mat_Moss_Cushion_albedo.png
  - textures/Mat_Moss_Cushion_normal.png
  - textures/Mat_Moss_Cushion_roughness.png
