# Crimson Candle — Single-Folder Unity FBX Package

Everything is organized inside one single `CrimsonCandle/` folder ready to drop straight into your Unity Hub project's `Assets/` directory.

## Folder Structure
```
CrimsonCandle/
├── CrimsonCandle.fbx              (Combined FBX 7.4 model + FlameAnchor animation take)
├── Textures/                      (1024x1024 PBR Maps + URP MaskMap + Flame & Smoke sprites)
├── Scripts/
│   ├── CandleFlameController.cs   (Runtime flickering light, wax glow, blow-out smoke surge)
│   └── Editor/
│       └── CrimsonCandleAutoSetup.cs  (One-click Unity menu builder!)
└── README_Unity_FBX.md
```

## Mesh Specs
- Geometry: 45,628 triangles · 24,804 vertices (merged into 6 clean sub-meshes)
- Hierarchy: `CrimsonCandle` → `CandleBody`, `MeltPool`, `WaxDrips`, `BasePuddle`, `Wick`, `WickEmber`, `FlameAnchor`, `SmokeAnchor`
- Embedded Animation Take: `Candle_IdleFlicker` (3s looping sway & breathing on `FlameAnchor`)
- Pivot: Bottom-center at (0, 0, 0), Y-up

## Fast 2-Step Setup in Unity Hub
1. Extract this ZIP and drag the single **`CrimsonCandle`** folder into your Unity project's **`Assets/`** folder.
2. In Unity's top menu bar, click **`Tools → Crimson Candle → Build Complete Prefab`**.
   - Unity will automatically build the wax & wick materials, assign the PBR normal/emission maps, attach the flickering Point Light, create the Flame billboard & curling Smoke Particle System, wire `CandleFlameController.cs`, and save **`CrimsonCandle_Lit.prefab`** right inside the folder!
   - *(Tip: set Transform Scale to `(0.12, 0.12, 0.12)` for a realistic ~24 cm tabletop pillar candle.)*
