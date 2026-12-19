import os
import math
import bpy
import numpy as np

BRAIN_DIR = r"C:\Users\Metin\.gemini\antigravity\brain\8f371254-b55b-4c8a-9200-70e4f184a74b"
ASSETS2D = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Assets2D"
UNITY_ART = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Unity\Assets\Art2D"

GENERATED = {
    "app_icon": "app_icon_1024_1797695975332.jpg",
    "game_logo": "game_logo_1797695987591.jpg",
    "menu_bg": "menu_bg_1797695974540.jpg",
    "store_banner": "store_banner_1797695987481.jpg",
    "skybox_day": "skybox_day_1797695985118.jpg",
    "ui_icons_sheet": "ui_icons_sheet_1797695980289.jpg",
    "shop_cards_sheet": "shop_cards_sheet_1797695981865.jpg",
    "textures_sheet": "textures_sheet_1797695981484.jpg",
    "particles_sheet": "particles_sheet_1797695993426.jpg",
}


def load_rgba(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size[0], img.size[1]
    arr = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)
    return arr  # bottom-up (Blender convention)


def save_rgba(arr, rel_subpath):
    h, w, _ = arr.shape
    arr_c = np.clip(arr, 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(name="tmp_save", width=w, height=h, alpha=True)
    img.pixels.foreach_set(arr_c.ravel())
    img.file_format = 'PNG'
    for base in (ASSETS2D, UNITY_ART):
        dst = os.path.join(base, rel_subpath)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        img.filepath_raw = dst
        img.save()
    bpy.data.images.remove(img)
    print(f"[2D] Saved {rel_subpath} ({w}x{h})")


def key_white_bg(arr, thresh=0.92, softness=0.08):
    out = arr.copy()
    lum = np.minimum(np.minimum(out[..., 0], out[..., 1]), out[..., 2])
    # Smooth alpha falloff near pure white
    alpha = np.clip((thresh - lum) / softness + 1.0, 0.0, 1.0)
    # Keep slightly brighter interior whites if surrounded? Simple border-safe luminance key works great for icons/logos with dark outlines!
    out[..., 3] = np.where(lum > thresh, np.clip((1.0 - lum) / (1.0 - thresh), 0.0, 1.0), 1.0)
    return out


def key_black_bg(arr):
    out = arr.copy()
    maxc = np.maximum(np.maximum(out[..., 0], out[..., 1]), out[..., 2])
    out[..., 3] = np.clip((maxc - 0.05) / 0.25, 0.0, 1.0)
    return out


def slice_grid(arr, cols, rows, names, folder, mode="raw", margin=0.03):
    h, w, _ = arr.shape
    cw = w // cols
    ch = h // rows
    mx = int(cw * margin)
    my = int(ch * margin)
    idx = 0
    # Reading order top-to-bottom (remember arr is bottom-up, so top row is rows-1)
    for r in range(rows - 1, -1, -1):
        for c in range(cols):
            if idx >= len(names):
                return
            x0, x1 = c * cw + mx, (c + 1) * cw - mx
            y0, y1 = r * ch + my, (r + 1) * ch - my
            tile = arr[y0:y1, x0:x1, :].copy()
            if mode == "white_key":
                tile = key_white_bg(tile, thresh=0.90)
            elif mode == "black_key":
                tile = key_black_bg(tile)
            save_rgba(tile, os.path.join(folder, names[idx] + ".png"))
            idx += 1


def make_skybox_variant(base, rel_path, top_col, mid_col, bot_col, add_aurora=False, add_stars=False, snow_haze=0.0):
    h, w, _ = base.shape
    y = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    out = base.copy()

    # Smooth vertical gradient
    grad = np.zeros((h, w, 3), dtype=np.float32)
    low_m = np.clip(y * 2.0, 0.0, 1.0)[..., None]
    hi_m = np.clip((y - 0.5) * 2.0, 0.0, 1.0)[..., None]
    c_bot = np.array(bot_col, dtype=np.float32)
    c_mid = np.array(mid_col, dtype=np.float32)
    c_top = np.array(top_col, dtype=np.float32)
    grad = np.where(y[..., None] < 0.5, c_bot * (1 - low_m) + c_mid * low_m, c_mid * (1 - hi_m) + c_top * hi_m)

    # Preserve cloud luminance detail from Nano Banana day skybox
    lum = (0.299 * base[..., 0] + 0.587 * base[..., 1] + 0.114 * base[..., 2])[..., None]
    detail = np.clip((lum - 0.55) * 1.4, -0.25, 0.35)
    out[..., :3] = np.clip(grad + detail, 0.0, 1.0)

    if add_aurora:
        wave1 = 0.68 + 0.09 * np.sin(x * 4.0 * math.pi) + 0.04 * np.cos(x * 8.0 * math.pi)
        band1 = np.exp(-((y - wave1) / 0.07) ** 2) * 0.75
        wave2 = 0.78 + 0.07 * np.cos(x * 3.0 * math.pi + 1.2)
        band2 = np.exp(-((y - wave2) / 0.05) ** 2) * 0.55
        out[..., 0] = np.clip(out[..., 0] + band2 * 0.95, 0, 1)
        out[..., 1] = np.clip(out[..., 1] + band1 * 0.95 + band2 * 0.25, 0, 1)
        out[..., 2] = np.clip(out[..., 2] + band1 * 0.45 + band2 * 0.75, 0, 1)

    if add_stars:
        rng = np.random.default_rng(1234)
        for _ in range(180):
            sx = int(rng.integers(2, w - 2))
            sy = int(rng.integers(int(h * 0.52), h - 2))
            out[sy - 1:sy + 2, sx - 1:sx + 2, :3] = 1.0

    if snow_haze > 0.0:
        out[..., :3] = out[..., :3] * (1.0 - snow_haze) + np.array([0.88, 0.96, 1.0], dtype=np.float32) * snow_haze

    out[..., 3] = 1.0
    save_rgba(out, rel_path)


def make_rounded_ui_box(w, h, radius, top_rgb, bot_rgb, border_rgb, border_w=10, glossy=True):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # Signed distance to rounded rectangle
    cx = np.maximum(np.abs(xx - (w - 1) * 0.5) - (w * 0.5 - radius), 0.0)
    cy = np.maximum(np.abs(yy - (h - 1) * 0.5) - (h * 0.5 - radius), 0.0)
    dist = np.sqrt(cx * cx + cy * cy) - radius

    arr = np.zeros((h, w, 4), dtype=np.float32)
    alpha = np.clip(0.5 - dist, 0.0, 1.0)
    inner = np.clip(0.5 - (dist + border_w), 0.0, 1.0)

    t = (yy / max(1.0, h - 1.0))[..., None]
    fill = np.array(bot_rgb, dtype=np.float32) * (1.0 - t) + np.array(top_rgb, dtype=np.float32) * t
    if glossy:
        # Glossy top highlight band (remember yy=h-1 is top)
        hi = np.clip((yy - h * 0.56) / (h * 0.12), 0.0, 1.0) * (1.0 - np.clip((yy - h * 0.88) / (h * 0.08), 0.0, 1.0))
        fill = np.clip(fill + hi[..., None] * 0.24, 0.0, 1.0)

    bcol = np.array(border_rgb, dtype=np.float32)
    rgb = bcol * (1.0 - inner[..., None]) + fill * inner[..., None]
    arr[..., :3] = rgb
    arr[..., 3] = alpha
    return arr


def make_checkered_flag(size=256):
    arr = np.zeros((size, size, 4), dtype=np.float32)
    cell = size // 8
    for y in range(size):
        for x in range(size):
            if x < size * 0.14:
                arr[y, x] = (0.12, 0.17, 0.27, 1.0)
            elif y > size * 0.35:
                is_w = ((x // cell) + (y // cell)) % 2 == 0
                arr[y, x] = (1.0, 1.0, 1.0, 1.0) if is_w else (0.12, 0.17, 0.27, 1.0)
    return arr


def main():
    print("=== Processing Nano Banana 2D Assets ===")
    # 1. Direct conversions
    save_rgba(load_rgba(os.path.join(BRAIN_DIR, GENERATED["app_icon"])), r"Icons\app_icon_1024.png")
    save_rgba(key_white_bg(load_rgba(os.path.join(BRAIN_DIR, GENERATED["game_logo"])), thresh=0.92), r"UI\game_logo.png")
    save_rgba(load_rgba(os.path.join(BRAIN_DIR, GENERATED["menu_bg"])), r"UI\menu_bg.png")
    save_rgba(load_rgba(os.path.join(BRAIN_DIR, GENERATED["store_banner"])), r"Store\store_banner.png")

    # 2. Skyboxes (day + 4 themed panoramic variants)
    sky_day = load_rgba(os.path.join(BRAIN_DIR, GENERATED["skybox_day"]))
    save_rgba(sky_day, r"Skyboxes\skybox_day.png")
    make_skybox_variant(sky_day, r"Skyboxes\skybox_dawn.png", (0.55, 0.62, 0.95), (1.0, 0.62, 0.78), (1.0, 0.85, 0.68))
    make_skybox_variant(sky_day, r"Skyboxes\skybox_sunset.png", (0.35, 0.28, 0.68), (0.98, 0.48, 0.42), (1.0, 0.78, 0.45))
    make_skybox_variant(sky_day, r"Skyboxes\skybox_aurora.png", (0.06, 0.11, 0.28), (0.12, 0.22, 0.46), (0.18, 0.32, 0.56), add_aurora=True, add_stars=True)
    make_skybox_variant(sky_day, r"Skyboxes\skybox_blizzard.png", (0.28, 0.62, 0.94), (0.56, 0.82, 0.99), (0.85, 0.95, 1.0), snow_haze=0.28)

    # 3. Slice 16 UI icons
    icon_names = [
        "icon_coin", "icon_gem", "icon_heart", "icon_shield",
        "icon_magnet", "icon_rocket", "icon_star", "icon_trophy",
        "icon_gear", "icon_shop", "icon_missions", "icon_leaderboard",
        "icon_pause", "icon_replay", "icon_sound", "icon_music",
    ]
    slice_grid(load_rgba(os.path.join(BRAIN_DIR, GENERATED["ui_icons_sheet"])), 4, 4, icon_names, "Icons", mode="white_key")

    # 4. Slice 16 Shop cards (8 skins + 8 sleds)
    shop_names = [
        "card_skin_classic", "card_skin_polar", "card_skin_ninja", "card_skin_astronaut",
        "card_skin_pirate", "card_skin_elf", "card_skin_robot", "card_skin_unicorn",
        "card_sled_green_rocket", "card_sled_pink", "card_sled_blue", "card_sled_flame",
        "card_sled_gold", "card_sled_rainbow", "card_sled_pumpkin", "card_sled_christmas_tree",
    ]
    slice_grid(load_rgba(os.path.join(BRAIN_DIR, GENERATED["shop_cards_sheet"])), 4, 4, shop_names, "Shop", mode="raw", margin=0.04)

    # 5. Slice 6 Seamless Textures
    tex_names = ["tex_snow", "tex_ice", "tex_track_border", "tex_asphalt", "tex_wood", "tex_sled_fabric"]
    slice_grid(load_rgba(os.path.join(BRAIN_DIR, GENERATED["textures_sheet"])), 3, 2, tex_names, "Textures", mode="raw", margin=0.01)

    # 6. Slice 6 Particle Sprites (black-keyed to clean alpha!)
    part_names = ["part_snowflake", "part_sparkle", "part_star", "part_smoke", "part_ice_shard", "part_confetti"]
    slice_grid(load_rgba(os.path.join(BRAIN_DIR, GENERATED["particles_sheet"])), 3, 2, part_names, "Particles", mode="black_key", margin=0.03)

    # 7. Crisp 9-slice glossy UI Kit
    save_rgba(make_rounded_ui_box(512, 180, 56, (0.28, 0.84, 0.44), (0.14, 0.58, 0.30), (0.09, 0.36, 0.18), 10), r"UI\btn_green.png")
    save_rgba(make_rounded_ui_box(512, 180, 56, (0.36, 0.78, 1.00), (0.16, 0.52, 0.88), (0.10, 0.28, 0.54), 10), r"UI\btn_blue.png")
    save_rgba(make_rounded_ui_box(512, 180, 56, (0.98, 0.34, 0.36), (0.82, 0.16, 0.20), (0.48, 0.08, 0.12), 10), r"UI\btn_red.png")
    save_rgba(make_rounded_ui_box(512, 512, 64, (0.97, 0.99, 1.00), (0.86, 0.94, 1.00), (0.35, 0.68, 0.98), 14, glossy=False), r"UI\panel_ice.png")
    save_rgba(make_rounded_ui_box(128, 512, 40, (0.15, 0.24, 0.42), (0.10, 0.16, 0.30), (0.56, 0.80, 1.00), 8, glossy=False), r"UI\progress_bg.png")
    save_rgba(make_rounded_ui_box(128, 512, 36, (1.00, 0.86, 0.28), (0.98, 0.58, 0.14), (1.00, 0.95, 0.65), 4, glossy=True), r"UI\progress_fill.png")
    save_rgba(make_checkered_flag(256), r"UI\flag_checkered.png")
    save_rgba(make_rounded_ui_box(256, 96, 36, (0.56, 0.79, 1.00), (0.36, 0.62, 0.92), (0.12, 0.20, 0.35), 6), r"UI\badge_common.png")
    save_rgba(make_rounded_ui_box(256, 96, 36, (0.28, 0.84, 0.48), (0.16, 0.62, 0.32), (0.09, 0.34, 0.18), 6), r"UI\badge_rare.png")
    save_rgba(make_rounded_ui_box(256, 96, 36, (0.82, 0.42, 1.00), (0.58, 0.22, 0.88), (0.30, 0.10, 0.48), 6), r"UI\badge_epic.png")
    save_rgba(make_rounded_ui_box(256, 96, 36, (1.00, 0.86, 0.28), (0.98, 0.60, 0.12), (0.56, 0.32, 0.04), 6), r"UI\badge_legendary.png")
    print("=== ALL 2D ASSETS PROCESSED ===")


if __name__ == "__main__":
    main()
