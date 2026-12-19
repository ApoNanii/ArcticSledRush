import os
import math
import struct
import zlib
import bpy
import bmesh
from mathutils import Vector, Euler

PROJECT_ROOT = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush"
MODELS_ROOT = os.path.join(PROJECT_ROOT, "Unity", "Assets", "Models")
MATERIALS_ROOT = os.path.join(PROJECT_ROOT, "Unity", "Assets", "Materials")
RENDERS_ROOT = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Renders")
PALETTE_PATH = os.path.join(MATERIALS_ROOT, "palette_arctic.png")

# 8x8 color palette grid (64 swatches, 32x32 px each => 256x256 PNG)
PALETTE_COLORS = {
    "snow":          (244, 250, 255),  # #F4FAFF
    "ice_blue":      (142, 201, 255),  # #8EC9FF
    "cyan_ice":      (56,  182, 255),  # #38B6FF
    "deep_ice":      (32,  125, 215),  # #207DD7
    "pink":          (255, 79,  163),  # #FF4FA3
    "pine_green":    (47,  168, 90),   # #2FA85A
    "dark_pine":     (28,  118, 62),   # #1C763E
    "gift_red":      (229, 56,  59),   # #E5383B
    "coin_yellow":   (255, 210, 63),   # #FFD23F
    "gold":          (255, 188, 25),   # #FFBC19
    "penguin_navy":  (30,  43,  69),   # #1E2B45
    "orange":        (255, 140, 36),   # #FF8C24
    "white":         (255, 255, 255),  # #FFFFFF
    "light_gray":    (205, 218, 232),  # #CDDAE8
    "mid_gray":      (130, 148, 168),  # #8294A8
    "dark_gray":     (58,  68,  84),   # #3A4454
    "charcoal":      (34,  40,  52),   # #222834
    "wood_light":    (194, 134, 82),   # #C28652
    "wood_dark":     (128, 78,  42),   # #804E2A
    "mint":          (78,  226, 178),  # #4EE2B2
    "purple":        (158, 86,  255),  # #9E56FF
    "lavender":      (184, 156, 255),  # #B89CFF
    "sky_glass":     (168, 224, 255),  # #A8E0FF
    "asphalt":       (74,  86,  104),  # #4A5668
    "flame_red":     (255, 68,  42),   # #FF442A
    "pumpkin":       (245, 124, 24),   # #F57C18
    "lime":          (138, 226, 52),   # #8AE234
    "teal":          (36,  188, 196),  # #24BCC4
    "brown_rock":    (138, 132, 142),  # #8A848E
    "cream":         (255, 244, 224),  # #FFF4E0
    "rose_light":    (255, 166, 206),  # #FFA6CE
    "silver":        (216, 226, 238),  # #D8E2EE
}

COLOR_NAMES = list(PALETTE_COLORS.keys())


def _write_png(path, width, height, rgb_bytes):
    def chunk(tag, data):
        return (struct.pack("!I", len(data)) + tag + data +
                struct.pack("!I", zlib.crc32(tag + data) & 0xffffffff))
    raw = bytearray()
    stride = width * 3
    for y in range(height):
        raw.append(0)
        raw.extend(rgb_bytes[y * stride:(y + 1) * stride])
    ihdr = struct.pack("!IIBBBBB", width, height, 8, 2, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", ihdr)
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 6))
    png += chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


def ensure_palette_texture():
    if os.path.exists(PALETTE_PATH):
        return PALETTE_PATH
    grid = 8
    cell = 32
    size = grid * cell
    buf = bytearray(size * size * 3)
    for idx, name in enumerate(COLOR_NAMES):
        gx = idx % grid
        gy = idx // grid
        r, g, b = PALETTE_COLORS[name]
        for py in range(gy * cell, (gy + 1) * cell):
            for px in range(gx * cell, (gx + 1) * cell):
                o = (py * size + px) * 3
                buf[o] = r
                buf[o + 1] = g
                buf[o + 2] = b
    _write_png(PALETTE_PATH, size, size, buf)
    return PALETTE_PATH


def get_uv_for_color(color_name):
    idx = COLOR_NAMES.index(color_name) if color_name in PALETTE_COLORS else 0
    grid = 8
    gx = idx % grid
    gy = idx // grid
    u = (gx + 0.5) / grid
    # PNG top-left is row 0; Blender UV v=1 is top
    v = 1.0 - (gy + 0.5) / grid
    return (u, v)


