#!/usr/bin/env python3
"""Build stylized low-poly Egyptian delivery-game art assets in Blender.

Run:
  blender --background --python ArtSource/build_art.py
Exports FBX to Assets/Art/Models/, .blend sources to ArtSource/,
preview panels to /tmp/art_panels/ and stats to /tmp/art_stats.json.

Conventions: metres, origin at ground centre, front of vehicles and
shop facades face -Y (so Unity FBX import faces +Z with the export
settings used here). Wheels/handlebar are separate pivoted objects.
"""
import bpy
import json
import math
import os
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FBX_DIR = os.path.join(ROOT, "Assets", "Art", "Models")
TEX_DIR = os.path.join(ROOT, "Assets", "Art", "Textures")
BLEND_DIR = os.path.join(ROOT, "ArtSource")
PANEL_DIR = "/tmp/art_panels"
os.makedirs(FBX_DIR, exist_ok=True)
os.makedirs(PANEL_DIR, exist_ok=True)

D = math.radians
MATS = {}
CUR_ROOT = None


# ---------------------------------------------------------------- materials
def mat(name, rgb, rough=0.75, metal=0.0, alpha=1.0, emission=None, e_strength=1.0):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if alpha < 1.0:
        bsdf.inputs["Alpha"].default_value = alpha
        m.diffuse_color = (*rgb, alpha)
        try:
            m.surface_render_method = 'BLENDED'
        except Exception:
            pass
    if emission is not None:
        for key in ("Emission Color", "Emission"):
            if key in bsdf.inputs:
                bsdf.inputs[key].default_value = (*emission, 1.0)
                break
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = e_strength
    MATS[name] = m
    return m


def mat_tex(tex_file, rough=0.65):
    name = "TEX_" + os.path.splitext(tex_file)[0]
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = rough
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(TEX_DIR, tex_file))
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    MATS[name] = m
    return m


# palette (sRGB-ish values, saturated stylized)
ORANGE = lambda: mat("HeroOrange", (0.95, 0.42, 0.10), 0.55)
ORANGE_D = lambda: mat("OrangeDark", (0.80, 0.32, 0.07), 0.6)
NAVY = lambda: mat("HeroNavy", (0.07, 0.16, 0.34), 0.6)
BLACK = lambda: mat("NearBlack", (0.05, 0.05, 0.06), 0.85)
TYRE = lambda: mat("Tyre", (0.04, 0.04, 0.045), 0.95)
GREY = lambda: mat("Grey", (0.45, 0.47, 0.50), 0.7)
DARKGREY = lambda: mat("DarkGrey", (0.16, 0.17, 0.19), 0.8)
CHROME = lambda: mat("Chrome", (0.75, 0.78, 0.82), 0.32, metal=0.85)
STEEL = lambda: mat("Steel", (0.55, 0.58, 0.62), 0.45, metal=0.6)
WHITE = lambda: mat("White", (0.96, 0.96, 0.94), 0.6)
CREAM = lambda: mat("Cream", (0.96, 0.90, 0.76), 0.8)
GLASS = lambda: mat("Glass", (0.55, 0.72, 0.82), 0.08, metal=0.05, alpha=0.16)
GLASS_DARK = lambda: mat("GlassDark", (0.10, 0.18, 0.26), 0.18, metal=0.15)
RED = lambda: mat("Red", (0.78, 0.10, 0.10), 0.55)
LENS = lambda: mat("HeadlampLens", (1.0, 0.95, 0.78), 0.3,
                   emission=(1.0, 0.92, 0.65), e_strength=0.7)
TAIL = lambda: mat("TailLight", (0.85, 0.08, 0.08), 0.35,
                   emission=(0.9, 0.05, 0.05), e_strength=0.8)
AMBER = lambda: mat("Indicator", (1.0, 0.55, 0.08), 0.4,
                    emission=(1.0, 0.45, 0.05), e_strength=0.5)
SKIN = lambda: mat("Skin", (0.62, 0.42, 0.28), 0.7)
JEANS = lambda: mat("Jeans", (0.13, 0.20, 0.38), 0.85)
BROWN = lambda: mat("BrownLeather", (0.36, 0.20, 0.11), 0.8)
WOOD = lambda: mat("Wood", (0.55, 0.36, 0.20), 0.85)
CONCRETE = lambda: mat("Concrete", (0.72, 0.69, 0.63), 0.95)
SAND = lambda: mat("SandWall", (0.87, 0.74, 0.55), 0.9)


# ---------------------------------------------------------------- helpers
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()


def empty(name, loc=(0, 0, 0), parent=None):
    o = bpy.data.objects.new(name, None)
    o.empty_display_type = 'PLAIN_AXES'
    o.empty_display_size = 0.15
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    if parent is not None:
        set_parent(o, parent)
    return o


def set_parent(obj, parent):
    bpy.context.view_layer.update()
    obj.parent = parent
    obj.matrix_parent_inverse = parent.matrix_world.inverted()


