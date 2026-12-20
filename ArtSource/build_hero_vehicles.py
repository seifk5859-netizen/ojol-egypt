#!/usr/bin/env python3
"""Hero vehicles v2 for ojol-egypt: delivery motorbike + rider, microbus,
tuk-tuk at much higher detail than the first pass (Seif judged v1 weak).

Run: blender --background --python ArtSource/build_hero_vehicles.py
Env: HERO_ONLY=DeliveryMotorbike,Rider,Microbus,TukTuk  HERO_NORENDER=1
Conventions (unchanged from build_art.py so game code keeps working):
metres, origin at ground centre, front faces -Y, wheels/handlebar are
separate pivoted empties, FBX axis_forward=-Z axis_up=Y (Unity loads with
rot -90 X, scale 100). Rider parts keep animator names + joint origins;
bike paint names (FuelTank/SidePanel/DeliveryBox/...) keep Customization
working; detail meshes use Dtl* names so neither system misclassifies them.
Decals: PIL/libraqm textures (make_hero_textures.py), planes oriented so
Arabic reads correctly from every side.
"""
import bpy, json, math, os, shutil
from mathutils import Vector, Matrix

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FBX_DIRS = [os.path.join(ROOT, "Assets", "Art", "Models"),
            os.path.join(ROOT, "Assets", "Resources", "Models")]
TEX_DIR = os.path.join(ROOT, "Assets", "Art", "Textures")
BLEND_DIR = os.path.join(ROOT, "ArtSource")
PREV_DIR = os.path.join(ROOT, "Screenshots", "hero_vehicles_v2")
os.makedirs(PREV_DIR, exist_ok=True)
D = math.radians
MATS = {}
CUR = None          # current model root empty

def srgb(c):        # 0-255 sRGB triple -> linear rgb for Principled
    def f(v):
        v /= 255.0
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return tuple(f(v) for v in c)

def mat(name, rgb255, rough=0.6, metal=0.0, alpha=1.0, emission=None, es=1.0):
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*srgb(rgb255), 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
        m.diffuse_color = (*srgb(rgb255), alpha)
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    if emission is not None:
        for k in ("Emission Color", "Emission"):
            if k in b.inputs:
                b.inputs[k].default_value = (*srgb(emission), 1.0); break
        if "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = es
    MATS[name] = m; return m

def mat_tex(tex_file, rough=0.55):
    name = "Tex_" + os.path.splitext(tex_file)[0]
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = rough
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(TEX_DIR, tex_file))
    nt.links.new(tex.outputs["Color"], b.inputs["Base Color"])
    MATS[name] = m; return m

# palette
PAINT_RED   = lambda: mat("BikePaint", (196, 30, 38), 0.28, 0.15)
PAINT_WHITE = lambda: mat("BusWhite", (244, 245, 247), 0.32, 0.1)
PAINT_YEL   = lambda: mat("TukYellow", (250, 190, 30), 0.3, 0.1)
ORANGE      = lambda: mat("BoxOrange", (242, 107, 29), 0.45)
BLACK       = lambda: mat("BlackPlastic", (24, 24, 28), 0.65)
VINYL       = lambda: mat("BlackVinyl", (30, 30, 34), 0.5)
RUBBER      = lambda: mat("TyreRubber", (18, 18, 20), 0.95)
CHROME      = lambda: mat("Chrome", (225, 230, 235), 0.16, 1.0)
ALU         = lambda: mat("Aluminium", (170, 175, 180), 0.38, 0.9)
STEEL_D     = lambda: mat("DarkSteel", (70, 74, 80), 0.45, 0.85)
ENGINE_M    = lambda: mat("EngineAlloy", (140, 145, 150), 0.42, 0.85)
GLASS       = lambda: mat("Glass", (150, 195, 215), 0.06, 0.1, alpha=0.42)
GLASS_D     = lambda: mat("GlassDark", (52, 78, 96), 0.08, 0.2, alpha=0.58)
LENS        = lambda: mat("HeadlampLens", (255, 244, 200), 0.15, 0.1,
                          emission=(255, 230, 160), es=0.55)
AMBER       = lambda: mat("IndicatorAmber", (245, 140, 20), 0.3, 0.0,
                          emission=(245, 120, 10), es=0.35)
REDLENS     = lambda: mat("TailRed", (190, 20, 25), 0.25, 0.0,
                          emission=(200, 15, 20), es=0.4)
WHITE       = lambda: mat("TrimWhite", (250, 250, 250), 0.5)
GREY        = lambda: mat("BumperGrey", (95, 100, 106), 0.7)
BLUE        = lambda: mat("StripeBlue", (16, 58, 138), 0.35, 0.1)
CREAM       = lambda: mat("SeatCream", (222, 205, 175), 0.8)
SEAT_BLUE   = lambda: mat("SeatBlue", (38, 70, 130), 0.85)
SEAT_RED    = lambda: mat("SeatRedVinyl", (150, 32, 40), 0.55)

# ---------------------------------------------------------------- primitives
def _finish(o, material, parent, smooth_angle=42):
    if material: o.data.materials.append(material)
    if smooth_angle:
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        try: bpy.ops.object.shade_smooth_by_angle(angle=D(smooth_angle))
        except Exception:
            for p in o.data.polygons: p.use_smooth = True
        o.select_set(False)
    set_parent(o, parent if parent is not None else CUR)
    return o

def set_parent(o, parent):
    """Parent while preserving world transform (geometry is built in world
    coords; pivots sit at axles/joints)."""
    if parent is None:
        o.parent = None; return
    bpy.context.view_layer.update()
    o.parent = parent
    o.matrix_parent_inverse = parent.matrix_world.inverted()

def _fix_winding(verts_l, faces):
    """Flip faces if signed volume is negative (normals pointing inward)."""
    vol = 0.0
    for f in faces:
        v0 = Vector(verts_l[f[0]])
        for k in range(1, len(f) - 1):
            vol += v0.dot(Vector(verts_l[f[k]]).cross(Vector(verts_l[f[k+1]])))
    if vol < 0:
        faces = [tuple(reversed(f)) for f in faces]
    return faces

def mesh_obj(name, verts, faces, material, parent=None, uvs=None, smooth_angle=42):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    if uvs:
        layer = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return _finish(o, material, parent, smooth_angle)

def empty(name, loc, parent=None):
    o = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    set_parent(o, parent if parent is not None else CUR)
    bpy.context.view_layer.update()
    o.empty_display_size = 0.08
    return o

def bevel_box(name, loc, dims, material, parent=None, bevel=0.015, rot=(0,0,0), seg=3):
    bpy.ops.mesh.primitive_cube_add(location=loc)
    o = bpy.context.object; o.name = name
    o.dimensions = dims; o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    b = min(bevel, min(dims) * 0.45)
    if b > 0.001:
        mod = o.modifiers.new("bev", 'BEVEL'); mod.width = b; mod.segments = seg
        mod.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return _finish(o, material, parent)

def box(name, loc, dims, material, parent=None, rot=(0,0,0)):
    return bevel_box(name, loc, dims, material, parent, bevel=0.004, rot=rot, seg=1)

def sphere(name, loc, scale, material, parent=None, rot=(0,0,0), seg=28, rings=18):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, location=loc)
    o = bpy.context.object; o.name = name
    o.scale = scale; o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return _finish(o, material, parent, smooth_angle=60)

def tube(name, p1, p2, r, material, parent=None, r2=None, verts=14):
    p1, p2 = Vector(p1), Vector(p2)
    d = p2 - p1; L = d.length
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r,
        radius2=r if r2 is None else r2, depth=L, location=(p1 + p2) / 2)
    o = bpy.context.object; o.name = name
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return _finish(o, material, parent, smooth_angle=50)

def tube_path(name, points, r, material, parent=None, verts=10, r_end=None, smooth=True):
    """Smooth tube through points (Catmull-Rom sampled)."""
    pts = [Vector(p) for p in points]
    if smooth and len(pts) > 2:
        ext = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
        sm = []
        for i in range(len(ext) - 3):
            for t in [j / 6 for j in range(6)]:
                p = 0.5 * ((2 * ext[i+1]) + (-ext[i] + ext[i+2]) * t +
                           (2*ext[i] - 5*ext[i+1] + 4*ext[i+2] - ext[i+3]) * t*t +
                           (-ext[i] + 3*ext[i+1] - 3*ext[i+2] + ext[i+3]) * t*t*t)
                sm.append(p)
        sm.append(pts[-1]); pts = sm
    verts_l, faces = [], []
    up = Vector((0, 0, 1))
    for i, p in enumerate(pts):
        tan = (pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]).normalized()
        side = tan.cross(up)
        if side.length < 0.01: side = tan.cross(Vector((0, 1, 0)))
        side.normalize(); nrm = side.cross(tan).normalized()
        rr = r if r_end is None else r + (r_end - r) * i / (len(pts) - 1)
        for j in range(verts):
            a = 2 * math.pi * j / verts
            verts_l.append(p + (side * math.cos(a) + nrm * math.sin(a)) * rr)
        if i:
            b0, b1 = (i-1) * verts, i * verts
            for j in range(verts):
                faces.append((b0+j, b0+(j+1) % verts, b1+(j+1) % verts, b1+j))
    c0 = len(verts_l); verts_l.append(pts[0]); c1 = len(verts_l); verts_l.append(pts[-1])
    last = (len(pts)-1) * verts
    for j in range(verts):
        faces.append((c0, (j+1) % verts, j))
        faces.append((c1, last+j, last+(j+1) % verts))
    return mesh_obj(name, verts_l, faces, material, parent, smooth_angle=55)

def lathe(name, center, axis, profile, material, parent=None, seg=40):
    """Revolve closed profile [(along, radius)] around axis 'X'/'Y'/'Z'."""
    c = Vector(center); verts_l, faces = [], []
    for along, r in profile:
        for j in range(seg):
            a = 2 * math.pi * j / seg
            ca, sa = math.cos(a) * r, math.sin(a) * r
            if axis == 'X':   v = c + Vector((along, ca, sa))
            elif axis == 'Y': v = c + Vector((ca, along, sa))
            else:             v = c + Vector((ca, sa, along))
            verts_l.append(v)
    n = len(profile)
    for i in range(n):
        i2 = (i + 1) % n
        for j in range(seg):
            j2 = (j + 1) % seg
            faces.append((i*seg+j, i*seg+j2, i2*seg+j2, i2*seg+j))
    return mesh_obj(name, verts_l, _fix_winding(verts_l, faces), material, parent, smooth_angle=55)

def loft(name, sections, material, parent=None, cap=True):
    """sections: list of equal-length closed loops of Vector (not repeating 1st)."""
    verts_l, faces = [], []
    for s in sections: verts_l.extend(s)
    n = len(sections[0])
    for i in range(len(sections) - 1):
        for j in range(n):
            j2 = (j + 1) % n
            faces.append((i*n+j, i*n+j2, (i+1)*n+j2, (i+1)*n+j))
    if cap:
        for si, flip in ((0, True), (len(sections)-1, False)):
            ctr = sum(sections[si], Vector()) / n
            ci = len(verts_l); verts_l.append(ctr)
            for j in range(n):
                j2 = (j + 1) % n
                faces.append((ci, si*n+j2, si*n+j) if flip else (ci, si*n+j, si*n+j2))
    if cap: faces = _fix_winding(verts_l, faces)
    return mesh_obj(name, verts_l, faces, material, parent, smooth_angle=48)

