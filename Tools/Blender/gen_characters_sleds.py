import os
import sys
import math
import bpy
from mathutils import Vector, Euler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common_utils as cu

CHAR_DIR = os.path.join(cu.MODELS_ROOT, "Characters")
SLED_DIR = os.path.join(cu.MODELS_ROOT, "Sleds")
ACC_DIR = os.path.join(cu.MODELS_ROOT, "Accessories")
SKIN_DIR = os.path.join(cu.MODELS_ROOT, "Skins")


def build_penguin_mesh(body_color="penguin_navy", belly_color="snow", beak_color="orange", extra_fn=None, name="PenguinMesh"):
    parts = []
    # Plump rounded cartoon torso
    parts.append(cu.add_sphere("Torso", radius=0.42, loc=(0, 0, 0.56), scale=(1.0, 0.92, 1.18), color=body_color, segs=14, rings=10))
    # White belly patch
    parts.append(cu.add_sphere("Belly", radius=0.35, loc=(0, 0.14, 0.53), scale=(0.88, 0.72, 1.05), color=belly_color, segs=12, rings=8))
    # Big cute head (~38% height)
    parts.append(cu.add_sphere("Head", radius=0.34, loc=(0, 0.02, 1.12), scale=(1.04, 1.0, 0.96), color=body_color, segs=14, rings=10))
    # Face cheeks
    parts.append(cu.add_sphere("FaceL", radius=0.19, loc=(-0.11, 0.20, 1.10), scale=(0.9, 0.65, 1.0), color=belly_color, segs=10, rings=8))
    parts.append(cu.add_sphere("FaceR", radius=0.19, loc=(0.11, 0.20, 1.10), scale=(0.9, 0.65, 1.0), color=belly_color, segs=10, rings=8))
    # Eyes + white sparkle
    for side, sx in (("L", -0.13), ("R", 0.13)):
        parts.append(cu.add_sphere(f"Eye{side}", radius=0.065, loc=(sx, 0.29, 1.16), scale=(1, 0.7, 1.1), color="charcoal", segs=8, rings=6))
        parts.append(cu.add_sphere(f"EyeHi{side}", radius=0.024, loc=(sx + (0.02 if sx < 0 else -0.02), 0.34, 1.19), color="white", segs=6, rings=4))
    # Cute rounded orange beak
    parts.append(cu.add_cone("Beak", radius1=0.10, radius2=0.02, depth=0.22, loc=(0, 0.37, 1.06), rot=(math.radians(95), 0, 0), color=beak_color, verts=8))
    # Flipper wings
    parts.append(cu.add_sphere("WingL", radius=0.14, loc=(-0.44, 0.0, 0.62), scale=(0.55, 0.85, 2.2), color=body_color, segs=10, rings=6))
    parts.append(cu.add_sphere("WingR", radius=0.14, loc=(0.44, 0.0, 0.62), scale=(0.55, 0.85, 2.2), color=body_color, segs=10, rings=6))
    # Cute feet
    parts.append(cu.add_sphere("FootL", radius=0.14, loc=(-0.18, 0.12, 0.08), scale=(0.95, 1.55, 0.45), color=beak_color, segs=8, rings=6))
    parts.append(cu.add_sphere("FootR", radius=0.14, loc=(0.18, 0.12, 0.08), scale=(0.95, 1.55, 0.45), color=beak_color, segs=8, rings=6))
    # Little tail
    parts.append(cu.add_cone("Tail", radius1=0.14, radius2=0.03, depth=0.20, loc=(0, -0.38, 0.28), rot=(math.radians(-60), 0, 0), color=body_color, verts=8))

    if extra_fn:
        parts.extend(extra_fn())

    return cu.join_objects(parts, name, ground_origin=True)


