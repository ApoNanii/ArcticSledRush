import os
import sys
import math
import bpy
import bmesh

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common_utils as cu

COL_DIR = os.path.join(cu.MODELS_ROOT, "Collectibles")
TRACK_DIR = os.path.join(cu.MODELS_ROOT, "Track")


def build_collectible(name, ctype):
    parts = []
    if ctype == "coin":
        parts.append(cu.add_cylinder("Disc", radius=0.45, depth=0.14, loc=(0, 0, 0.5), rot=(math.radians(90), 0, 0), color="coin_yellow", verts=12))
    elif ctype == "big_coin":
        parts.append(cu.add_cylinder("Disc", radius=0.72, depth=0.20, loc=(0, 0, 0.78), rot=(math.radians(90), 0, 0), color="gold", verts=14))
    elif ctype == "mystery_gift":
        parts.append(cu.add_box("Box", size=(0.85, 0.85, 0.85), loc=(0, 0, 0.45), color="pink", bevel=0.06))
        parts.append(cu.add_box("Rib", size=(0.90, 0.22, 0.90), loc=(0, 0, 0.45), color="coin_yellow", bevel=0.02))
    elif ctype == "star":
        parts.append(cu.add_sphere("Core", radius=0.42, loc=(0, 0, 0.55), scale=(1.0, 0.45, 1.0), color="coin_yellow", segs=5, rings=4))
    elif ctype == "gem":
        parts.append(cu.add_cone("Top", radius1=0.42, radius2=0.01, depth=0.52, loc=(0, 0, 0.78), color="cyan_ice", verts=6))
        parts.append(cu.add_cone("Bot", radius1=0.42, radius2=0.01, depth=0.52, loc=(0, 0, 0.26), rot=(math.radians(180), 0, 0), color="deep_ice", verts=6))
    elif ctype == "pow_magnet":
        parts.append(cu.add_torus("U", major_r=0.38, minor_r=0.12, loc=(0, 0, 0.55), rot=(math.radians(90), 0, 0), color="gift_red", maj_s=10, min_s=6))
    elif ctype == "pow_shield":
        parts.append(cu.add_sphere("Orb", radius=0.48, loc=(0, 0, 0.55), scale=(1.0, 0.45, 1.1), color="cyan_ice", segs=10, rings=6))
    elif ctype == "pow_turbo":
        parts.append(cu.add_cylinder("Body", radius=0.22, depth=0.72, loc=(0, 0, 0.55), color="flame_red", verts=8))
        parts.append(cu.add_cone("Nose", radius1=0.22, radius2=0.02, depth=0.32, loc=(0, 0, 1.05), color="coin_yellow", verts=8))
    elif ctype == "pow_double":
        parts.append(cu.add_box("Badge", size=(0.82, 0.24, 0.82), loc=(0, 0, 0.55), rot=(0, math.radians(45), 0), color="gold", bevel=0.06))
    elif ctype == "pow_autojump":
        parts.append(cu.add_cone("Arrow", radius1=0.44, radius2=0.02, depth=0.72, loc=(0, 0, 0.65), color="lime", verts=8))
    elif ctype == "pow_giant":
        parts.append(cu.add_sphere("Fist", radius=0.50, loc=(0, 0, 0.58), color="purple", segs=10, rings=6))
    elif ctype == "pow_ghost":
        parts.append(cu.add_sphere("Head", radius=0.42, loc=(0, 0, 0.72), color="lavender", segs=10, rings=6))
        parts.append(cu.add_cylinder("Tail", radius=0.40, depth=0.52, loc=(0, 0, 0.40), color="white", verts=8))
    return cu.join_objects(parts, name, ground_origin=True)


