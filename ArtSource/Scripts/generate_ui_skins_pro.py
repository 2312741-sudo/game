#!/usr/bin/env python3
"""
Generates high-resolution 9-sliced smoked-glass UI skin PNGs for UI Toolkit
into Assets/TramChanh/Resources/UI/Skin/ using NumPy + Pillow.
"""
import os
import numpy as np
from PIL import Image, ImageFilter

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
    "Assets", "TramChanh", "Resources", "UI", "Skin",
)


def rounded_rect_sdf(h: int, w: int, left: float, top: float, right: float, bottom: float, radius: float) -> np.ndarray:
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32) + 0.5
    cx = (left + right) * 0.5
    cy = (top + bottom) * 0.5
    hx = (right - left) * 0.5 - radius
    hy = (bottom - top) * 0.5 - radius
    qx = np.abs(xx - cx) - hx
    qy = np.abs(yy - cy) - hy
    out_d = np.sqrt(np.maximum(qx, 0.0) ** 2 + np.maximum(qy, 0.0) ** 2)
    in_d = np.minimum(np.maximum(qx, qy), 0.0)
    return out_d + in_d - radius


def composite_over(bg: np.ndarray, fg: np.ndarray) -> np.ndarray:
    a = fg[..., 3:4]
    out_a = a + bg[..., 3:4] * (1.0 - a)
    safe_a = np.maximum(out_a, 1e-6)
    out_rgb = (fg[..., :3] * a + bg[..., :3] * bg[..., 3:4] * (1.0 - a)) / safe_a
    out = np.concatenate([out_rgb, out_a], axis=-1)
    return np.clip(out, 0.0, 1.0)


def make_glass_panel(
    size: int,
    pad: int,
    radius: float,
    top_col: tuple,
    bot_col: tuple,
    rim_col: tuple,
    top_hl_col: tuple,
    shadow_alpha: float,
    shadow_blur: float,
    shadow_offset_y: float = 3.0,
    accent_bar: bool = False,
) -> Image.Image:
    ss = 2
    s = size * ss
    sdf = rounded_rect_sdf(s, s, pad * ss, pad * ss, (size - pad) * ss, (size - pad) * ss, radius * ss)

    # 1. Soft drop shadow
    sdf_sh = rounded_rect_sdf(
        s, s,
        pad * ss, (pad + shadow_offset_y) * ss,
        (size - pad) * ss, (size - pad + shadow_offset_y) * ss,
        radius * ss,
    )
    sh_mask = np.clip(0.5 - sdf_sh * 0.6, 0.0, 1.0)
    sh_img = Image.fromarray((sh_mask * 255.0).astype(np.uint8), mode="L").filter(
        ImageFilter.GaussianBlur(radius=shadow_blur * ss)
    )
    sh_alpha = (np.asarray(sh_img, dtype=np.float32) / 255.0) * shadow_alpha
    canvas = np.zeros((s, s, 4), dtype=np.float32)
    canvas[..., 3] = sh_alpha

    # 2. Inner gradient body
    body_alpha = np.clip(0.5 - sdf, 0.0, 1.0)
    yy = np.linspace(0.0, 1.0, s, dtype=np.float32)[:, None]
    t = np.clip((yy - pad / size) / max(1e-4, 1.0 - 2.0 * pad / size), 0.0, 1.0)
    body = np.zeros((s, s, 4), dtype=np.float32)
    for c in range(4):
        body[..., c] = top_col[c] * (1.0 - t) + bot_col[c] * t
    body[..., 3] *= body_alpha
    canvas = composite_over(canvas, body)

    # 3. Subtle crisp 1px outer glass rim
    rim_band = np.clip(0.5 - np.abs(sdf + 0.6 * ss), 0.0, 1.0)
    rim = np.zeros((s, s, 4), dtype=np.float32)
    for c in range(4):
        rim[..., c] = rim_col[c]
    rim[..., 3] *= rim_band
    canvas = composite_over(canvas, rim)

    # 4. Crisp top specular highlight edge
    top_band = np.clip(0.5 - np.abs(sdf + 1.3 * ss), 0.0, 1.0)
    top_fade = np.clip(1.0 - (yy - pad / size) * 5.0, 0.0, 1.0)
    hl = np.zeros((s, s, 4), dtype=np.float32)
    for c in range(4):
        hl[..., c] = top_hl_col[c]
    hl[..., 3] *= top_band * top_fade
    canvas = composite_over(canvas, hl)

    # 5. Optional subtle warm amber top accent gleam for Hero modals
    if accent_bar:
        xx = np.linspace(0.0, 1.0, s, dtype=np.float32)[None, :]
        horiz = np.exp(-((xx - 0.5) * 3.1) ** 2)
        bar_y = np.clip(1.0 - np.abs(yy * size - (pad + 1.5)) / 1.6, 0.0, 1.0)
        inside = np.clip(-sdf / (2.0 * ss), 0.0, 1.0)
        glow = np.zeros((s, s, 4), dtype=np.float32)
        glow[..., 0] = 1.0
        glow[..., 1] = 0.66
        glow[..., 2] = 0.20
        glow[..., 3] = bar_y * horiz * inside * 0.85
        canvas = composite_over(canvas, glow)

    img = Image.fromarray((np.clip(canvas, 0.0, 1.0) * 255.0).astype(np.uint8), mode="RGBA")
    return img.resize((size, size), resample=Image.Resampling.LANCZOS)


