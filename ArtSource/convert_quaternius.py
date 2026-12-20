#!/usr/bin/env python3
"""Phase 68: convert licensed CC0 Quaternius models to ojol-egypt conventions.

Cars (Realistic Car Pack, CC0): NormalCar1->CarSedan, NormalCar2->CarHatch,
SUV->CarSUV, Taxi->Taxi (Cairo black/white), Cop->Police (white/blue).
Conventions matched to build_traffic_vehicles.py: metres, ground origin,
front faces -Y, pivoted Wheel_FL/FR/RL/RR mesh nodes, paint material named
CarPaint/TaxiPaint/PolicePaint (VehicleVariants.TintPaint), lamp faces split
into HeadlightLens/TailLightLens objects (TrafficAI lamp detection by name),
SirenR/SirenB objects (PoliceSystem toggles them), FBX axis_forward=-Z
axis_up=Y exported to Assets/Art/Models + Assets/Resources/Models.

Characters (Ultimate Modular Men/Women via Poly Pizza, CC0): Casual, Hoodie,
Business, Worker, Formal(woman) -> Ped*.fbx with Idle/Walk/Run takes only,
feet at z=0, facing -Y.

Run: blender --background --python ArtSource/convert_quaternius.py
Env: Q_ONLY=Cars|Peds   Q_SRC=/tmp/licensed (default)
Sources/licenses: docs/LICENSES.md
"""
import bpy, bmesh, math, os, shutil, sys
from mathutils import Vector, Matrix

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.environ.get("Q_SRC", "/tmp/licensed")
CAR_DIR = os.path.join(SRC, "quaternius/cars/Realistic Car Pack - Nov 2018/FBX")
GLB_DIR = os.path.join(SRC, "quaternius/polypizza")
FBX_DIRS = [os.path.join(ROOT, "Assets/Art/Models"),
            os.path.join(ROOT, "Assets/Resources/Models")]

# ---------------------------------------------------------------- materials
def make_mat(name, rgb, rough=0.5, metal=0.0, emission=None, es=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    # rgb given as 0-255 sRGB; Principled wants linear
    lin = [((c/255.0 + 0.055)/1.055)**2.4 if c/255.0 > 0.04045 else (c/255.0)/12.92
           for c in rgb]
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emission:
        elin = [((c/255.0 + 0.055)/1.055)**2.4 if c/255.0 > 0.04045 else (c/255.0)/12.92
                for c in emission]
        bsdf.inputs["Emission Color"].default_value = (*elin, 1.0)
        bsdf.inputs["Emission Strength"].default_value = es
    return m

def car_materials(paint_name, paint_rgb):
    return {
        "paint":    make_mat(paint_name, paint_rgb, 0.3, 0.12),
        "paint2":   make_mat("PolicePaintBlue", (24, 64, 160), 0.3, 0.12),
        "glass":    make_mat("GlassWindows", (42, 56, 74), 0.12, 0.2),
        "plastic":  make_mat("BlackPlastic", (40, 42, 46), 0.75),
        "alu":      make_mat("Aluminium", (172, 177, 184), 0.35, 0.8),
        "headlamp": make_mat("HeadlampLens", (255, 240, 205), 0.25, 0.1),
        "taillamp": make_mat("TailRed", (205, 32, 32), 0.3, 0.1),
        "tyre":     make_mat("TyreRubber", (34, 34, 37), 0.92),
        "siren_r":  make_mat("SirenRed", (220, 30, 30), 0.25, 0.0, (255, 30, 30), 0.9),
        "siren_b":  make_mat("SirenBlue", (30, 70, 230), 0.25, 0.0, (40, 90, 255), 0.9),
        "reflect":  make_mat("ReflectWhite", (240, 242, 245), 0.25, 0.4),
        "amber":    make_mat("IndicatorAmber", (238, 140, 20), 0.35, 0.0),
    }

# ---------------------------------------------------------------- mesh utils
def bbox(objs):
    mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3)
    for o in objs:
        if o.type != 'MESH':
            continue
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx

def split_faces(obj, keep, new_name):
    """Duplicate obj keeping only faces where keep(face_center_world, mat_name)."""
    dup = obj.copy(); dup.data = obj.data.copy(); dup.name = new_name
    bpy.context.collection.objects.link(dup)
    bm = bmesh.new(); bm.from_mesh(dup.data)
    kill = []
    for f in bm.faces:
        c = dup.matrix_world @ f.calc_center_median()
        m = dup.data.materials[f.material_index]
        if not keep(c, m.name if m else ""):
            kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bm.to_mesh(dup.data); bm.free()
    if len(dup.data.polygons) == 0:
        bpy.data.objects.remove(dup, do_unlink=True)
        return None
    return dup