def rrect_loop(cx, cy, cz, hw, hh, r, plane='XZ', seg=4, hw_top=None):
    """Rounded-rectangle loop. plane XZ: width=x height=z at fixed y=cy.
       plane XY: width=x height=y at fixed z=cz."""
    hwt = hw if hw_top is None else hw_top
    pts = []
    corners = [((hw-r), -(hh-r), -90), ((hwt-r), (hh-r), 0),
               (-(hwt-r), (hh-r), 90), (-(hw-r), -(hh-r), 180)]
    for ccx, ccy, a0 in corners:
        for k in range(seg + 1):
            a = D(a0 + 90 * k / seg)
            u, v = ccx + r * math.cos(a), ccy + r * math.sin(a)
            pts.append(Vector((cx+u, cy, cz+v)) if plane == 'XZ'
                       else Vector((cx+u, cy+v, cz)))
    # drop consecutive duplicates
    out = []
    for p in pts:
        if not out or (p - out[-1]).length > 1e-6: out.append(p)
    return out

def prism_yz(name, poly, x_half, material, parent=None, bevel=0.012, x_off=0.0):
    """Extrude (y,z) polygon across x, bevelled."""
    n = len(poly)
    verts_l = [Vector((x_off-x_half, y, z)) for y, z in poly] + \
              [Vector((x_off+x_half, y, z)) for y, z in poly]
    faces = [tuple(range(n-1, -1, -1)), tuple(range(n, 2*n))]
    for j in range(n):
        j2 = (j + 1) % n
        faces.append((j, j2, n+j2, n+j))
    o = mesh_obj(name, verts_l, _fix_winding(verts_l, faces), material, parent, smooth_angle=0)
    if bevel > 0:
        mod = o.modifiers.new("bev", 'BEVEL'); mod.width = bevel
        mod.segments = 3; mod.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.modifier_apply(modifier=mod.name)
        try: bpy.ops.object.shade_smooth_by_angle(angle=D(42))
        except Exception: pass
        o.select_set(False)
    return o

def arc_band(name, cy, cz, radius, width, a0, a1, material, parent=None,
             thick=0.012, seg=18, cx=0.0):
    """Curved fender band in YZ plane. Angle deg: 0=top, + toward rear(+Y)."""
    verts_l, faces = [], []
    for i in range(seg + 1):
        a = D(a0 + (a1 - a0) * i / seg)
        y, z = cy + radius * math.sin(a), cz + radius * math.cos(a)
        verts_l.append(Vector((cx - width/2, y, z)))
        verts_l.append(Vector((cx + width/2, y, z)))
    for i in range(seg):
        faces.append((2*i, 2*i+1, 2*i+3, 2*i+2))
    o = mesh_obj(name, verts_l, faces, material, parent, smooth_angle=55)
    mod = o.modifiers.new("sol", 'SOLIDIFY'); mod.thickness = thick
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name); o.select_set(False)
    return o

def decal(name, center, right, up, w, h, tex_file, parent=None, rough=0.5):
    """Textured plane; right = image +u dir in world, up = image up.
       Winding chosen so the face normal = right x up (viewer side)."""
    c, r, u = Vector(center), Vector(right).normalized(), Vector(up).normalized()
    corners = [c - r*w/2 - u*h/2, c + r*w/2 - u*h/2,
               c + r*w/2 + u*h/2, c - r*w/2 + u*h/2]
    uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
    # flip winding if geometric normal points into the vehicle (heuristic:
    # viewer side is away from the model centre horizontally)
    n = r.cross(u)
    outward = Vector((c.x, c.y, 0))
    face = (0, 1, 2, 3) if outward.length < 1e-4 or n.dot(outward) > 0 else (0, 3, 2, 1)
    return mesh_obj(name, corners, [face], mat_tex(tex_file, rough),
                    parent, uvs=uvs, smooth_angle=0)

def join_objs(objs, name, origin=None, parent=None):
    bpy.context.view_layer.update()
    for o in objs:  # bake world transform into mesh, detach
        o.data.transform(o.matrix_world)
        o.parent = None
        o.matrix_world = Matrix.Identity(4)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.object; o.name = name
    if origin is not None:
        o.data.transform(Matrix.Translation(-Vector(origin)))
        o.location = origin
    set_parent(o, parent if parent is not None else CUR)
    return o

def tread_blocks(name, center, radius, width, count, material, parent,
                 block_h=0.016, chevron=True):
    objs = []
    for i in range(count):
        a = 2 * math.pi * i / count
        y = center[1] + (radius + block_h/2 - 0.004) * math.cos(a)
        z = center[2] + (radius + block_h/2 - 0.004) * math.sin(a)
        tilt = D(18) if (i % 2 == 0) else D(-18)
        bpy.ops.mesh.primitive_cube_add(location=(center[0], y, z))
        o = bpy.context.object
        o.dimensions = (width, 2 * math.pi * radius / count * 0.62, block_h)
        o.rotation_euler = (a - math.pi/2, 0, tilt if chevron else 0)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        if material: o.data.materials.append(material)
        objs.append(o)
    return join_objs(objs, name, parent=parent)

def wheel(name, center, radius, width, parent, style='spoke', rim_r=None,
          tread_n=38, disc=False):
    """Pivoted wheel empty at axle; tyre lathe + tread + rim + hub (+spokes)."""
    piv = empty(name, center, parent)
    w2 = width / 2
    prof = [(-w2*0.55, radius*0.62), (-w2, radius*0.78), (-w2*1.02, radius*0.92),
            (-w2*0.72, radius*0.995), (0, radius), (w2*0.72, radius*0.995),
            (w2*1.02, radius*0.92), (w2, radius*0.78), (w2*0.55, radius*0.62),
            (w2*0.4, radius*0.58), (-w2*0.4, radius*0.58)]
    lathe(name + "_Tyre", center, 'X', prof, RUBBER(), piv, seg=44)
    tread_blocks(name + "_Tread", center, radius - 0.004, width * 0.86,
                 tread_n, RUBBER(), piv)
    rr = rim_r or radius * 0.60
    rim_prof = [(-w2*0.62, rr*0.94), (-w2*0.62, rr), (w2*0.62, rr),
                (w2*0.62, rr*0.94), (w2*0.3, rr*0.88), (-w2*0.3, rr*0.88)]
    lathe(name + "_Rim", center, 'X', rim_prof,
          CHROME() if style == 'spoke' else ALU(), piv, seg=40)
    tube(name + "_Hub", (center[0]-w2*0.85, center[1], center[2]),
         (center[0]+w2*0.85, center[1], center[2]), radius*0.14,
         ALU() if style == 'spoke' else STEEL_D(), piv, verts=18)
    if style == 'spoke':
        spokes = []
        for i in range(28):
            a = 2 * math.pi * i / 28
            xo = (w2 * 0.55) if i % 2 == 0 else (-w2 * 0.55)
            p1 = (center[0]+xo, center[1]+radius*0.13*math.cos(a),
                  center[2]+radius*0.13*math.sin(a))
            a2 = a + D(24 if i % 2 == 0 else -24)
            p2 = (center[0], center[1]+rr*0.96*math.cos(a2),
                  center[2]+rr*0.96*math.sin(a2))
            spokes.append(tube("sp", p1, p2, 0.0032, CHROME(), piv, verts=6))
        join_objs(spokes, name + "_Spokes", parent=piv)
    else:  # steel disc rim face + vent holes + lug nuts, both sides
        for s in (-1, 1):
            xo = center[0] + s * w2 * 0.66
            lathe(name + "_Disc", (xo, center[1], center[2]), 'X',
                  [(-0.012, radius*0.16), (-0.012, rr*0.97), (0.012, rr*0.97),
                   (0.012, radius*0.16)], ALU(), piv, seg=36)
            holes = []
            for i in range(6):
                a = 2 * math.pi * i / 6 + 0.3
                holes.append(tube("vh", (xo - 0.02, center[1]+rr*0.62*math.cos(a),
                    center[2]+rr*0.62*math.sin(a)),
                    (xo + 0.02, center[1]+rr*0.62*math.cos(a),
                    center[2]+rr*0.62*math.sin(a)), rr*0.17, BLACK(), piv, verts=14))
            join_objs(holes, name + "_Vents", parent=piv)
            lugs = []
            for i in range(5):
                a = 2 * math.pi * i / 5
                lugs.append(tube("lug", (xo, center[1]+radius*0.20*math.cos(a),
                    center[2]+radius*0.20*math.sin(a)),
                    (xo + s*0.035, center[1]+radius*0.20*math.cos(a),
                    center[2]+radius*0.20*math.sin(a)), 0.016, STEEL_D(), piv, verts=6))
            join_objs(lugs, name + "_Lugs", parent=piv)
            tube(name + "_Hubcap", (xo, center[1], center[2]),
                 (xo + s*0.04, center[1], center[2]), radius*0.17, CHROME(), piv, verts=20)
    if disc:  # brake disc, left side
        xo = center[0] - w2 - 0.012
        lathe(name + "_BrakeDisc", (xo, center[1], center[2]), 'X',
              [(-0.004, radius*0.20), (-0.004, radius*0.46),
               (0.004, radius*0.46), (0.004, radius*0.20)], ALU(), piv, seg=36)
        holes = []
        for i in range(12):
            a = 2 * math.pi * i / 12
            holes.append(tube("bh", (xo-0.008, center[1]+radius*0.36*math.cos(a),
                center[2]+radius*0.36*math.sin(a)),
                (xo+0.008, center[1]+radius*0.36*math.cos(a),
                center[2]+radius*0.36*math.sin(a)), 0.011, BLACK(), piv, verts=10))
        join_objs(holes, name + "_DiscHoles", parent=piv)
    return piv