def get_shared_material():
    ensure_palette_texture()
    mat_name = "ArcticPaletteMat"
    if mat_name in bpy.data.materials:
        return bpy.data.materials[mat_name]
    mat = bpy.data.materials.new(name=mat_name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.55
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.35
    tex = nt.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(PALETTE_PATH, check_existing=True)
    tex.image = img
    tex.interpolation = 'Closest'
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def set_uv_color(obj, color_name):
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv_layer = me.uv_layers.active.data
    u, v = get_uv_for_color(color_name)
    for loop in uv_layer:
        loop.uv = (u, v)
    mat = get_shared_material()
    if len(me.materials) == 0:
        me.materials.append(mat)
    else:
        me.materials[0] = mat


def shade_smooth(obj):
    if obj.type != 'MESH':
        return
    for p in obj.data.polygons:
        p.use_smooth = True


def add_box(name, size=(1, 1, 1), loc=(0, 0, 0), rot=(0, 0, 0), color="snow", bevel=0.05):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size) * 0.25),
                        segments=1, affect='EDGES', clamp_overlap=True)
        bm.to_mesh(obj.data)
        bm.free()
    set_uv_color(obj, color)
    return obj


def add_sphere(name, radius=0.5, loc=(0, 0, 0), scale=(1, 1, 1), color="snow", segs=12, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    shade_smooth(obj)
    set_uv_color(obj, color)
    return obj


def add_cylinder(name, radius=0.5, depth=1.0, loc=(0, 0, 0), rot=(0, 0, 0), color="snow", verts=12):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    shade_smooth(obj)
    set_uv_color(obj, color)
    return obj


def add_cone(name, radius1=0.6, radius2=0.05, depth=1.0, loc=(0, 0, 0), rot=(0, 0, 0), color="pine_green", verts=10):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=radius1, radius2=radius2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    shade_smooth(obj)
    set_uv_color(obj, color)
    return obj


def add_torus(name, major_r=0.7, minor_r=0.22, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), color="pink", maj_s=16, min_s=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major_r, minor_radius=minor_r,
                                     major_segments=maj_s, minor_segments=min_s,
                                     location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    shade_smooth(obj)
    set_uv_color(obj, color)
    return obj


def join_objects(objs, name, ground_origin=True):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    res = bpy.context.active_object
    res.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if ground_origin:
        verts = [v.co for v in res.data.vertices]
        if verts:
            min_z = min(v.z for v in verts)
            cx = 0.5 * (min(v.x for v in verts) + max(v.x for v in verts))
            cy = 0.5 * (min(v.y for v in verts) + max(v.y for v in verts))
            for v in res.data.vertices:
                v.co.x -= cx
                v.co.y -= cy
                v.co.z -= min_z
            res.data.update()
    return res


def count_tris(obj):
    if obj.type != 'MESH':
        return 0
    return sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)


def create_lod_copy(obj, ratio=0.45):
    lod = obj.copy()
    lod.data = obj.data.copy()
    lod.name = obj.name + "_LOD1"
    bpy.context.collection.objects.link(lod)
    mod = lod.modifiers.new(name="Decimate", type='DECIMATE')
    mod.ratio = ratio
    bpy.ops.object.select_all(action='DESELECT')
    lod.select_set(True)
    bpy.context.view_layer.objects.active = lod
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return lod


def export_fbx(objs, filepath, max_tris=None, make_lod=False):
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    export_list = list(objs)
    total_tris = sum(count_tris(o) for o in export_list if o.type == 'MESH')
    if max_tris is not None and total_tris > max_tris:
        # Auto-decimate slightly if over budget
        ratio = max(0.3, (max_tris * 0.92) / float(total_tris))
        for o in export_list:
            if o.type == 'MESH' and count_tris(o) > 40:
                mod = o.modifiers.new("BudgetDecimate", 'DECIMATE')
                mod.ratio = ratio
                bpy.ops.object.select_all(action='DESELECT')
                o.select_set(True)
                bpy.context.view_layer.objects.active = o
                bpy.ops.object.modifier_apply(modifier=mod.name)
        total_tris = sum(count_tris(o) for o in export_list if o.type == 'MESH')

    created_lods = []
    if make_lod:
        for o in list(export_list):
            if o.type == 'MESH' and count_tris(o) > 80:
                o.name = o.name + "_LOD0"
                lod = create_lod_copy(o, 0.45)
                export_list.append(lod)
                created_lods.append(lod)

    bpy.ops.object.select_all(action='DESELECT')
    for o in export_list:
        o.select_set(True)
    bpy.context.view_layer.objects.active = export_list[0]
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=any(o.type == 'ARMATURE' for o in export_list),
        bake_anim_use_all_actions=True,
        path_mode='RELATIVE',
    )
    for lod in created_lods:
        bpy.data.objects.remove(lod, do_unlink=True)
    print(f"[EXPORT] {os.path.basename(filepath)} -> {total_tris} tris (budget={max_tris})")
    return total_tris


def render_preview(out_name, cam_loc=(12, -16, 10), target=(0, 0, 1.5)):
    os.makedirs(RENDERS_ROOT, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = os.path.join(RENDERS_ROOT, out_name)
    scene.world = bpy.data.worlds.new("PreviewWorld")
    scene.world.color = (0.56, 0.79, 1.0)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = cam_loc
    direction = Vector(target) - Vector(cam_loc)
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj

    bpy.ops.render.render(write_still=True)
    print(f"[RENDER] Saved control render: {scene.render.filepath}")