def delete_faces(obj, kill_pred):
    bm = bmesh.new(); bm.from_mesh(obj.data)
    kill = []
    for f in bm.faces:
        c = obj.matrix_world @ f.calc_center_median()
        m = obj.data.materials[f.material_index]
        if kill_pred(c, m.name if m else ""):
            kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bm.to_mesh(obj.data); bm.free()

def remap_materials(obj, mapping):
    """mapping: old name -> material. Unmapped keep a plastic fallback."""
    for i, m in enumerate(obj.data.materials):
        if m is None:
            continue
        obj.data.materials[i] = mapping.get(m.name, mapping.get("_default"))
    # drop unused slots (materials.clear() would reset every face index)
    used = sorted({p.material_index for p in obj.data.polygons})
    remap = {old: new for new, old in enumerate(used)}
    mats = [obj.data.materials[i] for i in used]
    for p in obj.data.polygons:
        p.material_index = remap[p.material_index]
    for i, m in enumerate(mats):
        obj.data.materials[i] = m
    while len(obj.data.materials) > len(mats):
        obj.data.materials.pop(index=len(obj.data.materials) - 1)

def add_uv(obj):
    """Quaternius car meshes ship without UVs; Unity Mesh.CombineMeshes
    (StaticCombiner) then produces empty merged meshes, and the paint
    flake / tyre tread textures have nothing to sample. Position-based
    UVs are plenty for those multiplier textures."""
    me = obj.data
    if me.uv_layers:
        return
    uv = me.uv_layers.new(name="UVMap")
    for loop in me.loops:
        co = me.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = ((co.x + co.y) * 0.5, co.z * 0.5)