# ---------------------------------------------------------------- motorbike
def build_bike():
    global CUR
    root = empty("DeliveryMotorbike", (0, 0, 0), parent=None); CUR = root
    red, blk, chr_, alu = PAINT_RED(), BLACK(), CHROME(), ALU()

    # wheels (front under handlebar pivot, as before)
    hb = empty("Handlebar", (0, -0.46, 0.98), root)
    wheel("FrontWheel", (0, -0.68, 0.32), 0.32, 0.095, hb, 'spoke', disc=True)
    wheel("RearWheel", (0, 0.62, 0.30), 0.30, 0.115, root, 'spoke', tread_n=36)
    # rear sprocket + chain
    lathe("DtlSprocket", (-0.085, 0.62, 0.30), 'X',
          [(-0.006, 0.035), (-0.006, 0.105), (0.006, 0.105), (0.006, 0.035)],
          STEEL_D(), root, seg=28)
    tube_path("DtlChainTop", [(-0.085, 0.10, 0.42), (-0.085, 0.36, 0.415),
              (-0.085, 0.60, 0.40)], 0.014, STEEL_D(), root, verts=8)
    tube_path("DtlChainBot", [(-0.085, 0.10, 0.30), (-0.085, 0.36, 0.225),
              (-0.085, 0.60, 0.205)], 0.014, STEEL_D(), root, verts=8)

    # frame
    tube("DtlSpine", (0, -0.44, 0.96), (0, 0.34, 0.84), 0.032, STEEL_D(), root)
    tube("DtlDownTube", (0, -0.45, 0.94), (0, -0.18, 0.42), 0.030, STEEL_D(), root)
    for s in (-1, 1):
        tube(f"DtlCradle{s}", (s*0.07, -0.18, 0.42), (s*0.07, 0.28, 0.30), 0.02, STEEL_D(), root)
        tube(f"DtlSeatRail{s}", (s*0.09, 0.05, 0.80), (s*0.09, 0.72, 0.82), 0.018, STEEL_D(), root)
        bevel_box(f"DtlSwingarm{s}", (s*0.075, 0.38, 0.33), (0.045, 0.56, 0.07),
                  STEEL_D(), root, 0.015, rot=(D(4), 0, 0))
        # rear shock: body + chrome rod + coil spring helix
        p1, p2 = Vector((s*0.14, 0.60, 0.36)), Vector((s*0.13, 0.44, 0.80))
        tube(f"DtlShockBody{s}", p1, p1.lerp(p2, 0.45), 0.030, blk, root)
        tube(f"DtlShockRod{s}", p1.lerp(p2, 0.4), p2, 0.013, chr_, root)
        axis = (p2 - p1).normalized()
        side = axis.cross(Vector((1, 0, 0))).normalized()
        nrm = side.cross(axis).normalized()
        helix = []
        for i in range(61):
            t = i / 60; a = t * math.pi * 2 * 7
            helix.append(p1.lerp(p2, 0.08 + 0.84 * t) +
                         (side * math.cos(a) + nrm * math.sin(a)) * 0.042)
        tube_path(f"DtlShockSpring{s}", [tuple(p) for p in helix[::3]], 0.0075,
                  mat("SpringRed", (200, 40, 40), 0.4, 0.4), root, verts=6)

    # fuel tank: lofted teardrop
    secs = []
    tank_prof = [(-0.42, 0.055, 0.86, 0.075), (-0.34, 0.125, 0.865, 0.115),
                 (-0.18, 0.155, 0.86, 0.13), (0.0, 0.15, 0.845, 0.125),
                 (0.14, 0.125, 0.83, 0.105), (0.24, 0.085, 0.825, 0.08),
                 (0.30, 0.04, 0.82, 0.05)]
    for y, hw, cz, hh in tank_prof:
        secs.append(rrect_loop(0, y, cz, hw, hh, min(hw, hh) * 0.92, 'XZ', seg=5))
    loft("FuelTank", secs, red, root)
    tube("DtlTankCap", (0, -0.16, 0.985), (0, -0.16, 1.015), 0.038, chr_, root, verts=20)
    for s in (-1, 1):
        sphere(f"DtlKneePad{s}", (s*0.148, 0.02, 0.83), (0.018, 0.11, 0.07), blk, root)
        bevel_box(f"DtlTankStripe{s}", (s*0.150, -0.25, 0.90), (0.008, 0.24, 0.028),
                  WHITE(), root, 0.004, rot=(D(-6), 0, 0))

    # seat: stepped two-up loft + piping + stitch lines
    secs = []
    seat_prof = [(0.16, 0.085, 0.845, 0.045), (0.26, 0.135, 0.855, 0.055),
                 (0.42, 0.145, 0.865, 0.06), (0.52, 0.14, 0.895, 0.06),
                 (0.68, 0.135, 0.905, 0.058), (0.78, 0.10, 0.90, 0.05),
                 (0.83, 0.05, 0.885, 0.035)]
    for y, hw, cz, hh in seat_prof:
        secs.append(rrect_loop(0, y, cz, hw, hh, min(hw, hh) * 0.9, 'XZ', seg=4))
    loft("Seat", secs, VINYL(), root)
    for i, y in enumerate((0.30, 0.38, 0.58, 0.66)):
        tube_path(f"DtlSeatStitch{i}", [(-0.125, y, 0.905 if y < 0.5 else 0.945),
                  (0, y, 0.925 if y < 0.5 else 0.965),
                  (0.125, y, 0.905 if y < 0.5 else 0.945)], 0.004,
                  mat("Stitch", (120, 120, 125), 0.8), root, verts=6)
    tube_path("DtlGrabRail", [(-0.13, 0.72, 0.86), (-0.14, 0.86, 0.90),
              (0, 0.90, 0.92), (0.14, 0.86, 0.90), (0.13, 0.72, 0.86)],
              0.014, chr_, root)

    # side panels + under-seat body
    for s in (-1, 1):
        prism_yz(f"SidePanel{s}", [(0.08, 0.78), (0.30, 0.82), (0.62, 0.80),
                 (0.72, 0.70), (0.58, 0.58), (0.20, 0.56), (0.06, 0.66)],
                 0.016, red, root, bevel=0.01, x_off=s * 0.135)
        for i in range(3):
            box(f"DtlPanelVent{s}_{i}", (s*0.153, 0.30 + i*0.09, 0.70),
                (0.006, 0.055, 0.016), blk, root, rot=(D(18), 0, 0))
    bevel_box("DtlUnderSeat", (0, 0.42, 0.68), (0.24, 0.62, 0.26), blk, root, 0.05)
    prism_yz("ChainCover", [(0.02, 0.47), (0.55, 0.45), (0.66, 0.38),
             (0.60, 0.30), (0.10, 0.32), (0.0, 0.40)], 0.02, blk, root,
             bevel=0.01, x_off=-0.115)

    # engine: crankcase, finned cylinder, covers, levers, pegs
    bevel_box("DtlCrankcase", (0, 0.08, 0.38), (0.28, 0.40, 0.32), ENGINE_M(), root, 0.07)
    for s in (-1, 1):
        tube(f"DtlEngineCover{s}", (s*0.145, 0.10, 0.38), (s*0.175, 0.10, 0.38),
             0.105, alu, root, verts=26)
        bolts = []
        for i in range(6):
            a = 2 * math.pi * i / 6
            bolts.append(tube("b", (s*0.172, 0.10+0.085*math.cos(a), 0.38+0.085*math.sin(a)),
                              (s*0.185, 0.10+0.085*math.cos(a), 0.38+0.085*math.sin(a)),
                              0.009, STEEL_D(), root, verts=6))
        join_objs(bolts, f"DtlCoverBolts{s}", parent=root)
    fins = []
    for i in range(9):
        t = i / 8
        fins.append(bevel_box("fin", (0, -0.10 - 0.10*t, 0.50 + 0.20*t),
                    (0.27 - 0.03*t, 0.23, 0.016), blk, root, 0.006, rot=(D(26), 0, 0)))
    join_objs(fins, "DtlCylinderFins", parent=root)
    bevel_box("DtlCylinderHead", (0, -0.215, 0.725), (0.25, 0.24, 0.09), alu, root,
              0.03, rot=(D(26), 0, 0))
    tube("DtlSparkPlug", (0.10, -0.20, 0.74), (0.16, -0.20, 0.78), 0.016, blk, root)
    tube_path("DtlPlugLead", [(0.16, -0.20, 0.78), (0.15, -0.08, 0.86),
              (0.06, 0.05, 0.82)], 0.008, blk, root, verts=8)
    for s in (-1, 1):
        tube(f"DtlPegArm{s}", (s*0.13, 0.02, 0.38), (s*0.26, 0.02, 0.37), 0.014, STEEL_D(), root)
        ribs = [tube("peg", (s*(0.20+0.02*i), 0.02, 0.37), (s*(0.215+0.02*i), 0.02, 0.37),
                     0.026, RUBBER(), root, verts=12) for i in range(4)]
        join_objs(ribs, f"DtlFootPeg{s}", parent=root)
    tube_path("DtlGearLever", [(-0.17, 0.02, 0.36), (-0.26, -0.06, 0.35),
              (-0.27, -0.16, 0.36)], 0.011, alu, root, verts=8)
    tube("DtlGearTip", (-0.27, -0.16, 0.36), (-0.27, -0.23, 0.36), 0.018, RUBBER(), root)
    tube_path("DtlBrakePedal", [(0.17, 0.04, 0.34), (0.26, -0.04, 0.33),
              (0.27, -0.14, 0.35)], 0.011, alu, root, verts=8)
    bevel_box("DtlBrakePad", (0.27, -0.17, 0.355), (0.07, 0.09, 0.018), STEEL_D(), root, 0.006)
    tube_path("DtlKickStart", [(0.17, 0.16, 0.42), (0.27, 0.24, 0.44),
              (0.28, 0.34, 0.46)], 0.012, alu, root, verts=8)
    tube("DtlKickRubber", (0.28, 0.34, 0.46), (0.28, 0.43, 0.46), 0.02, RUBBER(), root)
    tube("DtlHorn", (0, -0.38, 0.72), (0, -0.42, 0.72), 0.055, blk, root, verts=20)

    # exhaust: header curve + chrome muffler with bands and dark outlet
    tube_path("DtlExhaustHeader", [(0.06, -0.26, 0.66), (0.13, -0.30, 0.50),
              (0.16, -0.18, 0.34), (0.17, 0.05, 0.30), (0.18, 0.22, 0.32)],
              0.027, chr_, root, verts=14)
    lathe("DtlMuffler", (0.185, 0.47, 0.345), 'Y',
          [(-0.26, 0.030), (-0.22, 0.052), (-0.05, 0.062), (0.16, 0.060),
           (0.24, 0.048), (0.27, 0.040), (0.27, 0.0), (-0.26, 0.0)],
          chr_, root, seg=30)
    tube("DtlMufflerOutlet", (0.185, 0.735, 0.345), (0.185, 0.755, 0.345), 0.026, blk, root, verts=18)
    for i, y in enumerate((0.30, 0.62)):
        lathe(f"DtlMufflerBand{i}", (0.185, y, 0.345), 'Y',
              [(-0.012, 0.064), (0.012, 0.064), (0.012, 0.058), (-0.012, 0.058)],
              STEEL_D(), root, seg=30)
    shield_holes = []
    for i in range(6):
        shield_holes.append(sphere("sh", (0.247, 0.34 + i*0.055, 0.345),
                                   (0.006, 0.016, 0.016), blk, root, seg=12, rings=8))
    join_objs(shield_holes, "DtlHeatShieldHoles", parent=root)

    # front end (under Handlebar pivot): forks, bars, controls, mirrors, lamp
    for s in (-1, 1):
        tube(f"DtlForkUpper{s}", (s*0.065, -0.475, 0.97), (s*0.065, -0.60, 0.60),
             0.021, chr_, hb)
        tube(f"DtlForkLower{s}", (s*0.065, -0.585, 0.65), (s*0.065, -0.68, 0.32),
             0.030, blk, hb)
        bevel_box(f"DtlForkReflector{s}", (s*0.098, -0.645, 0.46), (0.008, 0.03, 0.07),
                  AMBER(), hb, 0.004)
    bevel_box("DtlTripleClamp", (0, -0.465, 0.985), (0.20, 0.09, 0.05), alu, hb, 0.015)
    bevel_box("DtlTripleLower", (0, -0.50, 0.88), (0.19, 0.08, 0.045), alu, hb, 0.015)
    tube_path("DtlHandlebarTube", [(-0.335, -0.36, 1.065), (-0.30, -0.40, 1.075),
              (-0.18, -0.45, 1.06), (0, -0.465, 1.045), (0.18, -0.45, 1.06),
              (0.30, -0.40, 1.075), (0.335, -0.36, 1.065)], 0.014, chr_, hb, verts=12)
    for s in (-1, 1):
        ribs = []
        for i in range(5):
            t = i / 4
            ribs.append(tube("gr", (s*(0.285+0.045*t), -0.398+0.035*t, 1.073-0.006*t),
                             (s*(0.293+0.045*t), -0.392+0.035*t, 1.072-0.006*t),
                             0.021, RUBBER(), hb, verts=14))
        join_objs(ribs, f"DtlGrip{s}", parent=hb)
        tube(f"DtlBarEnd{s}", (s*0.338, -0.355, 1.064), (s*0.355, -0.345, 1.062),
             0.017, alu, hb)
        bevel_box(f"DtlSwitchgear{s}", (s*0.265, -0.415, 1.075), (0.055, 0.05, 0.05),
                  blk, hb, 0.012)
        tube_path(f"DtlLever{s}", [(s*0.27, -0.43, 1.06), (s*0.31, -0.50, 1.045),
                  (s*0.345, -0.545, 1.04)], 0.007, alu, hb, verts=8)
        # mirror: stem + oval housing + glass
        tube_path(f"DtlMirrorStem{s}", [(s*0.24, -0.43, 1.08), (s*0.30, -0.42, 1.20),
                  (s*0.335, -0.415, 1.27)], 0.008, blk, hb, verts=8)
        sphere(f"DtlMirrorShell{s}", (s*0.345, -0.415, 1.30), (0.082, 0.022, 0.058),
               blk, hb, rot=(0, 0, D(-s*6)))
        sphere(f"DtlMirrorGlass{s}", (s*0.345, -0.396, 1.30), (0.072, 0.008, 0.048),
               mat("MirrorGlass", (200, 220, 230), 0.05, 1.0), hb, rot=(0, 0, D(-s*6)))
    bevel_box("DtlMasterCyl", (0.235, -0.445, 1.10), (0.07, 0.055, 0.045), blk, hb, 0.01)
    tube_path("DtlBrakeHose", [(0.24, -0.45, 1.09), (0.16, -0.52, 0.92),
              (0.09, -0.60, 0.62), (0.075, -0.66, 0.40)], 0.006, blk, hb, verts=8)
    tube_path("DtlThrottleCable", [(-0.26, -0.42, 1.07), (-0.14, -0.48, 0.94),
              (-0.05, -0.36, 0.80)], 0.005, blk, hb, verts=8)
    # dash pod with dial texture + idiot lights
    bevel_box("DtlDashPod", (0, -0.475, 1.06), (0.17, 0.07, 0.10), blk, hb, 0.03,
              rot=(D(-18), 0, 0))
    decal("DtlDashDial", (0, -0.448, 1.085), (-1, 0, 0), (0, 0.32, 0.95),
          0.105, 0.105, "dash_dial.png", hb)
    for i, c in enumerate(((60,200,90), (245,160,30), (220,50,50))):
        sphere(f"DtlDashLight{i}", (-0.045 + i*0.045, -0.452, 1.028),
               (0.011, 0.006, 0.011), mat(f"DashLamp{i}", c, 0.3, 0,
               emission=c, es=0.7), hb, seg=12, rings=8)
    # headlight: bucket lathe + reflector + lens + rim; indicators on stalks
    lathe("HeadlightBucket", (0, -0.555, 0.90), 'Y',
          [(0.075, 0.02), (0.06, 0.075), (0.0, 0.095), (-0.055, 0.098),
           (-0.06, 0.085), (0.05, 0.055), (0.07, 0.0)], blk, hb, seg=32)
    lathe("DtlHeadlightRim", (0, -0.618, 0.90), 'Y',
          [(-0.012, 0.104), (0.012, 0.104), (0.012, 0.092), (-0.012, 0.092)],
          chr_, hb, seg=32)
    sphere("DtlHeadlightLens", (0, -0.615, 0.90), (0.09, 0.035, 0.09), LENS(), hb)
    tube("DtlHeadlightBulb", (0, -0.60, 0.90), (0, -0.625, 0.90), 0.022,
         mat("Bulb", (255, 250, 220), 0.2, 0, emission=(255, 240, 190), es=1.6), hb, verts=16)
    for s in (-1, 1):
        tube(f"DtlIndStalkF{s}", (s*0.09, -0.55, 0.90), (s*0.165, -0.55, 0.90),
             0.011, blk, hb)
        sphere(f"DtlIndicatorF{s}", (s*0.19, -0.55, 0.90), (0.032, 0.045, 0.032),
               AMBER(), hb)
    arc_band("FrontFender", -0.68, 0.32, 0.375, 0.15, -58, 42, red, hb, thick=0.014)
    for s in (-1, 1):
        tube(f"DtlFenderStay{s}", (s*0.07, -0.66, 0.40), (s*0.072, -0.44, 0.60),
             0.006, chr_, hb, verts=8)

    # rear: fender, tail light, indicators, plate
    arc_band("RearFender", 0.62, 0.30, 0.355, 0.17, 8, 78, red, root, thick=0.014)
    bevel_box("DtlTailHousing", (0, 0.855, 0.745), (0.17, 0.07, 0.11), blk, root, 0.025)
    bevel_box("DtlTailLens", (0, 0.892, 0.745), (0.145, 0.025, 0.085), REDLENS(), root, 0.01)
    for s in (-1, 1):
        tube(f"DtlIndStalkR{s}", (s*0.08, 0.85, 0.72), (s*0.155, 0.85, 0.72), 0.01, blk, root)
        sphere(f"DtlIndicatorR{s}", (s*0.18, 0.85, 0.72), (0.03, 0.042, 0.03), AMBER(), root)
    bevel_box("DtlPlateHolder", (0, 0.93, 0.56), (0.27, 0.02, 0.16), blk, root, 0.008,
              rot=(D(12), 0, 0))
    decal("DtlRearPlate", (0, 0.945, 0.565), (-1, 0, 0), (0, -0.21, 0.98),
          0.25, 0.125, "plate.png", root)
    # stands
    tube_path("DtlSideStand", [(-0.13, 0.16, 0.32), (-0.20, 0.36, 0.25),
              (-0.22, 0.55, 0.23)], 0.013, STEEL_D(), root, verts=10)
    for s in (-1, 1):
        tube(f"DtlCentreStand{s}", (s*0.11, 0.30, 0.26), (s*0.13, 0.48, 0.10),
             0.011, STEEL_D(), root, verts=8)

    # delivery box on rack: body, lid, hinges, latch, corners, decals
    for s in (-1, 1):
        tube(f"DtlRackLeg{s}", (s*0.15, 0.60, 0.82), (s*0.15, 0.66, 0.96), 0.013, STEEL_D(), root)
        tube(f"DtlRackLegB{s}", (s*0.15, 0.84, 0.84), (s*0.15, 0.80, 0.96), 0.013, STEEL_D(), root)
    rack = []
    for i in range(5):
        rack.append(tube("rk", (-0.22, 0.50 + i*0.11, 0.965), (0.22, 0.50 + i*0.11, 0.965),
                         0.009, STEEL_D(), root, verts=8))
    join_objs(rack, "DtlRearRack", parent=root)
    # phase 18: box slimmed/lowered (0.57x0.52 -> 0.50x0.46, lid top
    # 1.56 -> 1.47) so helmet/shoulders read over it in chase view
    bevel_box("DeliveryBox", (0, 0.72, 1.21), (0.50, 0.54, 0.46), ORANGE(), root, 0.045)
    bevel_box("DeliveryBoxLid", (0, 0.72, 1.465), (0.53, 0.57, 0.07),
              mat("BoxLid", (214, 88, 18), 0.45), root, 0.03)
    bevel_box("DtlBoxHandle", (0, 0.72, 1.515), (0.18, 0.06, 0.03), blk, root, 0.012)
    for sx in (-1, 1):
        for sy in (-1, 1):
            bevel_box(f"DtlBoxCorner{sx}_{sy}", (sx*0.243, 0.72+sy*0.263, 1.02),
                      (0.05, 0.05, 0.10), blk, root, 0.015)
    for s in (-1, 1):
        bevel_box(f"DtlBoxHinge{s}", (s*0.15, 0.458, 1.43), (0.09, 0.025, 0.06), STEEL_D(), root, 0.008)
        bevel_box(f"DtlBoxReflector{s}", (s*0.17, 0.993, 1.05), (0.10, 0.012, 0.045),
                  REDLENS(), root, 0.005)
    bevel_box("DtlBoxLatch", (0, 0.993, 1.38), (0.11, 0.02, 0.13), STEEL_D(), root, 0.008)
    tube("DtlBoxLock", (0, 0.997, 1.34), (0, 1.015, 1.34), 0.02, chr_, root, verts=14)
    decal("BoxLogoR", (0.253, 0.72, 1.21), (0, 1, 0), (0, 0, 1), 0.44, 0.44,
          "delivery_box.png", root)
    decal("BoxLogoL", (-0.253, 0.72, 1.21), (0, -1, 0), (0, 0, 1), 0.44, 0.44,
          "delivery_box.png", root)
    decal("BoxLogoBack", (0, 0.993, 1.21), (-1, 0, 0), (0, 0, 1), 0.44, 0.44,
          "delivery_box.png", root)
    return root

