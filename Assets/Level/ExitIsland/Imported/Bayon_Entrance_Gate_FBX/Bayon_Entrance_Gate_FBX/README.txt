Bayon Temple Entrance Gate — Unity 3D Ready FBX Package
=======================================================

Dimensions & Origin:
  - Scale: Real-world meters (UnitScaleFactor = 100)
  - Orientation: Y-Up, +Z Front (South), Right-Handed
  - Origin (0, 0, 0): Exact center of the entrance passage at ground level
  - Walkable Passage: 3.6m wide x 5.2m clear height

Hierarchy:
  - Gate_Foundation_And_Stairs  Laterite base, plinth, front/back stairs, Naga rails
  - Gate_Main_Portal_Structure  Central piers, pilasters, corbelled ceiling, pediments
  - Gate_Wings_West_And_East    Left/Right colonnaded wings & balustered windows
  - Gate_Hero_Center_Tower      Central 4-sided smiling Bayon face tower
  - Gate_Flanking_Face_Towers   West & East flanking smiling face towers
  - Gate_Guardian_Lions_And_Props  Paired Prasat Tao lions, braziers, rubble
  - Gate_Vegetation_And_Moss    Hanging vines, ferns, moss cushions
  - UCX_Colliders               Low-poly collision boxes & stair ramps (COL_*)

Unity 3D Setup:
  1. Copy this folder into Assets/ preserving textures/.
  2. For Mat_Jungle_Foliage and Mat_Jungle_Fern, enable Alpha Clipping / Cutout.
  3. On every child under UCX_Colliders (COL_*), disable MeshRenderer and add a
     BoxCollider (or MeshCollider). The stair ramps allow smooth walking through.
  4. Optional: assign *_normal.png as Normal Map and *_roughness.png into Smoothness.

Exported Textures (28):
  - textures/Mat_Courtyard_Flagstone_albedo.png
  - textures/Mat_Courtyard_Flagstone_normal.png
  - textures/Mat_Courtyard_Flagstone_roughness.png
  - textures/Mat_Laterite_Foundation_albedo.png
  - textures/Mat_Laterite_Foundation_normal.png
  - textures/Mat_Laterite_Foundation_roughness.png
  - textures/Mat_Sandstone_MossyDark_albedo.png
  - textures/Mat_Sandstone_MossyDark_normal.png
  - textures/Mat_Sandstone_MossyDark_roughness.png
  - textures/Mat_Sandstone_Ashlar_albedo.png
  - textures/Mat_Sandstone_Ashlar_normal.png
  - textures/Mat_Sandstone_Ashlar_roughness.png
  - textures/Mat_Sandstone_CarvedRelief_albedo.png
  - textures/Mat_Sandstone_CarvedRelief_normal.png
  - textures/Mat_Sandstone_CarvedRelief_roughness.png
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
  - textures/Mat_Entrance_MossyGround_albedo.png
  - textures/Mat_Entrance_MossyGround_normal.png
