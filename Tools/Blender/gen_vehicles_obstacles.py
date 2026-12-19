import os
import sys
import math
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common_utils as cu

VEH_DIR = os.path.join(cu.MODELS_ROOT, "Vehicles")
OBS_DIR = os.path.join(cu.MODELS_ROOT, "Obstacles")


def _add_wheels(parts, xs, ys, radius=0.35):
    for x in xs:
        for y in ys:
            parts.append(cu.add_cylinder("Wheel", radius=radius, depth=0.22,
                                         loc=(x, y, radius), rot=(0, math.radians(90), 0), color="charcoal", verts=10))
            parts.append(cu.add_cylinder("Hub", radius=radius * 0.5, depth=0.24,
                                         loc=(x, y, radius), rot=(0, math.radians(90), 0), color="silver", verts=8))


def build_vehicle(name, vtype, body_color="gift_red"):
    parts = []
    if vtype == "car":
        parts.append(cu.add_box("Chassis", size=(1.8, 3.4, 0.72), loc=(0, 0, 0.65), color=body_color, bevel=0.12))
        parts.append(cu.add_box("Cabin", size=(1.55, 1.7, 0.68), loc=(0, -0.15, 1.25), color="sky_glass", bevel=0.10))
        parts.append(cu.add_box("Roof", size=(1.48, 1.55, 0.14), loc=(0, -0.15, 1.62), color="snow", bevel=0.05))
        for sx in (-0.6, 0.6):
            parts.append(cu.add_sphere("Light", radius=0.14, loc=(sx, 1.70, 0.72), color="coin_yellow", segs=8, rings=6))
        _add_wheels(parts, (-0.92, 0.92), (-1.05, 1.05), 0.34)
    elif vtype == "taxi":
        parts.append(cu.add_box("Chassis", size=(1.8, 3.5, 0.72), loc=(0, 0, 0.65), color="coin_yellow", bevel=0.12))
        parts.append(cu.add_box("Cabin", size=(1.55, 1.75, 0.68), loc=(0, -0.10, 1.25), color="sky_glass", bevel=0.10))
        parts.append(cu.add_box("Roof", size=(1.48, 1.60, 0.12), loc=(0, -0.10, 1.60), color="coin_yellow", bevel=0.04))
        parts.append(cu.add_box("TaxiSign", size=(0.55, 0.24, 0.22), loc=(0, 0.0, 1.78), color="white", bevel=0.04))
        _add_wheels(parts, (-0.92, 0.92), (-1.05, 1.05), 0.34)
    elif vtype == "bus":
        parts.append(cu.add_box("Body", size=(2.25, 6.4, 2.05), loc=(0, 0, 1.45), color="ice_blue", bevel=0.14))
        parts.append(cu.add_box("Stripe", size=(2.30, 6.45, 0.28), loc=(0, 0, 1.05), color="gift_red", bevel=0.04))
        parts.append(cu.add_box("Windows", size=(2.28, 5.4, 0.72), loc=(0, 0.15, 1.85), color="sky_glass", bevel=0.04))
        parts.append(cu.add_box("SnowRoof", size=(2.05, 6.0, 0.16), loc=(0, 0, 2.52), color="snow", bevel=0.06))
        _add_wheels(parts, (-1.12, 1.12), (-2.0, 2.0), 0.44)
    elif vtype == "truck":
        parts.append(cu.add_box("Cab", size=(2.1, 1.9, 1.85), loc=(0, 1.85, 1.35), color="gift_red", bevel=0.12))
        parts.append(cu.add_box("Windshield", size=(1.9, 0.25, 0.75), loc=(0, 2.75, 1.65), color="sky_glass", bevel=0.04))
        parts.append(cu.add_box("Cargo", size=(2.2, 4.2, 2.2), loc=(0, -1.25, 1.62), color="snow", bevel=0.10))
        _add_wheels(parts, (-1.08, 1.08), (-2.4, -0.4, 1.9), 0.42)
    elif vtype == "ambulance":
        parts.append(cu.add_box("Body", size=(2.0, 4.4, 1.65), loc=(0, -0.1, 1.22), color="white", bevel=0.12))
        parts.append(cu.add_box("Stripe", size=(2.04, 4.42, 0.24), loc=(0, -0.1, 0.85), color="gift_red", bevel=0.03))
        parts.append(cu.add_box("CrossH", size=(2.08, 0.70, 0.20), loc=(0, -0.7, 1.48), color="gift_red", bevel=0.02))
        parts.append(cu.add_box("CrossV", size=(2.08, 0.20, 0.70), loc=(0, -0.7, 1.48), color="gift_red", bevel=0.02))
        parts.append(cu.add_box("Siren", size=(0.70, 0.28, 0.18), loc=(0, 1.4, 2.12), color="cyan_ice", bevel=0.04))
        _add_wheels(parts, (-1.0, 1.0), (-1.35, 1.35), 0.38)
    elif vtype == "delivery_van":
        parts.append(cu.add_box("Body", size=(1.95, 4.2, 1.6), loc=(0, 0, 1.18), color="pine_green", bevel=0.12))
        parts.append(cu.add_box("Windshield", size=(1.75, 0.35, 0.65), loc=(0, 1.95, 1.45), color="sky_glass", bevel=0.04))
        parts.append(cu.add_box("GiftTop", size=(1.1, 1.1, 0.75), loc=(0, -0.4, 2.32), color="gift_red", bevel=0.06))
        parts.append(cu.add_box("Ribbon", size=(1.14, 0.20, 0.78), loc=(0, -0.4, 2.32), color="coin_yellow", bevel=0.02))
        _add_wheels(parts, (-0.98, 0.98), (-1.25, 1.25), 0.36)
    elif vtype == "snowplow":
        parts.append(cu.add_box("Cab", size=(2.1, 2.4, 1.8), loc=(0, 0.2, 1.38), color="orange", bevel=0.12))
        parts.append(cu.add_box("Windshield", size=(1.85, 0.3, 0.7), loc=(0, 1.32, 1.65), color="sky_glass", bevel=0.04))
        parts.append(cu.add_box("Blade", size=(2.8, 0.38, 1.05), loc=(0, 2.05, 0.65), rot=(0, 0, math.radians(12)), color="coin_yellow", bevel=0.06))
        parts.append(cu.add_cylinder("Beacon", radius=0.16, depth=0.24, loc=(0, 0.4, 2.40), color="coin_yellow", verts=8))
        _add_wheels(parts, (-1.05, 1.05), (-0.85, 0.95), 0.48)
    elif vtype == "snowmobile":
        parts.append(cu.add_box("Hull", size=(0.95, 2.2, 0.55), loc=(0, 0, 0.52), color="pink", bevel=0.10))
        parts.append(cu.add_box("Seat", size=(0.65, 1.0, 0.26), loc=(0, -0.35, 0.88), color="charcoal", bevel=0.06))
        parts.append(cu.add_box("Windscreen", size=(0.68, 0.12, 0.42), loc=(0, 0.65, 0.95), rot=(math.radians(-35), 0, 0), color="sky_glass", bevel=0.03))
        parts.append(cu.add_box("Track", size=(0.62, 1.35, 0.32), loc=(0, -0.45, 0.18), color="dark_gray", bevel=0.04))
        for sx in (-0.48, 0.48):
            parts.append(cu.add_box("Ski", size=(0.18, 1.2, 0.08), loc=(sx, 0.85, 0.06), color="charcoal", bevel=0.02))
    return cu.join_objects(parts, name, ground_origin=True)