# ---------------------------------------------------------------- rider
def build_rider():
    global CUR
    root = empty("Rider", (0, 0, 0), parent=None); CUR = root
    jacket = mat("JacketTeal", (10, 110, 120), 0.75)
    jeans  = mat("Jeans", (42, 58, 96), 0.85)
    skin   = mat("Skin", (186, 138, 102), 0.65)
    hair   = mat("HairDark", (32, 24, 20), 0.8)
    helmet_m = mat("HelmetYellow", (248, 196, 32), 0.25, 0.1)
    refl   = mat("ReflectiveSilver", (215, 220, 225), 0.35, 0.6,
                 emission=(180, 190, 200), es=0.25)
    shoe_m = mat("ShoeWhite", (238, 238, 240), 0.7)

    # pelvis (origin: hip centre)
    parts = [sphere("p", (0, 0.29, 0.99), (0.185, 0.155, 0.145), jeans, root),
             tube("p", (0, 0.255, 1.095), (0, 0.235, 1.145), 0.165, BLACK(), root, verts=20)]
    # belt buckle
    parts.append(bevel_box("p", (0, 0.125, 1.12), (0.07, 0.02, 0.045), CHROME(), root, 0.006))
    join_objs(parts, "Pelvis", origin=(0, 0.29, 0.99), parent=root)

    # torso: lofted jacket leaning forward, zip, reflective bands, back logo
    secs = []
    torso_prof = [(0.27, 1.06, 0.175, 0.135), (0.22, 1.16, 0.195, 0.145),
                  (0.15, 1.28, 0.21, 0.15), (0.07, 1.38, 0.215, 0.145),
                  (0.015, 1.46, 0.20, 0.13), (-0.01, 1.51, 0.15, 0.105)]
    for cy, cz, hw, hd in torso_prof:   # loop in XY-ish plane at height cz
        loop = []
        for k in range(24):
            a = 2 * math.pi * k / 24
            loop.append(Vector((hw * math.cos(a), cy + hd * math.sin(a), cz)))
        secs.append(loop)
    parts = [loft("t", secs, jacket, root)]
    parts.append(tube_path("t", [(0, 0.125, 1.08), (0, 0.035, 1.27),
                   (0, -0.045, 1.45)], 0.014, BLACK(), root, verts=8))
    for (cy, cz, hw, hd) in ((0.175, 1.235, 0.207, 0.152), (0.045, 1.415, 0.218, 0.148)):
        band = []
        for k in range(25):
            a = 2 * math.pi * k / 24
            band.append((hw * math.cos(a), cy + hd * math.sin(a), cz))
        parts.append(tube_path("t", band, 0.011, refl, root, verts=8))
    parts.append(tube("t", (0, 0.0, 1.49), (0, -0.01, 1.545), 0.105, jacket, root, verts=20))
    parts.append(decal("t", (0, 0.318, 1.30), (-1, 0, 0), (0, -0.42, 0.91),
                       0.26, 0.26, "rider_back.png", root))
    for s in (-1, 1):  # chest pockets
        parts.append(bevel_box("t", (s*0.105, -0.055, 1.36), (0.09, 0.03, 0.10),
                               mat("JacketDark", (8, 84, 92), 0.75), root, 0.01,
                               rot=(D(24), 0, 0)))
    join_objs(parts, "Torso", origin=(0, 0.25, 1.08), parent=root)

    # neck + head (face, beard, ears) ; helmet separate part
    join_objs([tube("n", (0, 0.0, 1.47), (0, -0.015, 1.585), 0.055, skin, root, verts=16)],
              "Neck", origin=(0, 0.0, 1.50), parent=root)
    parts = [sphere("h", (0, -0.02, 1.645), (0.108, 0.115, 0.135), skin, root),
             sphere("h", (0, -0.045, 1.565), (0.092, 0.095, 0.085), skin, root),  # jaw
             sphere("h", (0, -0.068, 1.532), (0.078, 0.070, 0.060), mat("Beard", (48, 36, 30), 0.85), root),  # beard
             sphere("h", (0, -0.128, 1.625), (0.026, 0.035, 0.042), skin, root)]  # nose
    for s in (-1, 1):
        parts.append(sphere("h", (s*0.108, -0.01, 1.63), (0.02, 0.032, 0.045), skin, root))
        parts.append(sphere("h", (s*0.042, -0.122, 1.665), (0.017, 0.012, 0.014),
                            mat("Eyes", (25, 18, 14), 0.35), root, seg=14, rings=10))
        parts.append(bevel_box("h", (s*0.044, -0.118, 1.70), (0.052, 0.014, 0.013),
                               hair, root, 0.005, rot=(0, 0, D(-s*8))))
    parts.append(bevel_box("h", (0, -0.132, 1.578), (0.05, 0.014, 0.012),
                           mat("Lips", (150, 90, 80), 0.6), root, 0.005))
    join_objs(parts, "Head", origin=(0, -0.01, 1.56), parent=root)

    # open-face helmet: parametric shell (rim higher at front) + peak + stripe
    verts_l, faces = [], []
    NA, NP = 36, 12
    for j in range(NP + 1):
        for i in range(NA):
            a = 2 * math.pi * i / NA            # a=pi -> front (-Y)? x=sin, y=cos
            rim = D(98) - D(20) * max(0.0, -math.cos(a)) - D(8) * max(0.0, math.cos(a))
            phi = rim * j / NP                  # from top pole
            r = 0.152
            verts_l.append(Vector((r * math.sin(phi) * math.sin(a),
                                   -0.015 + r * 1.06 * math.sin(phi) * math.cos(a),
                                   1.655 + r * 1.08 * math.cos(phi))))
    for j in range(NP):
        for i in range(NA):
            i2 = (i + 1) % NA
            faces.append((j*NA+i, j*NA+i2, (j+1)*NA+i2, (j+1)*NA+i))
    shell = mesh_obj("hm", verts_l, faces, helmet_m, root, smooth_angle=60)
    mod = shell.modifiers.new("sol", 'SOLIDIFY'); mod.thickness = 0.012
    mod.offset = -1.0
    bpy.context.view_layer.objects.active = shell; shell.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name); shell.select_set(False)
    parts = [shell]
    # peak / brim at front
    parts.append(prism_yz("hm", [(-0.145, 1.735), (-0.24, 1.715), (-0.255, 1.70),
                                 (-0.15, 1.705)], 0.085, helmet_m, root, bevel=0.008))
    # centre stripe over the top (slot 1, tinted darker by Dress via Helmet name
    # only for slot0; stripe keeps its colour)
    stripe = []
    for i in range(13):
        t = i / 12; a = D(-62 + 124 * t)
        stripe.append(bevel_box("hm", (0, -0.015 + 0.160*math.sin(a),
                        1.655 + 0.163*math.cos(a)), (0.050, 0.056, 0.008),
                        mat("HelmetStripeM", (196, 30, 38), 0.3), root, 0.006,
                        rot=(-a, 0, 0)))
    parts.extend(stripe)
    for s in (-1, 1):  # chin strap + buckle
        parts.append(tube_path("hm", [(s*0.135, -0.02, 1.62), (s*0.10, -0.05, 1.52),
                       (s*0.045, -0.07, 1.495)], 0.013, BLACK(), root, verts=8))
    parts.append(bevel_box("hm", (0.05, -0.075, 1.50), (0.035, 0.02, 0.03),
                           CHROME(), root, 0.005))
    join_objs(parts, "Helmet", origin=(0, -0.01, 1.60), parent=root)

    # arms + legs, origins at joints, hands wrapped on grips (±0.325,-0.37,1.065)
    for s in (-1, 1):
        sh, el, wr = (s*0.215, 0.03, 1.42), (s*0.365, -0.06, 1.17), (s*0.325, -0.345, 1.07)
        parts = [tube("a", sh, el, 0.072, jacket, root, r2=0.058, verts=16),
                 sphere("a", sh, (0.085, 0.085, 0.085), jacket, root),
                 sphere("a", el, (0.06, 0.06, 0.06), jacket, root)]
        mid = Vector(sh).lerp(Vector(el), 0.55)
        parts.append(tube("a", tuple(Vector(sh).lerp(Vector(el), 0.48)),
                          tuple(Vector(sh).lerp(Vector(el), 0.62)), 0.066, refl, root, verts=16))
        join_objs(parts, f"UpperArm{s}", origin=sh, parent=root)
        parts = [tube("a", el, wr, 0.056, jacket, root, r2=0.045, verts=16),
                 tube("a", tuple(Vector(el).lerp(Vector(wr), 0.82)), wr, 0.05,
                      BLACK(), root, verts=16)]
        join_objs(parts, f"Forearm{s}", origin=el, parent=root)
        # glove: palm + curled fingers around grip axis (grip runs ~Y)
        parts = [sphere("g", (s*0.325, -0.375, 1.075), (0.05, 0.062, 0.055),
                        mat("GloveM", (35, 35, 40), 0.8), root)]
        for i in range(4):
            fx = s * (0.30 + 0.017 * i)
            parts.append(tube_path("g", [(fx, -0.415, 1.10), (fx, -0.445, 1.065),
                           (fx, -0.425, 1.03), (fx, -0.39, 1.035)], 0.0125,
                           mat("GloveM", (35, 35, 40), 0.8), root, verts=8))
        parts.append(tube_path("g", [(s*0.29, -0.35, 1.05), (s*0.295, -0.40, 1.03),
                       (s*0.315, -0.43, 1.045)], 0.014,
                       mat("GloveM", (35, 35, 40), 0.8), root, verts=8))
        join_objs(parts, f"Glove{s}", origin=wr, parent=root)

        hip, knee, ank = (s*0.13, 0.27, 0.96), (s*0.265, -0.15, 0.75), (s*0.26, 0.03, 0.45)
        parts = [tube("l", hip, knee, 0.098, jeans, root, r2=0.078, verts=16),
                 sphere("l", hip, (0.10, 0.10, 0.10), jeans, root),
                 sphere("l", knee, (0.082, 0.082, 0.082), jeans, root)]
        join_objs(parts, f"Thigh{s}", origin=hip, parent=root)
        parts = [tube("l", knee, ank, 0.072, jeans, root, r2=0.055, verts=16),
                 tube("l", tuple(Vector(knee).lerp(Vector(ank), 0.85)), ank, 0.062,
                      mat("JeansCuff", (90, 115, 160), 0.85), root, verts=16)]
        join_objs(parts, f"Shin{s}", origin=knee, parent=root)
        # sneaker: profile prism + sole + toe cap + laces; toe forward (-Y),
        # ball on peg (peg at y 0.02 z 0.37)
        parts = [prism_yz("s", [(0.10, 0.385), (0.105, 0.47), (0.03, 0.50),
                                (-0.06, 0.465), (-0.145, 0.435), (-0.185, 0.41),
                                (-0.19, 0.385)], 0.052, shoe_m, root,
                          bevel=0.018, x_off=s*0.26),
                 prism_yz("s", [(0.11, 0.355), (-0.195, 0.355), (-0.20, 0.388),
                                (0.11, 0.388)], 0.056,
                          mat("SoleM", (245, 245, 245), 0.8), root,
                          bevel=0.01, x_off=s*0.26),
                 sphere("s", (s*0.26, -0.165, 0.41), (0.050, 0.040, 0.032),
                        mat("ToeCap", (196, 30, 38), 0.6), root)]
        for i in range(4):
            parts.append(box("s", (s*0.26, -0.03 - i*0.032, 0.475 - i*0.012),
                             (0.07, 0.014, 0.008), WHITE(), root, rot=(D(20), 0, 0)))
        join_objs(parts, f"Shoe{s}", origin=ank, parent=root)
    return root