def finish(obj, material=None, parent="root", smooth=False, bevel=0.0):
    if material is not None:
        obj.data.materials.append(material)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    if bevel > 0:
        mod = obj.modifiers.new("bev", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = 'ANGLE'
    if parent == "root":
        parent = CUR_ROOT
    if parent is not None:
        set_parent(obj, parent)
    return obj


def apply_scale(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)


def box(name, loc, dims, material, rot=(0, 0, 0), bevel=0.0, parent="root"):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = dims
    o.rotation_euler = tuple(D(a) for a in rot)
    apply_scale(o)
    return finish(o, material, parent, bevel=bevel)


def cyl(name, loc, radius, depth, material, rot=(0, 0, 0), verts=16, parent="root"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth,
                                        location=loc)
    o = bpy.context.active_object
    o.name = name
    o.rotation_euler = tuple(D(a) for a in rot)
    return finish(o, material, parent, smooth=True)


def sphere(name, loc, radii, material, rot=(0, 0, 0), parent="root", seg=20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(8, seg * 2 // 3),
                                         radius=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = radii
    o.rotation_euler = tuple(D(a) for a in rot)
    apply_scale(o)
    return finish(o, material, parent, smooth=True)


def cone(name, loc, r1, r2, depth, material, rot=(0, 0, 0), verts=12, parent="root"):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2,
                                    depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.rotation_euler = tuple(D(a) for a in rot)
    return finish(o, material, parent, smooth=True)


def torus(name, loc, major, minor, material, rot=(0, 0, 0), parent="root"):
    bpy.ops.mesh.primitive_torus_add(major_segments=24, minor_segments=10,
                                     major_radius=major, minor_radius=minor, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.rotation_euler = tuple(D(a) for a in rot)
    return finish(o, material, parent, smooth=True)


def tube(name, p1, p2, radius, material, verts=10, parent="root"):
    a, b = Vector(p1), Vector(p2)
    mid = (a + b) / 2
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius,
                                        depth=(b - a).length, location=mid)
    o = bpy.context.active_object
    o.name = name
    o.rotation_euler = Vector((0, 0, 1)).rotation_difference((b - a).normalized()).to_euler()
    return finish(o, material, parent, smooth=True)


def limb(name, p1, p2, radius, material, parent="root"):
    tube(name, p1, p2, radius, material, verts=12, parent=parent)
    sphere(name + "_j1", p1, (radius, radius, radius), material, parent=parent, seg=14)
    sphere(name + "_j2", p2, (radius, radius, radius), material, parent=parent, seg=14)


FACE_ROT = {  # plane normal direction -> euler degrees (texture upright, unmirrored)
    'ny': (90, 0, 0),      # facing -Y (front / shop facade)
    'py': (90, 0, 180),    # facing +Y (rear)
    'px': (90, 0, 90),     # facing +X (right side)
    'nx': (90, 0, -90),    # facing -X (left side)
}


def plane_tex(name, loc, size, tex_file, facing='ny', extra_rot_x=0.0, parent="root"):
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = (size[0], size[1], 1.0)
    rx, ry, rz = FACE_ROT[facing]
    o.rotation_euler = (D(rx + extra_rot_x), D(ry), D(rz))
    apply_scale(o)
    return finish(o, mat_tex(tex_file), parent)


def prism_yz(name, profile, width, material, bevel=0.0, parent="root", x_off=0.0):
    """Extrude a (y,z) side profile across X."""
    n = len(profile)
    verts = [(x_off - width / 2, y, z) for y, z in profile] + \
            [(x_off + width / 2, y, z) for y, z in profile]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return finish(o, material, parent, bevel=bevel)


def grid_mesh(name, rows, material, parent="root", solidify=0.0, smooth=True):
    """rows: list of lists of (x,y,z) points forming a quad grid."""
    verts = [p for row in rows for p in row]
    cols = len(rows[0])
    faces = []
    for r in range(len(rows) - 1):
        for c in range(cols - 1):
            a = r * cols + c
            faces.append((a, a + 1, a + 1 + cols, a + cols))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if solidify > 0:
        mod = o.modifiers.new("sol", 'SOLIDIFY')
        mod.thickness = solidify
    return finish(o, material, parent, smooth=smooth)


def make_wheel(name, center, radius, width, style='spoke', parent="root",
               hub_mat=None):
    """Wheel with pivot empty at the axle; axle along X."""
    if parent == "root":
        parent = CUR_ROOT
    pivot = empty(name, center, parent=parent)
    cx, cy, cz = center
    torus(name + "_Tyre", center, radius - width / 2, width / 2, TYRE(),
          rot=(0, 90, 0), parent=pivot)
    if style == 'spoke':
        torus(name + "_Rim", center, radius * 0.60, 0.020, STEEL(),
              rot=(0, 90, 0), parent=pivot)
        cyl(name + "_Hub", center, radius * 0.20, width + 0.03, hub_mat or DARKGREY(),
            rot=(0, 90, 0), verts=12, parent=pivot)
        for i in range(6):
            box(name + f"_Spoke{i}", center, (0.022, radius * 1.18, 0.035),
                STEEL(), rot=(i * 30, 0, 0), parent=pivot)
    else:  # disc (car/van)
        cyl(name + "_Rim", center, radius * 0.58, width + 0.012, STEEL(),
            rot=(0, 90, 0), verts=18, parent=pivot)
        cyl(name + "_Hubcap", (cx + (width / 2 + 0.005) * (1 if cx >= 0 else -1), cy, cz),
            radius * 0.30, 0.03, hub_mat or GREY(), rot=(0, 90, 0), verts=14, parent=pivot)
        for i in range(5):
            a = D(i * 72)
            cyl(name + f"_Hole{i}",
                (cx + (width / 2 + 0.002) * (1 if cx >= 0 else -1),
                 cy + radius * 0.42 * math.cos(a), cz + radius * 0.42 * math.sin(a)),
                radius * 0.11, 0.035, DARKGREY(), rot=(0, 90, 0), verts=10, parent=pivot)
    return pivot


def fender_arc(name, center, radius, width, material, a0, a1, parent="root", segs=6):
    """Curved mudguard over a wheel; angles deg from +Z toward -Y(front)/+Y."""
    cx, cy, cz = center
    for i in range(segs):
        a = D(a0 + (a1 - a0) * (i + 0.5) / segs)
        y = cy - radius * math.sin(a)
        z = cz + radius * math.cos(a)
        seg_len = radius * D(abs(a1 - a0)) / segs + 0.02
        box(f"{name}_{i}", (cx, y, z), (width, seg_len, 0.025), material,
            rot=(-math.degrees(a), 0, 0), parent=parent)


# ---------------------------------------------------------------- motorbike
def build_bike():
    global CUR_ROOT
    CUR_ROOT = empty("DeliveryMotorbike")
    root = CUR_ROOT

    make_wheel("RearWheel", (0, 0.62, 0.30), 0.30, 0.10, 'spoke')
    # steering assembly: pivot the controller rotates around Y
    bar = empty("Handlebar", (0, -0.46, 0.98), parent=root)
    make_wheel("FrontWheel", (0, -0.68, 0.32), 0.32, 0.09, 'spoke', parent=bar)
    for s in (-1, 1):
        tube(f"Fork{s}", (0.055 * s, -0.50, 0.94), (0.055 * s, -0.68, 0.32),
             0.024, CHROME(), parent=bar)
        tube(f"ForkCover{s}", (0.06 * s, -0.50, 0.94), (0.06 * s, -0.58, 0.66),
             0.038, ORANGE(), parent=bar)
        tube(f"BarBend{s}", (0.16 * s, -0.44, 1.05), (0.30 * s, -0.38, 1.06),
             0.016, CHROME(), parent=bar)
        tube(f"Grip{s}", (0.28 * s, -0.385, 1.06), (0.36 * s, -0.35, 1.06),
             0.024, BLACK(), parent=bar)
        tube(f"MirrorStem{s}", (0.24 * s, -0.40, 1.06), (0.33 * s, -0.42, 1.22),
             0.010, BLACK(), parent=bar)
        box(f"Mirror{s}", (0.34 * s, -0.42, 1.26), (0.15, 0.025, 0.10),
            NAVY(), bevel=0.02, parent=bar)
        box(f"MirrorGlass{s}", (0.34 * s, -0.405, 1.26), (0.13, 0.006, 0.08),
            GLASS_DARK(), parent=bar)
        sphere(f"FrontIndicator{s}", (0.17 * s, -0.55, 0.90), (0.035, 0.045, 0.035),
               AMBER(), parent=bar, seg=12)
    tube("BarCross", (-0.18, -0.44, 1.05), (0.18, -0.44, 1.05), 0.016, CHROME(), parent=bar)
    box("TripleClamp", (0, -0.47, 0.97), (0.20, 0.10, 0.07), DARKGREY(), parent=bar)
    box("Dash", (0, -0.47, 1.04), (0.16, 0.05, 0.09), BLACK(), rot=(-25, 0, 0),
        bevel=0.015, parent=bar)
    cyl("HeadlightBucket", (0, -0.56, 0.90), 0.090, 0.10, NAVY(), rot=(90, 0, 0),
        verts=18, parent=bar)
    cyl("HeadlightLens", (0, -0.615, 0.90), 0.080, 0.02, LENS(), rot=(90, 0, 0),
        verts=18, parent=bar)
    torus("HeadlightRim", (0, -0.615, 0.90), 0.082, 0.012, CHROME(), parent=bar)
    fender_arc("FrontFender", (0, -0.68, 0.32), 0.35, 0.14, ORANGE(), -50, 18, parent=bar)

    # body
    tube("FrameSpine", (0, -0.45, 0.95), (0, 0.10, 0.80), 0.035, NAVY())
    prism_yz("FuelTank", [(-0.50, 0.76), (-0.44, 0.90), (-0.10, 0.97), (0.16, 0.90),
                          (0.20, 0.78), (-0.08, 0.70), (-0.42, 0.69)], 0.30,
             ORANGE(), bevel=0.035)
    cyl("TankCap", (0, -0.18, 0.975), 0.035, 0.025, CHROME(), verts=12)
    for s in (-1, 1):
        box(f"TankStripe{s}", (0.152 * s, -0.16, 0.83), (0.012, 0.36, 0.042),
            NAVY(), rot=(4, 0, 0))
        box(f"SideCover{s}", (0.14 * s, 0.38, 0.70), (0.02, 0.52, 0.20),
            ORANGE(), rot=(4, 0, 0), bevel=0.02)
        tube(f"Shock{s}", (0.13 * s, 0.50, 0.80), (0.13 * s, 0.63, 0.36),
             0.030, RED())
        tube(f"Swingarm{s}", (0.07 * s, 0.10, 0.38), (0.07 * s, 0.62, 0.30),
             0.028, DARKGREY())
        box(f"FootPeg{s}", (0.24 * s, 0.02, 0.36), (0.16, 0.07, 0.035), BLACK())
        sphere(f"RearIndicator{s}", (0.16 * s, 0.84, 0.74), (0.032, 0.04, 0.032),
               AMBER(), seg=12)
    prism_yz("UnderSeat", [(0.02, 0.60), (0.70, 0.64), (0.74, 0.82), (0.08, 0.82)],
             0.26, NAVY(), bevel=0.03)
    box("Seat", (0, 0.36, 0.875), (0.30, 0.66, 0.11), BLACK(), rot=(3, 0, 0), bevel=0.045)
    box("Engine", (0, 0.02, 0.43), (0.28, 0.42, 0.32), DARKGREY(), bevel=0.06)
    for i in range(4):
        box(f"CylFin{i}", (0, -0.16 - i * 0.012, 0.52 + i * 0.055),
            (0.24, 0.20, 0.018), GREY(), rot=(-18, 0, 0))
    cyl("Crankcase", (0, 0.10, 0.36), 0.12, 0.32, STEEL(), rot=(0, 90, 0), verts=18)
    box("ChainCover", (-0.10, 0.38, 0.35), (0.035, 0.56, 0.11), BLACK(), bevel=0.02)
    tube("ExhaustPipe", (0.10, -0.20, 0.44), (0.17, 0.16, 0.31), 0.030, CHROME())
    cyl("Muffler", (0.18, 0.44, 0.34), 0.058, 0.50, CHROME(), rot=(90, 0, 0), verts=16)
    cyl("MufflerTip", (0.18, 0.70, 0.34), 0.042, 0.03, BLACK(), rot=(90, 0, 0), verts=14)
    fender_arc("RearFender", (0, 0.62, 0.30), 0.345, 0.16, BLACK(), -68, 18)
    box("TailLight", (0, 0.86, 0.76), (0.14, 0.05, 0.09), TAIL(), bevel=0.02)
    box("RearPlate", (0, 0.90, 0.60), (0.24, 0.02, 0.15), WHITE(), rot=(12, 0, 0))
    tube("SideStand", (-0.14, 0.10, 0.34), (-0.20, 0.34, 0.16), 0.018, DARKGREY())

    # delivery top box
    box("RearRack", (0, 0.70, 0.94), (0.46, 0.52, 0.035), DARKGREY())
    for s in (-1, 1):
        tube(f"RackLeg{s}", (0.18 * s, 0.52, 0.93), (0.15 * s, 0.58, 0.72),
             0.018, DARKGREY())
    box("DeliveryBox", (0, 0.70, 1.235), (0.56, 0.56, 0.52), ORANGE(), bevel=0.05)
    box("DeliveryBoxLid", (0, 0.70, 1.51), (0.59, 0.59, 0.09), NAVY(), bevel=0.035)
    plane_tex("BoxLogoR", (0.283, 0.70, 1.235), (0.50, 0.46), "delivery_box.png", 'px')
    plane_tex("BoxLogoL", (-0.283, 0.70, 1.235), (0.50, 0.46), "delivery_box.png", 'nx')
    plane_tex("BoxLogoBack", (0, 0.983, 1.235), (0.50, 0.46), "delivery_box.png", 'py')
    box("BoxLatch", (0, 0.415, 1.42), (0.10, 0.02, 0.12), STEEL())
    for s in (-1, 1):
        box(f"BoxReflector{s}", (0.20 * s, 0.985, 1.02), (0.09, 0.015, 0.05), TAIL())
    return root


# ---------------------------------------------------------------- rider
def helmet_shell(center, radii, material):
    cx, cy, cz = center
    rx, ry, rz = radii
    rows = []
    steps_phi, steps_theta = 7, 24
    for i in range(steps_phi + 1):
        row = []
        for j in range(steps_theta + 1):
            theta = 2 * math.pi * j / steps_theta  # 0=+X, pi/2=+Y(back), -pi/2=front
            frontness = -math.sin(theta)            # 1 at front (-Y)
            phi_max = D(102 - 26 * max(0.0, frontness) + 10 * max(0.0, -frontness))
            phi = phi_max * i / steps_phi
            row.append((cx + rx * math.sin(phi) * math.cos(theta),
                        cy + ry * math.sin(phi) * math.sin(theta),
                        cz + rz * math.cos(phi)))
        rows.append(row)
    grid_mesh("Helmet", rows, material, solidify=0.014)
    # tinted visor patch across the front
    rows = []
    for i in range(4):
        phi = D(66 + 28 * i / 3)
        row = []
        for j in range(13):
            theta = D(-90 - 58 + 116 * j / 12)
            row.append((cx + (rx + 0.008) * math.sin(phi) * math.cos(theta),
                        cy + (ry + 0.008) * math.sin(phi) * math.sin(theta),
                        cz + (rz + 0.008) * math.cos(phi)))
        rows.append(row)
    grid_mesh("Visor", rows, GLASS_DARK(), solidify=0.006)
    # centre stripe over the top
    for i in range(8):
        a = D(-63 + i * 18)
        box(f"HelmetStripe{i}", (cx, cy + (ry + 0.004) * math.sin(a),
                                 cz + (rz + 0.004) * math.cos(a)),
            (0.075, 0.118, 0.016), NAVY(), rot=(-math.degrees(a), 0, 0))


def build_rider():
    """Seated riding pose; origin matches the motorbike origin so the
    rider can be dropped straight onto DeliveryMotorbike."""
    global CUR_ROOT
    CUR_ROOT = empty("Rider")
    root = CUR_ROOT

    sphere("Pelvis", (0, 0.30, 0.99), (0.19, 0.165, 0.145), JEANS())
    sphere("Torso", (0, 0.17, 1.24), (0.215, 0.165, 0.30), ORANGE(), rot=(16, 0, 0))
    cyl("JacketHem", (0, 0.27, 1.02), 0.20, 0.10, NAVY(), rot=(10, 0, 0), verts=18)
    box("ChestStripe", (0, 0.015, 1.30), (0.30, 0.03, 0.065),
        mat("Reflective", (0.95, 0.85, 0.25), 0.4, emission=(0.9, 0.8, 0.2),
            e_strength=0.35), rot=(16, 0, 0))
    box("Zipper", (0, 0.005, 1.22), (0.035, 0.025, 0.42), NAVY(), rot=(16, 0, 0))
    box("BackPanel", (0, 0.345, 1.28), (0.28, 0.03, 0.34), NAVY(), rot=(16, 0, 0),
        bevel=0.02)
    plane_tex("BackLogo", (0, 0.368, 1.30), (0.24, 0.22), "delivery_box.png", 'py',
              extra_rot_x=-16)
    cyl("Collar", (0, 0.05, 1.47), 0.105, 0.09, NAVY(), rot=(14, 0, 0), verts=16)
    cyl("Neck", (0, 0.02, 1.50), 0.055, 0.12, SKIN(), verts=12)

    for s in (-1, 1):
        limb(f"UpperArm{s}", (0.21 * s, 0.10, 1.40), (0.345 * s, -0.09, 1.14),
             0.078, ORANGE())
        limb(f"Forearm{s}", (0.345 * s, -0.09, 1.14), (0.325 * s, -0.33, 1.07),
             0.062, ORANGE())
        sphere(f"Glove{s}", (0.325 * s, -0.36, 1.065), (0.062, 0.075, 0.062), NAVY(),
               seg=14)
        limb(f"Thigh{s}", (0.13 * s, 0.28, 0.97), (0.255 * s, -0.15, 0.73),
             0.098, JEANS())
        limb(f"Shin{s}", (0.255 * s, -0.15, 0.73), (0.255 * s, 0.00, 0.45),
             0.072, JEANS())
        box(f"Shoe{s}", (0.255 * s, -0.05, 0.415), (0.115, 0.28, 0.085), NAVY(),
            bevel=0.03)
        box(f"ShoeSole{s}", (0.255 * s, -0.05, 0.375), (0.12, 0.29, 0.035), WHITE(),
            bevel=0.015)

    sphere("Head", (0, -0.01, 1.60), (0.135, 0.145, 0.155), SKIN())
    sphere("Nose", (0, -0.15, 1.58), (0.028, 0.035, 0.04), SKIN(), seg=12)
    box("Mouth", (0, -0.132, 1.525), (0.055, 0.015, 0.014),
        mat("MouthDark", (0.35, 0.16, 0.12), 0.8))
    for s in (-1, 1):
        sphere(f"Ear{s}", (0.135 * s, -0.01, 1.60), (0.025, 0.035, 0.045), SKIN(),
               seg=10)
        tube(f"ChinStrap{s}", (0.145 * s, 0.0, 1.62), (0.05 * s, -0.09, 1.47),
             0.014, BLACK(), verts=8)
    helmet_shell((0, 0.025, 1.65), (0.172, 0.185, 0.175), ORANGE())
    return root


# ---------------------------------------------------------------- microbus
def build_microbus():
    global CUR_ROOT
    CUR_ROOT = empty("Microbus")
    root = CUR_ROOT
    body_white = mat("MicrobusWhite", (0.94, 0.94, 0.92), 0.45)
    stripe_blue = mat("MicrobusBlue", (0.05, 0.35, 0.75), 0.5)

    prism_yz("Body", [(-2.32, 0.34), (-2.36, 0.92), (-2.30, 1.10), (-1.88, 1.92),
                      (-1.70, 1.98), (2.18, 1.98), (2.34, 1.90), (2.34, 0.34)],
             1.84, body_white, bevel=0.045)
    box("LowerSkirt", (0, 0, 0.36), (1.80, 4.58, 0.26), DARKGREY(), bevel=0.03)
    box("Roof", (0, 0.22, 2.00), (1.76, 4.05, 0.10), body_white, bevel=0.05)
    box("RoofAC", (0, 0.55, 2.10), (0.92, 1.70, 0.13), mat("RoofPod", (0.85, 0.86, 0.84), 0.7),
        bevel=0.05)

    # glasshouse
    box("Windshield", (0, -2.085, 1.50), (1.60, 0.035, 0.92), GLASS_DARK(),
        rot=(-24, 0, 0), bevel=0.02)
    box("WindshieldPillar", (0, -2.10, 1.50), (0.05, 0.04, 0.92), body_white,
        rot=(-24, 0, 0))
    plane_tex("RouteBoard", (0, -2.17, 1.76), (0.98, 0.25), "microbus_route.png",
              'ny', extra_rot_x=-24)
    box("RearWindow", (0, 2.345, 1.48), (1.42, 0.03, 0.66), GLASS_DARK(), bevel=0.02)
    for s in (-1, 1):
        x = 0.928 * s
        # driver window + three passenger panes with pillars between
        box(f"DriverWindow{s}", (x, -1.74, 1.52), (0.025, 0.68, 0.62), GLASS_DARK(),
            bevel=0.02)
        for i, cy in enumerate((-0.85, 0.18, 1.21)):
            box(f"SideWindow{s}_{i}", (x, cy, 1.52), (0.025, 0.88, 0.62),
                GLASS_DARK(), bevel=0.02)
        box(f"RearSideWindow{s}", (x, 2.02, 1.52), (0.025, 0.52, 0.62),
            GLASS_DARK(), bevel=0.02)
        # Egyptian microbus livery: blue band + orange pinstripe
        box(f"Stripe{s}", (x, 0.05, 0.94), (0.02, 4.55, 0.24), stripe_blue)
        box(f"Pinstripe{s}", (x, 0.05, 0.775), (0.02, 4.55, 0.07), ORANGE())
        tube(f"MirrorArm{s}", (0.90 * s, -2.05, 1.62), (1.06 * s, -2.12, 1.60),
             0.018, BLACK())
        box(f"Mirror{s}", (1.08 * s, -2.12, 1.52), (0.06, 0.16, 0.30), BLACK(),
            bevel=0.02)
        box(f"DoorHandle{s}", (0.935 * s, -1.28, 1.08), (0.02, 0.16, 0.035), DARKGREY())
        # wheel-arch shadow discs behind the wheels
        for wy in (-1.52, 1.52):
            cyl(f"Arch{s}_{wy}", (0.90 * s, wy, 0.40), 0.40, 0.06, BLACK(),
                rot=(0, 90, 0), verts=20)
    # sliding door outline (right side)
    for (loc, dims) in [((0.932, 0.72, 1.06), (0.015, 1.02, 0.03)),
                        ((0.932, 0.72, 0.42), (0.015, 1.02, 0.03)),
                        ((0.932, 0.22, 0.74), (0.015, 0.03, 0.66)),
                        ((0.932, 1.22, 0.74), (0.015, 0.03, 0.66)),
                        ((0.932, 0.55, 1.13), (0.015, 1.50, 0.025))]:
        box("SlidingDoorLine", loc, dims, GREY())
    box("SlidingHandle", (0.94, 0.30, 1.02), (0.025, 0.05, 0.16), DARKGREY())
    cyl("FuelFlap", (-0.935, 1.55, 0.95), 0.09, 0.02, GREY(), rot=(0, 90, 0), verts=16)

    # face
    box("Grille", (0, -2.375, 0.74), (1.05, 0.04, 0.26), DARKGREY(), bevel=0.02)
    for i in range(3):
        box(f"GrilleSlat{i}", (0, -2.40, 0.66 + i * 0.08), (0.95, 0.015, 0.03), CHROME())
    box("FrontStripe", (0, -2.365, 0.94), (1.80, 0.03, 0.24), stripe_blue)
    for s in (-1, 1):
        box(f"Headlight{s}", (0.63 * s, -2.38, 0.94), (0.42, 0.05, 0.20), LENS(),
            bevel=0.03)
        box(f"FrontIndicator{s}", (0.86 * s, -2.37, 0.94), (0.10, 0.05, 0.20), AMBER(),
            bevel=0.02)
        box(f"TailLight{s}", (0.80 * s, 2.36, 0.95), (0.16, 0.04, 0.48), TAIL(),
            bevel=0.02)
        box(f"RearIndicator{s}", (0.80 * s, 2.36, 1.26), (0.16, 0.04, 0.12), AMBER())
    box("FrontBumper", (0, -2.40, 0.42), (1.88, 0.14, 0.24), GREY(), bevel=0.04)
    box("RearBumper", (0, 2.40, 0.42), (1.88, 0.14, 0.24), GREY(), bevel=0.04)
    box("FrontPlate", (0, -2.478, 0.42), (0.46, 0.015, 0.14), WHITE())
    box("FrontPlateStripe", (-0.16, -2.488, 0.42), (0.12, 0.008, 0.14), stripe_blue)
    box("RearPlate", (0, 2.478, 0.60), (0.46, 0.015, 0.14), WHITE())
    tube("Exhaust", (0.55, 2.20, 0.22), (0.55, 2.48, 0.20), 0.035, STEEL())
    box("SideStep", (0.98, -1.55, 0.30), (0.22, 0.70, 0.06), DARKGREY())

    for sx, sy, nm in ((-1, -1, "Wheel_FL"), (1, -1, "Wheel_FR"),
                       (-1, 1, "Wheel_RL"), (1, 1, "Wheel_RR")):
        make_wheel(nm, (0.80 * sx, 1.52 * sy, 0.36), 0.36, 0.23, 'disc')
    return root


# ---------------------------------------------------------------- tuk-tuk
def build_tuktuk():
    global CUR_ROOT
    CUR_ROOT = empty("TukTuk")
    root = CUR_ROOT
    yellow = mat("TukYellow", (0.98, 0.72, 0.08), 0.5)
    teal = mat("TukTeal", (0.02, 0.52, 0.48), 0.55)
    canopy_mat = mat("CanopyBlack", (0.08, 0.08, 0.10), 0.9)

    make_wheel("FrontWheel", (0, -0.98, 0.27), 0.27, 0.09, 'spoke')
    for s in (-1, 1):
        make_wheel("Wheel_R" + ("L" if s < 0 else "R"), (0.56 * s, 0.88, 0.28),
                   0.28, 0.12, 'disc')
        tube(f"Fork{s}", (0.05 * s, -0.80, 0.86), (0.05 * s, -0.98, 0.27),
             0.022, CHROME())
        tube(f"CanopyPostF{s}", (0.60 * s, -0.62, 0.95), (0.62 * s, -0.66, 1.72),
             0.022, BLACK())
        tube(f"CanopyPostR{s}", (0.60 * s, 1.18, 0.95), (0.62 * s, 1.22, 1.72),
             0.022, BLACK())
        tube(f"MirrorStem{s}", (0.24 * s, -0.60, 1.10), (0.36 * s, -0.64, 1.30),
             0.010, BLACK())
        box(f"Mirror{s}", (0.38 * s, -0.64, 1.34), (0.14, 0.025, 0.10), BLACK(),
            bevel=0.02)
        sphere(f"Indicator{s}", (0.30 * s, -1.02, 0.82), (0.04, 0.04, 0.04), AMBER(),
               seg=12)
        box(f"TailLight{s}", (0.46 * s, 1.355, 0.72), (0.14, 0.03, 0.10), TAIL(),
            bevel=0.02)
        box(f"SideStripe{s}", (0.63 * s, 0.72, 0.82), (0.02, 1.15, 0.12), yellow)

    # front cowl + apron
    sphere("FrontCowl", (0, -0.86, 0.72), (0.30, 0.24, 0.37), yellow)
    box("Apron", (0, -0.78, 0.38), (0.46, 0.28, 0.40), yellow, bevel=0.09)
    cyl("HeadlightBucket", (0, -1.09, 0.87), 0.105, 0.09, CHROME(), rot=(90, 0, 0),
        verts=18)
    cyl("HeadlightLens", (0, -1.145, 0.87), 0.092, 0.025, LENS(), rot=(90, 0, 0), verts=18)
    box("CowlStripe", (0, -1.045, 0.62), (0.32, 0.03, 0.09), teal, rot=(14, 0, 0))
    fender_arc("FrontFender", (0, -0.98, 0.27), 0.31, 0.15, yellow, -46, 16)
    box("FrontPlate", (0, -1.06, 0.42), (0.30, 0.02, 0.11), WHITE(), rot=(10, 0, 0))

    # cockpit
    box("Floor", (0, 0.02, 0.34), (1.00, 1.55, 0.08), DARKGREY(), bevel=0.02)
    tube("SteerColumn", (0, -0.78, 0.88), (0, -0.60, 1.08), 0.028, DARKGREY())
    tube("Handlebar", (-0.27, -0.58, 1.10), (0.27, -0.58, 1.10), 0.017, CHROME())
    for s in (-1, 1):
        tube(f"Grip{s}", (0.24 * s, -0.58, 1.10), (0.33 * s, -0.55, 1.10),
             0.024, BLACK())
    box("DashPod", (0, -0.66, 1.06), (0.22, 0.10, 0.12), BLACK(), rot=(-20, 0, 0),
        bevel=0.03)
    box("DriverSaddle", (0, -0.22, 0.80), (0.44, 0.42, 0.13), BROWN(), bevel=0.05)
    box("SaddleBase", (0, -0.22, 0.62), (0.40, 0.38, 0.26), teal, bevel=0.04)
    # windshield with frame
    box("Windshield", (0, -0.72, 1.38), (0.82, 0.025, 0.64), GLASS(), rot=(-13, 0, 0))
    for s in (-1, 1):
        tube(f"ScreenFrame{s}", (0.42 * s, -0.65, 1.08), (0.42 * s, -0.80, 1.70),
             0.020, BLACK())
    tube("ScreenTop", (-0.42, -0.80, 1.70), (0.42, -0.80, 1.70), 0.020, BLACK())
    tube("ScreenBottom", (-0.42, -0.65, 1.08), (0.42, -0.65, 1.08), 0.020, BLACK())

    # rear body + bench
    box("RearBody", (0, 0.74, 0.62), (1.24, 1.22, 0.62), teal, bevel=0.09)
    box("BenchSeat", (0, 0.80, 0.99), (1.06, 0.48, 0.14), BROWN(), bevel=0.05)
    box("BenchBack", (0, 1.10, 1.24), (1.06, 0.13, 0.46), BROWN(), rot=(-8, 0, 0),
        bevel=0.05)
    plane_tex("RearSign", (0, 1.358, 0.66), (0.78, 0.39), "tuktuk_rear.png", 'py')
    box("RearPlate", (0, 1.36, 0.36), (0.32, 0.02, 0.12), WHITE())
    tube("Exhaust", (0.34, 1.05, 0.24), (0.38, 1.42, 0.22), 0.032, STEEL())

    # canopy: curved sheet across X, extruded along Y
    rows = []
    for iy in range(5):
        y = -0.74 + 2.04 * iy / 4
        row = []
        for ix in range(11):
            t = ix / 10
            x = -0.68 + 1.36 * t
            z = 1.70 + 0.19 * math.sin(math.pi * t)
            row.append((x, y, z))
        rows.append(row)
    grid_mesh("Canopy", rows, canopy_mat, solidify=0.035)
    box("CanopyValance", (0, -0.76, 1.66), (1.30, 0.03, 0.14), yellow)
    # shaabi tassels along canopy sides and rear
    tassel_cols = [(0.85, 0.15, 0.15), (0.98, 0.72, 0.08), (0.02, 0.52, 0.48),
                   (0.95, 0.42, 0.10)]
    k = 0
    for s in (-1, 1):
        for i in range(7):
            cone(f"Tassel{k}", (0.67 * s, -0.60 + i * 0.30, 1.63), 0.035, 0.0, 0.11,
                 mat(f"Tassel{k % 4}", tassel_cols[k % 4], 0.8), rot=(180, 0, 0),
                 verts=8)
            k += 1
    for i in range(7):
        cone(f"Tassel{k}", (-0.54 + i * 0.18, 1.29, 1.66), 0.035, 0.0, 0.11,
             mat(f"Tassel{k % 4}", tassel_cols[k % 4], 0.8), rot=(180, 0, 0), verts=8)
        k += 1
    return root


# ---------------------------------------------------------------- shopfronts
def chair(name, loc, rot_z, seat_mat):
    """Simple plastic cafe chair, facing -Y before rot_z."""
    x, y, z = loc
    c, s = math.cos(D(rot_z)), math.sin(D(rot_z))

    def lp(dx, dy):
        return (x + dx * c - dy * s, y + dx * s + dy * c)

    px, py = lp(0, 0)
    box(name + "Seat", (px, py, z + 0.45), (0.42, 0.40, 0.05), seat_mat,
        rot=(0, 0, rot_z), bevel=0.02)
    px, py = lp(0, 0.20)
    box(name + "Back", (px, py, z + 0.68), (0.42, 0.05, 0.40), seat_mat,
        rot=(-8, 0, rot_z), bevel=0.02)
    for dx in (-0.18, 0.18):
        for dy in (-0.17, 0.17):
            px, py = lp(dx, dy)
            cyl(name + "Leg", (px, py, z + 0.22), 0.022, 0.45, seat_mat, verts=8)


def shop_shell(name, facade_mat, accent_mat, sign_tex, awning_a, awning_b,
               slab_depth=1.15):
    """Common 4.0 m wide shopfront module. Facade front at y=0, interior
    cavity behind glass to y=0.9, sign band on top. Origin ground centre
    of the facade line."""
    global CUR_ROOT
    CUR_ROOT = empty(name)
    root = CUR_ROOT

    box("Sidewalk", (0, -slab_depth / 2 + 0.05, 0.04), (4.0, slab_depth, 0.08),
        CONCRETE())
    box("CurbStripe", (0, -slab_depth + 0.02, 0.085), (4.0, 0.07, 0.012),
        mat("CurbPaint", (0.95, 0.75, 0.15), 0.8))
    # facade: pillars + header + parapet (storefront opening x -1.6..1.6)
    for s in (-1, 1):
        box(f"Pillar{s}", (1.80 * s, 0.18, 1.80), (0.40, 0.36, 3.60), facade_mat,
            bevel=0.02)
        box(f"PillarTrim{s}", (1.80 * s, -0.015, 0.38), (0.44, 0.05, 0.60),
            accent_mat)
    box("Header", (0, 0.18, 3.02), (4.0, 0.36, 1.16), facade_mat)
    box("Parapet", (0, 0.22, 3.66), (4.06, 0.48, 0.14), accent_mat, bevel=0.02)
    box("Cornice", (0, -0.02, 2.50), (4.02, 0.10, 0.10), accent_mat)
    # interior cavity
    box("InteriorFloor", (0, 0.48, 0.03), (3.6, 0.96, 0.06),
        mat("ShopFloor", (0.80, 0.72, 0.60), 0.9))
    box("BackWall", (0, 0.92, 1.55), (3.6, 0.08, 3.10),
        mat("InteriorWall", (0.94, 0.88, 0.74), 0.9))
    for s in (-1, 1):
        box(f"InteriorSide{s}", (1.78 * s, 0.48, 1.55), (0.06, 0.92, 3.10),
            mat("InteriorWall", (0.94, 0.88, 0.74), 0.9))
    box("InteriorCeiling", (0, 0.48, 2.52), (3.6, 0.96, 0.08), CREAM())
    box("WarmGlow", (0, 0.86, 2.30), (3.2, 0.03, 0.30),
        mat("WarmLight", (1.0, 0.85, 0.55), 0.6, emission=(1.0, 0.80, 0.45),
            e_strength=2.4))

    # sign band + Arabic texture
    box("SignBand", (0, -0.10, 3.05), (3.92, 0.20, 0.98), accent_mat, bevel=0.03)
    plane_tex("Sign", (0, -0.205, 3.05), (3.82, 0.92), sign_tex, 'ny')
    for s in (-1, 1):
        sphere(f"SignLamp{s}", (1.55 * s, -0.30, 3.62), (0.05, 0.05, 0.05),
               mat("Bulb", (1.0, 0.88, 0.60), 0.4, emission=(1.0, 0.82, 0.45),
                   e_strength=1.6), seg=10)
        tube(f"SignLampArm{s}", (1.55 * s, -0.05, 3.66), (1.55 * s, -0.30, 3.64),
             0.014, BLACK())

    # striped awning
    for i in range(8):
        x = -1.75 + i * 0.50
        box(f"Awning{i}", (x, -0.46, 2.34), (0.50, 1.00, 0.035),
            awning_a if i % 2 == 0 else awning_b, rot=(19, 0, 0))
    box("AwningValance", (0, -0.93, 2.12), (4.0, 0.03, 0.16), awning_a)
    for s in (-1, 1):
        tube(f"AwningRod{s}", (1.90 * s, -0.02, 2.05), (1.90 * s, -0.90, 2.18),
             0.014, STEEL())

    # glass storefront with mullions; door in the right-hand bay
    frame = DARKGREY()
    box("GlassTop", (0, 0.0, 2.46), (3.24, 0.06, 0.09), frame)
    box("GlassBottom", (-0.40, 0.0, 0.14), (2.44, 0.06, 0.28), frame)
    for i, x in enumerate((-1.60, -0.80, 0.0, 0.80, 1.60)):
        box(f"Mullion{i}", (x, 0.0, 1.30), (0.07, 0.06, 2.36), frame)
    for i, cx in enumerate((-1.20, -0.40, 0.40)):
        box(f"GlassPane{i}", (cx, 0.01, 1.36), (0.74, 0.02, 2.10), GLASS())
    # door (x 0.84..1.56)
    box("DoorGlass", (1.20, 0.01, 1.42), (0.66, 0.02, 1.86), GLASS())
    box("DoorKick", (1.20, 0.0, 0.24), (0.72, 0.05, 0.48), accent_mat)
    box("DoorTop", (1.20, 0.0, 2.40), (0.72, 0.05, 0.12), frame)
    tube("DoorHandle", (0.92, -0.06, 0.85), (0.92, -0.06, 1.25), 0.018, CHROME())
    box("Step", (1.20, -0.28, 0.05), (0.95, 0.55, 0.10), CONCRETE())
    return root


def ac_unit(x, y, z, pipe=True):
    box("ACUnit", (x, y, z), (0.78, 0.26, 0.58),
        mat("ACWhite", (0.88, 0.88, 0.85), 0.7), bevel=0.03)
    cyl("ACFan", (x, y - 0.14, z), 0.20, 0.02, DARKGREY(), rot=(90, 0, 0), verts=20)
    for i in range(3):
        box(f"ACGrille{i}", (x, y - 0.155, z - 0.14 + i * 0.14), (0.44, 0.01, 0.03),
            GREY())
    if pipe:
        tube("ACPipe", (x + 0.30, y + 0.05, z - 0.29), (x + 0.30, y + 0.10, 0.4),
             0.022, GREY())


def build_koshary():
    red = mat("KosharyRed", (0.72, 0.12, 0.13), 0.6)
    root = shop_shell("Shop_Koshary", SAND(), red, "sign_koshary.png",
                      red, CREAM())
    # interior: tiled counter, big steel pots, menu, jar shelf
    box("Counter", (-0.35, 0.52, 0.56), (2.55, 0.55, 1.06), CREAM(), bevel=0.02)
    box("CounterFront", (-0.35, 0.235, 0.56), (2.55, 0.03, 0.92),
        mat("TileTeal", (0.10, 0.55, 0.55), 0.35))
    box("CounterTop", (-0.35, 0.52, 1.12), (2.65, 0.62, 0.06), STEEL())
    for i, x in enumerate((-1.25, -0.55, 0.15)):
        cyl(f"Pot{i}", (x, 0.52, 1.32), 0.24, 0.34, STEEL(), verts=18)
        cyl(f"PotLid{i}", (x, 0.52, 1.52), 0.25, 0.05, CHROME(), verts=18)
        sphere(f"PotKnob{i}", (x, 0.52, 1.57), (0.045, 0.045, 0.04), BLACK(), seg=10)
    cyl("SaucePot", (0.72, 0.52, 1.27), 0.15, 0.24,
        mat("SauceRed", (0.75, 0.15, 0.08), 0.5), verts=14)
    plane_tex("MenuBoard", (-1.05, 0.87, 1.85), (0.78, 0.98), "menu_koshary.png", 'ny')
    box("Shelf", (0.75, 0.80, 1.95), (1.55, 0.16, 0.05), WOOD())
    jar_cols = [(0.85, 0.55, 0.10), (0.75, 0.15, 0.08), (0.95, 0.80, 0.30),
                (0.45, 0.30, 0.12), (0.85, 0.55, 0.10), (0.75, 0.15, 0.08)]
    for i, col in enumerate(jar_cols):
        cyl(f"Jar{i}", (0.18 + i * 0.23, 0.80, 2.10), 0.075, 0.24,
            mat(f"JarCol{i}", col, 0.4), verts=12)
    for i, x in enumerate((-1.1, 0.0, 1.1)):
        tube(f"LampCord{i}", (x, 0.45, 2.48), (x, 0.45, 2.22), 0.008, BLACK())
        cone(f"LampShade{i}", (x, 0.45, 2.16), 0.13, 0.04, 0.12, red, verts=14)
        sphere(f"LampBulb{i}", (x, 0.45, 2.10), (0.04, 0.04, 0.04),
               mat("Bulb", (1.0, 0.88, 0.60), 0.4, emission=(1.0, 0.82, 0.45),
                   e_strength=1.6), seg=10)
    # outside: crates, gas cylinder, A-board, stools
    crate = mat("CrateBlue", (0.10, 0.35, 0.75), 0.8)
    for i, (x, z, r) in enumerate(((-1.72, 0.24, 4), (-1.70, 0.56, -5),
                                   (-1.74, 0.88, 2))):
        box(f"Crate{i}", (x, -0.55, z), (0.48, 0.38, 0.32), crate, rot=(0, 0, r),
            bevel=0.02)
    cyl("GasCylinder", (1.78, -0.48, 0.42), 0.17, 0.68,
        mat("GasOrange", (0.90, 0.45, 0.10), 0.55), verts=16)
    cyl("GasValve", (1.78, -0.48, 0.82), 0.05, 0.12, STEEL(), verts=10)
    box("ABoard", (-0.95, -0.95, 0.42), (0.62, 0.04, 0.84), WOOD(), rot=(-14, 0, 0))
    plane_tex("ABoardMenu", (-0.985, -0.985, 0.43), (0.54, 0.72),
              "menu_koshary.png", 'ny', extra_rot_x=-14)
    for i, x in enumerate((-0.15, 0.45)):
        cyl(f"Stool{i}", (x, -0.78, 0.46), 0.19, 0.06, red, verts=14)
        cyl(f"StoolLeg{i}", (x, -0.78, 0.22), 0.035, 0.44, DARKGREY(), verts=8)
    ac_unit(-1.45, 0.38, 4.02, pipe=False)
    return root


def build_ahwa():
    green = mat("AhwaGreen", (0.05, 0.38, 0.30), 0.6)
    root = shop_shell("Shop_Ahwa", mat("AhwaWall", (0.82, 0.70, 0.50), 0.9),
                      green, "sign_ahwa.png", green,
                      mat("AwningCream", (0.94, 0.88, 0.70), 0.85), slab_depth=1.95)
    # interior: TV, tea counter, cup shelf
    box("TV", (-0.85, 0.84, 2.00), (1.05, 0.06, 0.62), BLACK(), bevel=0.02)
    box("TVScreen", (-0.85, 0.805, 2.00), (0.95, 0.015, 0.52),
        mat("TVGlow", (0.25, 0.55, 0.85), 0.4, emission=(0.20, 0.50, 0.90),
            e_strength=1.1))
    box("TeaCounter", (0.85, 0.60, 0.52), (1.35, 0.50, 1.0), WOOD(), bevel=0.02)
    cyl("Teapot", (0.60, 0.58, 1.14), 0.11, 0.20, STEEL(), verts=14)
    cyl("Kettle", (1.05, 0.58, 1.12), 0.09, 0.16, CHROME(), verts=14)
    box("CupShelf", (0.85, 0.82, 1.85), (1.30, 0.14, 0.04), WOOD())
    for i in range(6):
        cyl(f"Cup{i}", (0.35 + i * 0.20, 0.82, 1.94), 0.045, 0.11, WHITE(), verts=10)
    plane_tex("Poster", (1.80, -0.045, 1.55), (0.34, 0.43), "poster_ahwa.png", 'ny')
    # string lights under the awning
    bulb = mat("Bulb", (1.0, 0.88, 0.60), 0.4, emission=(1.0, 0.82, 0.45),
               e_strength=1.6)
    pts = []
    for i in range(13):
        x = -1.85 + i * (3.70 / 12)
        z = 2.06 - 0.10 * math.sin(math.pi * (i % 4) / 4)
        pts.append((x, -0.97, z))
        sphere(f"StringBulb{i}", (x, -0.97, z - 0.055), (0.032, 0.032, 0.042),
               bulb, seg=8)
    for i in range(len(pts) - 1):
        tube(f"StringWire{i}", pts[i], pts[i + 1], 0.006, BLACK(), verts=6)
    # pavement tables, chairs, shisha
    plastic = mat("ChairBlue", (0.12, 0.38, 0.80), 0.7)
    for ti, (tx, ty) in enumerate(((-1.05, -1.42), (0.85, -1.48))):
        cyl(f"TableTop{ti}", (tx, ty, 0.72), 0.36, 0.045,
            mat("TableTop", (0.92, 0.90, 0.85), 0.5), verts=20)
        cyl(f"TableLeg{ti}", (tx, ty, 0.37), 0.035, 0.68, DARKGREY(), verts=10)
        cyl(f"TableBase{ti}", (tx, ty, 0.10), 0.20, 0.04, DARKGREY(), verts=16)
        chair(f"Chair{ti}a", (tx - 0.62, ty + 0.05, 0.08), 90, plastic)
        chair(f"Chair{ti}b", (tx + 0.62, ty - 0.05, 0.08), -90, plastic)
        chair(f"Chair{ti}c", (tx + 0.05, ty - 0.66, 0.08), 180, plastic)
        # tea glasses on the table
        for gi, (gx, gy) in enumerate(((-0.15, 0.10), (0.16, -0.08))):
            cyl(f"TeaGlass{ti}_{gi}", (tx + gx, ty + gy, 0.80), 0.035, 0.11,
                mat("Tea", (0.55, 0.25, 0.05), 0.3), verts=10)
    # shisha beside first table
    sx, sy = 1.58, -1.02
    sphere("ShishaBase", (sx, sy, 0.22), (0.11, 0.11, 0.16),
           mat("ShishaGlass", (0.15, 0.45, 0.70), 0.25, alpha=0.75))
    tube("ShishaStem", (sx, sy, 0.34), (sx, sy, 0.78), 0.018, CHROME())
    cyl("ShishaTray", (sx, sy, 0.72), 0.11, 0.015, STEEL(), verts=16)
    cone("ShishaBowl", (sx, sy, 0.84), 0.045, 0.02, 0.09, BROWN(), verts=12)
    tube("ShishaHose1", (sx, sy, 0.55), (sx + 0.30, sy - 0.18, 0.38), 0.016, RED())
    tube("ShishaHose2", (sx + 0.30, sy - 0.18, 0.38), (sx + 0.42, sy - 0.30, 0.62),
         0.016, RED())
    ac_unit(1.45, 0.38, 4.02, pipe=False)
    return root


def build_pharmacy():
    green = mat("PharmacyGreen", (0.05, 0.58, 0.32), 0.55)
    root = shop_shell("Shop_Pharmacy", mat("PharmacyWall", (0.93, 0.94, 0.92), 0.7),
                      green, "sign_pharmacy.png", green, WHITE())
    # interior: stocked shelves + counter
    box("ShelfUnit", (-0.45, 0.78, 1.35), (2.30, 0.18, 2.30), WHITE(), bevel=0.02)
    box_cols = [(0.85, 0.25, 0.20), (0.15, 0.45, 0.85), (0.95, 0.70, 0.15),
                (0.20, 0.70, 0.40), (0.90, 0.90, 0.88), (0.65, 0.30, 0.75)]
    k = 0
    for lvl in range(4):
        z = 0.62 + lvl * 0.52
        box(f"ShelfBoard{lvl}", (-0.45, 0.66, z - 0.16), (2.20, 0.30, 0.04),
            mat("ShelfGrey", (0.82, 0.84, 0.82), 0.7))
        for i in range(9):
            h = 0.26 + 0.05 * ((i + lvl) % 3)
            box(f"MedBox{k}", (-1.42 + i * 0.24, 0.66, z + h / 2 - 0.14),
                (0.17, 0.16, h), mat(f"MedCol{k % 6}", box_cols[k % 6], 0.65),
                bevel=0.008)
            k += 1
    box("Counter", (0.95, 0.55, 0.55), (1.15, 0.50, 1.02), WHITE(), bevel=0.02)
    box("CounterStripe", (0.95, 0.29, 0.78), (1.15, 0.02, 0.22), green)
    box("CounterTop", (0.95, 0.55, 1.09), (1.22, 0.56, 0.05),
        mat("ShelfGrey", (0.82, 0.84, 0.82), 0.7))
    plane_tex("Poster", (-1.80, -0.045, 1.55), (0.34, 0.43),
              "poster_pharmacy.png", 'ny')
    # projecting cross sign, readable from both sides of the street
    box("CrossSignBoard", (1.86, -0.52, 2.92), (0.07, 0.72, 0.72), WHITE(),
        bevel=0.03)
    for s in (-1, 1):
        box(f"CrossV{s}", (1.86 + 0.045 * s, -0.52, 2.92), (0.02, 0.20, 0.52),
            mat("CrossGlow", (0.05, 0.65, 0.35), 0.4, emission=(0.05, 0.70, 0.35),
                e_strength=0.9))
        box(f"CrossH{s}", (1.86 + 0.045 * s, -0.52, 2.92), (0.02, 0.52, 0.20),
            mat("CrossGlow", (0.05, 0.65, 0.35), 0.4, emission=(0.05, 0.70, 0.35),
                e_strength=0.9))
    tube("CrossSignArm", (1.86, -0.05, 3.20), (1.86, -0.52, 3.20), 0.018, DARKGREY())
    # plant pots + ramp
    for i, x in enumerate((-1.70, 1.70)):
        cyl(f"PlantPot{i}", (x, -0.62, 0.24), 0.20, 0.34,
            mat("Terracotta", (0.72, 0.35, 0.20), 0.85), verts=14)
        sphere(f"Plant{i}", (x, -0.62, 0.56), (0.23, 0.23, 0.21),
               mat("PlantGreen", (0.16, 0.48, 0.22), 0.9), seg=12)
        sphere(f"PlantTop{i}", (x + 0.08, -0.58, 0.72), (0.15, 0.15, 0.14),
               mat("PlantGreen2", (0.22, 0.56, 0.26), 0.9), seg=10)
    box("Ramp", (1.20, -0.72, 0.065), (0.95, 0.45, 0.05), CONCRETE(), rot=(7, 0, 0))
    ac_unit(-1.45, 0.38, 4.02, pipe=False)
    return root


# ---------------------------------------------------------------- export/render
def descendants(root):
    out = [root]
    for c in root.children:
        out.extend(descendants(c))
    return out


def model_stats(root):
    dg = bpy.context.evaluated_depsgraph_get()
    tris = 0
    meshes = 0
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for o in descendants(root):
        if o.type != 'MESH':
            continue
        meshes += 1
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        tris += len(me.loop_triangles)
        ev.to_mesh_clear()
        for corner in o.bound_box:
            w = o.matrix_world @ Vector(corner)
            mins = Vector(map(min, mins, w))
            maxs = Vector(map(max, maxs, w))
    return {"objects": len(descendants(root)), "meshes": meshes, "triangles": tris,
            "dims_m": [round(maxs[i] - mins[i], 3) for i in range(3)],
            "min": [round(v, 3) for v in mins], "max": [round(v, 3) for v in maxs]}


def export_fbx(root, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in descendants(root):
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(FBX_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True,
        axis_forward='-Z', axis_up='Y',
        # NOTE: bake_space_transform breaks nested pivots (Handlebar>FrontWheel)
        apply_unit_scale=True, bake_space_transform=False,
        object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE',
        embed_textures=True, path_mode='COPY', add_leaf_bones=False)
    return path


def setup_world():
    world = bpy.data.worlds.new("World")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.62, 0.76, 0.92, 1.0)
    bg.inputs[1].default_value = 0.55
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0
    scene.view_settings.view_transform = 'Standard'


def render_panel(path, cam_loc, target, lens=45, res=(720, 540), ground=True,
                 samples=32):
    global CUR_ROOT
    saved_root = CUR_ROOT
    CUR_ROOT = None
    if ground:
        box("PreviewGround", (0, 0, -0.02), (60, 60, 0.04),
            mat("PreviewGround", (0.76, 0.70, 0.60), 1.0), parent=None)
    sun_data = bpy.data.lights.new("Sun", 'SUN')
    sun_data.energy = 2.3
    sun_data.angle = D(5)
    sun = bpy.data.objects.new("Sun", sun_data)
    bpy.context.scene.collection.objects.link(sun)
    sun.rotation_euler = (D(52), D(8), D(-38))
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = lens
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = cam_loc
    direction = Vector(target) - Vector(cam_loc)
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene = bpy.context.scene
    scene.camera = cam
    # Eevee needs EGL/GPU which this VM lacks; Cycles CPU instead.
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.adaptive_threshold = 0.05
    scene.cycles.device = 'CPU'
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    CUR_ROOT = saved_root
    print("RENDERED", path)


MODELS = [
    ("DeliveryMotorbike", build_bike, (-3.1, -3.3, 1.75), (0, 0, 0.78), 45),
    ("Rider", build_rider, (-2.5, -2.9, 1.65), (0, 0, 1.0), 45),
    ("Microbus", build_microbus, (-6.4, -6.2, 3.1), (0, 0, 1.0), 45),
    ("TukTuk", build_tuktuk, (-3.9, -4.1, 2.3), (0, 0, 0.88), 45),
    ("Shop_Koshary", build_koshary, (-3.6, -7.8, 2.7), (0, -0.2, 1.65), 50),
    ("Shop_Ahwa", build_ahwa, (-3.6, -8.2, 2.7), (0, -0.3, 1.60), 50),
    ("Shop_Pharmacy", build_pharmacy, (-3.6, -7.8, 2.7), (0, -0.2, 1.65), 50),
]


def main():
    only = os.environ.get("ART_ONLY", "")
    stats = {}
    if only and os.path.exists("/tmp/art_stats.json"):
        stats = json.load(open("/tmp/art_stats.json"))
    street_only = bool(os.environ.get("ART_STREET"))
    models = [] if street_only else [m for m in MODELS if not only or m[0] in only.split(",")]
    for name, builder, cam_loc, target, lens in models:
        reset_scene()
        setup_world()
        root = builder()
        bpy.context.view_layer.update()
        st = model_stats(root)
        fbx = export_fbx(root, name)
        st["fbx"] = fbx
        st["fbx_bytes"] = os.path.getsize(fbx)
        bpy.ops.file.pack_all()
        blend_path = os.path.join(BLEND_DIR, name + ".blend")
        bpy.ops.wm.save_as_mainfile(filepath=blend_path)
        st["blend"] = blend_path
        render_panel(os.path.join(PANEL_DIR, name + ".png"), cam_loc, target, lens)
        stats[name] = st
        print("MODEL", name, json.dumps(st), flush=True)

    if only:
        with open("/tmp/art_stats.json", "w") as f:
            json.dump(stats, f, indent=2)
        print("SUBSET DONE", only, flush=True)
        return
    # hero panel: rider seated on the bike (proves the shared origin)
    if not street_only:
        reset_scene()
        setup_world()
        build_bike()
        build_rider()
        render_panel(os.path.join(PANEL_DIR, "Hero_BikeRider.png"),
                     (-3.1, -3.3, 1.85), (0, 0, 0.92), 45)

    # street preview scene (preview only, not an exported asset)
    reset_scene()
    setup_world()
    global CUR_ROOT
    CUR_ROOT = None
    box("StreetGround", (0, -4, -0.03), (44, 30, 0.05),
        mat("StreetGround", (0.74, 0.68, 0.58), 1.0), parent=None)
    box("Road", (0, -5.1, 0.005), (30, 3.9, 0.03),
        mat("Asphalt", (0.23, 0.23, 0.25), 0.95), parent=None)
    for i in range(11):
        box(f"LaneDash{i}", (-12.5 + i * 2.5, -5.1, 0.025), (1.2, 0.14, 0.012),
            WHITE(), parent=None)
    shops = []
    for builder, x in ((build_koshary, -4.05), (build_ahwa, 0.0),
                       (build_pharmacy, 4.05)):
        r = builder()
        r.location = (x, 0, 0)
        shops.append(r)
    bike = build_bike()
    rider = build_rider()
    for r in (bike, rider):
        r.location = (-1.55, -2.75, 0)
        r.rotation_euler = (0, 0, D(42))
    bus = build_microbus()
    bus.location = (3.35, -6.05, 0)
    bus.rotation_euler = (0, 0, D(90))
    tuk = build_tuktuk()
    tuk.location = (-4.35, -4.15, 0)
    tuk.rotation_euler = (0, 0, D(-90))
    bpy.context.view_layer.update()
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(
        filepath=os.path.join(BLEND_DIR, "StreetPreview.blend"))
    with open("/tmp/art_stats.json", "w") as f:
        json.dump(stats, f, indent=2)
    render_panel(os.path.join(PANEL_DIR, "Street.png"), (0.5, -17.8, 5.6),
                 (0, -0.9, 1.25), 38, res=(1440, 810), ground=False, samples=24)
    print("ALL DONE")


main()