def build_obstacle(name, otype):
    parts = []
    if otype == "pine_tree":
        parts.append(cu.add_cylinder("Trunk", radius=0.22, depth=0.9, loc=(0, 0, 0.45), color="wood_dark", verts=8))
        parts.append(cu.add_cone("Tier1", radius1=1.35, radius2=0.35, depth=1.5, loc=(0, 0, 1.45), color="pine_green", verts=9))
        parts.append(cu.add_cone("Tier2", radius1=1.05, radius2=0.25, depth=1.3, loc=(0, 0, 2.35), color="pine_green", verts=9))
        parts.append(cu.add_cone("Tier3", radius1=0.72, radius2=0.04, depth=1.1, loc=(0, 0, 3.15), color="snow", verts=9))
    elif otype == "snowy_deciduous":
        parts.append(cu.add_cylinder("Trunk", radius=0.24, depth=1.5, loc=(0, 0, 0.75), color="wood_dark", verts=8))
        parts.append(cu.add_sphere("Canopy1", radius=1.05, loc=(0, 0, 2.25), color="pine_green", segs=10, rings=7))
        parts.append(cu.add_sphere("Canopy2", radius=0.75, loc=(0.55, 0.25, 2.05), color="dark_pine", segs=8, rings=6))
        parts.append(cu.add_sphere("SnowCap", radius=0.85, loc=(0, 0, 2.75), scale=(1.1, 1.1, 0.55), color="snow", segs=10, rings=6))
    elif otype == "rock":
        parts.append(cu.add_sphere("RockMain", radius=1.0, loc=(0, 0, 0.65), scale=(1.2, 0.95, 0.78), color="brown_rock", segs=7, rings=5))
        parts.append(cu.add_sphere("RockSide", radius=0.62, loc=(0.75, 0.25, 0.42), scale=(1.0, 0.9, 0.72), color="mid_gray", segs=6, rings=5))
        parts.append(cu.add_sphere("SnowTop", radius=0.78, loc=(0, 0, 1.15), scale=(1.1, 0.85, 0.35), color="snow", segs=7, rings=4))
    elif otype == "snowman":
        parts.append(cu.add_sphere("Base", radius=0.68, loc=(0, 0, 0.62), color="snow", segs=10, rings=8))
        parts.append(cu.add_sphere("Mid", radius=0.50, loc=(0, 0, 1.45), color="snow", segs=10, rings=8))
        parts.append(cu.add_sphere("Head", radius=0.35, loc=(0, 0, 2.12), color="snow", segs=10, rings=8))
        parts.append(cu.add_cone("Carrot", radius1=0.08, radius2=0.01, depth=0.32, loc=(0, 0.42, 2.12), rot=(math.radians(90), 0, 0), color="orange", verts=6))
        parts.append(cu.add_torus("Scarf", major_r=0.34, minor_r=0.08, loc=(0, 0, 1.82), color="gift_red", maj_s=10, min_s=6))
        parts.append(cu.add_cylinder("HatBrim", radius=0.40, depth=0.06, loc=(0, 0, 2.44), color="charcoal", verts=10))
        parts.append(cu.add_cylinder("HatTop", radius=0.26, depth=0.38, loc=(0, 0, 2.64), color="charcoal", verts=10))
    elif otype == "barrier":
        for sx in (-1.1, 1.1):
            parts.append(cu.add_box("Post", size=(0.18, 0.22, 1.05), loc=(sx, 0, 0.52), color="dark_gray", bevel=0.02))
        parts.append(cu.add_box("Rail1", size=(2.6, 0.14, 0.28), loc=(0, 0, 0.82), color="gift_red", bevel=0.02))
        parts.append(cu.add_box("Rail2", size=(1.2, 0.16, 0.28), loc=(0, 0, 0.82), color="white", bevel=0.02))
    elif otype == "sign":
        parts.append(cu.add_cylinder("Pole", radius=0.08, depth=2.3, loc=(0, 0, 1.15), color="silver", verts=8))
        parts.append(cu.add_box("Board", size=(1.1, 0.12, 0.95), loc=(0, 0, 2.15), rot=(0, math.radians(45), 0), color="coin_yellow", bevel=0.04))
    elif otype == "bus_stop":
        for sx in (-1.4, 1.4):
            parts.append(cu.add_box("Post", size=(0.14, 0.14, 2.4), loc=(sx, -0.5, 1.2), color="dark_gray", bevel=0.02))
        parts.append(cu.add_box("Glass", size=(2.7, 0.08, 1.9), loc=(0, -0.5, 1.2), color="sky_glass", bevel=0.01))
        parts.append(cu.add_box("Roof", size=(3.1, 1.4, 0.18), loc=(0, 0, 2.45), color="ice_blue", bevel=0.04))
        parts.append(cu.add_box("Bench", size=(2.1, 0.45, 0.12), loc=(0, -0.15, 0.52), color="wood_light", bevel=0.02))
    elif otype == "street_lamp":
        parts.append(cu.add_cylinder("Pole", radius=0.10, depth=4.4, loc=(0, 0, 2.2), color="dark_gray", verts=8))
        parts.append(cu.add_box("Arm", size=(0.12, 1.1, 0.12), loc=(0, 0.5, 4.35), color="dark_gray", bevel=0.02))
        parts.append(cu.add_sphere("Lamp", radius=0.26, loc=(0, 1.0, 4.18), color="coin_yellow", segs=8, rings=6))
    elif otype == "cabin":
        parts.append(cu.add_box("Walls", size=(3.2, 3.0, 2.2), loc=(0, 0, 1.1), color="wood_light", bevel=0.06))
        parts.append(cu.add_cone("Roof", radius1=2.6, radius2=0.1, depth=1.6, loc=(0, 0, 2.9), rot=(0, 0, math.radians(45)), color="snow", verts=4))
        parts.append(cu.add_box("Door", size=(0.75, 0.14, 1.35), loc=(0, 1.52, 0.68), color="wood_dark", bevel=0.02))
        parts.append(cu.add_box("Window", size=(0.70, 0.14, 0.70), loc=(0.85, 1.52, 1.30), color="coin_yellow", bevel=0.02))
    elif otype == "jump_ramp":
        parts.append(cu.add_box("Base", size=(2.8, 3.6, 0.24), loc=(0, 0, 0.12), color="ice_blue", bevel=0.04))
        parts.append(cu.add_box("Slope", size=(2.7, 3.8, 0.24), loc=(0, 0.05, 0.72), rot=(math.radians(20), 0, 0), color="cyan_ice", bevel=0.04))
        parts.append(cu.add_box("Chevron", size=(1.6, 0.45, 0.08), loc=(0, 0.6, 1.06), rot=(math.radians(20), 0, 0), color="coin_yellow", bevel=0.02))
    elif otype == "big_springboard":
        parts.append(cu.add_box("Base", size=(3.2, 4.8, 0.30), loc=(0, 0, 0.15), color="gift_red", bevel=0.05))
        parts.append(cu.add_box("Slope", size=(3.1, 5.2, 0.26), loc=(0, 0.1, 1.25), rot=(math.radians(26), 0, 0), color="coin_yellow", bevel=0.05))
        parts.append(cu.add_box("Stripe", size=(1.8, 0.7, 0.08), loc=(0, 1.2, 1.92), rot=(math.radians(26), 0, 0), color="white", bevel=0.02))
    elif otype == "grind_rail":
        for sy in (-3.2, 0.0, 3.2):
            parts.append(cu.add_cylinder("Support", radius=0.09, depth=0.95, loc=(0, sy, 0.48), color="dark_gray", verts=8))
        parts.append(cu.add_cylinder("RailBar", radius=0.14, depth=7.6, loc=(0, 0, 0.98), rot=(math.radians(90), 0, 0), color="cyan_ice", verts=10))
    elif otype == "icicle":
        parts.append(cu.add_cone("Spike1", radius1=0.38, radius2=0.02, depth=2.1, loc=(0, 0, 1.05), color="cyan_ice", verts=6))
        parts.append(cu.add_cone("Spike2", radius1=0.25, radius2=0.02, depth=1.4, loc=(0.35, 0.15, 0.70), color="ice_blue", verts=6))
    elif otype == "ice_spikes":
        for sx, sy, h in ((-0.7, 0, 1.4), (0, 0.2, 1.95), (0.7, -0.1, 1.5), (-0.3, -0.35, 1.15), (0.35, 0.35, 1.2)):
            parts.append(cu.add_cone("Spike", radius1=0.36, radius2=0.02, depth=h, loc=(sx, sy, h * 0.5), color="cyan_ice", verts=6))
    return cu.join_objects(parts, name, ground_origin=True)