# ---------------------------------------------------------------- microbus
def build_microbus():
    global CUR
    root = empty("Microbus", (0, 0, 0), parent=None); CUR = root
    white, blk = PAINT_WHITE(), BLACK()

    # body shell: lofted sections, sloped nose/windshield, flat roof
    # (y, halfwidth_bottom, halfwidth_top, z_bottom, z_top)
    prof = [(-2.36, 0.86, 0.84, 0.40, 1.00), (-2.34, 0.90, 0.88, 0.34, 1.10),
            (-2.26, 0.92, 0.89, 0.32, 1.20), (-2.02, 0.92, 0.86, 0.32, 1.62),
            (-1.78, 0.92, 0.845, 0.32, 1.94), (-1.62, 0.92, 0.84, 0.32, 2.02),
            (-0.6, 0.92, 0.84, 0.32, 2.04), (0.8, 0.92, 0.84, 0.32, 2.04),
            (2.05, 0.92, 0.84, 0.32, 2.04), (2.30, 0.915, 0.835, 0.33, 2.02),
            (2.36, 0.89, 0.81, 0.38, 1.96)]
    secs = []
    for y, hwb, hwt, zb, zt in prof:
        secs.append(rrect_loop(0, y, (zb+zt)/2, hwb, (zt-zb)/2, 0.13, 'XZ',
                               seg=5, hw_top=hwt))
    loft("Body", secs, white, root)
    bevel_box("DtlLowerSkirt", (0, 0, 0.30), (1.80, 4.55, 0.22), GREY(), root, 0.05)
    # blue waist stripe + orange pinstripe, sides and front
    for s in (-1, 1):
        bevel_box(f"DtlStripe{s}", (s*0.923, 0.02, 0.98), (0.012, 4.62, 0.20), BLUE(), root, 0.005)
        box(f"DtlPinstripe{s}", (s*0.925, 0.02, 1.115), (0.01, 4.62, 0.035), ORANGE(), root)
        decal(f"DtlSideDecal{s}", (s*0.932, 0.05, 0.66),
              (0, s, 0), (0, 0, 1), 1.9, 0.36, "microbus_side.png", root)
    bevel_box("DtlFrontStripe", (0, -2.365, 0.98), (1.72, 0.012, 0.20), BLUE(), root, 0.005)

    # interior (visible through glass): floor, dash, wheel, seats
    box("DtlCabinFloor", (0, 0.1, 0.52), (1.66, 4.3, 0.06), mat("CabinFloor", (70,70,75), 0.9), root)
    bevel_box("DtlDashboard", (0, -2.02, 1.13), (1.62, 0.42, 0.24),
              mat("DashGrey", (55, 58, 64), 0.8), root, 0.05)
    tube("DtlSteerColumn", (-0.45, -1.98, 1.08), (-0.45, -1.80, 1.22), 0.028, blk, root)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.21, minor_radius=0.022,
        major_segments=28, minor_segments=10, location=(-0.45, -1.78, 1.25),
        rotation=(D(62), 0, 0))
    sw = bpy.context.object; sw.name = "DtlSteeringWheel"
    _finish(sw, blk, root, smooth_angle=50)
    tube("DtlSteerSpoke", (-0.66, -1.80, 1.225), (-0.24, -1.80, 1.225), 0.016, blk, root)
    def seat(name, x, y, w=0.55):
        bevel_box(name+"Base", (x, y, 0.82), (w, 0.52, 0.16), SEAT_BLUE(), root, 0.05)
        bevel_box(name+"Back", (x, y+0.30, 1.16), (w, 0.15, 0.62), SEAT_BLUE(), root,
                  0.05, rot=(D(-8), 0, 0))
        bevel_box(name+"Head", (x, y+0.36, 1.56), (0.26, 0.11, 0.18), SEAT_BLUE(), root, 0.04)
        box(name+"Ped", (x, y, 0.62), (w*0.7, 0.4, 0.26), STEEL_D(), root)
    seat("DtlDriverSeat", -0.45, -1.52)
    seat("DtlPassSeat", 0.45, -1.52)
    for i, y in enumerate((-0.55, 0.35, 1.25)):
        seat(f"DtlBench{i}L", -0.42, y, w=0.78)
        seat(f"DtlBench{i}R", 0.42, y, w=0.78)
    seat("DtlBenchRear", 0, 2.0, w=1.5)
    box("DtlCeiling", (0, 0.25, 1.97), (1.6, 3.9, 0.04), CREAM(), root)

    # glazing: rubber frame + glass inset, pillars stay body colour
    def window_side(s, y, w, name, z=1.55, h=0.60):
        bevel_box(name+"Frame", (s*0.907, y, z), (0.03, w+0.06, h+0.06), blk, root, 0.025)
        bevel_box(name, (s*0.918, y, z), (0.02, w, h), GLASS_D(), root, 0.02)
    for s in (-1, 1):
        window_side(s, -1.72, 0.72, f"DtlDriverWin{s}")
        for i, y in enumerate((-0.85, 0.08, 1.01)):
            window_side(s, y, 0.80, f"DtlSideWin{s}_{i}")
        window_side(s, 1.92, 0.62, f"DtlRearSideWin{s}")
    # windshield on the slope + wipers + route board inside top
    bevel_box("DtlWindshieldFrame", (0, -1.955, 1.585), (1.66, 0.05, 0.94), blk, root,
              0.04, rot=(D(-37), 0, 0))
    bevel_box("DtlWindshield", (0, -1.968, 1.588), (1.56, 0.04, 0.86), GLASS_D(), root,
              0.03, rot=(D(-37), 0, 0))
    for s in (-1, 1):
        tube_path(f"DtlWiper{s}", [(s*0.38, -2.13, 1.30), (s*0.30, -2.06, 1.47),
                  (s*0.24, -2.00, 1.62)], 0.011, blk, root, verts=8)
    bevel_box("DtlRouteBoardFrame", (0, -1.905, 1.80), (1.02, 0.035, 0.28), blk, root,
              0.02, rot=(D(18), 0, 0))
    decal("DtlRouteBoard", (0, -1.928, 1.80), (1, 0, 0), (0, -0.31, 0.95),
          0.96, 0.24, "microbus_route.png", root)
    bevel_box("DtlRearWinFrame", (0, 2.345, 1.56), (1.52, 0.05, 0.72), blk, root, 0.04)
    bevel_box("DtlRearWindow", (0, 2.355, 1.56), (1.42, 0.04, 0.63), GLASS_D(), root, 0.03)
    tube_path("DtlRearWiper", [(0.1, 2.385, 1.28), (0.22, 2.385, 1.48),
              (0.30, 2.385, 1.66)], 0.01, blk, root, verts=8)
    decal("DtlRearDecal", (0, 2.372, 1.02), (-1, 0, 0), (0, 0, 1), 1.35, 0.34,
          "microbus_rear.png", root)

    # front face: grille, lamps, bumper, plate, emblem
    bevel_box("DtlGrille", (0, -2.375, 0.72), (1.02, 0.05, 0.30), blk, root, 0.03)
    slats = [box("gs", (0, -2.405, 0.62 + i*0.065), (0.94, 0.015, 0.028), CHROME(), root)
             for i in range(4)]
    join_objs(slats, "DtlGrilleSlats", parent=root)
    tube("DtlEmblem", (0, -2.40, 0.86), (0, -2.43, 0.86), 0.055, CHROME(), root, verts=24)
    for s in (-1, 1):
        bevel_box(f"DtlHeadlightHouse{s}", (s*0.655, -2.365, 0.99), (0.46, 0.06, 0.24),
                  blk, root, 0.04)
        bevel_box(f"DtlHeadlight{s}", (s*0.655, -2.39, 0.99), (0.42, 0.04, 0.20),
                  LENS(), root, 0.035)
        for i in range(2):
            tube(f"DtlReflector{s}_{i}", (s*(0.56+i*0.19), -2.40, 0.99),
                 (s*(0.56+i*0.19), -2.42, 0.99), 0.062,
                 mat("Reflector", (240, 242, 245), 0.25, 0.4,
                     emission=(255, 246, 210), es=0.5), root, verts=20)
        bevel_box(f"DtlFrontIndicator{s}", (s*0.865, -2.36, 0.99), (0.09, 0.05, 0.20),
                  AMBER(), root, 0.025)
        bevel_box(f"DtlFogLamp{s}", (s*0.62, -2.44, 0.44), (0.20, 0.04, 0.11),
                  LENS(), root, 0.03)
    bevel_box("DtlFrontBumper", (0, -2.42, 0.42), (1.88, 0.16, 0.26), GREY(), root, 0.06)
    bevel_box("DtlRearBumper", (0, 2.42, 0.42), (1.88, 0.16, 0.26), GREY(), root, 0.06)
    decal("DtlFrontPlate", (0, -2.505, 0.42), (1, 0, 0), (0, 0, 1), 0.44, 0.22,
          "plate.png", root)
    decal("DtlRearPlate", (0, 2.505, 0.62), (-1, 0, 0), (0, 0, 1), 0.44, 0.22,
          "plate.png", root)

    # rear lamps: stacked red/amber/white segments
    for s in (-1, 1):
        bevel_box(f"DtlTailHouse{s}", (s*0.80, 2.365, 1.02), (0.17, 0.05, 0.56), blk, root, 0.03)
        bevel_box(f"DtlTailRed{s}", (s*0.80, 2.39, 1.16), (0.14, 0.03, 0.26), REDLENS(), root, 0.02)
        bevel_box(f"DtlTailAmber{s}", (s*0.80, 2.39, 0.96), (0.14, 0.03, 0.13), AMBER(), root, 0.02)
        bevel_box(f"DtlTailWhite{s}", (s*0.80, 2.39, 0.83), (0.14, 0.03, 0.11), LENS(), root, 0.02)
        bevel_box(f"DtlRearHandle{s}", (s*0.18, 2.38, 1.10), (0.16, 0.03, 0.035), blk, root, 0.01)

    # doors: outlines, handles, sliding rail (right), fuel flap (left)
    for s in (-1, 1):
        outline = [(-2.12, 0.42), (-2.12, 1.86), (-1.30, 1.86), (-1.30, 0.42)]
        pts = [(s*0.928, y, z) for y, z in outline] + [(s*0.928, -2.12, 0.42)]
        tube_path(f"DtlDoorOutline{s}", pts, 0.007, mat("PanelGap", (60,62,66), 0.8),
                  root, verts=6, smooth=False)
        bevel_box(f"DtlDoorHandle{s}", (s*0.935, -1.42, 1.14), (0.025, 0.17, 0.04),
                  blk, root, 0.012)
        bevel_box(f"DtlSideStep{s}", (s*0.96, -2.02, 0.28), (0.16, 0.46, 0.05),
                  STEEL_D(), root, 0.02)
        # mirrors on arms
        tube_path(f"DtlMirrorArm{s}", [(s*0.90, -2.08, 1.62), (s*1.06, -2.16, 1.66),
                  (s*1.09, -2.16, 1.58)], 0.016, blk, root, verts=8)
        bevel_box(f"DtlMirrorShell{s}", (s*1.10, -2.16, 1.47), (0.07, 0.17, 0.32),
                  blk, root, 0.03)
        bevel_box(f"DtlMirrorGlass{s}", (s*1.10, -2.065, 1.47), (0.055, 0.015, 0.28),
                  mat("MirrorGlass", (200, 220, 230), 0.05, 1.0), root, 0.02)
    tube("DtlSlidingRail", (0.928, -0.15, 1.18), (0.928, 1.55, 1.18), 0.011, STEEL_D(), root, verts=8)
    outline = [(-0.42, 0.42), (-0.42, 1.86), (0.55, 1.86), (0.55, 0.42)]
    tube_path("DtlSlidingOutline", [(0.928, y, z) for y, z in outline] +
              [(0.928, -0.42, 0.42)], 0.007, mat("PanelGap", (60,62,66), 0.8), root,
              verts=6, smooth=False)
    bevel_box("DtlSlidingHandle", (0.935, -0.28, 1.10), (0.025, 0.05, 0.17), blk, root, 0.012)
    tube("DtlFuelFlap", (-0.918, 1.55, 1.22), (-0.928, 1.55, 1.22), 0.065, white, root, verts=24)

    # roof: ribs, AC pod with vents, antenna
    ribs = [box("rr", (x, 0.25, 2.045), (0.05, 3.7, 0.018), white, root)
            for x in (-0.55, -0.28, 0.28, 0.55)]
    join_objs(ribs, "DtlRoofRibs", parent=root)
    bevel_box("DtlRoofAC", (0, 0.55, 2.11), (0.95, 1.75, 0.14), white, root, 0.05)
    vents = [box("rv", (0, -0.05 + i*0.24, 2.185), (0.75, 0.10, 0.015), GREY(), root)
             for i in range(6)]
    join_objs(vents, "DtlRoofACVents", parent=root)
    tube_path("DtlAntenna", [(0.72, -1.55, 2.02), (0.76, -1.48, 2.30),
              (0.78, -1.44, 2.44)], 0.006, blk, root, verts=6)

    # wheels + arches + mudflaps + exhaust
    for nm, x, y in (("Wheel_FL", -0.845, -1.52), ("Wheel_FR", 0.845, -1.52),
                     ("Wheel_RL", -0.845, 1.52), ("Wheel_RR", 0.845, 1.52)):
        wheel(nm, (x, y, 0.36), 0.36, 0.24, root, 'steel', tread_n=40)
        s = 1 if x > 0 else -1
        tube(f"DtlArchInner{nm}", (s*0.68, y, 0.42), (s*0.73, y, 0.42), 0.43, blk, root, verts=28)
        arc_pts = [(s*0.93, y + 0.435*math.sin(D(a)), 0.36 + 0.435*math.cos(D(a)))
                   for a in range(-82, 83, 12)]
        tube_path(f"DtlArchTrim{nm}", arc_pts, 0.02, blk, root, verts=8)
        bevel_box(f"DtlMudflap{nm}", (x, y + 0.44, 0.20), (0.26, 0.03, 0.36), blk, root, 0.01)
    tube_path("DtlExhaust", [(0.45, 1.6, 0.24), (0.52, 2.1, 0.22), (0.55, 2.42, 0.24)],
              0.035, STEEL_D(), root, verts=12)
    tube("DtlExhaustTip", (0.55, 2.42, 0.24), (0.55, 2.52, 0.24), 0.04, blk, root, verts=14)
    return root

