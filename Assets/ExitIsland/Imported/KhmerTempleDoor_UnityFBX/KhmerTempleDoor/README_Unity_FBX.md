# Khmer Carved Sandstone Temple Door — Animated Unity FBX Package

Everything is combined inside one single `KhmerTempleDoor/` folder ready to drop straight into Unity Hub's `Assets/` directory.

## Embedded FBX Animations & Hierarchy
- **`LeftDoorPivot`** & **`RightDoorPivot`** — True hinged double-leaf stone doors with solid thickness & proud 5-rosette central astragal
- **Hollow Open Frame** — Clean see-through stone doorway with nothing inside behind the doors, ready to fit any room or temple interior in Unity
- **Embedded Animation Takes**:
  - `Door_Open` (2.2s smooth inward swing, 0° → 94°)
  - `Door_Close` (2.2s smooth swing back, 94° → 0°)

## Folder Contents
```
KhmerTempleDoor/
├── KhmerTempleDoor.fbx             (FBX 7.4 model + Door_Open & Door_Close clips)
├── Textures/                       (1024x1024 Carved Albedo, Normal, Roughness, AO, URP MaskMap, Sandstone & Smoke)
├── Scripts/
│   ├── TempleDoorAtmosphere.cs     (Interactive E-key / ToggleDoor(), light fade & incense smoke)
│   └── Editor/
│       └── TempleDoorAutoSetup.cs  (One-click Unity menu prefab builder!)
└── README_Unity_FBX.md
```

- Geometry: 32,960 triangles · 18,252 vertices
- Pivot: Bottom-center at (0, 0, 0), Y-up

## Fast 2-Step Setup in Unity Hub
1. Extract and drag the single **`KhmerTempleDoor/`** folder into your project's **`Assets/`** directory.
2. In Unity's top menu bar, click **`Tools → Khmer Temple Door → Build Complete Prefab`**, press **Play**, and press **`E`** to open and close the doors!
