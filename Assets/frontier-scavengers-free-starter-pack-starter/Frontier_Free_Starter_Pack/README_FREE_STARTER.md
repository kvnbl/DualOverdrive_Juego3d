# Frontier Scavengers & Horrors — Free Starter Pack (V3.0 Ultimate Animations & VFX Edition)

Thank you for downloading the **Frontier Scavengers & Horrors — Free Starter Pack**!
Built in a **chunky stylized low-poly aesthetic**, every 3D character, monster, weapon, 2m tile, and sculpted 3D VFX mesh in this pack shares a **single `1024×1024` color + emission atlas** so your entire scene renders in **1 single draw call** in **Godot 4, Unity, Unreal Engine 5, Blender, and Three.js**!

---

## What's Inside This Free Starter Pack (24 Models + 8 VFX Sprite Sheets + 50 Animations)

| Category | Included Free Assets |
| :--- | :--- |
| **3 Playable Survivors (`Rig_Medium`)** | `Char_Vanguard` (Armored Tank), `Char_Drifter` (Wasteland Gunslinger), `Char_Synth` (Tactical Android) — each with **17 clips incl. 2 Exclusive Class-Signature Ultimates**! |
| **3 Hostile Monsters (3 Distinct Rigs!)** | `Mon_RadCrawler` (`Rig_Critter` 0.85m), `Mon_XenoStalker` (`Rig_Medium` 1.85m), `Mon_MutantBrute` (`Rig_Large` 2.50m Boss!) |
| **5 Modular Socket Attachments** | `Head_Survivor_Spiky`, `Helmet_AstroDome`, `Head_Veteran_Beard` (`headslot`) + `Back_ScrapJetpack`, `Back_SpiderMechaLegs` (`backslot`) |
| **4 Weapons & Shields** | `Ranged_PulseRifle`, `Melee_PlasmaBlade`, `Shield_EnergyRiot`, `Monster_RebarClub` (`handslot.r` / `handslot.l`) |
| **4 Stylized 3D VFX Meshes (`VFX/`)** | `VFX_MuzzleFlash_Star`, `VFX_PlasmaBolt_Projectile`, `VFX_SlashArc_Crescent`, `VFX_Shockwave_Ring` (1-Draw-Call Atlas!) |
| **8 RGBA Particle Sprites & Flipbooks** | `fx_soft_glow_spark_256.png`, `fx_ring_shockwave_256.png`, `fx_smoke_puff_flipbook_4x4.png`, `fx_plasma_explosion_flipbook_4x4.png`, `fx_electric_arc_flipbook_2x2.png`, `fx_slash_crescent_flipbook_2x2.png`, `fx_vortex_swirl_flipbook_4x4.png`, `fx_shatter_shards_256.png` + `frontier_particle_presets.json` |
| **5 Modular `2.0m × 2.0m` Outpost Pieces** | `Floor_ColonyPlate`, `Floor_HazardPad`, `Wall_OutpostSolid`, `Doorway_BlastAirlock`, `Cover_TacticalBarrier` |
| **3 Shared Animation Libraries** | `Rig_Medium_Anims.glb` (29 clips), `Rig_Large_Anims.glb` (11 clips), `Rig_Critter_Anims.glb` (10 clips) — also embedded directly inside every character/monster `.glb` & `.fbx`! |
| **1 Biome Texture Atlas** | `frontier_atlas_default.png` + `frontier_emission_default.png` (`1024×1024` PNG) |

---

## Quick Engine Setup (Under 2 Minutes)

1. **Zero-Offset Bone Sockets:** Every modular helmet, backpack, and weapon exports with its pivot at `(0, 0, 0)` in world space. Parent any head to `headslot`, backpack to `backslot`, or weapon to `handslot.r` / `handslot.l` with local transform `(0, 0, 0)`!
2. **Plug-and-Play 3D VFX & GPU Particles:** Spawn `VFX_MuzzleFlash_Star` / `VFX_PlasmaBolt_Projectile` aligned to `+Z` forward (glTF), or feed `Textures/VFX_Sprites/*.png` + `VFX_Presets/frontier_particle_presets.json` into Godot `GPUParticles3D`, Unity Shuriken/VFX Graph, or Unreal Niagara.
3. **True `2.0m × 2.0m` Grid Snapping:** Set editor grid snap to `2.0m` (`1.0m` half-step) and `90°` rotation to build corridors and rooms effortlessly.
4. **Hybrid Rigid Armor Skinning:** Armor plates, helmets, and robot chassis are weighted `1.0` to rigid bones — zero rubbery armor distortion during melee or jump clips.

## License

This Free Starter Pack is free to download and royalty-free to use in personal and commercial games and projects. You may not resell, redistribute, or share the raw asset files as a standalone pack. See the license file included in this download (`LICENSE_FREE.txt`, or `LICENSE` in the Godot addon).

---

## Upgrade to the Complete 111-Model Mega-Pack for Just $2.99 USD!

Need the rest of the squad (each with 2 Unique Signature Ultimates!), flying drones, colossal mecha bosses, full 18-piece Ultimate 3D VFX arsenal (Orbital Laser Pillars, Meteor Craters, 720° Blade Cyclones, Void Singularities, Crystal Supernovas & Railbeams), airlocks, cryo-pods, and instant biome swaps?

| Feature | Free Starter Pack ($0) | Complete Mega-Pack ($2.99 USD) |
| :--- | :---: | :---: |
| **Playable Survivors** | 3 | **All 6** (`+ Rigger, BioMed, Marauder` — **12 Unique Signatures!**) |
| **Hostile Monsters & Bosses** | 3 | **All 6** (`+ SporeHusk, Flying ScrapDrone, 2.5m MechaReaper`) |
| **Stylized 3D VFX + Flipbooks** | 4 3D VFX + 8 Flipbooks | **All 18 3D VFX + 8 Flipbooks + 16 Presets** (`Orbital Laser, Crater, Tornado Cyclone, Singularity, Crystal Nova, Railbeam, Shield Dome, Fireball...`) |
| **Modular Heads & Backpacks** | 5 | **All 20** (`13 Heads/Helmets + 7 Backpacks`) |
| **Sci-Fi Weapons, Shields & Tools** | 4 | **All 26** (`7 Melee, 7 Blasters, 6 Shields/Tools, 6 Boss/Arena Props`) |
| **`2.0m × 2.0m` Environment Kit** | 5 | **All 34** (`Roofs, Stairs, Cryo-Pods, Fusion Core, Alien Flora & Full Outpost`) |
| **NLA Animation Clips** | 50 (3 Rigs) | **All 60** (`All 4 Custom Rigs + 14 Actor-Unique Signatures!`) |
| **Biome Texture Palettes** | 1 (`default` + 8 VFX PNGs) | **All 4 Biomes (`24 PNGs`)** (`Default, Desert, Orbital, Hazard` — Recolors Models & 3D VFX Live!) |
| **Formats & Master Source** | `.GLB` + `.FBX` | **`.GLB` + `.FBX` + `Frontier_MegaPack_Master.blend` + Full Diorama** |

Check **`FREE_VS_FULL_COMPARISON.png`** in this archive for a visual preview of everything unlocked in the Complete Mega-Pack!
