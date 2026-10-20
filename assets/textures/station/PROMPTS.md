# Station texture generation

Generated with the built-in **image_gen** tool on 2026-10-13, using the user's
uploaded pictures as style references. New artwork, not imported reference
images. No CLI or API key was used. Original PNGs are retained alongside this file.

- [Light steel panels](steel-panels-light.png)
- [Dark steel panels](steel-panels-dark.png)

## Light texture — final generation prompt

Use case: stylized-concept. Asset type: ORIGINAL seamless square albedo texture for repeating on walls inside a Roblox 6DOF space station. The three input images are STYLE REFERENCES ONLY, not edit targets. Create a new pattern inspired by their industrial sci-fi panels: overlapping rectangular steel plates of varied sizes, fine recessed dark seams, occasional ventilation slits, access covers, subtle bevels, bolts and restrained mechanical greebles. Cool neutral medium-light gray brushed metal with modest weathering. Balance broad readable plates with small details; medium density like references 1 and 2, not the ultra-dense pattern of reference 3. Exactly orthographic flat surface, uniform diffuse illumination, no perspective, no cast shadows, no specular white hotspots, no text, logos, border or watermark. CRITICAL: a single full-frame seamless repeating 1024x1024 tile; left/right and top/bottom pattern features and tone must join smoothly; no outer frame. No scene or room render. Suitable when one repeat covers 24x24 Roblox studs; readable at a distance, not overly noisy. Output one texture only.

## Dark texture — final generation prompt

Use case: stylized-concept. Asset type: ORIGINAL seamless square albedo texture for tiling walls of a Roblox 6DOF space station. The supplied image is a STYLE REFERENCE ONLY; make a new different industrial panel arrangement. Medium-dark graphite gray steel, mechanically assembled rectangular overlapping plates, broad plain areas with restrained inset access covers, ventilation grooves, round bolt heads and an occasional radial vent, subtle worn scuffs. Similar retro sci-fi visual language to the reference, moderately detailed and readable, not packed with tiny circuit traces. Full frame single square seamless tile; all four opposite edges must match in structure and brightness when repeated. Exactly front-on orthographic flat texture with diffuse neutral lighting, no perspective, no baked dramatic shadows, no glare, no border, no lettering, no logos, no watermarks. No scene render, no surrounding objects. Output one tile only, intended resolution 1024x1024. Texture should remain visible in a dark game room (medium-dark rather than black).

## Actual runtime settings

The tool returned 1254×1254 PNGs. These are retained unchanged. Runtime pixel
payloads are resampled to 512×512 for this computer, with **32 studs per repeat**
selected after Studio preview. The prompts requested seamless edges; the result
is tiled with world-aligned offsets, without claiming mathematically identical
opposite pixel edges.
