Cambodian Gemstone Sanctuary — Unity 3D URP/HDRP FBX Package
============================================================

Dimensions & Origin:
  - Scale: Real-world meters (~18m grotto radius, ~8.6m Bayon arch height)
  - Orientation: Y-Up, +Z Front, Right-Handed
  - Origin (0, 0, 0): Center base of the Bayon lotus altar island

Modular Hierarchy:
  - Altar_Bayon_LotusPedestal     Carved sandstone altar & gold lotus cradle
  - Gem_Hero_Sapphire             Faceted royal Pailin sapphire centerpiece
  - Environment_Bayon_Arch        Carved Khmer archway with zircon crest
  - Cluster_Ruby_West             Hexagonal Pailin ruby crystal spires
  - Cluster_Emerald_East          Angkor emerald beryl crystal cluster
  - Cluster_Amethyst_Geode        Royal amethyst crystal formation
  - Cluster_Zircon_Accent         Ratanakiri blue zircon crystal cluster
  - Cluster_Citrine_Front*        Golden citrine accent crystal points
  - Environment_Stone_Grotto      Dark basalt cavern boulders & rim
  - Environment_Pool_Surface      Shallow mirror sanctuary pool

Unity 3D Setup:
  1. Copy this folder into Assets/ preserving textures/.
  2. Assign *_normal.png as Normal Map (sRGB off, Texture Type: Normal).
  3. Configure Mat_Gem_* shaders as Transparent / Refractive Glass (IOR 1.55-1.93).
  4. Add blue/crimson/emerald PointLights inside the crystal clusters for bounce glow.

Exported Textures (22):
  - textures/Mat_Grotto_WetFlagstone_albedo.png
  - textures/Mat_Grotto_WetFlagstone_normal.png
  - textures/Mat_Sandstone_MossyDark_albedo.png
  - textures/Mat_Sandstone_MossyDark_normal.png
  - textures/Mat_Sandstone_MossyDark_roughness.png
  - textures/Mat_Laterite_Foundation_albedo.png
  - textures/Mat_Laterite_Foundation_normal.png
  - textures/Mat_Laterite_Foundation_roughness.png
  - textures/Mat_Sandstone_CarvedRelief_albedo.png
  - textures/Mat_Sandstone_CarvedRelief_normal.png
  - textures/Mat_Sandstone_CarvedRelief_roughness.png
  - textures/Mat_Sandstone_BayonFace_albedo.png
  - textures/Mat_Sandstone_BayonFace_normal.png
  - textures/Mat_Sandstone_BayonFace_roughness.png
  - textures/Mat_Moss_Cushion_albedo.png
  - textures/Mat_Moss_Cushion_normal.png
  - textures/Mat_Moss_Cushion_roughness.png
  - textures/Mat_Sandstone_Ashlar_albedo.png
  - textures/Mat_Sandstone_Ashlar_normal.png
  - textures/Mat_Sandstone_Ashlar_roughness.png
  - textures/Mat_Grotto_DarkBasalt_albedo.png
  - textures/Mat_Grotto_DarkBasalt_normal.png
