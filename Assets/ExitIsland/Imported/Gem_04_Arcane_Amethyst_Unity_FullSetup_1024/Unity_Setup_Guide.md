# Gem 4 of 4 — Amethyst of Void (Arcane Amethyst)

Complete plug-and-play Unity Hub FBX + PBR asset package.

## Package Specifications
- **Model File**: `Models/Gem_04_Arcane_Amethyst.fbx` (FBX 7.4 ASCII, Y-Up, 1.66m height at Scale Factor `1.0`)
- **Texture Resolution**: `1024 × 1024 px` PNG
- **Target Pipeline**: **Unity URP / Built-in Standard**
- **Pivot Point**: **Bottom Center (Y = 0 at crystal tip)**
- **Hierarchy Parts**: `MainCrystal`, `InnerCore`, `GoldCollar`, `GoldTrimUpper`, `GoldTrimLower`, `SideFlange_L/R`, `FrontBezel`, `BackBezel`, `FrontInsetGem`, `BackInsetGem`, `EnergyRibbonPrimary`, `EnergyRibbonSecondary`

## One-Click Setup in Unity Hub / Unity Editor

1. Open your project in **Unity Hub** (URP 3D template recommended; Built-in Standard & HDRP also supported).
2. Extract this entire ZIP directly into:
   ```
   Assets/ElementalGems/Gem_04_Arcane_Amethyst/
   ```
   Make sure `Models/`, `Textures/`, `Scripts/`, and `Editor/` sit side-by-side inside that folder.
3. Wait a moment for Unity to finish compiling the scripts.
4. In the top Unity menu bar, click:
   **`Tools → Elemental Gems → Setup Arcane Amethyst (Gem_04_Arcane_Amethyst)`**
5. Done! The setup script automatically:
   - Configures FBX import scale to `1.0`
   - Sets Normal Map texture type and disables `sRGB` on linear PBR maps
   - Creates and wires `M_Gem_04_Arcane_Amethyst_Crystal`, `M_OrnateGold`, and `M_Gem_04_Arcane_Amethyst_Ribbon` (transparent additive)
   - Attaches `ElementalGemAnimator.cs` (floating hover, slow rotation, ribbon swirl, emission pulse)
   - Adds a trigger `SphereCollider` for game pickups/interactions
   - Saves a ready-to-drag prefab at `Assets/ElementalGems/Gem_04_Arcane_Amethyst/Prefabs/Gem_04_Arcane_Amethyst.prefab`

## Manual Material Settings (If skipping the Editor script)
- **Crystal Material (`M_Gem_04_Arcane_Amethyst_Crystal`)**
  - Base / Albedo: `Gem_04_Arcane_Amethyst_Crystal_Albedo.png` (sRGB ON)
  - Normal Map: `Gem_04_Arcane_Amethyst_Crystal_Normal.png` (Texture Type: Normal Map)
  - Metallic Map: `Gem_04_Arcane_Amethyst_Crystal_MetallicSmoothness.png` (sRGB OFF, Smoothness Source: Metallic Alpha, Smoothness: 1.0)
  - Occlusion (AO): `Gem_04_Arcane_Amethyst_Crystal_AO.png` (sRGB OFF)
  - Emission: `Gem_04_Arcane_Amethyst_Crystal_Emission.png` (sRGB ON, HDR Color intensity `1.45`)
- **Gold Material (`M_OrnateGold`)**
  - Albedo: `OrnateGold_Albedo.png`, Normal: `OrnateGold_Normal.png`, Metallic: `OrnateGold_MetallicSmoothness.png`, AO: `OrnateGold_AO.png`
- **Ribbon Material (`M_Gem_04_Arcane_Amethyst_Ribbon`)**
  - Surface Type: Transparent · Blend Mode: Additive · Render Face: Both
  - Base & Emission: `Gem_04_Arcane_Amethyst_Ribbon_Albedo.png` (HDR intensity `1.6`)
