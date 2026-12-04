AT-6 TARANTULA - SPIDER TANK  (v1.0)
Animated low-poly model made in Blockbench - by Yordan Chinea Espino
=====================================================================

A six-legged hydraulic spider tank: armored hull, turret with a long 125 mm
cannon, roof machine gun, radar, antennas, rear cargo basket and a tracked
"foot" at the end of every leg. Free to use in your projects - please read
LICENSE.txt first (no resale, no redistribution, no edited versions).


CONTENTS
--------
  Blockbench/   AT6_Tarantula_SpiderTank.bbmodel   full project: model, groups and the 7 animations
                AT6_Tarantula_SpiderTank.png       texture (also embedded in the .bbmodel)
  GLB/          AT6_Tarantula_SpiderTank.glb       model + texture + all 7 animations
                                                   (Blender, Unity, Godot, Unreal, Roblox, web...)
  OBJ/          AT6_Tarantula_SpiderTank.obj/.mtl/.png   static model in its rest pose
  Previews/     renders, Blockbench captures and animation GIFs
  LICENSE.txt   what you can and cannot do with the model
  README.txt    this file


SPECS
-----
  Geometry     1,676 cubes - about 17,200 triangles (8,617 quads in the OBJ)
  Texture      one 2048 x 2048 PNG, flat colors with pixel details
               (4 texels per Blockbench unit)
  Rig          129 groups/bones: hull, turret, cannon, barrel, machine gun,
               radar, periscope, antennas and, on every leg, hip, femur, tibia,
               ankle, foot, 4 hydraulic pistons, 4 wheels and 2 track belts
  Size         254.6 x 89.75 x 273.1 Blockbench units
               = 15.9 x 5.6 x 17.1 units in the GLB/OBJ (16 Blockbench units = 1)
  Facing       the tank faces -Z (north in Blockbench)


ANIMATIONS
----------
  idle       6.0 s  loop   breathing hull, turret scanning, radar and periscope spinning
  walk       2.4 s  loop   alternating-tripod walk, in place
  drive      1.0 s  loop   crouches and rolls on its tracks: wheels turn, track blocks move
  aim        8.0 s  loop   turret sweeps left and right, cannon elevates
  fire       2.2 s  once   cannon recoil, hull kick, antennas whip
  stomp      2.8 s  once   rears up on the front legs and slams down
  power_up   3.2 s  hold   starts crouched and stands up (ends standing)

  All animations keep the feet planted (inverse kinematics) and every piston
  follows its joints.
  "walk" and "drive" are in place: move the whole model forward in your engine.
  Matching speeds so the feet and tracks do not slide:
     walk  : 18.06 Blockbench units/s  =  1.13 units/s in the GLB
     drive : 20.0  Blockbench units/s  =  1.25 units/s in the GLB


LEG NAMES
---------
  FR / MR / RR = front, middle, rear legs on the RIGHT side of the tank
  FL / ML / RL = front, middle, rear legs on the LEFT side
  Example: femur_FR, foot_RL, wheel_ML_2, knee_cylinder_a_FL


TIPS
----
  - Pixel-sharp look: set the texture filter to "nearest" / "point" / "closest"
    (in Roblox, set ResampleMode to Pixelated on a SurfaceAppearance). With
    linear filtering the small details look blurry.
  - Blockbench: open the .bbmodel and use the Animate tab to preview the clips.
  - Engines: import the GLB. Animations are baked at 24 fps and named as
    listed above. The OBJ has no animations or bones.
  - Scale the model to fit your game; scaling is allowed by the license.


LICENSE (SHORT VERSION - the full text is in LICENSE.txt)
---------------------------------------------------------
  Free for personal and commercial projects: games, Roblox, apps, videos,
  streams, films and marketing.
  Not allowed: reselling or redistributing the model (even for free),
  making edited versions (recolors, remixes, kitbashes) or claiming it as
  your own. Credit is appreciated but not required.