def build_track_module(name, mtype, length=30.0, width=12.0, steps=12):
    """Build a seamless 30m track module starting at Y=0 and ending at Y=length with matching snow cross-section."""
    mesh = bpy.data.meshes.new(name + "_Mesh")
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    bm = bmesh.new()
    # Cross-section X profile (left snow bank -> left edge -> track -> right edge -> right snow bank)
    xs = [-10.0, -7.2, -6.0, -2.0, 2.0, 6.0, 7.2, 10.0]
    base_zs = [2.2, 1.1, 0.0, 0.0, 0.0, 0.0, 1.1, 2.2]

    rows = []
    for i in range(steps + 1):
        t = i / float(steps)
        y = t * length
        # Smooth bell envelope 0 at ends so start/end cross-sections always match seamlessly!
        bell = math.sin(math.pi * t)
        bell_sq = bell * bell

        row = []
        for j, x in enumerate(xs):
            z = base_zs[j]
            dx = 0.0
            if mtype == "bump":
                z += 1.65 * bell_sq
            elif mtype == "dip":
                z -= 1.35 * bell_sq
            elif mtype == "halfpipe":
                if abs(x) >= 5.5:
                    z += 2.6 * bell
                elif abs(x) >= 1.9:
                    z += 0.45 * bell
            elif mtype == "curve_left":
                dx = -2.2 * bell_sq
            elif mtype == "curve_right":
                dx = 2.2 * bell_sq
            v = bm.verts.new((x + dx, y, z))
            row.append(v)
        rows.append(row)

    uv_layer = bm.loops.layers.uv.new("UVMap")
    uv_snow = cu.get_uv_for_color("snow")
    uv_bank = cu.get_uv_for_color("ice_blue")

    for i in range(steps):
        for j in range(len(xs) - 1):
            f = bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]))
            f.smooth = True
            uv = uv_bank if (j <= 1 or j >= len(xs) - 3) else uv_snow
            for loop in f.loops:
                loop[uv_layer].uv = uv

    bm.to_mesh(mesh)
    bm.free()

    mat = cu.get_shared_material()
    mesh.materials.append(mat)
    parts = [obj]

    if mtype == "tunnel_entry":
        parts.append(cu.add_box("ArchTop", size=(15.2, 4.0, 1.6), loc=(0, 15.0, 6.0), color="cyan_ice", bevel=0.25))
        for sx in (-7.0, 7.0):
            parts.append(cu.add_box("Wall", size=(1.6, 15.0, 5.6), loc=(sx, 22.5, 2.8), color="ice_blue", bevel=0.15))
        parts.append(cu.add_box("Roof", size=(15.4, 15.0, 1.2), loc=(0, 22.5, 5.9), color="ice_blue", bevel=0.15))
    elif mtype == "tunnel_exit":
        for sx in (-7.0, 7.0):
            parts.append(cu.add_box("Wall", size=(1.6, 15.0, 5.6), loc=(sx, 7.5, 2.8), color="ice_blue", bevel=0.15))
        parts.append(cu.add_box("Roof", size=(15.4, 15.0, 1.2), loc=(0, 7.5, 5.9), color="ice_blue", bevel=0.15))
        parts.append(cu.add_box("ArchExit", size=(15.2, 4.0, 1.6), loc=(0, 15.0, 6.0), color="cyan_ice", bevel=0.25))

    # Join WITHOUT shifting Y origin so segment always runs strictly from Y=0 to Y=30
    res = cu.join_objects(parts, name, ground_origin=False)
    return res


def main():
    print("=== Generating Collectibles & Track Modules ===")
    collectibles = [
        ("Col_Coin", "coin"),
        ("Col_BigCoin", "big_coin"),
        ("Col_MysteryGift", "mystery_gift"),
        ("Col_Star", "star"),
        ("Col_Gem", "gem"),
        ("Pow_Magnet", "pow_magnet"),
        ("Pow_Shield", "pow_shield"),
        ("Pow_Turbo", "pow_turbo"),
        ("Pow_DoubleScore", "pow_double"),
        ("Pow_AutoJump", "pow_autojump"),
        ("Pow_Giant", "pow_giant"),
        ("Pow_Ghost", "pow_ghost"),
    ]
    for cname, ctype in collectibles:
        cu.clear_scene()
        obj = build_collectible(cname, ctype)
        cu.export_fbx([obj], os.path.join(COL_DIR, f"{cname}.fbx"), max_tris=120, make_lod=False)

    tracks = [
        ("Track_Straight", "straight"),
        ("Track_CurveLeft", "curve_left"),
        ("Track_CurveRight", "curve_right"),
        ("Track_Bump", "bump"),
        ("Track_Dip", "dip"),
        ("Track_HalfPipe", "halfpipe"),
        ("Track_TunnelEntry", "tunnel_entry"),
        ("Track_TunnelExit", "tunnel_exit"),
    ]
    for tname, mtype in tracks:
        cu.clear_scene()
        obj = build_track_module(tname, mtype)
        cu.export_fbx([obj], os.path.join(TRACK_DIR, f"{tname}.fbx"), max_tris=1200, make_lod=False)

    # Control render
    cu.clear_scene()
    for i, (tname, mtype) in enumerate(tracks[:4]):
        o = build_track_module(tname, mtype)
        o.location = (0, i * 30.0, 0)
    cu.render_preview("preview_collectibles_track.png", cam_loc=(28, -22, 22), target=(0, 45, 0))


if __name__ == "__main__":
    main()