# ---------------------------------------------------------------- tuk-tuk
def build_tuktuk():
    global CUR
    root = empty("TukTuk", (0, 0, 0), parent=None); CUR = root
    yel, blk = PAINT_YEL(), BLACK()

    # rear body tub: lofted, rounded; side stripe + decal; rear panel
    prof = [(0.18, 0.52, 0.50, 0.34, 0.86), (0.45, 0.62, 0.60, 0.30, 0.92),
            (0.85, 0.64, 0.62, 0.30, 0.94), (1.20, 0.63, 0.61, 0.32, 0.94),
            (1.34, 0.58, 0.56, 0.38, 0.92)]
    secs = [rrect_loop(0, y, (zb+zt)/2, hwb, (zt-zb)/2, 0.12, 'XZ', seg=5, hw_top=hwt)
            for y, hwb, hwt, zb, zt in prof]
    loft("RearBody", secs, yel, root)
    for s in (-1, 1):
        bevel_box(f"DtlSideStripe{s}", (s*0.638, 0.82, 0.875), (0.012, 1.02, 0.055), blk, root, 0.005)
        decal(f"DtlSideDecal{s}", (s*0.645, 0.82, 0.63), (0, s, 0), (0, 0, 1),
              0.88, 0.20, "tuktuk_side.png", root)
        arc_pts = [(s*0.645, 0.88 + 0.345*math.sin(D(a)), 0.28 + 0.345*math.cos(D(a)))
                   for a in range(-80, 81, 12)]
        tube_path(f"DtlRearArch{s}", arc_pts, 0.02, blk, root, verts=8)
    decal("DtlRearSign", (0, 1.365, 0.66), (-1, 0, 0), (0, 0, 1), 0.84, 0.42,
          "tuktuk_rear.png", root)
    for s in (-1, 1):
        bevel_box(f"DtlTailHouse{s}", (s*0.50, 1.35, 0.88), (0.16, 0.05, 0.13), blk, root, 0.025)
        bevel_box(f"DtlTailLight{s}", (s*0.50, 1.38, 0.88), (0.13, 0.03, 0.10), REDLENS(), root, 0.02)
        bevel_box(f"DtlRearMudflap{s}", (s*0.56, 1.24, 0.18), (0.24, 0.03, 0.32), blk, root, 0.01)
    decal("DtlRearPlate", (0, 1.375, 0.36), (-1, 0, 0), (0, 0, 1), 0.34, 0.17,
          "plate.png", root)
    tube_path("DtlRearBumperBar", [(-0.58, 1.34, 0.30), (-0.60, 1.44, 0.30),
              (0, 1.47, 0.30), (0.60, 1.44, 0.30), (0.58, 1.34, 0.30)],
              0.022, CHROME(), root, verts=10)

    # floor + driver area
    bevel_box("DtlFloor", (0, -0.05, 0.36), (0.94, 1.30, 0.07),
              mat("FloorSteel", (60, 62, 66), 0.8), root, 0.02)
    ribs = [box("fr", (x, -0.05, 0.40), (0.035, 1.2, 0.012), STEEL_D(), root)
            for x in (-0.4, -0.24, -0.08, 0.08, 0.24, 0.4)]
    join_objs(ribs, "DtlFloorRibs", parent=root)
    bevel_box("DtlSaddleBase", (0, -0.20, 0.62), (0.46, 0.46, 0.42), yel, root, 0.06)
    secs = [rrect_loop(0, y, cz, hw, hh, min(hw, hh)*0.9, 'XZ', seg=4)
            for y, hw, cz, hh in ((-0.42, 0.16, 0.87, 0.05), (-0.28, 0.23, 0.89, 0.065),
                                  (-0.05, 0.24, 0.90, 0.07), (0.08, 0.20, 0.89, 0.06))]
    loft("DriverSaddle", secs, SEAT_RED(), root)
    bevel_box("DtlDriverBackrest", (0, 0.10, 1.00), (0.52, 0.11, 0.34), SEAT_RED(), root,
              0.05, rot=(D(-8), 0, 0))
    for s in (-1, 1):
        tube(f"DtlBackrestPost{s}", (s*0.18, 0.08, 0.84), (s*0.18, 0.11, 0.98),
             0.014, STEEL_D(), root)

    # passenger bench: tufted cushion + back, piping, buttons
    bevel_box("BenchSeat", (0, 0.82, 0.99), (1.08, 0.50, 0.17), SEAT_RED(), root, 0.06)
    bevel_box("BenchBack", (0, 1.13, 1.23), (1.08, 0.14, 0.44), SEAT_RED(), root, 0.06,
              rot=(D(-7), 0, 0))
    buttons = []
    for ix in range(5):
        for iz in range(2):
            buttons.append(sphere("bt", (-0.40 + ix*0.20, 1.045 - iz*0.02,
                                  1.14 + iz*0.19), (0.022, 0.012, 0.022),
                                  mat("SeatButton", (110, 22, 30), 0.6), root, seg=12, rings=8))
        buttons.append(sphere("bt", (-0.40 + ix*0.20, 0.82, 1.078),
                              (0.022, 0.022, 0.010), mat("SeatButton", (110, 22, 30), 0.6),
                              root, seg=12, rings=8))
    join_objs(buttons, "DtlBenchButtons", parent=root)
    tube_path("DtlBenchPiping", [(-0.53, 0.60, 1.06), (-0.54, 0.82, 1.075),
              (-0.53, 1.04, 1.06), (0, 1.07, 1.06), (0.53, 1.04, 1.06),
              (0.54, 0.82, 1.075), (0.53, 0.60, 1.06)], 0.011, CREAM(), root, verts=8)
    for s in (-1, 1):  # chrome grab rails beside bench
        tube_path(f"DtlGrabRail{s}", [(s*0.60, 0.42, 0.92), (s*0.62, 0.55, 1.08),
                  (s*0.62, 1.05, 1.08), (s*0.60, 1.18, 0.94)], 0.016, CHROME(), root, verts=10)

    # front cowl: lofted shield, apron, leg shield inner, chrome trim, stripe
    prof = [(-1.08, 0.20, 0.16, 0.42, 0.78), (-1.02, 0.27, 0.22, 0.36, 0.92),
            (-0.92, 0.31, 0.26, 0.34, 1.02), (-0.78, 0.315, 0.27, 0.36, 1.06),
            (-0.64, 0.29, 0.25, 0.42, 1.04), (-0.55, 0.24, 0.21, 0.55, 0.98)]
    secs = [rrect_loop(0, y, (zb+zt)/2, hwb, (zt-zb)/2, 0.11, 'XZ', seg=5, hw_top=hwt)
            for y, hwb, hwt, zb, zt in prof]
    loft("FrontCowl", secs, yel, root)
    bevel_box("DtlCowlStripe", (0, -1.045, 0.60), (0.34, 0.03, 0.10), blk, root, 0.02,
              rot=(D(14), 0, 0))
    tube_path("DtlCowlTrim", [(-0.28, -0.86, 0.48), (-0.20, -1.0, 0.62),
              (0, -1.06, 0.68), (0.20, -1.0, 0.62), (0.28, -0.86, 0.48)],
              0.012, CHROME(), root, verts=8)
    tube("DtlCowlBadge", (0, -1.02, 0.80), (0, -1.055, 0.80), 0.045, CHROME(), root, verts=20)
    decal("DtlFrontPlate", (0, -1.085, 0.50), (1, 0, 0), (0, 0.24, 0.97), 0.30, 0.15,
          "plate.png", root)
    # steering column, handlebar, dash, mirrors (pivoted as one assembly)
    hb = empty("Handlebar", (0, -0.62, 1.02), root)
    tube("DtlSteerColumn", (0, -0.72, 0.86), (0, -0.63, 1.06), 0.032, STEEL_D(), hb)
    tube_path("DtlHandlebarTube", [(-0.31, -0.52, 1.12), (-0.24, -0.58, 1.13),
              (0, -0.615, 1.11), (0.24, -0.58, 1.13), (0.31, -0.52, 1.12)],
              0.015, CHROME(), hb, verts=12)
    for s in (-1, 1):
        tube(f"DtlGrip{s}", (s*0.27, -0.545, 1.122), (s*0.325, -0.51, 1.118),
             0.022, RUBBER(), hb, verts=14)
        tube_path(f"DtlMirrorStem{s}", [(s*0.22, -0.58, 1.13), (s*0.33, -0.60, 1.26),
                  (s*0.37, -0.61, 1.34)], 0.008, blk, hb, verts=8)
        sphere(f"DtlMirrorShell{s}", (s*0.38, -0.61, 1.38), (0.078, 0.02, 0.055), blk, hb)
        sphere(f"DtlMirrorGlass{s}", (s*0.38, -0.592, 1.38), (0.068, 0.008, 0.046),
               mat("MirrorGlass", (200, 220, 230), 0.05, 1.0), hb)
        tube_path(f"DtlLever{s}", [(s*0.25, -0.57, 1.11), (s*0.30, -0.64, 1.09),
                  (s*0.335, -0.68, 1.085)], 0.007, ALU(), hb, verts=8)
    bevel_box("DtlDashPod", (0, -0.63, 1.10), (0.24, 0.10, 0.13), blk, hb, 0.04,
              rot=(D(-16), 0, 0))
    decal("DtlDashDial", (0, -0.595, 1.135), (-1, 0, 0), (0, 0.28, 0.96),
          0.11, 0.11, "dash_dial.png", hb)
    # headlight + indicators on cowl
    lathe("HeadlightBucket", (0, -1.06, 0.90), 'Y',
          [(0.06, 0.02), (0.045, 0.085), (-0.02, 0.105), (-0.055, 0.108),
           (-0.06, 0.095), (0.04, 0.06), (0.055, 0.0)], CHROME(), root, seg=32)
    sphere("DtlHeadlightLens", (0, -1.115, 0.90), (0.095, 0.035, 0.095), LENS(), root)
    for s in (-1, 1):
        tube(f"DtlIndStalk{s}", (s*0.24, -0.98, 0.86), (s*0.32, -1.0, 0.86), 0.011, blk, root)
        sphere(f"DtlIndicator{s}", (s*0.35, -1.01, 0.86), (0.034, 0.048, 0.034), AMBER(), root)
    # front fork + fender + wheel (wheel pivots with handlebar)
    for s in (-1, 1):
        tube(f"DtlFork{s}", (s*0.055, -0.80, 0.72), (s*0.055, -0.98, 0.27), 0.026, STEEL_D(), hb)
        tube(f"DtlForkCover{s}", (s*0.055, -0.82, 0.68), (s*0.055, -0.90, 0.45), 0.038, yel, hb)
    arc_band("FrontFender", -0.98, 0.27, 0.325, 0.16, -55, 48, yel, hb, thick=0.014)
    wheel("FrontWheel", (0, -0.98, 0.27), 0.27, 0.10, hb, 'steel', tread_n=34)
    wheel("Wheel_RL", (-0.60, 0.88, 0.28), 0.28, 0.13, root, 'steel', tread_n=34)
    wheel("Wheel_RR", (0.60, 0.88, 0.28), 0.28, 0.13, root, 'steel', tread_n=34)
    # exhaust + engine hint under bench
    bevel_box("DtlEngineBlock", (0, 0.95, 0.34), (0.62, 0.62, 0.34), STEEL_D(), root, 0.06)
    tube_path("DtlExhaustPipe", [(0.20, 0.85, 0.30), (0.38, 1.05, 0.26),
              (0.42, 1.28, 0.26)], 0.026, CHROME(), root, verts=12)
    lathe("DtlMuffler", (0.42, 1.22, 0.26), 'Y',
          [(-0.20, 0.028), (-0.14, 0.05), (0.08, 0.055), (0.18, 0.045),
           (0.20, 0.038), (0.20, 0.0), (-0.20, 0.0)], ALU(), root, seg=26)
    tube("DtlMufflerOutlet", (0.42, 1.42, 0.26), (0.42, 1.45, 0.26), 0.024, blk, root, verts=14)

    # windshield + frame + wiper
    bevel_box("DtlWindshield", (0, -0.72, 1.40), (0.86, 0.025, 0.62), GLASS(), root,
              0.03, rot=(D(12), 0, 0))
    for s in (-1, 1):
        tube(f"DtlScreenPost{s}", (s*0.44, -0.66, 1.10), (s*0.44, -0.79, 1.70),
             0.018, blk, root)
    tube("DtlScreenTop", (-0.44, -0.79, 1.70), (0.44, -0.79, 1.70), 0.018, blk, root)
    tube("DtlScreenBottom", (-0.44, -0.66, 1.10), (0.44, -0.66, 1.10), 0.018, blk, root)
    tube_path("DtlWiper", [(-0.05, -0.70, 1.14), (0.08, -0.735, 1.34),
              (0.16, -0.75, 1.50)], 0.009, blk, root, verts=8)

    # canopy: curved vinyl roof (parametric sheet + solidify), seams,
    # scalloped valance + tassels, chrome posts
    verts_l, faces = [], []
    NX, NY = 16, 14
    for j in range(NY + 1):
        y = -0.82 + 2.14 * j / NY
        edge = min(1.0, min(j, NY - j) / 2.5)          # droop at front/rear
        for i in range(NX + 1):
            x = -0.68 + 1.36 * i / NX
            z = 1.80 - 0.16 * (x / 0.68) ** 2 - 0.10 * (1 - edge)
            verts_l.append(Vector((x, y, z)))
    for j in range(NY):
        for i in range(NX):
            a = j * (NX+1) + i
            faces.append((a, a+1, a+NX+2, a+NX+1))
    canopy = mesh_obj("Canopy", verts_l, faces, VINYL(), root, smooth_angle=60)
    mod = canopy.modifiers.new("sol", 'SOLIDIFY'); mod.thickness = 0.018
    bpy.context.view_layer.objects.active = canopy; canopy.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name); canopy.select_set(False)
    seams = []
    for y in (-0.35, 0.25, 0.85):
        pts = [(x, y, 1.805 - 0.16 * (x / 0.68) ** 2) for x in
               [(-0.66 + 0.132 * k) for k in range(11)]]
        seams.append(tube_path("cs", pts, 0.008, blk, root, verts=6))
    join_objs(seams, "DtlCanopySeams", parent=root)
    # valance scallops + tassels around sides/rear/front
    scallops, tassels = [], []
    tas_cols = [(230, 60, 50), (250, 190, 30), (40, 160, 90), (40, 100, 220)]
    spots = []
    for k in range(8):
        y = -0.70 + k * 0.275
        spots += [(-0.675, y), (0.675, y)]
    for k in range(7):
        spots.append((-0.54 + k * 0.18, 1.315))
    for k in range(7):
        spots.append((-0.54 + k * 0.18, -0.815))
    for i, (x, y) in enumerate(spots):
        z = 1.80 - 0.16 * (x / 0.68) ** 2 - (0.10 if abs(y) > 1.2 or y < -0.7 else 0.0)
        scallops.append(sphere("sc", (x, y, z - 0.028), (0.058, 0.058, 0.042),
                               VINYL(), root, seg=14, rings=10))
        c = tas_cols[i % 4]
        tassels.append(tube("ta", (x, y, z - 0.065), (x, y, z - 0.155), 0.013,
                            mat(f"Tassel{i%4}", c, 0.8), root, r2=0.022, verts=10))
    join_objs(scallops, "DtlValance", parent=root)
    join_objs(tassels, "DtlTassels", parent=root)
    for s in (-1, 1):
        tube(f"DtlCanopyPostF{s}", (s*0.60, -0.62, 1.02), (s*0.63, -0.70, 1.66),
             0.017, CHROME(), root)
        tube(f"DtlCanopyPostR{s}", (s*0.60, 1.22, 0.94), (s*0.63, 1.26, 1.66),
             0.017, CHROME(), root)
    return root

