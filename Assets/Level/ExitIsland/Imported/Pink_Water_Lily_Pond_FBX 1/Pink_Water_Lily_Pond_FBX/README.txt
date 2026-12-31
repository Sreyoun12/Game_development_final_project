Pink Water Lily Pond — Unity 3D URP/HDRP FBX Package
====================================================

Dimensions & Origin:
  - Scale: Real-world meters (~8.4m x 8.4m calm pond surface)
  - Orientation: Y-Up, +Z Front, Right-Handed
  - Origin (0, 0, 0): Center of the calm pond water plane

Modular Hierarchy:
  - Pond_SubmergedFloor                Dappled olive-slate silt bed (y = -0.36m)
  - Pond_WaterSurface                  Calm rippled pond surface (y = 0m)
  - Water_Lilies_Flowers_And_Buds      18 layered blooms & closed buds on stems
  - Floating_Green_Lily_Pads           27 serrated notched green Nymphaea pads

Unity 3D Setup:
  1. Copy this folder into Assets/ preserving textures/.
  2. For Mat_LilyPad_* materials, enable Alpha Clipping / Cutout (~0.48) and
     set Render Face to Both (Double-Sided).
  3. For Mat_WaterLily_Petal* and CalyxSepal, set Render Face to Both.
  4. Swap Mat_Pond_CalmWater to your preferred URP/HDRP Water/Planar Reflection
     shader using the exported normal map.

Exported Textures (16):
  - textures/Mat_Pond_SiltBed_albedo.png
  - textures/Mat_Pond_CalmWater_normal.png
  - textures/Mat_WaterLily_CalyxSepal_albedo.png
  - textures/Mat_WaterLily_CalyxSepal_normal.png
  - textures/Mat_WaterLily_PetalOuter_albedo.png
  - textures/Mat_WaterLily_PetalOuter_normal.png
  - textures/Mat_WaterLily_PetalInner_albedo.png
  - textures/Mat_WaterLily_PetalInner_normal.png
  - textures/Mat_WaterLily_BudPetal_albedo.png
  - textures/Mat_WaterLily_BudPetal_normal.png
  - textures/Mat_LilyPad_FreshGreen_albedo.png
  - textures/Mat_LilyPad_FreshGreen_normal.png
  - textures/Mat_LilyPad_SunlitOlive_albedo.png
  - textures/Mat_LilyPad_SunlitOlive_normal.png
  - textures/Mat_LilyPad_DeepMoss_albedo.png
  - textures/Mat_LilyPad_DeepMoss_normal.png
