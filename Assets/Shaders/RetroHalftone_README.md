# Retro Halftone Post Effect

The active URP 2D renderer runs `RetroHalftone.mat` as a full-screen pass after Unity post-processing.

## Controls

- **Color Levels** — per-channel palette reduction. Lower values produce a harsher limited-color image.
- **Halftone Cell Size** — size of the ordered 4×4 Bayer pattern in screen pixels.
- **Halftone Strength** — how strongly the Bayer threshold breaks up color transitions.
- **Scanline Strength** — darkening applied to one row in each scanline interval.
- **Scanline Spacing** — number of screen rows between scanlines.
- **Print Grain** — stable cell-based breakup; intentionally does not shimmer frame to frame.
- **RGB Split** — horizontal red/blue separation measured in screen pixels.
- **Vignette** — subtle edge darkening without a simulated monitor bezel.

## Suggested presets

### Clean print

- Color Levels: `6`
- Halftone Cell Size: `2`
- Halftone Strength: `0.55`
- Scanline Strength: `0`
- Print Grain: `0.015`
- RGB Split: `0`
- Vignette: `0`

### Print + CRT (default)

- Color Levels: `6`
- Halftone Cell Size: `2`
- Halftone Strength: `0.65`
- Scanline Strength: `0.10`
- Scanline Spacing: `2`
- Print Grain: `0.025`
- RGB Split: `0.35`
- Vignette: `0.08`

### Heavy CRT

- Color Levels: `4`
- Halftone Cell Size: `1`
- Halftone Strength: `0.35`
- Scanline Strength: `0.18`
- Scanline Spacing: `2`
- Print Grain: `0.035`
- RGB Split: `0.75`
- Vignette: `0.15`

Edit the values on `Assets/Materials/RetroHalftone.mat`. Disable the **Retro Halftone** renderer feature on `Assets/Settings/Renderer2D.asset` to bypass the effect globally.

Screen Space - Overlay canvases render after the camera and are not affected. Use Screen Space - Camera or World Space for UI that should receive the effect.