def main():
    print("=== Generating Vehicles & Obstacles ===")
    vehicles = [
        ("Veh_CarRed", "car", "gift_red"),
        ("Veh_CarBlue", "car", "ice_blue"),
        ("Veh_CarYellow", "car", "coin_yellow"),
        ("Veh_CarMint", "car", "mint"),
        ("Veh_Taxi", "taxi", "coin_yellow"),
        ("Veh_Bus", "bus", "ice_blue"),
        ("Veh_Truck", "truck", "gift_red"),
        ("Veh_Ambulance", "ambulance", "white"),
        ("Veh_DeliveryVan", "delivery_van", "pine_green"),
        ("Veh_Snowplow", "snowplow", "orange"),
        ("Veh_Snowmobile", "snowmobile", "pink"),
    ]
    for vname, vtype, col in vehicles:
        cu.clear_scene()
        obj = build_vehicle(vname, vtype, col)
        cu.export_fbx([obj], os.path.join(VEH_DIR, f"{vname}.fbx"), max_tris=1500, make_lod=True)

    obstacles = [
        ("Obs_PineTree", "pine_tree", 400, True),
        ("Obs_SnowyDeciduous", "snowy_deciduous", 400, True),
        ("Obs_Rock", "rock", 300, True),
        ("Obs_Snowman", "snowman", 400, True),
        ("Obs_Barrier", "barrier", 250, True),
        ("Obs_Sign", "sign", 250, True),
        ("Obs_BusStop", "bus_stop", 500, True),
        ("Obs_StreetLamp", "street_lamp", 300, True),
        ("Obs_Cabin", "cabin", 700, True),
        ("Obs_JumpRamp", "jump_ramp", 300, False),
        ("Obs_BigSpringboard", "big_springboard", 350, False),
        ("Obs_GrindRail", "grind_rail", 350, False),
        ("Obs_Icicle", "icicle", 250, False),
        ("Obs_IceSpikes", "ice_spikes", 350, False),
    ]
    for oname, otype, budget, lod in obstacles:
        cu.clear_scene()
        obj = build_obstacle(oname, otype)
        cu.export_fbx([obj], os.path.join(OBS_DIR, f"{oname}.fbx"), max_tris=budget, make_lod=lod)

    # Control render
    cu.clear_scene()
    for i, (vname, vtype, col) in enumerate(vehicles[:6]):
        o = build_vehicle(vname, vtype, col)
        o.location = ((i - 2.5) * 4.2, 0, 0)
    for i, (oname, otype, _, _) in enumerate(obstacles[:7]):
        o = build_obstacle(oname, otype)
        o.location = ((i - 3.0) * 3.8, 7.0, 0)
    cu.render_preview("preview_vehicles_obstacles.png", cam_loc=(0, -18, 11), target=(0, 3.0, 1.5))


if __name__ == "__main__":
    main()