def make_button_skin(w: int, h: int, pad: int, radius: float, top_rgb, bot_rgb, rim_rgba, hl_rgba, shadow_alpha=0.52) -> Image.Image:
    ss = 2
    sw, sh = w * ss, h * ss
    sdf = rounded_rect_sdf(sh, sw, pad * ss, pad * ss, (w - pad) * ss, (h - pad) * ss, radius * ss)
    sdf_sh = rounded_rect_sdf(sh, sw, pad * ss, (pad + 2.5) * ss, (w - pad) * ss, (h - pad + 2.5) * ss, radius * ss)

    sh_mask = np.clip(0.5 - sdf_sh * 0.6, 0.0, 1.0)
    sh_img = Image.fromarray((sh_mask * 255.0).astype(np.uint8), mode="L").filter(ImageFilter.GaussianBlur(radius=3.5 * ss))
    canvas = np.zeros((sh, sw, 4), dtype=np.float32)
    canvas[..., 3] = (np.asarray(sh_img, dtype=np.float32) / 255.0) * shadow_alpha

    body_alpha = np.clip(0.5 - sdf, 0.0, 1.0)
    yy = np.linspace(0.0, 1.0, sh, dtype=np.float32)[:, None]
    t = np.clip((yy - pad / h) / max(1e-4, 1.0 - 2.0 * pad / h), 0.0, 1.0)
    body = np.zeros((sh, sw, 4), dtype=np.float32)
    for c in range(3):
        body[..., c] = top_rgb[c] * (1.0 - t) + bot_rgb[c] * t
    body[..., 3] = body_alpha * (top_rgb[3] if len(top_rgb) > 3 else 1.0)
    canvas = composite_over(canvas, body)

    # Top gloss sheen
    sheen = np.clip(1.0 - t * 2.4, 0.0, 1.0) * 0.14 * body_alpha
    gloss = np.zeros((sh, sw, 4), dtype=np.float32)
    gloss[..., :3] = 1.0
    gloss[..., 3] = sheen
    canvas = composite_over(canvas, gloss)

    # Crisp perimeter rim + brighter top edge
    rim_band = np.clip(0.5 - np.abs(sdf + 0.55 * ss), 0.0, 1.0)
    rim = np.zeros((sh, sw, 4), dtype=np.float32)
    for c in range(4):
        rim[..., c] = rim_rgba[c]
    rim[..., 3] *= rim_band
    canvas = composite_over(canvas, rim)

    top_band = np.clip(0.5 - np.abs(sdf + 1.2 * ss), 0.0, 1.0) * np.clip(1.0 - t * 4.5, 0.0, 1.0)
    hl = np.zeros((sh, sw, 4), dtype=np.float32)
    for c in range(4):
        hl[..., c] = hl_rgba[c]
    hl[..., 3] *= top_band
    canvas = composite_over(canvas, hl)

    img = Image.fromarray((np.clip(canvas, 0.0, 1.0) * 255.0).astype(np.uint8), mode="RGBA")
    return img.resize((w, h), resample=Image.Resampling.LANCZOS)


