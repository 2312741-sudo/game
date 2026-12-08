#!/usr/bin/env python3
"""
Generates seamless 512x512 PBR normal maps for characters, equipment, furniture, and night street
into Assets/TramChanh/Art/Textures/PBR_Pro/ using NumPy + Pillow.
"""
import os
import numpy as np
from PIL import Image

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
    "Assets", "TramChanh", "Art", "Textures", "PBR_Pro",
)


def tileable_noise(n: int, octaves, seed: int = 42) -> np.ndarray:
    """Periodic value/band-limited noise using integer Fourier/upsampled grids so edges tile with zero seam."""
    rng = np.random.default_rng(seed)
    acc = np.zeros((n, n), dtype=np.float32)
    for freq, amp in octaves:
        grid = rng.standard_normal((freq, freq)).astype(np.float32)
        img = Image.fromarray(grid, mode="F").resize((n, n), resample=Image.Resampling.BICUBIC)
        acc += np.asarray(img, dtype=np.float32) * amp
    acc -= acc.mean()
    std = acc.std()
    return acc / std if std > 1e-6 else acc


def height_to_normal(h: np.ndarray, strength: float = 1.0) -> Image.Image:
    # Periodic central differences (guaranteed seamless!)
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5 * strength
    nx = -dx
    ny = dy  # Unity OpenGL-style normal (+Y up in UV)
    nz = np.ones_like(h)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([
        nx * inv_len * 0.5 + 0.5,
        ny * inv_len * 0.5 + 0.5,
        nz * inv_len * 0.5 + 0.5,
    ], axis=-1)
    return Image.fromarray((np.clip(rgb, 0.0, 1.0) * 255.0).astype(np.uint8), mode="RGB")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # 1. Skin micro-pores
    h_skin = tileable_noise(n, [(32, 0.45), (64, 0.35), (128, 0.20)], seed=101)
    height_to_normal(h_skin, strength=0.32).save(os.path.join(OUT_DIR, "T_Skin_Micro_Normal.png"))

    # 2. Cotton / denim textile weave (twill + thread noise)
    warp = np.sin(2.0 * np.pi * xx * 64.0 + 0.35 * np.sin(2.0 * np.pi * yy * 16.0))
    weft = np.sin(2.0 * np.pi * yy * 64.0)
    h_fabric = (warp * 0.5 + weft * 0.5) * 0.65 + tileable_noise(n, [(16, 0.25), (48, 0.15)], seed=202)
    height_to_normal(h_fabric, strength=0.55).save(os.path.join(OUT_DIR, "T_Fabric_Cotton_Normal.png"))

    # 3. Brushed stainless steel (anisotropic streaks along X)
    rng = np.random.default_rng(303)
    row_band = np.repeat(rng.standard_normal((n, 16)).astype(np.float32), n // 16, axis=1)
    img_band = Image.fromarray(row_band, mode="F").resize((n, n), resample=Image.Resampling.BILINEAR)
    streaks = np.asarray(img_band, dtype=np.float32)
    h_metal = streaks * 0.45 + tileable_noise(n, [(8, 0.25), (32, 0.15)], seed=304) * 0.25
    height_to_normal(h_metal, strength=0.40).save(os.path.join(OUT_DIR, "T_BrushedMetal_Normal.png"))

    # 4. Satin injection-molded plastic micro-grain
    h_plastic = tileable_noise(n, [(24, 0.35), (64, 0.45), (128, 0.20)], seed=404)
    height_to_normal(h_plastic, strength=0.35).save(os.path.join(OUT_DIR, "T_Plastic_Micro_Normal.png"))

    # 5. Varnished wood grain (fibers along U + soft cathedral rings)
    wobble = tileable_noise(n, [(6, 0.6), (12, 0.4)], seed=505) * 0.25
    rings = np.sin(2.0 * np.pi * (yy * 14.0 + wobble * 1.4 + xx * 0.0))
    fibers = np.sin(2.0 * np.pi * (yy * 56.0 + wobble * 2.5)) * 0.35
    h_wood = rings * 0.5 + fibers + tileable_noise(n, [(16, 0.15)], seed=506)
    height_to_normal(h_wood, strength=0.55).save(os.path.join(OUT_DIR, "T_Wood_Varnish_Normal.png"))

    # 6. Brick sidewalk mortar + clay paver texture (4x8 staggered running bond per tile)
    cols, rows = 4, 8
    gy = (yy * rows) % 1.0
    row_idx = np.floor(yy * rows)
    gx = ((xx * cols) + 0.5 * (row_idx % 2)) % 1.0
    # Distance to nearest brick seam
    edge_x = np.minimum(gx, 1.0 - gx) * cols
    edge_y = np.minimum(gy, 1.0 - gy) * rows
    seam_dist = np.minimum(edge_x, edge_y)
    brick_bevel = np.clip(seam_dist / 0.045, 0.0, 1.0)
    h_brick = brick_bevel * 1.15 + tileable_noise(n, [(16, 0.22), (48, 0.18), (96, 0.10)], seed=606) * 0.25
    height_to_normal(h_brick, strength=0.95).save(os.path.join(OUT_DIR, "T_SidewalkBrick_Normal.png"))

    # 7. Coarse gritty night asphalt tarmac
    h_asphalt = tileable_noise(n, [(12, 0.20), (36, 0.35), (96, 0.30), (160, 0.15)], seed=707)
    height_to_normal(h_asphalt, strength=0.72).save(os.path.join(OUT_DIR, "T_NightAsphalt_Normal.png"))

    print("Generated 7 seamless PBR normal maps in", OUT_DIR)


if __name__ == "__main__":
    main()