# ---------------------------------------------------------------- export
def descendants(root):
    out = [root]
    for c in root.children: out.extend(descendants(c))
    return out

def model_stats(root):
    dg = bpy.context.evaluated_depsgraph_get()
    tris = meshes = 0
    mins, maxs = Vector((1e9,)*3), Vector((-1e9,)*3)
    for o in descendants(root):
        if o.type != 'MESH': continue
        meshes += 1
        ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles()
        tris += len(me.loop_triangles); ev.to_mesh_clear()
        for corner in o.bound_box:
            w = o.matrix_world @ Vector(corner)
            mins = Vector(map(min, mins, w)); maxs = Vector(map(max, maxs, w))
    return {"objects": len(descendants(root)), "meshes": meshes,
            "triangles": tris,
            "dims_m": [round(maxs[i]-mins[i], 3) for i in range(3)],
            "min": [round(v, 3) for v in mins], "max": [round(v, 3) for v in maxs]}

def export_fbx(root, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in descendants(root): o.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(FBX_DIRS[0], name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_space_transform=False, object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE',
        embed_textures=True, path_mode='COPY', add_leaf_bones=False)
    shutil.copyfile(path, os.path.join(FBX_DIRS[1], name + ".fbx"))
    return path

def setup_scene():
    global CUR
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear(); CUR = None
    world = bpy.data.worlds.new("World"); bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.55, 0.70, 0.90, 1.0); bg.inputs[1].default_value = 0.6
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    sc.view_settings.view_transform = 'Standard'

