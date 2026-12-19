import os
import sys
import math
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common_utils as cu

BIOME_DIR = os.path.join(cu.MODELS_ROOT, "Biomes")


def build_decor(name, dtype):
    parts = []
    # CITY
    if dtype == "skyscraper_glass":
        parts.append(cu.add_box("Tower", size=(4.5, 4.5, 16.0), loc=(0, 0, 8.0), color="sky_glass", bevel=0.14))
        for z in (3.0, 6.5, 10.0, 13.5):
            parts.append(cu.add_box("Band", size=(4.65, 4.65, 0.35), loc=(0, 0, z), color="ice_blue", bevel=0.04))
        parts.append(cu.add_box("SnowCap", size=(4.3, 4.3, 0.45), loc=(0, 0, 16.2), color="snow", bevel=0.10))
    elif dtype == "building_a":
        parts.append(cu.add_box("Main", size=(4.2, 3.8, 9.0), loc=(0, 0, 4.5), color="light_gray", bevel=0.10))
        parts.append(cu.add_box("Roof", size=(4.4, 4.0, 0.45), loc=(0, 0, 9.2), color="snow", bevel=0.08))
        for z in (2.5, 5.0, 7.2):
            parts.append(cu.add_box("WinRow", size=(4.26, 2.8, 0.85), loc=(0, 0, z), color="coin_yellow", bevel=0.02))
    elif dtype == "building_b":
        parts.append(cu.add_box("Main", size=(5.0, 4.0, 6.8), loc=(0, 0, 3.4), color="rose_light", bevel=0.10))
        parts.append(cu.add_box("Roof", size=(5.2, 4.2, 0.5), loc=(0, 0, 7.0), color="snow", bevel=0.08))
        for z in (2.2, 4.8):
            parts.append(cu.add_box("WinRow", size=(5.06, 3.0, 0.9), loc=(0, 0, z), color="sky_glass", bevel=0.02))
    elif dtype == "bridge":
        for sx in (-7.2, 7.2):
            parts.append(cu.add_box("Pillar", size=(1.2, 1.4, 6.0), loc=(sx, 0, 3.0), color="light_gray", bevel=0.06))
        parts.append(cu.add_box("Span", size=(16.0, 2.4, 0.9), loc=(0, 0, 6.1), color="ice_blue", bevel=0.06))
        parts.append(cu.add_box("Snow", size=(15.8, 2.2, 0.25), loc=(0, 0, 6.65), color="snow", bevel=0.04))
    elif dtype == "crossroad_arch":
        for sx in (-6.8, 6.8):
            parts.append(cu.add_cylinder("Pole", radius=0.25, depth=5.5, loc=(sx, 0, 2.75), color="dark_gray", verts=8))
        parts.append(cu.add_box("Beam", size=(14.2, 0.45, 0.55), loc=(0, 0, 5.4), color="dark_gray", bevel=0.04))
        parts.append(cu.add_box("Sign", size=(3.8, 0.25, 1.1), loc=(0, 0, 5.4), color="pine_green", bevel=0.04))
    # FOREST
    elif dtype == "decorated_pine":
        parts.append(cu.add_cylinder("Trunk", radius=0.30, depth=1.1, loc=(0, 0, 0.55), color="wood_dark", verts=8))
        parts.append(cu.add_cone("T1", radius1=1.8, radius2=0.5, depth=2.0, loc=(0, 0, 1.8), color="pine_green", verts=9))
        parts.append(cu.add_cone("T2", radius1=1.35, radius2=0.3, depth=1.7, loc=(0, 0, 3.1), color="pine_green", verts=9))
        parts.append(cu.add_cone("T3", radius1=0.85, radius2=0.05, depth=1.3, loc=(0, 0, 4.2), color="snow", verts=9))
        parts.append(cu.add_sphere("Star", radius=0.26, loc=(0, 0, 4.95), color="coin_yellow", segs=8, rings=6))
        for ang, z, r, col in ((0, 1.8, 1.35, "gift_red"), (2.1, 1.8, 1.35, "coin_yellow"), (4.2, 1.8, 1.35, "pink"),
                               (1.0, 3.0, 0.95, "cyan_ice"), (3.5, 3.0, 0.95, "gift_red")):
            parts.append(cu.add_sphere("Bauble", radius=0.18, loc=(math.cos(ang)*r, math.sin(ang)*r, z), color=col, segs=6, rings=5))
    elif dtype == "giant_gift":
        parts.append(cu.add_box("Box", size=(2.2, 2.2, 2.0), loc=(0, 0, 1.0), color="gift_red", bevel=0.10))
        parts.append(cu.add_box("RibX", size=(2.28, 0.42, 2.08), loc=(0, 0, 1.0), color="coin_yellow", bevel=0.03))
        parts.append(cu.add_box("RibY", size=(0.42, 2.28, 2.08), loc=(0, 0, 1.0), color="coin_yellow", bevel=0.03))
        parts.append(cu.add_torus("Bow1", major_r=0.42, minor_r=0.14, loc=(-0.32, 0, 2.2), rot=(0, math.radians(35), 0), color="coin_yellow", maj_s=10, min_s=6))
        parts.append(cu.add_torus("Bow2", major_r=0.42, minor_r=0.14, loc=(0.32, 0, 2.2), rot=(0, math.radians(-35), 0), color="coin_yellow", maj_s=10, min_s=6))
    elif dtype == "light_garland":
        for sx in (-6.6, 6.6):
            parts.append(cu.add_cylinder("Post", radius=0.18, depth=4.8, loc=(sx, 0, 2.4), color="wood_dark", verts=8))
        colors = ["gift_red", "coin_yellow", "pine_green", "cyan_ice", "pink"]
        for i in range(9):
            t = (i / 8.0) * 2.0 - 1.0
            x = t * 6.2
            z = 4.6 - (1.0 - t * t) * 1.1
            parts.append(cu.add_sphere(f"Bulb{i}", radius=0.22, loc=(x, 0, z), color=colors[i % len(colors)], segs=6, rings=5))
    # MOUNTAIN
    elif dtype == "cliff":
        parts.append(cu.add_cone("Peak1", radius1=4.5, radius2=0.8, depth=9.5, loc=(0, 0, 4.75), color="brown_rock", verts=7))
        parts.append(cu.add_cone("SnowPeak", radius1=2.2, radius2=0.2, depth=3.5, loc=(0, 0, 8.2), color="snow", verts=7))
    elif dtype == "ice_arch":
        for sx in (-6.6, 6.6):
            parts.append(cu.add_cone("Leg", radius1=1.4, radius2=0.9, depth=5.5, loc=(sx, 0, 2.75), color="ice_blue", verts=7))
        parts.append(cu.add_box("Top", size=(14.4, 2.2, 1.5), loc=(0, 0, 5.8), color="cyan_ice", bevel=0.25))
    elif dtype == "chalet":
        parts.append(cu.add_box("Base", size=(4.6, 4.0, 2.8), loc=(0, 0, 1.4), color="wood_light", bevel=0.06))
        parts.append(cu.add_cone("Roof", radius1=3.8, radius2=0.1, depth=2.4, loc=(0, 0, 4.0), rot=(0, 0, math.radians(45)), color="snow", verts=4))
        parts.append(cu.add_box("Chimney", size=(0.65, 0.65, 1.6), loc=(1.1, 0.6, 4.5), color="gift_red", bevel=0.03))
        parts.append(cu.add_box("Win", size=(1.6, 0.16, 0.9), loc=(0, 2.02, 1.6), color="coin_yellow", bevel=0.02))
    elif dtype == "ski_lift":
        parts.append(cu.add_cylinder("Mast", radius=0.24, depth=7.5, loc=(0, 0, 3.75), color="dark_gray", verts=8))
        parts.append(cu.add_box("CrossBar", size=(4.4, 0.3, 0.3), loc=(0, 0, 7.2), color="dark_gray", bevel=0.03))
        parts.append(cu.add_box("Chair", size=(1.2, 0.9, 1.1), loc=(1.8, 0, 5.2), color="gift_red", bevel=0.06))
    # CHRISTMAS VILLAGE
    elif dtype == "village_house_a":
        parts.append(cu.add_box("Wall", size=(3.8, 3.4, 2.8), loc=(0, 0, 1.4), color="cream", bevel=0.06))
        parts.append(cu.add_cone("Roof", radius1=3.2, radius2=0.1, depth=2.1, loc=(0, 0, 3.8), rot=(0, 0, math.radians(45)), color="gift_red", verts=4))
        parts.append(cu.add_box("Win", size=(1.2, 0.15, 0.9), loc=(0, 1.72, 1.5), color="coin_yellow", bevel=0.02))
    elif dtype == "village_house_b":
        parts.append(cu.add_box("Wall", size=(3.6, 3.4, 3.0), loc=(0, 0, 1.5), color="mint", bevel=0.06))
        parts.append(cu.add_cone("Roof", radius1=3.0, radius2=0.1, depth=2.2, loc=(0, 0, 4.0), rot=(0, 0, math.radians(45)), color="snow", verts=4))
        parts.append(cu.add_box("Win", size=(1.1, 0.15, 0.9), loc=(0, 1.72, 1.55), color="coin_yellow", bevel=0.02))
    elif dtype == "market_stall":
        parts.append(cu.add_box("Counter", size=(3.0, 1.4, 1.1), loc=(0, 0, 0.55), color="wood_light", bevel=0.04))
        for sx in (-1.35, 1.35):
            parts.append(cu.add_cylinder("Post", radius=0.08, depth=2.4, loc=(sx, 0, 1.2), color="wood_dark", verts=6))
        parts.append(cu.add_box("Awning1", size=(3.2, 1.8, 0.25), loc=(0, 0, 2.45), rot=(math.radians(15), 0, 0), color="gift_red", bevel=0.04))
        parts.append(cu.add_box("Awning2", size=(1.4, 1.84, 0.27), loc=(0, 0, 2.45), rot=(math.radians(15), 0, 0), color="white", bevel=0.03))
    elif dtype == "giant_candy_cane":
        parts.append(cu.add_cylinder("Stem", radius=0.32, depth=3.6, loc=(0, 0, 1.8), color="white", verts=10))
        for z in (0.7, 1.5, 2.3, 3.1):
            parts.append(cu.add_cylinder("Stripe", radius=0.34, depth=0.35, loc=(0, 0, z), color="gift_red", verts=10))
        parts.append(cu.add_torus("Hook", major_r=0.72, minor_r=0.31, loc=(0.72, 0, 3.6), rot=(math.radians(90), 0, 0), color="gift_red", maj_s=12, min_s=8))
    elif dtype == "giant_christmas_tree":
        parts.append(cu.add_cylinder("Trunk", radius=0.65, depth=1.6, loc=(0, 0, 0.8), color="wood_dark", verts=8))
        parts.append(cu.add_cone("T1", radius1=3.2, radius2=1.0, depth=3.2, loc=(0, 0, 3.0), color="pine_green", verts=10))
        parts.append(cu.add_cone("T2", radius1=2.4, radius2=0.6, depth=2.8, loc=(0, 0, 5.2), color="pine_green", verts=10))
        parts.append(cu.add_cone("T3", radius1=1.5, radius2=0.1, depth=2.2, loc=(0, 0, 7.2), color="snow", verts=10))
        parts.append(cu.add_sphere("TopStar", radius=0.55, loc=(0, 0, 8.6), color="coin_yellow", segs=8, rings=6))
    # ICE
    elif dtype == "ice_crystal":
        parts.append(cu.add_cone("C1", radius1=0.85, radius2=0.05, depth=4.2, loc=(0, 0, 2.1), color="cyan_ice", verts=6))
        parts.append(cu.add_cone("C2", radius1=0.60, radius2=0.05, depth=2.8, loc=(0.8, 0.3, 1.3), rot=(0, math.radians(18), 0), color="ice_blue", verts=6))
        parts.append(cu.add_cone("C3", radius1=0.55, radius2=0.05, depth=2.4, loc=(-0.7, -0.2, 1.1), rot=(0, math.radians(-20), 0), color="deep_ice", verts=6))
    elif dtype == "ice_geyser":
        parts.append(cu.add_cone("Mound", radius1=1.6, radius2=0.75, depth=1.2, loc=(0, 0, 0.6), color="snow", verts=10))
        parts.append(cu.add_cylinder("Jet", radius=0.42, depth=3.2, loc=(0, 0, 2.4), color="cyan_ice", verts=8))
    elif dtype == "ice_tunnel":
        for sx in (-6.8, 6.8):
            parts.append(cu.add_box("Wall", size=(1.6, 12.0, 5.2), loc=(sx, 0, 2.6), color="ice_blue", bevel=0.20))
        parts.append(cu.add_box("Roof", size=(15.2, 12.0, 1.4), loc=(0, 0, 5.6), color="cyan_ice", bevel=0.25))
    return cu.join_objects(parts, name, ground_origin=True)


