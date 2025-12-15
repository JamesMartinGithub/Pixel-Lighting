# Pixel-Lighting
(2025) Dynamic and static lighting in Unity for 2D pixel art games using compute shaders.

Realtime static light baking is supported unlike Unity's built in lighting, and performance is very similar.

## Technologies/Techniques Used:
- High performance compute shader written in HLSL
- Lighting calculations performed using vector maths, line segment intersections, and light attenuation formulas
- Minimal CPU-GPU communication and avoidance of warp divergence

## Features:
- Realtime static and dynamic light support
- Support for any number of lights and box colliders
- Light sources ignore backfaces for shadow calculation when using axis-aligned box colliders
- Light source range, falloff, tint (with alpha for intensity), and arc parameters
- Circular and spot lights supported with any rotation and arc angle

## Gallery:
<img src="https://github.com/user-attachments/assets/9e2e8f80-adde-4919-8dbc-186027578dda" width="311" height="174" style="display:none">
<img src="https://github.com/user-attachments/assets/03c135b1-1d4a-40fe-b65d-7ecad906c176" width="311" height="174" style="display:none">