def render(path, cam_loc, target, lens=42, res=(880, 660), samples=18):
    global CUR
    saved, CUR = CUR, None
    bevel_box("PreviewGround", (0, 0, -0.021), (70, 70, 0.04),
              mat("PreviewGround", (176, 168, 152), 1.0, emission=(120,114,100), es=0.35), parent=None, bevel=0.0)
    # asphalt strip + kerb for scale
    bevel_box("PreviewRoad", (0, 0, -0.004), (9, 70, 0.012),
              mat("PreviewAsphalt", (92, 94, 98), 0.95, emission=(40,41,44), es=0.3), parent=None, bevel=0.0)
    sun_data = bpy.data.lights.new("Sun", 'SUN')
    sun_data.energy = 2.6; sun_data.angle = D(4)
    sun = bpy.data.objects.new("Sun", sun_data)
    bpy.context.scene.collection.objects.link(sun)
    sun.rotation_euler = (D(50), D(10), D(-40))
    cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = lens
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = cam_loc
    cam.rotation_euler = (Vector(target) - Vector(cam_loc)).to_track_quat('-Z', 'Y').to_euler()
    sc = bpy.context.scene; sc.camera = cam
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples
    sc.cycles.use_denoising = True; sc.cycles.use_adaptive_sampling = True
    sc.cycles.adaptive_threshold = 0.05; sc.cycles.device = 'CPU'
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDERED", path, flush=True)
    CUR = saved

MODELS = [
    ("DeliveryMotorbike", build_bike, (0, 0, 0.72),
     [("front3q", (-2.7, -3.1, 1.6)), ("side", (-3.6, 0.05, 0.85)),
      ("rear3q", (2.7, 3.2, 1.7))]),
    ("Rider", build_rider, (0, 0, 0.95),
     [("front3q", (-2.3, -2.8, 1.7)), ("side", (-3.3, 0.0, 1.0))]),
    ("Microbus", build_microbus, (0, 0, 1.0),
     [("front3q", (-5.6, -5.8, 2.9)), ("side", (-7.6, 0.1, 1.25)),
      ("rear3q", (5.6, 6.0, 2.9))]),
    ("TukTuk", build_tuktuk, (0, 0.15, 0.88),
     [("front3q", (-3.6, -3.9, 2.2)), ("side", (-4.6, 0.15, 1.0)),
      ("rear3q", (3.6, 4.1, 2.2))]),
]

def main():
    only = os.environ.get("HERO_ONLY", "")
    stats = {}
    for name, builder, target, views in MODELS:
        if only and name not in only.split(","): continue
        setup_scene()
        root = builder()
        bpy.context.view_layer.update()
        st = model_stats(root)
        st["fbx"] = export_fbx(root, name)
        st["fbx_bytes"] = os.path.getsize(st["fbx"])
        bpy.ops.file.pack_all()
        blend_path = os.path.join(BLEND_DIR, name + ".blend")
        bpy.ops.wm.save_as_mainfile(filepath=blend_path)
        st["blend"] = blend_path
        stats[name] = st
        print("MODEL", name, json.dumps(st), flush=True)
        if not os.environ.get("HERO_NORENDER"):
            for vname, cam in views:
                render(os.path.join(PREV_DIR, f"{name}_{vname}.png"), cam, target)
    if not only or "DeliveryMotorbike" in only:
        setup_scene(); build_bike(); build_rider()
        bpy.context.view_layer.update()
        if not os.environ.get("HERO_NORENDER"):
            render(os.path.join(PREV_DIR, "Hero_BikeRider_front3q.png"),
                   (-2.8, -3.3, 1.8), (0, 0, 0.85))
            render(os.path.join(PREV_DIR, "Hero_BikeRider_side.png"),
                   (-3.8, 0.05, 1.0), (0, 0, 0.85))
            render(os.path.join(PREV_DIR, "Hero_BikeRider_rear3q.png"),
                   (2.8, 3.4, 1.9), (0, 0, 0.85))
    with open("/tmp/hero_stats.json", "w") as f: json.dump(stats, f, indent=2)
    print("HERO DONE", json.dumps(stats))

if __name__ == "__main__":
    main()