def main():
    print("=== Generating Biome Decor ===")
    specs = [
        ("Dec_SkyscraperGlass", "skyscraper_glass", 800, True),
        ("Dec_BuildingA", "building_a", 700, True),
        ("Dec_BuildingB", "building_b", 700, True),
        ("Dec_Bridge", "bridge", 600, False),
        ("Dec_CrossroadArch", "crossroad_arch", 400, False),
        ("Dec_DecoratedPine", "decorated_pine", 450, True),
        ("Dec_GiantGift", "giant_gift", 400, True),
        ("Dec_LightGarland", "light_garland", 450, False),
        ("Dec_Cliff", "cliff", 400, True),
        ("Dec_IceArch", "ice_arch", 400, False),
        ("Dec_Chalet", "chalet", 600, True),
        ("Dec_SkiLift", "ski_lift", 450, True),
        ("Dec_VillageHouseA", "village_house_a", 600, True),
        ("Dec_VillageHouseB", "village_house_b", 600, True),
        ("Dec_MarketStall", "market_stall", 500, True),
        ("Dec_GiantCandyCane", "giant_candy_cane", 400, True),
        ("Dec_GiantChristmasTree", "giant_christmas_tree", 600, True),
        ("Dec_IceCrystal", "ice_crystal", 300, True),
        ("Dec_IceGeyser", "ice_geyser", 300, False),
        ("Dec_IceTunnel", "ice_tunnel", 500, False),
    ]
    for name, dtype, budget, lod in specs:
        cu.clear_scene()
        obj = build_decor(name, dtype)
        cu.export_fbx([obj], os.path.join(BIOME_DIR, f"{name}.fbx"), max_tris=budget, make_lod=lod)

    # Control render
    cu.clear_scene()
    sample = specs[:8]
    for i, (name, dtype, _, _) in enumerate(sample):
        o = build_decor(name, dtype)
        o.location = ((i - 3.5) * 6.5, 0, 0)
    cu.render_preview("preview_biomes_decor.png", cam_loc=(0, -34, 16), target=(0, 0, 4.0))


if __name__ == "__main__":
    main()