def build_rigged_penguin():
    cu.clear_scene()
    mesh_obj = build_penguin_mesh(name="Penguin_Hero")

    # Create simple 7-bone armature
    arm_data = bpy.data.armatures.new("PenguinRig")
    arm_obj = bpy.data.objects.new("PenguinRig", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')

    bones_spec = [
        ("Root",  (0, 0, 0.0),   (0, 0, 0.35), None),
        ("Torso", (0, 0, 0.35),  (0, 0, 0.90), "Root"),
        ("Head",  (0, 0, 0.90),  (0, 0, 1.45), "Torso"),
        ("WingL", (-0.35, 0, 0.72), (-0.58, 0, 0.45), "Torso"),
        ("WingR", (0.35, 0, 0.72),  (0.58, 0, 0.45),  "Torso"),
        ("FootL", (-0.18, 0, 0.15), (-0.18, 0.25, 0.05), "Root"),
        ("FootR", (0.18, 0, 0.15),  (0.18, 0.25, 0.05),  "Root"),
    ]
    eb = arm_data.edit_bones
    created = {}
    for bname, head, tail, parent in bones_spec:
        b = eb.new(bname)
        b.head = Vector(head)
        b.tail = Vector(tail)
        if parent:
            b.parent = created[parent]
        created[bname] = b
    bpy.ops.object.mode_set(mode='OBJECT')

    # Assign clean procedural vertex weights by spatial region
    for bname, _, _, _ in bones_spec:
        mesh_obj.vertex_groups.new(name=bname)
    for v in mesh_obj.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        if z > 0.90:
            vg = "Head"
        elif x < -0.34 and 0.25 < z <= 0.90:
            vg = "WingL"
        elif x > 0.34 and 0.25 < z <= 0.90:
            vg = "WingR"
        elif z < 0.18 and x < 0:
            vg = "FootL"
        elif z < 0.18 and x >= 0:
            vg = "FootR"
        else:
            vg = "Torso"
        mesh_obj.vertex_groups[vg].add([v.index], 1.0, 'REPLACE')

    mod = mesh_obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm_obj
    mesh_obj.parent = arm_obj

    # Create 9 animation clips
    anim_defs = {
        "Glide":     [(1, {"Torso": (0.12, 0, 0), "WingL": (0, 0, 0.25), "WingR": (0, 0, -0.25)}),
                      (15, {"Torso": (0.18, 0, 0), "WingL": (0, 0, 0.35), "WingR": (0, 0, -0.35)}),
                      (30, {"Torso": (0.12, 0, 0), "WingL": (0, 0, 0.25), "WingR": (0, 0, -0.25)})],
        "TurnLeft":  [(1, {"Torso": (0.15, 0.32, 0.15), "Head": (0, 0.20, 0), "WingL": (0, 0, 0.5)}),
                      (15, {"Torso": (0.15, 0.38, 0.18), "Head": (0, 0.24, 0), "WingL": (0, 0, 0.55)})],
        "TurnRight": [(1, {"Torso": (0.15, -0.32, -0.15), "Head": (0, -0.20, 0), "WingR": (0, 0, -0.5)}),
                      (15, {"Torso": (0.15, -0.38, -0.18), "Head": (0, -0.24, 0), "WingR": (0, 0, -0.55)})],
        "Jump":      [(1, {"Torso": (-0.20, 0, 0), "WingL": (0, 0, -0.8), "WingR": (0, 0, 0.8)}),
                      (15, {"Torso": (-0.28, 0, 0), "WingL": (0, 0, -1.0), "WingR": (0, 0, 1.0)})],
        "TrickFlip": [(1, {"Root": (0, 0, 0), "WingL": (0, 0, -1.1), "WingR": (0, 0, 1.1)}),
                      (12, {"Root": (math.pi, 0, 0)}),
                      (24, {"Root": (2 * math.pi, 0, 0)})],
        "Land":      [(1, {"Torso": (0.35, 0, 0), "WingL": (0, 0, 0.4), "WingR": (0, 0, -0.4)}),
                      (12, {"Torso": (0.12, 0, 0), "WingL": (0, 0, 0.2), "WingR": (0, 0, -0.2)})],
        "Crash":     [(1, {"Root": (0.8, 0.4, 0.3), "Head": (-0.4, 0, 0), "WingL": (0, 0, -1.2), "WingR": (0, 0, 1.2)}),
                      (20, {"Root": (1.4, 0.6, 0.4)})],
        "Victory":   [(1, {"Torso": (-0.1, 0, 0), "WingL": (0, 0, -1.2), "WingR": (0, 0, 1.2)}),
                      (12, {"Torso": (0.1, 0.15, 0), "WingL": (0, 0, -0.7), "WingR": (0, 0, 0.7)}),
                      (24, {"Torso": (-0.1, -0.15, 0), "WingL": (0, 0, -1.2), "WingR": (0, 0, 1.2)})],
        "MenuIdle":  [(1, {"Torso": (0.04, 0, 0), "Head": (0, 0, 0.10), "WingL": (0, 0, 0.10), "WingR": (0, 0, -0.10)}),
                      (20, {"Torso": (-0.04, 0, 0), "Head": (0, 0, -0.10), "WingL": (0, 0, 0.25), "WingR": (0, 0, -0.25)}),
                      (40, {"Torso": (0.04, 0, 0), "Head": (0, 0, 0.10), "WingL": (0, 0, 0.10), "WingR": (0, 0, -0.10)})],
    }

    arm_obj.animation_data_create()
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'XYZ'

    for aname, keyframes in anim_defs.items():
        act = bpy.data.actions.new(name=aname)
        arm_obj.animation_data.action = act
        for frame, poses in keyframes:
            bpy.context.scene.frame_set(frame)
            for pb in arm_obj.pose.bones:
                pb.rotation_euler = Euler(poses.get(pb.name, (0, 0, 0)), 'XYZ')
                pb.keyframe_insert(data_path="rotation_euler", frame=frame)
        act.use_fake_user = True

    cu.export_fbx([arm_obj, mesh_obj], os.path.join(CHAR_DIR, "Penguin_Hero.fbx"), max_tris=3000, make_lod=False)


def build_sled(name, style):
    parts = []
    if style == "green_rocket":
        # Rounded inflatable snow tube / sled with twin side rockets
        parts.append(cu.add_torus("Tube", major_r=0.72, minor_r=0.24, loc=(0, 0, 0.26), scale=(0.95, 1.25, 0.9), color="pine_green"))
        parts.append(cu.add_cylinder("Seat", radius=0.58, depth=0.14, loc=(0, 0, 0.18), color="lime", verts=12))
        for sx in (-0.85, 0.85):
            parts.append(cu.add_cylinder("RocketBody", radius=0.14, depth=0.75, loc=(sx, -0.25, 0.34), rot=(math.radians(90), 0, 0), color="gift_red", verts=10))
            parts.append(cu.add_cone("RocketNose", radius1=0.14, radius2=0.02, depth=0.25, loc=(sx, 0.24, 0.34), rot=(math.radians(90), 0, 0), color="coin_yellow", verts=10))
            parts.append(cu.add_cone("RocketNozzle", radius1=0.16, radius2=0.10, depth=0.18, loc=(sx, -0.70, 0.34), rot=(math.radians(90), 0, 0), color="dark_gray", verts=10))
    elif style == "pink":
        parts.append(cu.add_torus("Tube", major_r=0.75, minor_r=0.26, loc=(0, 0, 0.26), scale=(1.0, 1.18, 0.95), color="pink"))
        parts.append(cu.add_cylinder("Seat", radius=0.60, depth=0.14, loc=(0, 0, 0.18), color="rose_light", verts=12))
        parts.append(cu.add_box("FrontBumper", size=(0.75, 0.25, 0.22), loc=(0, 0.95, 0.30), color="white", bevel=0.07))
    elif style == "blue":
        # Sleek ice toboggan with twin runners
        parts.append(cu.add_box("Deck", size=(1.1, 1.8, 0.16), loc=(0, 0, 0.28), color="ice_blue", bevel=0.06))
        parts.append(cu.add_box("FrontCurve", size=(1.06, 0.45, 0.32), loc=(0, 0.92, 0.44), rot=(math.radians(-35), 0, 0), color="cyan_ice", bevel=0.06))
        for sx in (-0.48, 0.48):
            parts.append(cu.add_box("Runner", size=(0.10, 2.0, 0.16), loc=(sx, 0.05, 0.10), color="white", bevel=0.03))
    elif style == "flame":
        parts.append(cu.add_box("Deck", size=(1.15, 1.95, 0.20), loc=(0, 0, 0.28), color="flame_red", bevel=0.07))
        parts.append(cu.add_cone("Nose", radius1=0.58, radius2=0.12, depth=0.65, loc=(0, 1.25, 0.32), rot=(math.radians(90), 0, 0), color="orange", verts=8))
        for sx in (-0.56, 0.56):
            parts.append(cu.add_box("Fin", size=(0.12, 0.70, 0.38), loc=(sx, -0.55, 0.42), color="coin_yellow", bevel=0.03))
        parts.append(cu.add_box("Spoiler", size=(1.2, 0.22, 0.12), loc=(0, -0.88, 0.62), color="gold", bevel=0.03))
    elif style == "gold":
        parts.append(cu.add_torus("Tube", major_r=0.76, minor_r=0.25, loc=(0, 0, 0.26), scale=(1.0, 1.22, 0.92), color="gold"))
        parts.append(cu.add_cylinder("Seat", radius=0.62, depth=0.16, loc=(0, 0, 0.18), color="gift_red", verts=12))
        parts.append(cu.add_cone("CrownEmblem", radius1=0.24, radius2=0.30, depth=0.22, loc=(0, 0.92, 0.45), color="coin_yellow", verts=6))
    elif style == "rainbow":
        colors = ["gift_red", "orange", "coin_yellow", "pine_green", "cyan_ice", "purple"]
        for i, col in enumerate(colors):
            y = -0.75 + i * 0.30
            parts.append(cu.add_box(f"Stripe{i}", size=(1.18, 0.28, 0.24), loc=(0, y, 0.24), color=col, bevel=0.06))
        parts.append(cu.add_box("Nose", size=(1.1, 0.35, 0.26), loc=(0, 1.05, 0.34), rot=(math.radians(-28), 0, 0), color="pink", bevel=0.06))
    elif style == "pumpkin":
        for i in range(6):
            ang = i * math.pi / 3.0
            parts.append(cu.add_sphere(f"Rib{i}", radius=0.42, loc=(math.cos(ang) * 0.42, math.sin(ang) * 0.46, 0.34), scale=(1.0, 1.0, 0.72), color="pumpkin", segs=10, rings=8))
        parts.append(cu.add_cylinder("Stem", radius=0.09, depth=0.28, loc=(0, -0.55, 0.62), rot=(math.radians(-25), 0, 0), color="dark_pine", verts=8))
    elif style == "christmas_tree":
        parts.append(cu.add_box("Base", size=(1.2, 1.85, 0.20), loc=(0, 0, 0.18), color="wood_dark", bevel=0.05))
        parts.append(cu.add_cone("Tree1", radius1=0.72, radius2=0.25, depth=0.85, loc=(0, 0.25, 0.32), rot=(math.radians(90), 0, 0), color="pine_green", verts=8))
        parts.append(cu.add_cone("Tree2", radius1=0.52, radius2=0.05, depth=0.75, loc=(0, 0.92, 0.34), rot=(math.radians(90), 0, 0), color="pine_green", verts=8))
        parts.append(cu.add_sphere("Star", radius=0.14, loc=(0, 1.32, 0.36), color="coin_yellow", segs=8, rings=6))
        for bx, by, col in ((-0.45, 0.15, "gift_red"), (0.45, 0.15, "coin_yellow"), (-0.32, 0.68, "pink"), (0.32, 0.68, "cyan_ice")):
            parts.append(cu.add_sphere("Bulb", radius=0.10, loc=(bx, by, 0.44), color=col, segs=8, rings=6))
    return cu.join_objects(parts, name, ground_origin=True)


def build_accessory(name, style):
    parts = []
    if style == "santa_hat":
        parts.append(cu.add_torus("Brim", major_r=0.33, minor_r=0.09, loc=(0, 0, 0.08), color="white", maj_s=12, min_s=6))
        parts.append(cu.add_cone("Cone", radius1=0.30, radius2=0.06, depth=0.52, loc=(0, -0.05, 0.34), rot=(math.radians(-18), 0, 0), color="gift_red", verts=10))
        parts.append(cu.add_sphere("Pom", radius=0.11, loc=(0, -0.16, 0.58), color="white", segs=8, rings=6))
    elif style == "red_scarf":
        parts.append(cu.add_torus("Neck", major_r=0.34, minor_r=0.10, loc=(0, 0, 0.12), color="gift_red", maj_s=12, min_s=6))
        parts.append(cu.add_box("Tail1", size=(0.16, 0.55, 0.08), loc=(0.15, -0.45, 0.10), rot=(0, 0, math.radians(-18)), color="gift_red", bevel=0.02))
        parts.append(cu.add_box("Stripe", size=(0.17, 0.10, 0.09), loc=(0.20, -0.62, 0.10), rot=(0, 0, math.radians(-18)), color="white", bevel=0.01))
    elif style == "ski_goggles":
        parts.append(cu.add_torus("Strap", major_r=0.34, minor_r=0.04, loc=(0, 0, 0.12), color="dark_gray", maj_s=12, min_s=6))
        parts.append(cu.add_box("Frame", size=(0.44, 0.14, 0.18), loc=(0, 0.32, 0.12), color="orange", bevel=0.04))
        parts.append(cu.add_box("Lens", size=(0.38, 0.08, 0.13), loc=(0, 0.37, 0.12), color="cyan_ice", bevel=0.02))
    elif style == "helmet":
        parts.append(cu.add_sphere("Shell", radius=0.39, loc=(0, 0, 0.18), scale=(1.02, 1.05, 0.85), color="ice_blue", segs=12, rings=8))
        parts.append(cu.add_box("Visor", size=(0.48, 0.24, 0.14), loc=(0, 0.30, 0.12), color="coin_yellow", bevel=0.04))
    elif style == "crown":
        parts.append(cu.add_cylinder("Band", radius=0.26, depth=0.14, loc=(0, 0, 0.08), color="gold", verts=10))
        for i in range(5):
            ang = i * 2 * math.pi / 5.0
            parts.append(cu.add_cone(f"Tip{i}", radius1=0.07, radius2=0.01, depth=0.18, loc=(math.cos(ang)*0.22, math.sin(ang)*0.22, 0.22), color="coin_yellow", verts=6))
    elif style == "cape":
        parts.append(cu.add_box("Cloth", size=(0.76, 0.95, 0.06), loc=(0, -0.48, 0.22), rot=(math.radians(24), 0, 0), color="gift_red", bevel=0.02))
        parts.append(cu.add_sphere("Clasp", radius=0.09, loc=(0, 0.02, 0.42), color="gold", segs=8, rings=6))
    return cu.join_objects(parts, name, ground_origin=True)


def build_skin_variant(name, body, belly, beak, extra_type):
    def extra():
        ep = []
        if extra_type == "ninja":
            ep.append(cu.add_torus("Headband", major_r=0.35, minor_r=0.06, loc=(0, 0.02, 1.24), color="gift_red", maj_s=12, min_s=6))
            ep.append(cu.add_box("BandTail", size=(0.10, 0.35, 0.05), loc=(0.12, -0.42, 1.24), rot=(0, 0, 0.3), color="gift_red", bevel=0.01))
        elif extra_type == "astronaut":
            ep.append(cu.add_torus("Collar", major_r=0.35, minor_r=0.07, loc=(0, 0.02, 0.92), color="gift_red", maj_s=12, min_s=6))
            ep.append(cu.add_box("Jetpack", size=(0.45, 0.24, 0.50), loc=(0, -0.45, 0.65), color="silver", bevel=0.05))
        elif extra_type == "pirate":
            ep.append(cu.add_box("Hat", size=(0.75, 0.42, 0.24), loc=(0, 0.02, 1.48), color="charcoal", bevel=0.05))
            ep.append(cu.add_sphere("Patch", radius=0.08, loc=(0.13, 0.31, 1.16), color="charcoal", segs=8, rings=6))
        elif extra_type == "elf":
            ep.append(cu.add_cone("ElfHat", radius1=0.32, radius2=0.04, depth=0.55, loc=(0, -0.02, 1.62), rot=(math.radians(-15), 0, 0), color="pine_green", verts=10))
            ep.append(cu.add_sphere("Bell", radius=0.09, loc=(0, -0.12, 1.88), color="coin_yellow", segs=8, rings=6))
        elif extra_type == "robot":
            ep.append(cu.add_cylinder("Antenna", radius=0.03, depth=0.32, loc=(0, 0, 1.56), color="silver", verts=6))
            ep.append(cu.add_sphere("Bulb", radius=0.08, loc=(0, 0, 1.74), color="cyan_ice", segs=8, rings=6))
        elif extra_type == "unicorn":
            ep.append(cu.add_cone("Horn", radius1=0.08, radius2=0.01, depth=0.40, loc=(0, 0.24, 1.48), rot=(math.radians(28), 0, 0), color="coin_yellow", verts=8))
            ep.append(cu.add_box("Mane", size=(0.14, 0.24, 0.45), loc=(0, -0.28, 1.15), color="pink", bevel=0.04))
        return ep
    return build_penguin_mesh(body_color=body, belly_color=belly, beak_color=beak, extra_fn=extra, name=name)


def main():
    print("=== Generating Characters, Sleds, Accessories, Skins ===")
    build_rigged_penguin()

    sled_specs = [
        ("Sled_GreenRocket", "green_rocket"),
        ("Sled_Pink", "pink"),
        ("Sled_Blue", "blue"),
        ("Sled_Flame", "flame"),
        ("Sled_Gold", "gold"),
        ("Sled_Rainbow", "rainbow"),
        ("Sled_Pumpkin", "pumpkin"),
        ("Sled_ChristmasTree", "christmas_tree"),
    ]
    for sname, style in sled_specs:
        cu.clear_scene()
        obj = build_sled(sname, style)
        cu.export_fbx([obj], os.path.join(SLED_DIR, f"{sname}.fbx"), max_tris=1500, make_lod=False)

    acc_specs = [
        ("Acc_SantaHat", "santa_hat"),
        ("Acc_RedScarf", "red_scarf"),
        ("Acc_SkiGoggles", "ski_goggles"),
        ("Acc_Helmet", "helmet"),
        ("Acc_Crown", "crown"),
        ("Acc_Cape", "cape"),
    ]
    for aname, style in acc_specs:
        cu.clear_scene()
        obj = build_accessory(aname, style)
        cu.export_fbx([obj], os.path.join(ACC_DIR, f"{aname}.fbx"), max_tris=600, make_lod=False)

    skin_specs = [
        ("Skin_Classic",   "penguin_navy", "snow",  "orange", "classic"),
        ("Skin_Polar",     "ice_blue",     "white", "cyan_ice", "polar"),
        ("Skin_Ninja",     "charcoal",     "light_gray", "orange", "ninja"),
        ("Skin_Astronaut", "white",        "ice_blue", "gold", "astronaut"),
        ("Skin_Pirate",    "penguin_navy", "cream", "orange", "pirate"),
        ("Skin_Elf",       "pine_green",   "cream", "orange", "elf"),
        ("Skin_Robot",     "silver",       "cyan_ice", "coin_yellow", "robot"),
        ("Skin_Unicorn",   "lavender",     "white", "pink", "unicorn"),
    ]
    for kname, body, belly, beak, et in skin_specs:
        cu.clear_scene()
        obj = build_skin_variant(kname, body, belly, beak, et)
        cu.export_fbx([obj], os.path.join(SKIN_DIR, f"{kname}.fbx"), max_tris=3000, make_lod=False)

    # Render contact sheet of hero + all 8 sleds + all 8 skins
    cu.clear_scene()
    for i, (sname, style) in enumerate(sled_specs):
        o = build_sled(sname, style)
        o.location = ((i - 3.5) * 2.4, 0, 0)
    for i, (kname, body, belly, beak, et) in enumerate(skin_specs):
        o = build_skin_variant(kname, body, belly, beak, et)
        o.location = ((i - 3.5) * 2.4, 3.0, 0)
    cu.render_preview("preview_characters_sleds.png", cam_loc=(0, -14, 7.5), target=(0, 1.5, 0.8))


if __name__ == "__main__":
    main()