def make_vignette(size: int = 512) -> Image.Image:
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / (size - 1.0)
    dx = (xx - 0.5) * 1.65
    dy = (yy - 0.45) * 1.45
    r = np.sqrt(dx * dx + dy * dy)
    # Clear window in center so live 3D stall glows, soft dark vignette on left/edges behind UI
    alpha = np.clip(0.18 + 0.62 * np.clip((r - 0.22) / 0.85, 0.0, 1.0) ** 1.35, 0.0, 0.82)
    canvas = np.zeros((size, size, 4), dtype=np.float32)
    canvas[..., 0] = 0.02
    canvas[..., 1] = 0.045
    canvas[..., 2] = 0.055
    canvas[..., 3] = alpha
    return Image.fromarray((canvas * 255.0).astype(np.uint8), mode="RGBA")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)

    # 1. Smoked-glass HUD panel card (128x128, 9-slice border 28px)
    make_glass_panel(
        size=128, pad=10, radius=14.0,
        top_col=(0.055, 0.105, 0.115, 0.90),
        bot_col=(0.035, 0.072, 0.082, 0.93),
        rim_col=(0.95, 0.72, 0.36, 0.30),
        top_hl_col=(1.0, 0.96, 0.88, 0.22),
        shadow_alpha=0.58, shadow_blur=4.5,
    ).save(os.path.join(OUT_DIR, "UI_Card_Glass.png"))

    # 2. Elevated Modal plate (160x160, 9-slice border 34px)
    make_glass_panel(
        size=160, pad=12, radius=18.0,
        top_col=(0.052, 0.098, 0.108, 0.95),
        bot_col=(0.030, 0.062, 0.072, 0.97),
        rim_col=(0.96, 0.62, 0.22, 0.45),
        top_hl_col=(1.0, 0.94, 0.82, 0.28),
        shadow_alpha=0.72, shadow_blur=6.0, accent_bar=True,
    ).save(os.path.join(OUT_DIR, "UI_Card_Modal.png"))

    # 3. Dark Pill Capsule (96x48 -> 96x96 square texture? Use 96x64 for capsule!)
    make_button_skin(
        96, 56, pad=7, radius=21.0,
        top_rgb=(0.055, 0.108, 0.118, 0.90),
        bot_rgb=(0.035, 0.070, 0.080, 0.94),
        rim_rgba=(0.98, 0.74, 0.34, 0.38),
        hl_rgba=(1.0, 0.96, 0.88, 0.22),
        shadow_alpha=0.50,
    ).save(os.path.join(OUT_DIR, "UI_Pill_Dark.png"))

    # 4. Primary Button Normal & Hover (128x64)
    make_button_skin(
        128, 64, pad=6, radius=11.0,
        top_rgb=(0.99, 0.56, 0.14, 1.0),
        bot_rgb=(0.84, 0.34, 0.05, 1.0),
        rim_rgba=(1.0, 0.78, 0.42, 0.75),
        hl_rgba=(1.0, 0.96, 0.88, 0.52),
        shadow_alpha=0.50,
    ).save(os.path.join(OUT_DIR, "UI_Btn_Primary.png"))

    make_button_skin(
        128, 64, pad=6, radius=11.0,
        top_rgb=(1.0, 0.64, 0.22, 1.0),
        bot_rgb=(0.92, 0.42, 0.08, 1.0),
        rim_rgba=(1.0, 0.88, 0.58, 0.90),
        hl_rgba=(1.0, 0.98, 0.92, 0.65),
        shadow_alpha=0.58,
    ).save(os.path.join(OUT_DIR, "UI_Btn_Primary_Hover.png"))

    # 5. Secondary Button Normal & Hover (128x64)
    make_button_skin(
        128, 64, pad=6, radius=11.0,
        top_rgb=(0.11, 0.20, 0.21, 0.95),
        bot_rgb=(0.07, 0.14, 0.15, 0.97),
        rim_rgba=(0.50, 0.72, 0.68, 0.36),
        hl_rgba=(1.0, 1.0, 1.0, 0.18),
        shadow_alpha=0.40,
    ).save(os.path.join(OUT_DIR, "UI_Btn_Secondary.png"))

    make_button_skin(
        128, 64, pad=6, radius=11.0,
        top_rgb=(0.16, 0.28, 0.29, 0.98),
        bot_rgb=(0.10, 0.20, 0.21, 0.99),
        rim_rgba=(0.96, 0.66, 0.28, 0.58),
        hl_rgba=(1.0, 0.95, 0.85, 0.28),
        shadow_alpha=0.48,
    ).save(os.path.join(OUT_DIR, "UI_Btn_Secondary_Hover.png"))

    # 6. Progress Track & Fill (64x24)
    make_button_skin(
        64, 24, pad=2, radius=10.0,
        top_rgb=(0.03, 0.06, 0.07, 0.85),
        bot_rgb=(0.05, 0.10, 0.11, 0.85),
        rim_rgba=(1.0, 1.0, 1.0, 0.16),
        hl_rgba=(0.0, 0.0, 0.0, 0.0),
        shadow_alpha=0.0,
    ).save(os.path.join(OUT_DIR, "UI_Progress_Track.png"))

    make_button_skin(
        64, 24, pad=2, radius=10.0,
        top_rgb=(1.0, 0.76, 0.24, 1.0),
        bot_rgb=(0.95, 0.46, 0.10, 1.0),
        rim_rgba=(1.0, 0.92, 0.65, 0.7),
        hl_rgba=(1.0, 0.98, 0.90, 0.55),
        shadow_alpha=0.0,
    ).save(os.path.join(OUT_DIR, "UI_Progress_Fill.png"))

    # 7. Title Vignette
    make_vignette(512).save(os.path.join(OUT_DIR, "UI_Title_Vignette.png"))

    print("Generated 10 UI skin PNGs in", OUT_DIR)


if __name__ == "__main__":
    main()