def export_fbx(root, name, animated=False):
    bpy.ops.object.select_all(action='DESELECT')
    stack = [root]
    while stack:
        o = stack.pop(); o.select_set(True); stack.extend(o.children)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(FBX_DIRS[0], name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_space_transform=False,
        object_types={'MESH', 'EMPTY', 'ARMATURE'} if animated else {'MESH', 'EMPTY'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE',
        embed_textures=False, path_mode='COPY', add_leaf_bones=False,
        bake_anim=animated, bake_anim_use_all_actions=animated,
        bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=1.0 if animated else 0.0)
    shutil.copyfile(path, os.path.join(FBX_DIRS[1], name + ".fbx"))
    print(f"EXPORTED {name} {os.path.getsize(path)} bytes")
    return path

# ---------------------------------------------------------------- cars
# out name, source fbx, paint mat, paint rgb, target (W, L, H), extra
CARS = [
    ("CarSedan", "NormalCar1", "CarPaint",    (178, 32, 38),   (1.86, 4.62, 1.44), {}),
    ("CarHatch", "NormalCar2", "CarPaint",    (36, 92, 168),   (1.80, 4.05, 1.46), {}),
    ("CarSUV",   "SUV",        "CarPaint",    (210, 212, 215), (1.96, 4.62, 1.70), {}),
    ("Taxi",     "Taxi",       "TaxiPaint",   (244, 245, 247), (1.86, 4.62, 1.46), {}),  # original TAXI roof sign kept
    ("Police",   "Cop",        "PolicePaint", (244, 245, 247), (1.86, 4.55, 1.48), {"police": True}),
]

def convert_car(out, src, paint_name, paint_rgb, target, extra):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(CAR_DIR, src + ".fbx"))
    bpy.context.view_layer.update()
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    body = next(o for o in objs if "Wheel" not in o.name)
    front = [o for o in objs if "Front" in o.name and "Wheel" in o.name]
    back = next(o for o in objs if "BackWheels" in o.name)
    # bake transforms so local == world (origins at 0), then re-pivot wheels
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # split combined rear wheels into L/R
    rear_r = split_faces(back, lambda c, m: c.x > 0, "Wheel_RR")
    rear_l = split_faces(back, lambda c, m: c.x < 0, "Wheel_RL")
    bpy.data.objects.remove(back, do_unlink=True)
    wheels = {}
    for o in front:
        mn, mx = bbox([o]); cx = (mn.x + mx.x) / 2
        o.name = "Wheel_FL" if cx < 0 else "Wheel_FR"
        wheels[o.name] = o
    wheels["Wheel_RL"], wheels["Wheel_RR"] = rear_l, rear_r

    mats = car_materials(paint_name, paint_rgb)
    if extra.get("police"):
        # Cop: black body + white doors -> Egyptian white body, blue doors
        body_map = {"Black": mats["paint"], "White": mats["paint2"],
                    "Windows": mats["glass"], "Grey": mats["alu"],
                    "Headlights": mats["headlamp"], "TailLights": mats["taillamp"],
                    "WhiteLights": mats["reflect"], "BlueLights": mats["siren_b"],
                    "_default": mats["plastic"]}
    elif out == "Taxi":
        # yellow body + black roof/pillars -> Cairo black-and-white taxi
        body_map = {"Yellow": mats["paint"], "Black": mats["plastic"],
                    "Windows": mats["glass"], "Grey": mats["alu"],
                    "Headlights": mats["headlamp"], "TailLights": mats["taillamp"],
                    "_default": mats["plastic"]}
    else:
        body_map = {"Blue": mats["paint"], "LightBlue": mats["paint"],
                    "White": mats["paint"], "Orange": mats["paint"],
                    "DarkOrange": mats["paint"], "Yellow": mats["paint"],
                    "Windows": mats["glass"], "Black": mats["plastic"],
                    "Grey": mats["alu"], "Material.007": mats["plastic"],
                    "Headlights": mats["headlamp"], "TailLights": mats["taillamp"],
                    "_default": mats["plastic"]}
    wheel_map = {"Black": mats["tyre"], "Grey": mats["alu"],
                 "_default": mats["tyre"]}

    # split lamp / siren faces into named objects (TrafficAI/PoliceSystem)
    parts = []
    head = split_faces(body, lambda c, m: m == "Headlights", "HeadlightLens")
    if extra.get("police"):
        siren_b = split_faces(body, lambda c, m: m == "BlueLights", "SirenB")
        # red half of the light bar uses TailLights material up high
        siren_r = split_faces(body, lambda c, m: m == "TailLights" and c.z > 1.0, "SirenR")
        tail = split_faces(body, lambda c, m: m == "TailLights" and c.z <= 1.0, "TailLightLens")
        delete_faces(body, lambda c, m: m in ("Headlights", "TailLights", "BlueLights"))
        parts += [siren_b, siren_r]
    else:
        tail = split_faces(body, lambda c, m: m == "TailLights", "TailLightLens")
        delete_faces(body, lambda c, m: m in ("Headlights", "TailLights"))
    body.name = "Body"
    parts += [body, head, tail]
    parts = [p for p in parts if p]
    for p in parts:
        remap_materials(p, body_map)
        if p.name == "SirenR":
            remap_materials(p, {"_default": mats["siren_r"], "TailRed": mats["siren_r"]})
    for w in wheels.values():
        remap_materials(w, wheel_map)

    # ---- scale: body non-uniform to target; wheels uniform (spin stays
    # circular) at s*kz, centres repositioned, ground contact at z=0
    all_objs = parts + list(wheels.values())
    mn, mx = bbox(all_objs)
    size = mx - mn
    sx, sy = target[0] / size.x, target[1] / size.y
    kz = target[2] / (size.z * sy)          # extra height factor over uniform
    sz = sy * kz
    cx, cy = (mn.x + mx.x) / 2, (mn.y + mx.y) / 2
    for p in parts:
        p.data.transform(Matrix.Diagonal((sx, sy, sz, 1.0)))
        p.data.transform(Matrix.Translation((-cx * sx, -cy * sy, -mn.z * sz)))
    wheel_s = sy * kz
    for w in wheels.values():
        wmn, wmx = bbox([w])
        centre = (wmn + wmx) / 2
        r = (wmx.z - wmn.z) / 2 * wheel_s
        w.data.transform(Matrix.Translation(-centre))
        w.data.transform(Matrix.Diagonal((wheel_s, wheel_s, wheel_s, 1.0)))
        w.location = Vector(((centre.x - cx) * sx, (centre.y - cy) * sy, r))
    if extra.get("taxi_sign"):
        bpy.ops.mesh.primitive_cube_add(size=1.0)
        sign = bpy.context.object; sign.name = "TaxiSign"
        sign.dimensions = (0.52, 0.20, 0.17)
        sign.location = (0, -0.05, target[2] + 0.07)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        sign.data.materials.append(mats["amber"])
        parts.append(sign)

    # Unity Mesh.CombineMeshes with subMeshIndex on a non-readable FBX
    # mesh yields an EMPTY merged mesh (phase68 cage cars): every mesh
    # must be single-material, like the procedural hero models. Split
    # body by material; wheels become pivoted empties with tyre/rim
    # child meshes (TrafficAI collects the topmost Wheel_* node).
    split_parts = []
    for p in parts:
        if len(p.data.materials) <= 1:
            split_parts.append(p); continue
        for m in list(p.data.materials):
            sub = split_faces(p, lambda c, mn, want=m.name: mn == want,
                              p.name + "_" + m.name)
            if sub:
                remap_materials(sub, {"_default": m, m.name: m})
                split_parts.append(sub)
        bpy.data.objects.remove(p, do_unlink=True)
    parts = split_parts
    wheel_pivots = {}
    for wname, w in wheels.items():
        pivot = bpy.data.objects.new(wname, None)
        bpy.context.collection.objects.link(pivot)
        pivot.location = w.location
        for m in list(w.data.materials):
            sub = split_faces(w, lambda c, mn, want=m.name: mn == want,
                              wname + "_" + m.name)
            if sub:
                remap_materials(sub, {"_default": m, m.name: m})
                sub.parent = pivot
                # mesh verts are already centred on the pivot; identity
                # child transform (FBX export mangles matrix_parent_inverse
                # into a doubled offset in Unity -- floating tyres)
                sub.matrix_parent_inverse = Matrix.Identity(4)
                sub.location = (0, 0, 0)
                sub.rotation_euler = (0, 0, 0)
                sub.scale = (1, 1, 1)
        bpy.data.objects.remove(w, do_unlink=True)
        wheel_pivots[wname] = pivot
    wheels = wheel_pivots
    for o in parts + [c for w in wheels.values() for c in w.children]:
        add_uv(o)
    root = bpy.data.objects.new(out, None)
    bpy.context.collection.objects.link(root)
    for o in parts + list(wheels.values()):
        o.parent = root
    bpy.context.view_layer.update()
    mn, mx = bbox(parts + list(wheels.values()))
    print(f"CAR {out} size={tuple(round(v,3) for v in mx-mn)} "
          f"min={tuple(round(v,3) for v in mn)} wheels="
          f"{ {k: tuple(round(v,2) for v in v.location) for k,v in wheels.items()} }")
    bpy.ops.wm.save_as_mainfile(
        filepath=os.path.join(ROOT, "ArtSource", out + "_quaternius.blend"))
    export_fbx(root, out)

