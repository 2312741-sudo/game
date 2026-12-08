#!/usr/bin/env python3
"""
Generate photorealistic counter & workstation textures in Assets/TramChanh/Art/Textures/
while preserving exact UV atlas regions:
  - T_Wood_DarkCounter_BaseColor.png (2048x2048): warm oiled walnut/teak butcher-block planks
  - T_Wood_Normal_v2.png (2048x2048): matching tangent-space grain & plank-seam normal map
  - T_Steel_Brushed_BaseColor.png (1024x1024): satin brushed steel + non-blown-out topping & drain mat atlas
  - T_Grill_Elmich_BaseColor.png (1024x1024): satin titanium-silver Elmich lid, charcoal housing, cast-iron ribs
"""

import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TEX_DIR = os.path.join(ROOT, "Assets", "TramChanh", "Art", "Textures")


def _smooth_noise_1d(length: int, scale: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    n = max(4, length // scale + 2)
    pts = rng.uniform(0.0, 1.0, size=n)
    pts[-1] = pts[0]
    x = np.linspace(0, n - 1, length, endpoint=False)
    idx = np.floor(x).astype(int)
    t = x - idx
    t = t * t * (3.0 - 2.0 * t)
    return pts[idx] * (1.0 - t) + pts[(idx + 1) % n] * t


def _fbm_2d(h: int, w: int, octaves=(64, 32, 16, 8), seed=42) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.55
    norm = 0.0
    for grid in octaves:
        low = rng.uniform(0.0, 1.0, size=(grid, grid)).astype(np.float32)
        im = Image.fromarray((low * 255.0).astype(np.uint8), mode="L").resize(
            (w, h), resample=Image.Resampling.BICUBIC
        )
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * amp
        norm += amp
        amp *= 0.5
    return acc / max(norm, 1e-6)


def generate_walnut_counter():
    W, H = 2048, 2048
    n_planks = 6
    plank_h = H / n_planks

    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    u = xx / W
    v = yy / H

    # Smooth stretched organic warp along plank length (high U coherence, gentle Y curvature)
    warp_long = np.asarray(
        Image.fromarray(
            (_fbm_2d(128, 32, octaves=(4, 8, 16), seed=101) * 255).astype(np.uint8)
        ).resize((W, H), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0

    # Long straight wood fibers & vessels stretched strongly horizontally along U
    fiber_coarse = np.asarray(
        Image.fromarray(
            (_fbm_2d(512, 32, octaves=(16, 48, 96), seed=202) * 255).astype(np.uint8)
        ).resize((W, H), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0

    fiber_fine = np.asarray(
        Image.fromarray(
            (_fbm_2d(1024, 64, octaves=(48, 128, 256), seed=303) * 255).astype(np.uint8)
        ).resize((W, H), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0

    # Rich oiled walnut / teak butcher-block palette per plank (warm, varied, natural)
    plank_tints = [
        np.array([104.0, 66.0, 39.0], dtype=np.float32),
        np.array([92.0, 57.0, 34.0], dtype=np.float32),
        np.array([112.0, 72.0, 44.0], dtype=np.float32),
        np.array([88.0, 54.0, 32.0], dtype=np.float32),
        np.array([108.0, 68.0, 41.0], dtype=np.float32),
        np.array([96.0, 60.0, 36.0], dtype=np.float32),
    ]
    plank_phase = [0.15, 1.37, 2.84, 0.72, 4.11, 2.05]
    plank_u_shift = [0.00, 0.37, 0.69, 0.21, 0.54, 0.83]

    plank_idx = np.clip((yy / plank_h).astype(int), 0, n_planks - 1)
    local_v = (yy - plank_idx * plank_h) / plank_h

    dist_edge = np.minimum(local_v, 1.0 - local_v) * plank_h
    seam_groove = np.exp(-(dist_edge / 2.4) ** 2)
    bevel_ao = np.exp(-(dist_edge / 8.0) ** 2) * 0.18

    phase_map = np.zeros((H, W), dtype=np.float32)
    ushift_map = np.zeros((H, W), dtype=np.float32)
    tint_map = np.zeros((H, W, 3), dtype=np.float32)
    for p in range(n_planks):
        m = plank_idx == p
        phase_map[m] = plank_phase[p]
        ushift_map[m] = plank_u_shift[p]
        tint_map[m] = plank_tints[p]

    # Tight, authentic straight-grained cathedral rings (not overly wavy)
    ring_coord = (
        (local_v - 0.5) * 3.8
        + np.sin((u + ushift_map) * np.pi * 2.0 + phase_map) * 0.28
        + (warp_long - 0.5) * 1.15
        + (fiber_coarse - 0.5) * 0.18
    )
    rings = 0.5 + 0.5 * np.sin(ring_coord * np.pi * 2.4 + phase_map)
    early_late = rings ** 1.35

    # Vertical plank butt-joints staggered per plank
    butt_u = [(p * 0.37 + 0.28) % 1.0 for p in range(n_planks)]
    butt_seam = np.zeros((H, W), dtype=np.float32)
    for p in range(n_planks):
        m = plank_idx == p
        du = np.abs(((u - butt_u[p] + 0.5) % 1.0) - 0.5) * W
        butt_seam[m] = np.exp(-(du[m] / 2.2) ** 2)

    total_seam = np.clip(np.maximum(seam_groove, butt_seam), 0.0, 1.0)

    # Combine fine stretched fibers + cathedral rings (clean lumber look, no blotches)
    tone = (
        0.82
        + 0.22 * early_late
        + (fiber_coarse - 0.5) * 0.14
        + (fiber_fine - 0.5) * 0.12
    )
    # Subtle micro wood vessels stretched along plank U
    vessels = np.clip((0.5 - fiber_fine) * 0.35, 0.0, 0.10)

    albedo = tint_map * tone[..., None] * (1.0 - vessels[..., None])
    albedo[..., 0] += early_late * 9.0
    albedo[..., 1] += early_late * 4.5
    seam_shade = 1.0 - 0.65 * total_seam - bevel_ao
    albedo *= np.clip(seam_shade, 0.22, 1.04)[..., None]

    albedo_u8 = np.clip(albedo, 12, 180).astype(np.uint8)
    Image.fromarray(albedo_u8, mode="RGB").save(
        os.path.join(TEX_DIR, "T_Wood_DarkCounter_BaseColor.png"), optimize=True
    )

    height = (
        0.55
        + 0.05 * early_late
        + 0.04 * (fiber_fine - 0.5)
        - 0.04 * vessels
        - 0.45 * total_seam
    )
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5
    strength = 4.0
    nx = -dx * strength
    ny = dy * strength
    nz = np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack(
        [
            (nx * inv_len * 0.5 + 0.5) * 255.0,
            (ny * inv_len * 0.5 + 0.5) * 255.0,
            (nz * inv_len * 0.5 + 0.5) * 255.0,
        ],
        axis=-1,
    )
    nrm_u8 = np.clip(nrm, 0, 255).astype(np.uint8)
    Image.fromarray(nrm_u8, mode="RGB").save(
        os.path.join(TEX_DIR, "T_Wood_Normal_v2.png"), optimize=True
    )
    print("Saved T_Wood_DarkCounter_BaseColor.png and T_Wood_Normal_v2.png:", albedo_u8.mean(axis=(0, 1)).round(1))


def _draw_cube_grid(canvas: np.ndarray, x0: int, y0: int, x1: int, y1: int, step: int,
                    base_col, highlight_col, shadow_col, grout_col, seed: int):
    rng = np.random.default_rng(seed)
    w = x1 - x0
    h = y1 - y0
    patch = np.zeros((h, w, 3), dtype=np.float32)
    patch[:, :] = np.array(grout_col, dtype=np.float32)

    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cx = (xx % step) / step
    cy = (yy % step) / step
    ix = (xx // step).astype(int)
    iy = (yy // step).astype(int)

    # Per-cube subtle organic tint variation
    cell_var = rng.uniform(-10.0, 10.0, size=(h // step + 2, w // step + 2, 1)).astype(np.float32)
    var_map = cell_var[iy, ix]

    # Rounded bevel inside each cell [0.09 .. 0.91]
    pad = 0.10
    inside = (cx >= pad) & (cx <= 1.0 - pad) & (cy >= pad) & (cy <= 1.0 - pad)
    u = np.clip((cx - pad) / (1.0 - 2 * pad), 0.0, 1.0)
    v = np.clip((cy - pad) / (1.0 - 2 * pad), 0.0, 1.0)

    # Top-left dome lighting on each jelly cube
    dome = np.sin(u * np.pi) * np.sin(v * np.pi)
    tl_spec = np.exp(-(((u - 0.30) ** 2 + (v - 0.28) ** 2) / 0.055))
    edge_dark = 1.0 - 0.35 * ((1.0 - dome) ** 1.8)

    col = np.array(base_col, dtype=np.float32)[None, None, :] * edge_dark[..., None]
    col += (np.array(highlight_col, dtype=np.float32) - np.array(base_col, dtype=np.float32))[None, None, :] * (tl_spec[..., None] * 0.65)
    col = col * (1.0 - 0.18 * (1.0 - dome[..., None])) + var_map
    shadow_edge = np.exp(-(((u - 0.88) ** 2 + (v - 0.88) ** 2) / 0.08))
    col = col * (1.0 - 0.25 * shadow_edge[..., None]) + np.array(shadow_col, dtype=np.float32)[None, None, :] * (0.25 * shadow_edge[..., None])

    patch[inside] = col[inside]
    canvas[y0:y1, x0:x1] = np.clip(patch, 0, 232)


def generate_steel_atlas():
    W, H = 1024, 1024
    # Start from procedural satin brushed stainless across full texture
    rng = np.random.default_rng(77)

    # Fine horizontal brushed steel grain (low contrast, realistic satin mid-silver ~152)
    row_streak = rng.normal(0.0, 4.2, size=(H, 1)).astype(np.float32)
    fine_grain = rng.normal(0.0, 3.0, size=(H, W)).astype(np.float32)
    wide_grad = np.sin(np.linspace(0, np.pi * 3.0, H))[:, None].astype(np.float32) * 5.0
    # Smear fine grain horizontally using 1D blur kernel
    k = np.ones(19, dtype=np.float32) / 19.0
    brushed = np.apply_along_axis(lambda r: np.convolve(r, k, mode="same"), 1, fine_grain)

    base_l = 152.0 + row_streak + brushed * 1.4 + wide_grad
    canvas = np.stack([base_l - 1.5, base_l + 0.5, base_l + 3.0], axis=-1).astype(np.float32)

    # Preserve exact right-column atlas layout [720..1024]:
    # Frame border in [720..730] & separators
    canvas[:, 716:730] = np.array([148.0, 152.0, 156.0], dtype=np.float32)

    # Top-right strip y=[0..294]: yellow cup strip, off-white cup strip, straws + cubes
    # Left yellow band [730..825, 0..294]
    canvas[0:294, 730:825] = np.array([218.0, 168.0, 28.0], dtype=np.float32)
    for y in range(20, 280, 18):
        canvas[y:y + 3, 742:770] = np.array([232.0, 224.0, 195.0], dtype=np.float32)

    # Middle off-white band [825..920, 0..294]
    canvas[0:294, 825:920] = np.array([182.0, 192.0, 198.0], dtype=np.float32)
    for y in range(20, 280, 18):
        canvas[y:y + 3, 838:866] = np.array([148.0, 160.0, 168.0], dtype=np.float32)

    # Right straws + golden cubes [920..1024, 0..294]
    canvas[0:42, 920:1024] = np.array([196.0, 158.0, 32.0], dtype=np.float32)
    straw_cols = [[175, 42, 42], [42, 138, 62], [46, 108, 192], [218, 174, 38]]
    for i, x in enumerate(range(924, 1020, 12)):
        canvas[0:42, x:x + 7] = np.array(straw_cols[i % len(straw_cols)], dtype=np.float32)
    _draw_cube_grid(
        canvas, 920, 42, 1024, 294, step=16,
        base_col=[208, 168, 34], highlight_col=[228, 198, 72],
        shadow_col=[145, 108, 16], grout_col=[165, 125, 22], seed=11
    )

    # Horizontal divider y=[294..300]
    canvas[294:300, 720:1024] = np.array([155.0, 160.0, 165.0], dtype=np.float32)

    # Middle-left topping grid [730..875, 300..598]: Pearlescent coconut jelly cubes (NEVER 255!)
    _draw_cube_grid(
        canvas, 730, 300, 875, 598, step=20,
        base_col=[194, 200, 204], highlight_col=[220, 224, 226],
        shadow_col=[145, 158, 168], grout_col=[158, 170, 180], seed=22
    )

    # Middle-right topping grid [875..1024, 300..598]: Warm amber lemon/mango jelly cubes
    _draw_cube_grid(
        canvas, 875, 300, 1024, 598, step=18,
        base_col=[214, 158, 28], highlight_col=[232, 194, 72],
        shadow_col=[148, 96, 14], grout_col=[166, 114, 18], seed=33
    )

    # Bottom-right perforated charcoal drain mat [730..1024, 598..1024]
    canvas[598:1024, 730:1024] = np.array([42.0, 45.0, 49.0], dtype=np.float32)
    canvas[598:612, 730:1024] = np.array([30.0, 32.0, 35.0], dtype=np.float32)
    canvas[1014:1024, 730:1024] = np.array([30.0, 32.0, 35.0], dtype=np.float32)
    canvas[598:1024, 730:742] = np.array([30.0, 32.0, 35.0], dtype=np.float32)

    # Draw recessed circular holes
    yy, xx = np.mgrid[612:1012, 742:1018]
    hx = ((xx - 742) % 16) - 8.0
    hy = ((yy - 612) % 16) - 8.0
    r2 = hx * hx + hy * hy
    hole_mask = r2 <= 22.0
    rim_mask = (r2 > 22.0) & (r2 <= 32.0)
    sub = canvas[612:1012, 742:1018]
    sub[rim_mask] = np.array([56.0, 60.0, 65.0], dtype=np.float32)
    sub[hole_mask] = np.array([18.0, 20.0, 23.0], dtype=np.float32)

    out = np.clip(canvas, 0, 236).astype(np.uint8)
    Image.fromarray(out, mode="RGB").save(
        os.path.join(TEX_DIR, "T_Steel_Brushed_BaseColor.png"), optimize=True
    )
    print("Saved T_Steel_Brushed_BaseColor.png: meanRGB=", out.mean(axis=(0, 1)).round(1))


def generate_grill_atlas():
    W, H = 1024, 1024
    rng = np.random.default_rng(99)
    canvas = np.zeros((H, W, 3), dtype=np.float32)

    # 1. Top-left (0..512, 0..512): Powder-coated matte-satin charcoal-black body housing
    grain_tl = rng.normal(0.0, 2.2, size=(512, 512, 1)).astype(np.float32)
    canvas[0:512, 0:512] = np.array([33.0, 34.0, 37.0], dtype=np.float32) + grain_tl

    # 2. Bottom-right (512..1024, 512..1024): Dark base chassis
    grain_br = rng.normal(0.0, 2.0, size=(512, 512, 1)).astype(np.float32)
    canvas[512:1024, 512:1024] = np.array([23.0, 24.0, 27.0], dtype=np.float32) + grain_br

    # 3. Bottom-left (0..512, 512..1024): Dark cast-iron ribbed non-stick grill plate
    xx = np.arange(512, dtype=np.float32)[None, :]
    rib = 0.5 + 0.5 * np.cos(xx / 18.0 * np.pi * 2.0)
    rib_col = 28.0 + 24.0 * (rib ** 1.4) + rng.normal(0.0, 1.5, size=(512, 512))
    canvas[512:1024, 0:512] = np.stack([rib_col, rib_col + 1.0, rib_col + 3.0], axis=-1)

    # 4. Top-right (512..1024, 0..512): Satin titanium-silver brushed lid panel (NOT pure white!)
    k = np.ones(25, dtype=np.float32) / 25.0
    raw = rng.normal(0.0, 5.5, size=(512, 512)).astype(np.float32)
    brush = np.apply_along_axis(lambda r: np.convolve(r, k, mode="same"), 1, raw)
    row_tint = rng.normal(0.0, 3.0, size=(512, 1)).astype(np.float32)
    grad_y = np.linspace(6.0, -6.0, 512, dtype=np.float32)[:, None]
    luma = 132.0 + brush + row_tint + grad_y

    # Subtle inset beveled seam near perimeter of top-right lid panel
    yy_tr, xx_tr = np.mgrid[0:512, 0:512]
    edge_dist = np.minimum(np.minimum(xx_tr, 511 - xx_tr), np.minimum(yy_tr, 511 - yy_tr))
    bevel_groove = np.exp(-((edge_dist - 16.0) / 2.2) ** 2) * 34.0
    luma = np.clip(luma - bevel_groove, 70.0, 170.0)
    canvas[0:512, 512:1024] = np.stack([luma, luma + 1.5, luma + 4.0], axis=-1)

    im = Image.fromarray(np.clip(canvas, 0, 235).astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(im)

    # Draw crisp dark charcoal "o elmich" logo in exact original bbox x=[668..814] y=[238..271]
    cx, cy = 682, 255
    r = 12
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(52, 55, 60), width=3)
    font = None
    for fpath in [
        "/System/Library/Fonts/Helvetica.ttc",
        "/System/Library/Fonts/Supplemental/Arial.ttf",
        "/Library/Fonts/Arial.ttf",
    ]:
        if os.path.exists(fpath):
            try:
                font = ImageFont.truetype(fpath, 34)
                break
            except Exception:
                pass
    if font is not None:
        draw.text((702, 235), "elmich", fill=(52, 55, 60), font=font)
    else:
        draw.text((702, 245), "elmich", fill=(52, 55, 60))

    im.save(os.path.join(TEX_DIR, "T_Grill_Elmich_BaseColor.png"), optimize=True)
    arr = np.asarray(im, dtype=np.float32)
    print("Saved T_Grill_Elmich_BaseColor.png: lid_mean=", arr[0:512, 512:1024].mean(axis=(0, 1)).round(1))


if __name__ == "__main__":
    generate_walnut_counter()
    generate_steel_atlas()
    generate_grill_atlas()
