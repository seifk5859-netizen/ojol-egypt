#!/usr/bin/env python3
"""Phase 71: reconvert missing city props from licensed CC0 packs.

Sources (downloaded 2026-12-20, see docs/LICENSES.md):
  Kenney City Kit Commercial 2.1 / Suburban 2.0 / Roads 2.2 (CC0, kenney.nl)
  KayKit City Builder Bits 1.0 FREE (CC0, kaylousberg.itch.io/city-builder-bits)

Convention matched to existing Assets/Resources/Models/City/*.fbx buildings:
single joined mesh named after the file, XY centred, ground at z=0, front
faces -Y, metres in Blender, FBX axis_forward='-Z' axis_up='Y'
apply_unit_scale=True (Unity instantiates with Euler(-90,0,0), scale 100).
Kenney props use material 'CityKenney' + the Egyptian sand atlas
(CityKenney_sand.png, same atlas as the buildings). That 1024 atlas is a
2x2 grid of recolored pack colormaps, so UVs are remapped into the pack's
quadrant exactly as the existing buildings were: Commercial top-left
(u/2, .5+v/2), Roads bottom-left (u/2, v/2), Suburban bottom-right
(.5+u/2, v/2). KayKit props use material 'CityKayKit' + CityKayKit.png
with UVs unchanged. No new textures are added; textures are referenced,
not embedded, so props always use the current atlas files in the folder.
Each prop is scaled to the real-world size shown in
Screenshots/ready-city-lineup.png (PROPS section).

Run: blender --background --python ArtSource/convert_city_props.py
Env: PROP_SRC=/tmp/ojol-props/src (default)  PROP_OUT=<dir> (default City/)
"""
import bpy
import os
import shutil
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.environ.get("PROP_SRC", "/tmp/ojol-props/src")
OUT = os.environ.get(
    "PROP_OUT", os.path.join(ROOT, "Assets/Resources/Models/City"))
STAGE = "/tmp/ojol-props/converted"
CITY = os.path.join(ROOT, "Assets/Resources/Models/City")

KENNEY = {
    "commercial": os.path.join(
        SRC, "kenney_city-kit-commercial/Models/GLB format"),
    "roads": os.path.join(SRC, "kenney_city-kit-roads/Models/GLB format"),
    "suburban": os.path.join(
        SRC, "kenney_city-kit-suburban/Models/GLB format"),
}
KAYKIT = os.path.join(
    SRC, "kaykit/KayKit_City_Builder_Bits_1.0_FREE/Assets/gltf")

# out name, source path, material, texture file, (axis, target metres)
# axis: 0/1/2 = scale so bbox size on that axis equals target
PROPS = [
    ("PropKenney_Awning", f"{KENNEY['commercial']}/detail-awning.glb",
     "CityKenney", "CityKenney_sand.png", (2, 4.0)),
    ("PropKenney_AwningWide", f"{KENNEY['commercial']}/detail-awning-wide.glb",
     "CityKenney", "CityKenney_sand.png", (0, 6.4)),
    ("PropKenney_ParasolA", f"{KENNEY['commercial']}/detail-parasol-a.glb",
     "CityKenney", "CityKenney_sand.png", (2, 2.6)),
    ("PropKenney_ParasolB", f"{KENNEY['commercial']}/detail-parasol-b.glb",
     "CityKenney", "CityKenney_sand.png", (2, 2.6)),
    ("PropKenney_TrafficLight", f"{KENNEY['roads']}/traffic-light.glb",
     "CityKenney", "CityKenney_sand.png", (2, 3.6)),
    ("PropKenney_LightCurved", f"{KENNEY['roads']}/light-curved.glb",
     "CityKenney", "CityKenney_sand.png", (2, 6.0)),
    ("PropKenney_ElectricityPole", f"{KENNEY['roads']}/electricity-pole.glb",
     "CityKenney", "CityKenney_sand.png", (2, 9.0)),
    ("PropKenney_Dumpster", f"{KENNEY['roads']}/dumpster.glb",
     "CityKenney", "CityKenney_sand.png", (2, 1.3)),
    ("PropKenney_ConstructionCone", f"{KENNEY['roads']}/construction-cone.glb",
     "CityKenney", "CityKenney_sand.png", (2, 0.55)),
    ("PropKenney_ConstructionBarrier",
     f"{KENNEY['roads']}/construction-barrier.glb",
     "CityKenney", "CityKenney_sand.png", (2, 1.0)),
    ("PropKenney_TreeLarge", f"{KENNEY['suburban']}/tree-large.glb",
     "CityKenney", "CityKenney_sand.png", (2, 6.0)),
    ("PropKenney_TreeSmall", f"{KENNEY['suburban']}/tree-small.glb",
     "CityKenney", "CityKenney_sand.png", (2, 4.5)),
    ("PropKenney_Planter", f"{KENNEY['suburban']}/planter.glb",
     "CityKenney", "CityKenney_sand.png", (0, 1.6)),
    ("PropKayKit_Bench", f"{KAYKIT}/bench.gltf",
     "CityKayKit", "CityKayKit.png", (0, 1.8)),
    ("PropKayKit_Bush", f"{KAYKIT}/bush.gltf",
     "CityKayKit", "CityKayKit.png", (2, 0.9)),
    ("PropKayKit_Dumpster", f"{KAYKIT}/dumpster.gltf",
     "CityKayKit", "CityKayKit.png", (0, 2.0)),
    ("PropKayKit_Streetlight", f"{KAYKIT}/streetlight.gltf",
     "CityKayKit", "CityKayKit.png", (2, 6.0)),
    ("PropKayKit_TrafficLightA", f"{KAYKIT}/trafficlight_A.gltf",
     "CityKayKit", "CityKayKit.png", (2, 3.6)),
    ("PropKayKit_BoxA", f"{KAYKIT}/box_A.gltf",
     "CityKayKit", "CityKayKit.png", (0, 0.7)),
    ("PropKayKit_BoxB", f"{KAYKIT}/box_B.gltf",
     "CityKayKit", "CityKayKit.png", (0, 0.6)),
]