# ---------------------------------------------------------------- characters
PEDS = [
    ("PedCasual",   "kZ3DmIoGip-Casual_Character.glb"),
    ("PedHoodie",   "gKLBoRsyKe-Hoodie_Character.glb"),
    ("PedBusiness", "JFrLIKqvCH-Business_Man.glb"),
    ("PedWorker",   "Yg2bQZO6Hj-Worker.glb"),
    ("PedWoman",    "nIItLV9nxS-Animated_Woman.glb"),
]
KEEP_ACTIONS = ("Idle", "Walk", "Run")

def convert_ped(out, glb):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(GLB_DIR, glb))
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects):
        if o.name.startswith("Icosphere") or o.name == "RootNode":
            bpy.data.objects.remove(o, do_unlink=True)
    arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    # facing check: eye/face material faces vs body centre y
    mn, mx = bbox(meshes)
    print(f"PED {out} bbox min={tuple(round(v,2) for v in mn)} "
          f"max={tuple(round(v,2) for v in mx)} arm_loc={tuple(round(v,2) for v in arm.location)} "
          f"arm_rot={tuple(round(math.degrees(v)) for v in arm.rotation_euler)} "
          f"arm_scale={tuple(round(v,3) for v in arm.scale)}")
    # keep only Idle/Walk/Run, renamed plain; strip root-bone horizontal
    # translation so the walk is in-place (PedestrianAI moves the root)
    for act in list(bpy.data.actions):
        short = act.name.split("|")[-1]
        if short not in KEEP_ACTIONS:
            bpy.data.actions.remove(act)
            continue
        act.name = short
        act.use_fake_user = True
        try:  # Blender 4.4+ layered actions
            fcurves = act.layers[0].strips[0].channelbags[0].fcurves
        except Exception:
            fcurves = act.fcurves
        for fc in list(fcurves):
            if 'pose.bones["Hips"]' in fc.data_path and fc.data_path.endswith("location"):
                if fc.array_index in (0, 1):
                    vals = [kp.co.y for kp in fc.keyframe_points]
                    print(f"  {short} hips loc[{fc.array_index}] "
                          f"{min(vals):.3f}..{max(vals):.3f}")
                    base = vals[0]
                    for kp in fc.keyframe_points:
                        kp.co.y = base; kp.handle_left.y = base; kp.handle_right.y = base
    if arm.animation_data:
        arm.animation_data.action = bpy.data.actions.get("Walk")
    root = bpy.data.objects.new(out, None)
    bpy.context.collection.objects.link(root)
    arm.parent = root
    for m in meshes:
        if m.parent is None:
            m.parent = root
    bpy.context.view_layer.update()
    bpy.ops.wm.save_as_mainfile(
        filepath=os.path.join(ROOT, "ArtSource", out + "_quaternius.blend"))
    export_fbx(root, out, animated=True)

if __name__ == "__main__":
    only = os.environ.get("Q_ONLY", "")
    if only != "Peds":
        for args in CARS:
            convert_car(*args)
    if only != "Cars":
        for args in PEDS:
            convert_ped(*args)
    print("CONVERT DONE")
