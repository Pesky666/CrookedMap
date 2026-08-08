# Pip & Bramble — Locked 1-Bit Character Art Tech Spec

Reference image: `Pip_Bramble_Front_Locked.png`

## Character read

- Pip is practical, dryly observant, emotionally guarded and quietly kind. Her pose is compact and settled. Her key props are a cross-body satchel and chipped travelling mug. The small leaf clasp hints at her Witch heritage without revealing it.
- Bramble is theatrical, earnest, impulsively heroic, accident-prone and genuinely kind. His pose is open and deliberately heroic. His key props are a battered saucepan helmet, loose improvised strap, snagged short cloak and slightly oversized sword.
- Pip sees the real problem; Bramble has already declared it a quest. This contrast must remain readable without labels.

## Native construction

- Author gameplay characters on a **48 × 48 px cell**.
- Use only **pure black, pure white and transparency** in source sprites.
- No grey, antialiasing, semi-transparent edge pixels, gradients or colour.
- Pixel edges must remain axis-aligned with nearest-neighbour filtering and no sprite compression.
- Use a consistent **1 px black exterior outline**. A 2 px weight is permitted only at ground contact, deep overlaps and the darkest side of a major prop.
- Prefer broad continuous clusters and deliberate stepped curves. Avoid isolated single-pixel noise.
- Keep internal marks sparse: face, one or two garment separations and essential prop information only.

## Proportions and camera

- Camera-facing top-down three-quarter view; eyes address the camera.
- Character height: approximately **42–44 px**, leaving 2–3 px breathing room above and below.
- Total body height: **2–2.25 heads**. The head occupies roughly **45%** of the visible height.
- Eyes: approximately **2 × 3 px**, separated by at least 3 px.
- Hands, feet and facial features use simple solid clusters, not outlined miniature anatomy.
- Both characters share the same facial construction, outline weight, baseline and pixel density.

## Silhouette rules

- Pip: round, contained silhouette; large hooded head; short limbs; low practical props; restrained asymmetry from the satchel and mug.
- Bramble: upright triangular silhouette; helmet and raised sword add height; wider stance and open shoulders; cloak creates one controlled asymmetry.
- At 1× scale, Pip must be identifiable by hood/leaf/satchel and Bramble by saucepan/sword/cloak.
- Do not add generic class symbols, decorative armour, excessive seams or ornamental fantasy equipment.

## Floor shadow

- Every grounded character frame includes a hard-edged, pure-black pixel oval.
- Shadow width: **70–80% of body width**.
- Shadow height: **3–5 px**.
- Centre it directly beneath the boots and keep it visually separate from the legs where possible.
- No blur, grey, transparency falloff or lighting direction.

## Animation consistency

- Lock head size, eye spacing, baseline and shadow footprint across idle and walk frames.
- Walk cycles should use economical 2-frame foot alternation with a maximum 1 px body bob.
- Personality lives in pose: Pip moves economically; Bramble leads with chest, helmet and sword.
- Equipment stays attached to fixed anchors. Do not redraw proportions between frames.
- The sword renders one sorting order above Bramble's body.

## Unity import

- Texture Type: Sprite (2D and UI).
- Sprite Mode: Multiple for sheets.
- Pixels Per Unit: **48**.
- Mesh Type: Full Rect.
- Filter Mode: Point (no filter).
- Compression: None.
- Generate Mip Maps: Off.
- Wrap Mode: Clamp.
- Alpha Is Transparency: On.

## Exclusions

No jagged foliage noise, adult anatomy, anime gloss, smooth vector curves, halftone, CRT treatment, scanlines or baked posteffects. POSTFX belongs to the render pipeline and must not be painted into character assets.