def bbox(objects):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objects:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            for i in range(3):
                mn[i] = min(mn[i], p[i])
                mx[i] = max(mx[i], p[i])
    return mn, mx


def convert(name, path, mat_name, tex_file, target):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    assert meshes, f"no mesh in {path}"
    # bake world transforms into mesh data, then join into one mesh
    for o in meshes:
        o.data.transform(o.matrix_world)
        o.matrix_world.identity()
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name

    mn, mx = bbox([obj])
    size = mx - mn
    axis, metres = target
    scale = metres / size[axis]
    centre = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in obj.data.vertices:
        v.co = (v.co - centre) * scale
    obj.data.update()

    # remap Kenney UVs into the pack quadrant of the 2x2 Egyptian atlas
    quad = None
    if "city-kit-commercial" in path:
        quad = (0.0, 0.5)
    elif "city-kit-roads" in path:
        quad = (0.0, 0.0)
    elif "city-kit-suburban" in path:
        quad = (0.5, 0.0)
    if quad:
        uv = obj.data.uv_layers.active
        for loop in obj.data.loops:
            p = uv.data[loop.index].uv
            p.x = quad[0] + p.x / 2
            p.y = quad[1] + p.y / 2

    # single atlas material, same name/texture as the city buildings
    mat = bpy.data.materials.new(mat_name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.85
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(os.path.join(CITY, tex_file))
    img.name = tex_file
    tex.image = img
    mat.node_tree.links.new(tex.outputs["Color"],
                            bsdf.inputs["Base Color"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)

    os.makedirs(STAGE, exist_ok=True)
    staged = os.path.join(STAGE, name + ".fbx")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=staged, use_selection=True,
        axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, bake_space_transform=False,
        object_types={"MESH"},
        use_mesh_modifiers=True, mesh_smooth_type="FACE",
        embed_textures=False, path_mode="COPY", add_leaf_bones=False,
        bake_anim=False)
    os.makedirs(OUT, exist_ok=True)
    dest = os.path.join(OUT, name + ".fbx")
    shutil.copyfile(staged, dest)

    mn, mx = bbox([obj])
    obj.data.calc_loop_triangles()
    print(f"PROP {name} src={os.path.basename(path)} scale={scale:.4f} "
          f"dims={mx.x-mn.x:.3f}x{mx.y-mn.y:.3f}x{mx.z-mn.z:.3f} "
          f"mn=({mn.x:.3f},{mn.y:.3f},{mn.z:.3f}) "
          f"tris={len(obj.data.loop_triangles)} "
          f"verts={len(obj.data.vertices)} bytes={os.path.getsize(dest)}")


for prop in PROPS:
    convert(*prop)
print("DONE", len(PROPS), "props ->", OUT)
