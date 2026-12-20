#!/usr/bin/env python3
"""Traffic vehicles for ojol-egypt at hero quality, matching
build_hero_vehicles.py style/conventions (metres, origin at ground centre,
front faces -Y, pivoted Wheel_* empties, FBX axis_forward=-Z axis_up=Y).

Models: CarSedan, CarHatch, CarSUV, Taxi, Police, Pickup, PickupLoad,
TruckBox, TruckTarp, TrailerTruck, PanelVan.
Paint materials named CarPaint/PickupPaint/TruckPaint/VanPaint are tinted
per-instance in Unity (VehicleVariants.TintPaint); taxi/police stay fixed.
SirenR/SirenB object names are load-bearing (PoliceSystem toggles them).

Run: blender --background --python ArtSource/build_traffic_vehicles.py
Env: TRAFFIC_ONLY=CarSedan,Taxi  TRAFFIC_NORENDER=1  TRAFFIC_LINEUP=1
"""
import bpy, json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_hero_vehicles as H
from build_hero_vehicles import (mat, bevel_box, box, sphere, tube, tube_path,
    lathe, loft, rrect_loop, decal, join_objs, empty, D)
from mathutils import Vector

ROOT = H.ROOT
PREV_DIR = os.path.join(ROOT, "Screenshots", "traffic_vehicles")
os.makedirs(PREV_DIR, exist_ok=True)

# palette (hero mats reused where names already exist)
BLACK  = H.BLACK;  RUBBER = H.RUBBER; CHROME = H.CHROME; ALU = H.ALU
STEEL_D = H.STEEL_D; LENS = H.LENS; AMBER = H.AMBER
GLASS_D = lambda: mat("GlassTraffic", (34, 48, 62), 0.08, 0.2, alpha=0.86)
REDLENS = H.REDLENS; GREY = H.GREY; WHITE = H.WHITE; BLUE = H.BLUE
ORANGE = H.ORANGE; CREAM = H.CREAM
PANEL_GAP = lambda: mat("PanelGap", (52, 54, 58), 0.8)
DASH = lambda: mat("DashGrey", (55, 58, 64), 0.8)
SEAT_FABRIC = lambda: mat("SeatFabric", (74, 78, 92), 0.9)
SEAT_TAN = lambda: mat("SeatTan", (168, 140, 108), 0.85)
REFLECTOR = lambda: mat("Reflector", (240, 242, 245), 0.25, 0.4,
                        emission=(255, 246, 210), es=0.5)
MIRROR_GLASS = lambda: mat("MirrorGlass", (200, 220, 230), 0.05, 1.0)
CLADDING = lambda: mat("Cladding", (38, 40, 44), 0.75)
BOX_WHITE = lambda: mat("CargoWhite", (240, 241, 243), 0.5)
TARP = lambda: mat("TarpCanvas", (96, 110, 82), 0.95)
CONTAINER = lambda: mat("ContainerTeal", (14, 110, 120), 0.55, 0.1)
GAS_BLUE = lambda: mat("GasBottle", (38, 92, 150), 0.4, 0.3)
CRATE_WOOD = lambda: mat("CrateWood", (168, 128, 82), 0.85)
CRATE_GREEN = lambda: mat("CrateGreen", (52, 128, 66), 0.7)
CRATE_RED = lambda: mat("CrateRed", (178, 52, 40), 0.7)
SIREN_R = lambda: mat("SirenRed", (220, 30, 30), 0.25, 0.0,
                      emission=(255, 30, 30), es=0.9)
SIREN_B = lambda: mat("SirenBlue", (30, 70, 230), 0.25, 0.0,
                      emission=(40, 90, 255), es=0.9)

def paint(name, rgb):
    return mat(name, rgb, 0.3, 0.12)

# traffic perf: 1-seg bevels (hero used 3) + low-seg spheres; smooth shading
# keeps the rounded read at a fraction of the triangles.
def bevel_box(name, loc, dims, material, parent=None, bevel=0.015,
              rot=(0, 0, 0), seg=1):
    return H.bevel_box(name, loc, dims, material, parent, bevel, rot, seg)

def sphere(name, loc, scale, material, parent=None, rot=(0, 0, 0)):
    return H.sphere(name, loc, scale, material, parent, rot, seg=18, rings=12)

def tube_path(name, points, r, material, parent=None, verts=10, r_end=None,
              smooth=True):
    # Catmull-Rom x6 sampling explodes tri count on many-point paths (arch
    # trims alone were 1.1k tris each); arcs/ropes are already dense.
    if len(points) > 5:
        smooth = False
    return H.tube_path(name, points, r, material, parent, verts, r_end, smooth)

# ---------------------------------------------------------------- wheels
def car_wheel(name, center, radius, width, root, style='alloy', tread_n=26):
    """Leaner than hero bike wheel: tyre+tread+alloy 5-spoke or steel disc."""
    piv = empty(name, center, root)
    w2 = width / 2
    prof = [(-w2*0.5, radius*0.60), (-w2, radius*0.80), (-w2*1.0, radius*0.94),
            (-w2*0.66, radius*0.995), (0, radius), (w2*0.66, radius*0.995),
            (w2*1.0, radius*0.94), (w2, radius*0.80), (w2*0.5, radius*0.60),
            (w2*0.36, radius*0.56), (-w2*0.36, radius*0.56)]
    lathe(name + "_Tyre", center, 'X', prof, RUBBER(), piv, seg=30)
    H.tread_blocks(name + "_Tread", center, radius - 0.004, width * 0.84,
                   tread_n, RUBBER(), piv)
    rr = radius * 0.60
    # dark inner barrel so gaps between spokes read as depth
    lathe(name + "_Barrel", center, 'X',
          [(-w2*0.55, rr*0.98), (w2*0.55, rr*0.98), (w2*0.55, rr*0.90),
           (-w2*0.55, rr*0.90)], BLACK(), piv, seg=28)
    for s in (-1, 1):
        xo = center[0] + s * w2 * 0.72
        if style == 'alloy':
            lathe(name + "_RimLip", (xo, center[1], center[2]), 'X',
                  [(-0.02, rr*0.90), (-0.02, rr), (0.02, rr), (0.02, rr*0.90)],
                  ALU(), piv, seg=32)
            spokes = []
            for i in range(5):
                a = 2 * math.pi * i / 5 + 0.35
                cy = center[1] + rr*0.52*math.cos(a)
                cz = center[2] + rr*0.52*math.sin(a)
                spokes.append(bevel_box("sp", (xo, cy, cz),
                    (0.045, rr*0.34, rr*1.02), ALU(), piv, 0.012,
                    rot=(a + math.pi/2, 0, 0), seg=1))
            join_objs(spokes, name + "_Spokes", parent=piv)
            tube(name + "_Hub", (xo - 0.03, center[1], center[2]),
                 (xo + s*0.035, center[1], center[2]), radius*0.17, ALU(), piv, verts=18)
            lugs = []
            for i in range(5):
                a = 2 * math.pi * i / 5
                lugs.append(tube("lug", (xo + s*0.02,
                    center[1]+radius*0.115*math.cos(a),
                    center[2]+radius*0.115*math.sin(a)),
                    (xo + s*0.05, center[1]+radius*0.115*math.cos(a),
                    center[2]+radius*0.115*math.sin(a)), 0.013, STEEL_D(), piv, verts=6))
            join_objs(lugs, name + "_Lugs", parent=piv)
        else:  # steel disc + vent holes + hubcap
            lathe(name + "_Disc", (xo, center[1], center[2]), 'X',
                  [(-0.014, radius*0.15), (-0.014, rr*0.97), (0.014, rr*0.97),
                   (0.014, radius*0.15)], ALU(), piv, seg=32)
            holes = []
            for i in range(6):
                a = 2 * math.pi * i / 6 + 0.3
                holes.append(tube("vh", (xo - 0.02,
                    center[1]+rr*0.64*math.cos(a), center[2]+rr*0.64*math.sin(a)),
                    (xo + 0.02, center[1]+rr*0.64*math.cos(a),
                    center[2]+rr*0.64*math.sin(a)), rr*0.16, BLACK(), piv, verts=12))
            join_objs(holes, name + "_Vents", parent=piv)
            tube(name + "_Hubcap", (xo, center[1], center[2]),
                 (xo + s*0.045, center[1], center[2]), radius*0.18, CHROME(), piv, verts=20)
    return piv

def wheels4(root, x, yf, yr, r, w, style='alloy', tread_n=26, arch_x=None,
            mudflaps=True):
    for nm, sx, y in (("Wheel_FL", -x, yf), ("Wheel_FR", x, yf),
                      ("Wheel_RL", -x, yr), ("Wheel_RR", x, yr)):
        car_wheel(nm, (sx, y, r), r, w, root, style, tread_n)
        s = 1 if sx > 0 else -1
        ax = arch_x if arch_x else x + w/2 + 0.015
        tube(f"DtlArchInner{nm}", (s*(abs(sx)-w/2-0.055), y, r+0.05),
             (s*(abs(sx)-w/2-0.025), y, r+0.05), r+0.075, BLACK(), root, verts=24)
        pts = [(s*ax, y + (r+0.085)*math.sin(D(a)), r + (r+0.085)*math.cos(D(a)))
               for a in range(-80, 81, 13)]
        tube_path(f"DtlArchTrim{nm}", pts, 0.018, BLACK(), root, verts=8)
        if mudflaps:
            bevel_box(f"DtlMudflap{nm}", (sx, y + r + 0.04, 0.20),
                      (w + 0.02, 0.03, 0.25), BLACK(), root, 0.01)

# ---------------------------------------------------------------- shared details
def plate(root, y, z, tex, front=True, w=0.46):
    decal("DtlFrontPlate" if front else "DtlRearPlate", (0, y, z),
          (1, 0, 0) if front else (-1, 0, 0), (0, 0, 1), w, w*0.5, tex, root)
    bevel_box("DtlPlateFrame" + ("F" if front else "R"),
              (0, y + (0.012 if front else -0.012), z), (w+0.03, 0.02, w*0.5+0.03),
              BLACK(), root, 0.01)

def grille(root, y, z, w, h, slats=3, matl=None):
    bevel_box("DtlGrille", (0, y, z), (w, 0.05, h), BLACK(), root, 0.03)
    parts = [box("gs", (0, y - 0.028, z - h/2 + (i+0.5)*h/slats),
                 (w*0.92, 0.015, 0.026), matl or CHROME(), root)
             for i in range(slats)]
    join_objs(parts, "DtlGrilleSlats", parent=root)
    tube("DtlEmblem", (0, y - 0.03, z), (0, y - 0.055, z), 0.05, CHROME(), root, verts=20)

def headlights(root, y, z, x, w=0.44, h=0.17, sweep=0.0):
    for s in (-1, 1):
        bevel_box(f"DtlHeadHouse{s}", (s*x, y, z), (w+0.05, 0.07, h+0.05),
                  BLACK(), root, 0.04, rot=(0, 0, s*sweep))
        bevel_box(f"DtlHeadlight{s}", (s*x, y - 0.028, z), (w, 0.045, h),
                  LENS(), root, 0.035, rot=(0, 0, s*sweep))
        for i in range(2):
            tube(f"DtlReflector{s}_{i}", (s*x + (i-0.5)*w*0.44, y - 0.045, z),
                 (s*x + (i-0.5)*w*0.44, y - 0.065, z), h*0.34, REFLECTOR(),
                 root, verts=16)
        box(f"DtlDRL{s}", (s*x, y - 0.055, z + h*0.36), (w*0.9, 0.015, 0.028),
            mat("DRL", (230, 245, 255), 0.2, 0.0, emission=(210, 235, 255), es=0.8),
            root)
        bevel_box(f"DtlFrontIndicator{s}", (s*(x + w/2 + 0.035), y + 0.01, z),
                  (0.07, 0.06, h*0.9), AMBER(), root, 0.025)

def taillights(root, y, z, x, w=0.42, h=0.16):
    for s in (-1, 1):
        bevel_box(f"DtlTailHouse{s}", (s*x, y, z), (w+0.05, 0.06, h+0.05),
                  BLACK(), root, 0.035)
        bevel_box(f"DtlTaillight{s}", (s*x, y + 0.025, z), (w, 0.04, h),
                  REDLENS(), root, 0.03)
        box(f"DtlTailStrip{s}", (s*x, y + 0.05, z + h*0.18), (w*0.88, 0.015, 0.03),
            LENS(), root)
        bevel_box(f"DtlRearIndicator{s}", (s*(x + w/2 + 0.03), y, z),
                  (0.06, 0.05, h*0.85), AMBER(), root, 0.02)

def mirrors(root, x, y, z, paint_m=None, big=False):
    hh = 0.30 if big else 0.20
    for s in (-1, 1):
        tube_path(f"DtlMirrorArm{s}", [(s*(x-0.10), y, z-0.04),
                  (s*(x+0.02), y-0.03, z), (s*(x+0.05), y-0.03, z-0.05)],
                  0.016, BLACK(), root, verts=6, smooth=False)
        bevel_box(f"DtlMirrorShell{s}", (s*(x+0.07), y-0.03, z-hh/2+0.02),
                  (0.09, 0.15, hh), paint_m or BLACK(), root, 0.03)
        bevel_box(f"DtlMirrorGlass{s}", (s*(x+0.07), y+0.05, z-hh/2+0.02),
                  (0.07, 0.015, hh-0.04), MIRROR_GLASS(), root, 0.02)
        box(f"DtlMirrorIndicator{s}", (s*(x+0.07), y-0.11, z-hh/2+0.02),
            (0.07, 0.012, 0.035), AMBER(), root)

def door_outlines(root, x, doors, z0, z1, handles=True):
    """doors: list of (y_front, y_rear)."""
    for s in (-1, 1):
        for i, (yf, yr) in enumerate(doors):
            pts = [(s*x, yf, z0), (s*x, yf, z1), (s*x, yr, z1), (s*x, yr, z0),
                   (s*x, yf, z0)]
            tube_path(f"DtlDoorOutline{s}_{i}", pts, 0.006, PANEL_GAP(), root,
                      verts=6, smooth=False)
            if handles:
                bevel_box(f"DtlDoorHandle{s}_{i}", (s*(x+0.008), yr-0.16, z1-0.09),
                          (0.025, 0.17, 0.035), BLACK(), root, 0.012)

def side_glass(root, x, panes, z=1.22, h=0.42, lean=9):
    """panes: list of (y_center, length). Frame + glass, top leaning in."""
    for s in (-1, 1):
        for i, (yc, ln) in enumerate(panes):
            bevel_box(f"DtlWinFrame{s}_{i}", (s*(x-0.012), yc, z),
                      (0.035, ln+0.05, h+0.05), BLACK(), root, 0.025,
                      rot=(0, -s*D(lean), 0))
            bevel_box(f"DtlSideWin{s}_{i}", (s*x, yc, z), (0.025, ln, h),
                      GLASS_D(), root, 0.02, rot=(0, -s*D(lean), 0))

def sloped_glass(root, name, y, z, w, slope_len, angle_deg, wipers=2):
    """Windshield (angle<0, top toward rear) or rear window (angle>0)."""
    # offset along the outward normal so glass sits proud of the painted
    # cabin slope (coplanar glass loses to the paint and reads body-colour)
    a0 = D(angle_deg)
    ny, nz = -math.cos(a0), -math.sin(a0)
    if angle_deg > 0:
        ny, nz = -ny, -nz
    bevel_box(name + "Frame", (0, y + ny*0.018, z + nz*0.018),
              (w+0.08, 0.04, slope_len+0.06), BLACK(), root, 0.035,
              rot=(D(angle_deg), 0, 0))
    bevel_box(name, (0, y + ny*0.042, z + nz*0.042), (w, 0.03, slope_len),
              GLASS_D(), root, 0.03, rot=(D(angle_deg), 0, 0))
    if wipers:
        a = D(angle_deg)
        dy, dz = -math.sin(a), math.cos(a)   # up-the-glass direction (y,z)
        ny, nz = -math.cos(a), -math.sin(a)  # outward normal (y,z)
        if angle_deg > 0:
            ny, nz = -ny, -nz
        for i, sx in enumerate((-0.36, 0.36)[:wipers]):
            base_y = y - dy*slope_len*0.46 + ny*0.035
            base_z = z - dz*slope_len*0.46 + nz*0.035
            tip_y = base_y + dy*slope_len*0.55 + (0.10 if sx < 0 else -0.10)
            tip_z = base_z + dz*slope_len*0.55
            tube_path(f"DtlWiper{name}{i}",
                      [(sx, base_y, base_z), (sx*0.8, (base_y+tip_y)/2,
                        (base_z+tip_z)/2), (sx*0.62, tip_y, tip_z)],
                      0.010, BLACK(), root, verts=6, smooth=False)

def car_interior(root, y_dash, z_dash, seat_m, bench_y=None, seat_z=0.62,
                 width=1.5, wheel_x=-0.42):
    box("DtlCabinFloor", (0, 0.1, seat_z-0.28), (width, 2.6, 0.06),
        mat("CabinFloor", (70, 70, 75), 0.9), root)
    bevel_box("DtlDashboard", (0, y_dash, z_dash), (width, 0.38, 0.22),
              DASH(), root, 0.05)
    box("DtlDashScreen", (0.05, y_dash+0.16, z_dash+0.10), (0.34, 0.03, 0.20),
        mat("DashScreen", (30, 60, 90), 0.2, 0.0, emission=(40, 90, 140), es=0.5),
        root)
    vents = [box("dv", (vx, y_dash+0.20, z_dash+0.02), (0.20, 0.02, 0.06),
                 BLACK(), root) for vx in (-0.58, -0.30, 0.34, 0.62)]
    join_objs(vents, "DtlDashVents", parent=root)
    tube("DtlSteerColumn", (wheel_x, y_dash+0.10, z_dash-0.02),
         (wheel_x, y_dash+0.30, z_dash+0.10), 0.026, BLACK(), root)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.20, minor_radius=0.021,
        major_segments=22, minor_segments=7,
        location=(wheel_x, y_dash+0.34, z_dash+0.13), rotation=(D(64), 0, 0))
    sw = bpy.context.object; sw.name = "DtlSteeringWheel"
    H._finish(sw, BLACK(), root, smooth_angle=50)
    tube("DtlSteerSpoke", (wheel_x-0.19, y_dash+0.325, z_dash+0.115),
         (wheel_x+0.19, y_dash+0.325, z_dash+0.115), 0.015, BLACK(), root)
    bevel_box("DtlConsole", (0, y_dash+0.55, seat_z+0.02), (0.30, 0.75, 0.24),
              DASH(), root, 0.04)
    tube("DtlGearStick", (0, y_dash+0.38, seat_z+0.14),
         (0, y_dash+0.42, seat_z+0.30), 0.016, BLACK(), root)
    bevel_box("DtlGearKnob", (0, y_dash+0.42, seat_z+0.32), (0.07,)*3, BLACK(), root, 0.025)
    def seat(name, x, y, w=0.54):
        bevel_box(name+"Base", (x, y, seat_z), (w, 0.52, 0.15), seat_m, root, 0.05)
        bevel_box(name+"Back", (x, y+0.30, seat_z+0.34), (w, 0.15, 0.62),
                  seat_m, root, 0.05, rot=(D(-9), 0, 0))
        bevel_box(name+"Head", (x, y+0.36, seat_z+0.66), (0.25, 0.11, 0.16),
                  seat_m, root, 0.04)
    seat("DtlDriverSeat", wheel_x, y_dash+0.78)
    seat("DtlPassSeat", -wheel_x, y_dash+0.78)
    if bench_y is not None:
        bevel_box("DtlBenchBase", (0, bench_y, seat_z), (width-0.1, 0.52, 0.15),
                  seat_m, root, 0.05)
        bevel_box("DtlBenchBack", (0, bench_y+0.32, seat_z+0.32),
                  (width-0.1, 0.16, 0.60), seat_m, root, 0.05, rot=(D(-10), 0, 0))
        for hx in (-0.45, 0, 0.45):
            bevel_box("DtlBenchHead", (hx, bench_y+0.38, seat_z+0.58),
                      (0.24, 0.10, 0.15), seat_m, root, 0.04)
    bevel_box("DtlRearview", (0, y_dash+0.28, z_dash+0.42), (0.30, 0.03, 0.11),
              BLACK(), root, 0.02)

def exhaust(root, x, y, z=0.24, dual=False):
    xs = (-x, x) if dual else (x,)
    for i, ex in enumerate(xs):
        tube_path(f"DtlExhaust{i}", [(ex, y-0.7, z), (ex, y-0.25, z),
                  (ex, y, z+0.01)], 0.032, STEEL_D(), root, verts=10)
        tube(f"DtlExhaustTip{i}", (ex, y, z+0.01), (ex, y+0.10, z+0.01),
             0.042, CHROME(), root, verts=14)

# ---------------------------------------------------------------- cars
def loft_sections(prof, r=0.15, seg=4):
    return [rrect_loop(0, y, (zb+zt)/2, hwb, (zt-zb)/2, r, 'XZ', seg=seg,
                       hw_top=hwt) for y, hwb, hwt, zb, zt in prof]

def build_car(style='sedan', paint_m=None, extras=None):
    """style: sedan | hatch | suv. extras: None | taxi | police."""
    H.CUR = None
    name = {'sedan': 'CarSedan', 'hatch': 'CarHatch', 'suv': 'CarSUV'}[style] \
        if not extras else extras.capitalize()
    root = empty(name, (0, 0, 0), parent=None); H.CUR = root
    if paint_m is None:
        paint_m = paint("CarPaint", (178, 32, 38))
    suv = style == 'suv'; hatch = style == 'hatch'
    W = 0.94 if suv else 0.91            # half width
    belt = 1.10 if suv else 0.96
    roof = 1.74 if suv else (1.54 if hatch else 1.45)
    yf_w, yr_w = (-1.48, 1.48) if suv else (-1.42, 1.42)
    wr = 0.375 if suv else 0.335
    nose, tail = (-2.34, 2.34) if suv else (-2.30, 2.30 if not hatch else 2.02)
    # lower body loft
    prof = [(nose, W-0.13, W-0.19, 0.40, belt-0.30),
            (nose+0.05, W-0.05, W-0.11, 0.31, belt-0.20),
            (nose+0.22, W-0.01, W-0.06, 0.27, belt-0.07),
            (yf_w-0.45, W, W-0.045, 0.26, belt-0.03),
            (yf_w, W+0.005, W-0.04, 0.26, belt-0.01),
            (-0.85, W, W-0.04, 0.26, belt),
            (0.0, W, W-0.04, 0.26, belt),
            (0.9, W, W-0.04, 0.26, belt),
            (yr_w, W+0.005, W-0.04, 0.26, belt-0.01),
            (tail-0.38, W-0.01, W-0.05, 0.28, belt-0.03),
            (tail-0.10, W-0.04, W-0.09, 0.33, belt-0.07),
            (tail, W-0.11, W-0.17, 0.42, belt-0.12)]
    loft("Body", loft_sections(prof, 0.16), paint_m, root)
    # cabin loft (painted pillars/roof, glass proud of it)
    cw = W - 0.11
    if suv:
        cab = [(-1.08, cw-0.03, cw-0.10, belt-0.08, belt+0.04),
               (-0.86, cw, cw-0.08, belt-0.08, roof-0.22),
               (-0.62, cw, cw-0.06, belt-0.08, roof-0.03),
               (0.75, cw, cw-0.06, belt-0.08, roof),
               (1.55, cw, cw-0.07, belt-0.08, roof-0.02),
               (1.92, cw-0.02, cw-0.12, belt-0.08, roof-0.34),
               (2.08, cw-0.05, cw-0.16, belt-0.08, belt+0.06)]
    elif hatch:
        cab = [(-1.04, cw-0.03, cw-0.10, belt-0.08, belt+0.03),
               (-0.80, cw, cw-0.08, belt-0.08, roof-0.24),
               (-0.52, cw, cw-0.06, belt-0.08, roof-0.03),
               (0.55, cw, cw-0.06, belt-0.08, roof),
               (1.05, cw-0.01, cw-0.08, belt-0.08, roof-0.10),
               (1.62, cw-0.04, cw-0.14, belt-0.08, belt+0.16),
               (1.82, cw-0.06, cw-0.18, belt-0.08, belt+0.02)]
    else:
        cab = [(-1.04, cw-0.03, cw-0.10, belt-0.08, belt+0.03),
               (-0.80, cw, cw-0.08, belt-0.08, roof-0.20),
               (-0.50, cw, cw-0.06, belt-0.08, roof-0.02),
               (0.42, cw, cw-0.06, belt-0.08, roof),
               (0.82, cw-0.01, cw-0.08, belt-0.08, roof-0.09),
               (1.26, cw-0.04, cw-0.14, belt-0.08, belt+0.13),
               (1.46, cw-0.06, cw-0.18, belt-0.08, belt+0.01)]
    loft("DtlCabin", loft_sections(cab, 0.13), paint_m, root)
    # lower cladding / skirts
    bevel_box("DtlLowerSkirt", (0, 0, 0.27), (2*W-0.10, 1.95, 0.20),
              CLADDING() if suv else paint_m, root, 0.06)
    for s in (-1, 1):
        box(f"DtlSideSkirt{s}", (s*(W-0.01), 0, 0.31), (0.05, 1.9, 0.13),
            CLADDING() if suv else paint_m, root)
        # character crease + side indicator
        tube(f"DtlCrease{s}", (s*(W+0.004), -1.55, belt-0.22),
             (s*(W+0.004), (tail-0.55), belt-0.18), 0.008, PANEL_GAP(), root, verts=6)
        box(f"DtlSideIndicator{s}", (s*(W+0.006), -1.02, belt-0.14),
            (0.015, 0.11, 0.045), AMBER(), root)
    # glass
    gz, gh = (belt + roof)/2 + 0.01, roof - belt - 0.16
    if suv:
        side_glass(root, cw-0.015, [(-0.42, 0.72), (0.42, 0.82), (1.28, 0.72)],
                   z=gz, h=gh-0.03, lean=10)
        sloped_glass(root, "DtlWindshield", -0.86, (belt+roof)/2, 1.46, 0.72, -40)
        sloped_glass(root, "DtlRearWindow", 1.94, (belt+roof)/2+0.02, 1.40, 0.62, 48, wipers=1)
    elif hatch:
        side_glass(root, cw-0.015, [(-0.36, 0.66), (0.46, 0.78), (1.10, 0.38)],
                   z=gz, h=gh-0.03, lean=13)
        sloped_glass(root, "DtlWindshield", -0.82, (belt+roof)/2, 1.42, 0.68, -44)
        sloped_glass(root, "DtlRearWindow", 1.48, (belt+roof)/2, 1.34, 0.72, 52, wipers=1)
    else:
        side_glass(root, cw-0.015, [(-0.36, 0.66), (0.48, 0.78), (1.02, 0.30)],
                   z=gz, h=gh-0.03, lean=13)
        sloped_glass(root, "DtlWindshield", -0.82, (belt+roof)/2-0.01, 1.42, 0.66, -46)
        sloped_glass(root, "DtlRearWindow", 1.14, (belt+roof)/2-0.05, 1.28, 0.56, 54, wipers=0)
    # chrome window surround strip
    for s in (-1, 1):
        tube(f"DtlWinChrome{s}", (s*(cw+0.012), -0.92, belt+0.015),
             (s*(cw+0.012), 1.30 if not suv else 1.72, belt+0.015),
             0.011, CHROME(), root, verts=8)
    # interior
    car_interior(root, -0.88, belt+0.06, SEAT_TAN() if suv else SEAT_FABRIC(),
                 bench_y=0.70 if not hatch else 0.66,
                 seat_z=0.72 if suv else 0.62, width=2*cw-0.08)
    # front face
    fy = nose + 0.015
    grille(root, fy-0.01, belt-0.30, 0.92, 0.24 if not suv else 0.30,
           slats=3, matl=CHROME())
    headlights(root, fy+0.03, belt-0.24, 0.63, w=0.46, h=0.16, sweep=0.10)
    bevel_box("DtlFrontBumper", (0, nose-0.015, 0.44), (2*W-0.02, 0.14, 0.34),
              paint_m, root, 0.07)
    bevel_box("DtlFrontIntake", (0, nose-0.075, 0.36), (1.25, 0.05, 0.17),
              BLACK(), root, 0.04)
    for s in (-1, 1):
        bevel_box(f"DtlFogLamp{s}", (s*0.68, nose-0.07, 0.42), (0.24, 0.04, 0.10),
                  LENS(), root, 0.03)
    if suv:
        bevel_box("DtlSkidPlate", (0, nose-0.05, 0.24), (1.05, 0.10, 0.12),
                  ALU(), root, 0.03, rot=(D(18), 0, 0))
    plate(root, nose-0.095, 0.52, "plate_taxi.png" if extras == 'taxi' else
          "plate_police.png" if extras == 'police' else "plate_b.png", front=True)
    # rear face
    taillights(root, tail-0.015, belt-0.20, 0.62, w=0.44, h=0.15)
    bevel_box("DtlRearBumper", (0, tail+0.015, 0.46), (2*W-0.02, 0.14, 0.36),
              paint_m, root, 0.07)
    box("DtlRearReflectorStrip", (0, tail+0.09, 0.38), (1.30, 0.02, 0.05),
        REDLENS(), root)
    plate(root, tail+0.095, 0.68 if not hatch else 0.72,
          "plate_taxi.png" if extras == 'taxi' else
          "plate_police.png" if extras == 'police' else "plate_b.png", front=False)
    bevel_box("DtlTrunkHandle", (0, tail+0.03, belt-0.13), (0.34, 0.04, 0.045),
              CHROME(), root, 0.015)
    if hatch or suv:  # roof spoiler + high brake light
        sy = 1.30 if hatch else 1.68
        bevel_box("DtlSpoiler", (0, sy, roof+0.005), (1.28, 0.28, 0.045),
                  paint_m, root, 0.02, rot=(D(10), 0, 0))
        box("DtlHighBrake", (0, sy+0.15, roof-0.01), (0.42, 0.03, 0.045),
            REDLENS(), root)
    exhaust(root, 0.58, tail-0.02, z=0.26, dual=suv)
    # doors, mirrors, fuel flap, antenna
    door_outlines(root, W+0.004, [(-0.92, 0.02), (0.08, 1.02)], 0.34, belt-0.02)
    mirrors(root, W-0.06, -0.90, belt+0.22, paint_m)
    tube("DtlFuelFlap", (-(W-0.005), yr_w+0.42, belt-0.16),
         (-(W+0.008), yr_w+0.42, belt-0.16), 0.075, paint_m, root, verts=20)
    if suv:  # roof rails + side steps
        for s in (-1, 1):
            tube_path(f"DtlRoofRail{s}", [(s*0.62, -0.50, roof+0.055),
                      (s*0.62, 0.55, roof+0.065), (s*0.62, 1.55, roof+0.055)],
                      0.024, ALU(), root, verts=10)
            for py in (-0.42, 0.55, 1.47):
                tube(f"DtlRailPost{s}", (s*0.62, py, roof-0.02),
                     (s*0.62, py, roof+0.055), 0.018, ALU(), root, verts=8)
            bevel_box(f"DtlSideStep{s}", (s*(W+0.03), 0.05, 0.30),
                      (0.14, 1.85, 0.06), CLADDING(), root, 0.02)
    else:
        bevel_box("DtlSharkFin", (0, 0.52 if not hatch else 0.82, roof+0.015),
                  (0.03, 0.18, 0.055), paint_m, root, 0.012, rot=(D(-18), 0, 0))
    wheels4(root, W-0.075, yf_w, yr_w, wr, 0.24 if suv else 0.22,
            style='alloy', arch_x=W+0.008)
    if extras == 'taxi':
        # Cairo taxi: orange waist band, door decals, roof sign, rear slogan
        for s in (-1, 1):
            bevel_box(f"DtlTaxiBand{s}", (s*(W+0.006), 0.12, 0.72),
                      (0.014, 3.80, 0.17), ORANGE(), root, 0.005)
            decal(f"DtlTaxiDoor{s}", (s*(W+0.016), 0.05, 0.52), (0, s, 0),
                  (0, 0, 1), 1.55, 0.40, "taxi_door.png", root)
        bevel_box("DtlTaxiBandFront", (0, nose-0.005, 0.72), (1.70, 0.014, 0.17),
                  ORANGE(), root, 0.005)
        decal("DtlTaxiRear", (0, tail+0.028, 0.80), (-1, 0, 0), (0, 0, 1),
              1.30, 0.26, "taxi_rear.png", root)
        bevel_box("DtlTaxiSignBase", (0, -0.05, roof+0.045), (0.62, 0.30, 0.05),
                  BLACK(), root, 0.02)
        bevel_box("TaxiSign", (0, -0.05, roof+0.20), (0.66, 0.30, 0.26),
                  mat("TaxiSignYellow", (255, 214, 64), 0.35, 0.0,
                      emission=(255, 205, 60), es=0.45), root, 0.045)
        decal("DtlTaxiSignFront", (0, -0.205, roof+0.20), (1, 0, 0), (0, 0, 1),
              0.56, 0.20, "taxi_sign.png", root)
        decal("DtlTaxiSignRear", (0, 0.105, roof+0.20), (-1, 0, 0), (0, 0, 1),
              0.56, 0.20, "taxi_sign.png", root)
    if extras == 'police':
        for s in (-1, 1):
            bevel_box(f"DtlPoliceBand{s}", (s*(W+0.006), 0.12, 0.74),
                      (0.014, 3.80, 0.20), BLUE(), root, 0.005)
            box(f"DtlPolicePin{s}", (s*(W+0.007), 0.12, 0.875),
                (0.012, 3.80, 0.035), ORANGE(), root)
            decal(f"DtlPoliceDoor{s}", (s*(W+0.016), 0.05, 0.50), (0, s, 0),
                  (0, 0, 1), 1.35, 0.42, "police_door.png", root)
        bevel_box("DtlPoliceBandFront", (0, nose-0.005, 0.74), (1.70, 0.014, 0.20),
                  BLUE(), root, 0.005)
        decal("DtlPoliceRear", (0, tail+0.028, 0.80), (-1, 0, 0), (0, 0, 1),
              1.35, 0.27, "police_rear.png", root)
        # light bar: SirenR/SirenB names are toggled by PoliceSystem
        bevel_box("DtlLightBarBase", (0, -0.05, roof+0.05), (1.28, 0.34, 0.06),
                  BLACK(), root, 0.02)
        bevel_box("SirenR", (-0.33, -0.05, roof+0.17), (0.58, 0.30, 0.18),
                  SIREN_R(), root, 0.05)
        bevel_box("SirenB", (0.33, -0.05, roof+0.17), (0.58, 0.30, 0.18),
                  SIREN_B(), root, 0.05)
        box("DtlLightBarMid", (0, -0.05, roof+0.17), (0.10, 0.30, 0.16),
            LENS(), root)
        tube_path("DtlPoliceAntenna", [(0.55, 1.15, roof-0.02),
                  (0.58, 1.22, roof+0.30), (0.59, 1.25, roof+0.48)],
                  0.006, BLACK(), root, verts=6)
    return root

def build_sedan(): return build_car('sedan', paint("CarPaint", (178, 32, 38)))
def build_hatch(): return build_car('hatch', paint("CarPaint", (36, 92, 168)))
def build_suv():   return build_car('suv',   paint("CarPaint", (52, 66, 60)))
def build_taxi():  return build_car('sedan', paint("TaxiPaint", (244, 245, 247)), 'taxi')
def build_police(): return build_car('sedan', paint("PolicePaint", (244, 245, 247)), 'police')

# ---------------------------------------------------------------- pickup
def build_pickup(load='gas'):
    H.CUR = None
    name = 'Pickup' if load == 'gas' else 'PickupLoad'
    root = empty(name, (0, 0, 0), parent=None); H.CUR = root
    pm = paint("PickupPaint", (232, 233, 235) if load == 'gas' else (140, 44, 36))
    W, belt, roof = 0.94, 1.12, 1.80
    nose, tail = -2.52, 2.52
    # lower body: nose/hood + cab sides + bed sides in one loft
    prof = [(nose, W-0.14, W-0.20, 0.44, 0.92),
            (nose+0.06, W-0.05, W-0.11, 0.34, 1.02),
            (nose+0.26, W-0.01, W-0.06, 0.30, 1.08),
            (-1.62, W, W-0.045, 0.29, belt-0.02),
            (-0.95, W, W-0.04, 0.29, belt),
            (0.55, W, W-0.04, 0.29, belt),
            (1.62, W+0.005, W-0.04, 0.29, belt-0.01),
            (tail-0.30, W-0.01, W-0.05, 0.32, belt-0.03),
            (tail-0.08, W-0.04, W-0.09, 0.38, belt-0.06),
            (tail, W-0.11, W-0.17, 0.46, belt-0.10)]
    loft("Body", loft_sections(prof, 0.15), pm, root)
    bevel_box("DtlLowerSkirt", (0, 0, 0.30), (2*W-0.08, 4.55, 0.22), CLADDING(), root, 0.06)
    # double cab
    cw = W - 0.10
    cab = [(-1.28, cw-0.03, cw-0.10, belt-0.08, belt+0.05),
           (-1.06, cw, cw-0.08, belt-0.08, roof-0.26),
           (-0.86, cw, cw-0.06, belt-0.08, roof-0.03),
           (0.38, cw, cw-0.06, belt-0.08, roof),
           (0.58, cw-0.01, cw-0.08, belt-0.08, roof-0.06),
           (0.66, cw-0.03, cw-0.12, belt-0.08, belt+0.10)]
    loft("DtlCabin", loft_sections(cab, 0.13), pm, root)
    gz, gh = (belt+roof)/2 + 0.02, roof-belt-0.18
    side_glass(root, cw+0.005, [(-0.62, 0.72), (0.16, 0.66)], z=gz, h=gh, lean=7)
    sloped_glass(root, "DtlWindshield", -1.06, (belt+roof)/2, 1.50, 0.74, -38)
    bevel_box("DtlRearCabWinFrame", (0, 0.635, gz), (1.34, 0.04, 0.46), BLACK(), root, 0.03)
    bevel_box("DtlRearCabWindow", (0, 0.655, gz), (1.26, 0.03, 0.40), GLASS_D(), root, 0.025)
    car_interior(root, -1.10, belt+0.08, SEAT_FABRIC(), bench_y=0.28,
                 seat_z=0.74, width=2*cw-0.08)
    # bed: floor, inner walls, top rails, tailgate + decal
    bed_y0, bed_y1 = 0.72, 2.46
    box("DtlBedFloor", (0, (bed_y0+bed_y1)/2, 0.86), (1.66, bed_y1-bed_y0, 0.07),
        STEEL_D(), root)
    ribs = [box("br", (x, (bed_y0+bed_y1)/2, 0.905), (0.07, bed_y1-bed_y0-0.06, 0.025),
                BLACK(), root) for x in (-0.6, -0.3, 0, 0.3, 0.6)]
    join_objs(ribs, "DtlBedRibs", parent=root)
    for s in (-1, 1):
        bevel_box(f"DtlBedWallIn{s}", (s*0.845, (bed_y0+bed_y1)/2, 1.00),
                  (0.05, bed_y1-bed_y0, 0.30), pm, root, 0.015)
        bevel_box(f"DtlBedRail{s}", (s*0.90, (bed_y0+bed_y1)/2, belt+0.015),
                  (0.14, bed_y1-bed_y0+0.06, 0.05), BLACK(), root, 0.02)
        # wheel tub inside bed
        bevel_box(f"DtlBedTub{s}", (s*0.66, 1.62, 0.98), (0.36, 0.92, 0.24),
                  STEEL_D(), root, 0.06)
    bevel_box("DtlBedFrontWall", (0, bed_y0+0.03, 1.00), (1.70, 0.06, 0.30), pm, root, 0.015)
    bevel_box("DtlTailgate", (0, tail-0.03, 0.88), (1.72, 0.07, 0.52), pm, root, 0.02)
    decal("DtlTailgateDecal", (0, tail+0.012, 0.90), (-1, 0, 0), (0, 0, 1),
          1.45, 0.36, "pickup_tailgate.png", root)
    bevel_box("DtlTailgateHandle", (0, tail+0.015, 1.10), (0.30, 0.035, 0.05),
              BLACK(), root, 0.015)
    # chrome roll bar behind cab
    for s in (-1, 1):
        tube_path(f"DtlRollBar{s}", [(s*0.78, 0.86, 1.08), (s*0.78, 0.80, 1.62),
                  (s*0.72, 0.74, 1.78)], 0.032, CHROME(), root, verts=12)
    tube("DtlRollBarTop", (-0.72, 0.74, 1.78), (0.72, 0.74, 1.78), 0.032,
         CHROME(), root, verts=12)
    # load
    if load == 'gas':  # أنابيب بوتاجاز standing + one lying
        for i, (gx, gy) in enumerate(((-0.42, 1.15), (0.05, 1.12), (0.48, 1.18),
                                      (-0.20, 1.62), (0.30, 1.60))):
            tube(f"DtlGasBottle{i}", (gx, gy, 0.90), (gx, gy, 1.52), 0.165,
                 GAS_BLUE(), root, verts=20)
            sphere(f"DtlGasTop{i}", (gx, gy, 1.52), (0.165, 0.165, 0.10),
                   GAS_BLUE(), root)
            tube(f"DtlGasValve{i}", (gx, gy, 1.60), (gx, gy, 1.70), 0.035,
                 STEEL_D(), root, verts=10)
            tube(f"DtlGasRing{i}", (gx-0.17, gy, 1.18), (gx+0.17, gy, 1.18),
                 0.012, CHROME(), root, verts=8)
        tube("DtlGasLying", (-0.45, 2.18, 1.06), (0.42, 2.18, 1.06), 0.165,
             GAS_BLUE(), root, verts=20)
    else:  # produce crates stacked + sacks
        crate_mats = [CRATE_WOOD(), CRATE_GREEN(), CRATE_RED()]
        i = 0
        for layer, z in enumerate((1.06, 1.42)):
            for gx in (-0.43, 0.43):
                for gy in (1.12, 1.78) if layer == 0 else (1.45,):
                    bevel_box(f"DtlCrate{i}", (gx, gy, z), (0.80, 0.58, 0.34),
                              crate_mats[i % 3], root, 0.02,
                              rot=(0, 0, D(2 if i % 2 else -2)))
                    slats = [box("cs", (gx, gy-0.30, z-0.10+k*0.10),
                                 (0.74, 0.015, 0.045), BLACK(), root)
                             for k in range(3)]
                    join_objs(slats, f"DtlCrateSlats{i}", parent=root)
                    i += 1
        for j, (sx, sy) in enumerate(((-0.40, 2.22), (0.38, 2.24))):
            sphere(f"DtlSack{j}", (sx, sy, 1.08), (0.34, 0.26, 0.24),
                   mat("SackCloth", (196, 178, 142), 0.95), root)
    # front / rear faces
    grille(root, nose-0.005, 0.86, 1.02, 0.30, slats=3)
    headlights(root, nose+0.02, 0.92, 0.68, w=0.42, h=0.20)
    bevel_box("DtlFrontBumper", (0, nose-0.03, 0.50), (2*W-0.02, 0.16, 0.36),
              CLADDING(), root, 0.07)
    box("DtlBumperChrome", (0, nose-0.115, 0.60), (1.55, 0.02, 0.07), CHROME(), root)
    for s in (-1, 1):
        bevel_box(f"DtlFogLamp{s}", (s*0.70, nose-0.10, 0.44), (0.22, 0.04, 0.10),
                  LENS(), root, 0.03)
    plate(root, nose-0.125, 0.52, "plate_truck.png", front=True)
    for s in (-1, 1):  # vertical tail lamps on bed corners
        bevel_box(f"DtlTailHouse{s}", (s*0.83, tail-0.01, 0.92), (0.15, 0.06, 0.46),
                  BLACK(), root, 0.03)
        bevel_box(f"DtlTaillight{s}", (s*0.83, tail+0.025, 1.00), (0.12, 0.035, 0.26),
                  REDLENS(), root, 0.02)
        bevel_box(f"DtlRearIndicator{s}", (s*0.83, tail+0.025, 0.80),
                  (0.12, 0.035, 0.12), AMBER(), root, 0.02)
    bevel_box("DtlRearBumper", (0, tail+0.05, 0.48), (1.86, 0.18, 0.24),
              STEEL_D(), root, 0.05)
    plate(root, tail+0.15, 0.50, "plate_truck.png", front=False)
    exhaust(root, 0.62, tail-0.05, z=0.28)
    door_outlines(root, W+0.004, [(-1.02, -0.18), (-0.12, 0.58)], 0.40, belt-0.02)
    mirrors(root, W-0.02, -1.06, belt+0.30, pm, big=True)
    for s in (-1, 1):
        bevel_box(f"DtlSideStep{s}", (s*(W+0.02), -0.25, 0.34), (0.15, 1.55, 0.06),
                  CLADDING(), root, 0.02)
        tube(f"DtlCrease{s}", (s*(W+0.004), -1.70, 0.92), (s*(W+0.004), 2.30, 0.92),
             0.008, PANEL_GAP(), root, verts=6)
    tube("DtlFuelFlap", (-(W-0.005), 0.95, 0.88), (-(W+0.008), 0.95, 0.88),
         0.075, pm, root, verts=20)
    wheels4(root, W-0.09, -1.62, 1.62, 0.39, 0.26, style='steel', tread_n=34,
            arch_x=W+0.008)
    return root

def build_pickup_gas(): return build_pickup('gas')
def build_pickup_load(): return build_pickup('crates')

# ---------------------------------------------------------------- panel van
def build_van():
    H.CUR = None
    root = empty("PanelVan", (0, 0, 0), parent=None); H.CUR = root
    pm = paint("VanPaint", (244, 245, 247))
    W, roof = 0.92, 1.92
    prof = [(-2.14, W-0.12, W-0.18, 0.42, 0.98),
            (-2.12, W-0.04, W-0.10, 0.33, 1.10),
            (-2.02, W-0.01, W-0.06, 0.30, 1.30),
            (-1.78, W, W-0.07, 0.30, 1.72),
            (-1.58, W, W-0.08, 0.30, roof-0.03),
            (-0.6, W, W-0.08, 0.30, roof),
            (0.9, W, W-0.08, 0.30, roof),
            (1.95, W, W-0.08, 0.30, roof),
            (2.10, W-0.03, W-0.11, 0.34, roof-0.05),
            (2.14, W-0.08, W-0.16, 0.42, roof-0.12)]
    loft("Body", loft_sections(prof, 0.14), pm, root)
    bevel_box("DtlLowerSkirt", (0, 0, 0.29), (2*W-0.06, 4.0, 0.20), GREY(), root, 0.05)
    for s in (-1, 1):
        decal(f"DtlVanSide{s}", (s*(W+0.008), 0.45, 1.18), (0, s, 0), (0, 0, 1),
              2.35, 0.85, "van_side.png", root)
        bevel_box(f"DtlDriverWinFrame{s}", (s*(W-0.02), -1.52, 1.44),
                  (0.04, 0.78, 0.62), BLACK(), root, 0.03)
        bevel_box(f"DtlDriverWin{s}", (s*(W-0.008), -1.52, 1.44),
                  (0.025, 0.70, 0.55), GLASS_D(), root, 0.025)
        box(f"DtlVanStripe{s}", (s*(W+0.005), 0.0, 0.62), (0.012, 2.15, 0.09),
            mat("VanGreen", (37, 140, 70), 0.4), root)
    sloped_glass(root, "DtlWindshield", -1.86, 1.44, 1.52, 0.78, -34)
    car_interior(root, -1.78, 1.16, SEAT_FABRIC(), bench_y=None, seat_z=0.80,
                 width=1.55)
    box("DtlCargoBulkhead", (0, -0.85, 1.15), (1.66, 0.06, 1.45), GREY(), root)
    # sliding door outline + rail (right), rear double doors
    door_outlines(root, W+0.004, [(-1.95, -1.12)], 0.42, 1.78)
    outline = [(-0.95, 0.42), (-0.95, 1.80), (0.15, 1.80), (0.15, 0.42)]
    tube_path("DtlSlidingOutline", [(W+0.006, y, z) for y, z in outline] +
              [(W+0.006, -0.95, 0.42)], 0.006, PANEL_GAP(), root, verts=6, smooth=False)
    tube("DtlSlidingRail", (W+0.006, 0.2, 1.24), (W+0.006, 1.85, 1.24), 0.011,
         STEEL_D(), root, verts=8)
    bevel_box("DtlSlidingHandle", (W+0.012, -0.80, 1.16), (0.025, 0.05, 0.17),
              BLACK(), root, 0.012)
    tube("DtlRearDoorSplit", (0, 2.155, 0.45), (0, 2.155, 1.86), 0.008,
         PANEL_GAP(), root, verts=6)
    for s in (-1, 1):
        bevel_box(f"DtlRearWinFrame{s}", (s*0.42, 2.145, 1.48), (0.68, 0.04, 0.52),
                  BLACK(), root, 0.03)
        bevel_box(f"DtlRearWindow{s}", (s*0.42, 2.16, 1.48), (0.60, 0.03, 0.45),
                  GLASS_D(), root, 0.025)
        bevel_box(f"DtlRearHandle{s}", (s*0.14, 2.165, 1.08), (0.16, 0.03, 0.04),
                  BLACK(), root, 0.01)
        bevel_box(f"DtlTailHouse{s}", (s*0.82, 2.13, 0.95), (0.14, 0.05, 0.52),
                  BLACK(), root, 0.03)
        bevel_box(f"DtlTaillight{s}", (s*0.82, 2.16, 1.05), (0.11, 0.03, 0.28),
                  REDLENS(), root, 0.02)
        bevel_box(f"DtlRearIndicator{s}", (s*0.82, 2.16, 0.83), (0.11, 0.03, 0.13),
                  AMBER(), root, 0.02)
    grille(root, -2.135, 0.78, 0.95, 0.26, slats=3)
    headlights(root, -2.12, 1.02, 0.64, w=0.44, h=0.20)
    bevel_box("DtlFrontBumper", (0, -2.17, 0.44), (2*W-0.02, 0.15, 0.30),
              GREY(), root, 0.06)
    bevel_box("DtlRearBumper", (0, 2.17, 0.44), (2*W-0.02, 0.15, 0.30),
              GREY(), root, 0.06)
    plate(root, -2.26, 0.46, "plate_c.png", front=True)
    plate(root, 2.175, 0.72, "plate_c.png", front=False)
    mirrors(root, W-0.02, -1.92, 1.62, BLACK(), big=True)
    ribs = [box("rr", (x, 0.25, roof+0.008), (0.05, 3.3, 0.018), pm, root)
            for x in (-0.5, -0.25, 0.25, 0.5)]
    join_objs(ribs, "DtlRoofRibs", parent=root)
    tube_path("DtlAntenna", [(0.66, -1.45, roof-0.02), (0.70, -1.38, roof+0.26)],
              0.006, BLACK(), root, verts=6)
    exhaust(root, 0.55, 2.10, z=0.26)
    wheels4(root, W-0.08, -1.42, 1.42, 0.35, 0.23, style='steel', tread_n=32,
            arch_x=W+0.008)
    return root

# ---------------------------------------------------------------- trucks
def truck_cab(root, yf, W, roof, pm, stack=False):
    """Cab-over truck cab, front at yf, depth ~1.75. Returns cab rear y."""
    yr = yf + 1.78
    belt = roof - 1.05
    prof = [(yf, W-0.10, W-0.16, 0.52, belt-0.28),
            (yf+0.04, W-0.03, W-0.09, 0.40, belt-0.12),
            (yf+0.16, W, W-0.06, 0.36, belt+0.28),
            (yf+0.34, W, W-0.07, 0.36, roof-0.10),
            (yf+0.52, W, W-0.08, 0.36, roof),
            (yr-0.30, W, W-0.08, 0.36, roof),
            (yr-0.06, W-0.02, W-0.10, 0.40, roof-0.04),
            (yr, W-0.06, W-0.14, 0.48, roof-0.14)]
    loft("Body", loft_sections(prof, 0.13), pm, root)
    bevel_box("DtlCabSkirt", (0, (yf+yr)/2, 0.36), (2*W-0.10, 1.62, 0.24),
              CLADDING(), root, 0.05)
    # windshield + sun visor + marker lights
    sloped_glass(root, "DtlWindshield", yf+0.20, (belt+roof)/2+0.06,
                 2*W-0.34, 0.92, -16)
    bevel_box("DtlSunVisor", (0, yf+0.02, roof-0.06), (2*W-0.24, 0.34, 0.045),
              pm, root, 0.02, rot=(D(-8), 0, 0))
    markers = [box("mk", (mx, yf+0.10, roof+0.015), (0.11, 0.05, 0.045),
                   AMBER(), root) for mx in (-0.62, -0.31, 0, 0.31, 0.62)]
    join_objs(markers, "DtlMarkerLights", parent=root)
    for s in (-1, 1):
        bevel_box(f"DtlCabWinFrame{s}", (s*(W-0.015), yf+0.78, (belt+roof)/2+0.04),
                  (0.04, 1.02, 0.78), BLACK(), root, 0.03)
        bevel_box(f"DtlCabWindow{s}", (s*(W-0.002), yf+0.78, (belt+roof)/2+0.04),
                  (0.025, 0.94, 0.70), GLASS_D(), root, 0.025)
        bevel_box(f"DtlQuarterWin{s}", (s*(W-0.002), yf+1.48, (belt+roof)/2+0.04),
                  (0.025, 0.30, 0.62), GLASS_D(), root, 0.02)
    # interior hints
    box("DtlCabinFloor", (0, yf+0.95, belt-0.62), (2*W-0.3, 1.5, 0.06),
        mat("CabinFloor", (70, 70, 75), 0.9), root)
    bevel_box("DtlDashboard", (0, yf+0.42, belt-0.08), (2*W-0.34, 0.36, 0.24),
              DASH(), root, 0.05)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.24, minor_radius=0.024,
        major_segments=22, minor_segments=7,
        location=(-0.52, yf+0.72, belt+0.10), rotation=(D(58), 0, 0))
    sw = bpy.context.object; sw.name = "DtlSteeringWheel"
    H._finish(sw, BLACK(), root, smooth_angle=50)
    for i, sx in enumerate((-0.52, 0.52)):
        bevel_box(f"DtlTruckSeat{i}Base", (sx, yf+1.12, belt-0.30),
                  (0.62, 0.56, 0.18), SEAT_FABRIC(), root, 0.06)
        bevel_box(f"DtlTruckSeat{i}Back", (sx, yf+1.42, belt+0.12),
                  (0.62, 0.16, 0.72), SEAT_FABRIC(), root, 0.06, rot=(D(-8), 0, 0))
        bevel_box(f"DtlTruckSeat{i}Head", (sx, yf+1.50, belt+0.58),
                  (0.30, 0.12, 0.20), SEAT_FABRIC(), root, 0.04)
    # front face: grille panel, lamps, steel bumper, plate
    grille(root, yf-0.01, belt-0.52, 1.30, 0.42, slats=4)
    headlights(root, yf+0.01, belt-0.42, W-0.34, w=0.40, h=0.24)
    bevel_box("DtlFrontBumper", (0, yf-0.06, 0.52), (2*W-0.02, 0.18, 0.34),
              STEEL_D(), root, 0.06)
    box("DtlBumperStripe", (0, yf-0.155, 0.60), (2*W-0.30, 0.015, 0.07),
        mat("ReflectWhite", (245, 245, 245), 0.3, 0.0, emission=(255,255,255), es=0.25), root)
    for s in (-1, 1):
        bevel_box(f"DtlFogLamp{s}", (s*(W-0.36), yf-0.13, 0.48), (0.24, 0.04, 0.12),
                  LENS(), root, 0.03)
    plate(root, yf-0.16, 0.52, "plate_truck.png", front=True, w=0.52)
    # doors, steps, mirrors, horns
    door_outlines(root, W+0.004, [(yf+0.28, yf+1.34)], 0.48, roof-0.16)
    for s in (-1, 1):
        bevel_box(f"DtlCabStep1{s}", (s*(W+0.02), yf+0.72, 0.52),
                  (0.20, 0.62, 0.06), STEEL_D(), root, 0.02)
        bevel_box(f"DtlCabStep2{s}", (s*(W-0.02), yf+0.72, 0.84),
                  (0.16, 0.58, 0.06), STEEL_D(), root, 0.02)
        tube_path(f"DtlMirrorArm{s}", [(s*(W-0.04), yf+0.30, roof-0.30),
                  (s*(W+0.20), yf+0.16, roof-0.26), (s*(W+0.23), yf+0.16, roof-0.48)],
                  0.018, BLACK(), root, verts=8)
        bevel_box(f"DtlMirrorShell{s}", (s*(W+0.24), yf+0.16, roof-0.72),
                  (0.09, 0.17, 0.52), BLACK(), root, 0.035)
        bevel_box(f"DtlMirrorGlass{s}", (s*(W+0.24), yf+0.26, roof-0.72),
                  (0.07, 0.015, 0.46), MIRROR_GLASS(), root, 0.025)
        bevel_box(f"DtlWideMirror{s}", (s*(W+0.24), yf+0.16, roof-1.12),
                  (0.08, 0.15, 0.22), BLACK(), root, 0.03)
        tube(f"DtlAirHorn{s}", (s*0.55, yf+0.62, roof+0.07),
             (s*0.55, yf+0.30, roof+0.07), 0.035, CHROME(), root, r2=0.065, verts=14)
    # chassis rails + fuel tank + battery box
    for s in (-1, 1):
        box(f"DtlChassisRail{s}", (s*0.42, yr+1.6, 0.62), (0.14, 5.4, 0.30),
            STEEL_D(), root)
    tube("DtlFuelTank", (W-0.28, yr+0.55, 0.58), (W-0.28, yr+1.55, 0.58),
         0.30, ALU(), root, verts=24)
    for ty in (yr+0.72, yr+1.38):
        tube("DtlTankStrap", (W-0.28, ty, 0.27), (W-0.28, ty, 0.89), 0.012,
             BLACK(), root, verts=8)
    bevel_box("DtlBatteryBox", (-(W-0.30), yr+0.85, 0.58), (0.52, 0.85, 0.52),
              BLACK(), root, 0.04)
    if stack:  # vertical exhaust stack behind cab
        tube_path("DtlExhaustStack", [(W-0.22, yr+0.16, 0.5),
                  (W-0.22, yr+0.16, roof+0.28)], 0.055, CHROME(), root, verts=14)
        tube("DtlStackShield", (W-0.22, yr+0.16, 1.5), (W-0.22, yr+0.16, 2.5),
             0.075, STEEL_D(), root, verts=14)
        tube("DtlStackTip", (W-0.22, yr+0.16, roof+0.28),
             (W-0.22, yr+0.34, roof+0.40), 0.058, BLACK(), root, verts=14)
    return yr

def truck_rear_lights(root, y, x, z=0.78):
    for s in (-1, 1):
        bevel_box(f"DtlTailHouse{s}", (s*x, y, z), (0.34, 0.07, 0.20), BLACK(), root, 0.03)
        bevel_box(f"DtlTaillight{s}", (s*x-0.08, y+0.035, z), (0.16, 0.03, 0.15),
                  REDLENS(), root, 0.02)
        bevel_box(f"DtlRearIndicator{s}", (s*x+0.09, y+0.035, z), (0.13, 0.03, 0.15),
                  AMBER(), root, 0.02)
    bevel_box("DtlUnderrun", (0, y+0.06, 0.42), (2*x+0.25, 0.09, 0.20),
              STEEL_D(), root, 0.03)
    plate(root, y+0.115, 0.44, "plate_truck.png", front=False, w=0.52)

def side_guards(root, x, y0, y1, z=0.62):
    for s in (-1, 1):
        tube(f"DtlSideGuard{s}", (s*x, y0, z), (s*x, y1, z), 0.032, ALU(), root, verts=10)
        tube(f"DtlSideGuardLow{s}", (s*x, y0, z-0.26), (s*x, y1, z-0.26), 0.026,
             ALU(), root, verts=10)
        for gy in (y0+0.1, (y0+y1)/2, y1-0.1):
            tube(f"DtlGuardPost{s}", (s*x, gy, z-0.26), (s*x, gy, z), 0.022,
                 STEEL_D(), root, verts=8)
        strips = [box("rs", (s*(x+0.035), y0+0.35+i*0.85, z), (0.012, 0.42, 0.07),
                      REDLENS() if i % 2 else WHITE(), root)
                  for i in range(max(1, int((y1-y0-0.4)//0.85)))]
        join_objs(strips, f"DtlReflectStrips{s}", parent=root)

def build_truck_box():
    H.CUR = None
    root = empty("TruckBox", (0, 0, 0), parent=None); H.CUR = root
    pm = paint("TruckPaint", (36, 92, 168))
    W, roof = 1.10, 2.78
    yr = truck_cab(root, -3.42, W, roof, pm)
    # cargo box
    by0, by1, btop = yr+0.14, 3.42, 3.06
    bevel_box("DtlCargoBox", (0, (by0+by1)/2, (0.92+btop)/2),
              (2.26, by1-by0, btop-0.92), BOX_WHITE(), root, 0.03)
    bevel_box("DtlBoxRoof", (0, (by0+by1)/2, btop+0.025), (2.30, by1-by0+0.04, 0.06),
              ALU(), root, 0.02)
    for s in (-1, 1):
        ribs = [box("cr", (s*1.135, by0+0.35+i*0.52, (0.98+btop)/2),
                    (0.025, 0.09, btop-1.02), ALU(), root)
                for i in range(int((by1-by0-0.6)//0.52))]
        join_objs(ribs, f"DtlBoxRibs{s}", parent=root)
        decal(f"DtlBoxDecal{s}", (s*1.152, (by0+by1)/2, 2.12), (0, s, 0),
              (0, 0, 1), 3.9, 1.30, "truck_box_side.png", root)
        box(f"DtlBoxSkirt{s}", (s*1.10, (by0+by1)/2, 0.86), (0.06, by1-by0, 0.16),
            STEEL_D(), root)
    for sx in (-1.10, 1.10):
        for sy in (by0+0.04, by1-0.04):
            box("DtlCornerPost", (sx, sy, (0.92+btop)/2), (0.09, 0.09, btop-0.92),
                ALU(), root)
    # rear double doors + decal + hinges + locks
    decal("DtlTruckRear", (0, by1+0.012, 2.05), (-1, 0, 0), (0, 0, 1),
          2.05, 1.55, "truck_rear.png", root)
    tube("DtlRearDoorSplit", (0, by1+0.02, 0.98), (0, by1+0.02, 3.0), 0.010,
         PANEL_GAP(), root, verts=6)
    for s in (-1, 1):
        tube(f"DtlDoorLockRod{s}", (s*0.16, by1+0.035, 1.05),
             (s*0.16, by1+0.035, 2.95), 0.018, STEEL_D(), root, verts=8)
        bevel_box(f"DtlDoorLockHandle{s}", (s*0.16, by1+0.06, 1.45),
                  (0.05, 0.05, 0.30), BLACK(), root, 0.015)
        hinges = [box("hg", (s*1.08, by1+0.03, 1.25+i*0.75), (0.10, 0.05, 0.16),
                      STEEL_D(), root) for i in range(3)]
        join_objs(hinges, f"DtlRearHinges{s}", parent=root)
    truck_rear_lights(root, by1+0.02, 0.92)
    side_guards(root, 1.08, -0.9, 1.15)
    # spare wheel under rear
    car_wheel("DtlSpareWheel", (0, 2.85, 0.42), 0.42, 0.26, root, 'steel', 26)
    wheels4(root, W-0.11, -2.55, 2.05, 0.48, 0.34, style='steel', tread_n=36,
            arch_x=W+0.01)
    return root

def build_truck_tarp():
    H.CUR = None
    root = empty("TruckTarp", (0, 0, 0), parent=None); H.CUR = root
    pm = paint("TruckPaint", (178, 44, 36))
    W, roof = 1.10, 2.78
    yr = truck_cab(root, -3.42, W, roof, pm)
    by0, by1 = yr+0.14, 3.42
    # bed + side boards
    box("DtlBedFloor", (0, (by0+by1)/2, 0.98), (2.20, by1-by0, 0.10), STEEL_D(), root)
    for s in (-1, 1):
        bevel_box(f"DtlBedSide{s}", (s*1.08, (by0+by1)/2, 1.28),
                  (0.07, by1-by0, 0.55), pm, root, 0.02)
        posts = [box("bp", (s*1.12, by0+0.3+i*0.95, 1.28), (0.05, 0.09, 0.60),
                     STEEL_D(), root) for i in range(5)]
        join_objs(posts, f"DtlBedPosts{s}", parent=root)
    bevel_box("DtlBedFront", (0, by0+0.04, 1.45), (2.20, 0.08, 0.95), pm, root, 0.02)
    bevel_box("DtlTailboard", (0, by1-0.04, 1.28), (2.20, 0.08, 0.55), pm, root, 0.02)
    decal("DtlTailboardDecal", (0, by1+0.012, 1.30), (-1, 0, 0), (0, 0, 1),
          1.85, 0.46, "pickup_tailgate.png", root)
    # arched canvas tarp (loft, narrower at top) + seams + ropes
    secs = []
    for y, shrink in ((by0+0.10, 0.94), (by0+0.35, 1.0), (0.6, 1.0),
                      (2.2, 1.0), (by1-0.42, 1.0), (by1-0.14, 0.95)):
        secs.append(rrect_loop(0, y, 2.16, 1.10*shrink, 0.82, 0.42, 'XZ',
                               seg=6, hw_top=0.72*shrink))
    loft("DtlTarp", secs, TARP(), root)
    for i, ry in enumerate((-0.9, 0.15, 1.2, 2.25)):
        pts = []
        for a in range(-78, 79, 13):
            pts.append((1.13*math.sin(D(a)), ry + 0.16*math.sin(D(a*2)),
                        2.16 + 0.85*math.cos(D(a))))
        tube_path(f"DtlTarpRope{i}", pts, 0.014,
                  mat("Rope", (150, 128, 92), 0.95), root, verts=6)
    for s in (-1, 1):
        tube(f"DtlTarpEdgeRope{s}", (s*1.12, by0+0.15, 1.52),
             (s*1.12, by1-0.18, 1.52), 0.014, mat("Rope", (150, 128, 92), 0.95),
             root, verts=6)
        hooks = [tube("hk", (s*1.13, by0+0.5+i*0.8, 1.30),
                      (s*1.13, by0+0.5+i*0.8, 1.52), 0.011, STEEL_D(), root, verts=6)
                 for i in range(6)]
        join_objs(hooks, f"DtlTarpHooks{s}", parent=root)
    # crates peeking at the rear opening under rolled flap
    for i, gx in enumerate((-0.55, 0.0, 0.55)):
        bevel_box(f"DtlRearCrate{i}", (gx, by1-0.30, 1.78), (0.52, 0.42, 0.52),
                  [CRATE_WOOD(), CRATE_GREEN(), CRATE_RED()][i], root, 0.02)
    tube("DtlRolledFlap", (-1.02, by1-0.10, 2.52), (1.02, by1-0.10, 2.52),
         0.09, TARP(), root, verts=16)
    truck_rear_lights(root, by1+0.02, 0.92)
    side_guards(root, 1.08, -0.9, 1.15)
    car_wheel("DtlSpareWheel", (0, 2.85, 0.42), 0.42, 0.26, root, 'steel', 26)
    wheels4(root, W-0.11, -2.55, 2.05, 0.48, 0.34, style='steel', tread_n=36,
            arch_x=W+0.01)
    return root

def build_trailer():
    H.CUR = None
    root = empty("TrailerTruck", (0, 0, 0), parent=None); H.CUR = root
    pm = paint("TruckPaint", (232, 233, 235))
    W, roof = 1.12, 3.02
    yr = truck_cab(root, -5.72, W, roof, pm, stack=True)
    # tractor rear deck + fifth wheel + mudguards
    box("DtlTractorDeck", (0, yr+0.55, 0.98), (1.9, 1.7, 0.10), STEEL_D(), root)
    tube("DtlFifthWheel", (0, yr+0.62, 1.06), (0, yr+0.62, 1.14), 0.46,
         BLACK(), root, verts=28)
    for s in (-1, 1):
        pts = [(s*1.03, -3.55 + 0.58*math.sin(D(a)), 0.52 + 0.58*math.cos(D(a)))
               for a in range(-65, 66, 13)]
        tube_path(f"DtlTractorGuard{s}", pts, 0.035, BLACK(), root, verts=8)
    # container
    cy0, cy1, ctop, cbot = -3.18, 5.62, 3.62, 1.18
    bevel_box("DtlContainer", (0, (cy0+cy1)/2, (cbot+ctop)/2),
              (2.44, cy1-cy0, ctop-cbot), CONTAINER(), root, 0.025)
    bevel_box("DtlContainerRoof", (0, (cy0+cy1)/2, ctop+0.02),
              (2.46, cy1-cy0+0.03, 0.06), CONTAINER(), root, 0.02)
    for s in (-1, 1):
        ribs = [box("cr", (s*1.225, cy0+0.42+i*0.46, (cbot+ctop)/2),
                    (0.03, 0.10, ctop-cbot-0.10), CONTAINER(), root)
                for i in range(int((cy1-cy0-0.8)//0.46))]
        join_objs(ribs, f"DtlContainerRibs{s}", parent=root)
        decal(f"DtlContainerDecal{s}", (s*1.248, 1.15, 2.42), (0, s, 0),
              (0, 0, 1), 6.4, 1.75, "trailer_side.png", root)
        box(f"DtlContainerRail{s}", (s*1.21, (cy0+cy1)/2, cbot+0.05),
            (0.07, cy1-cy0, 0.14), STEEL_D(), root)
    for sx in (-1.18, 1.18):
        for sy in (cy0+0.05, cy1-0.05):
            for sz in (cbot+0.08, ctop-0.08):
                box("DtlCornerCasting", (sx, sy, sz), (0.16, 0.16, 0.16),
                    STEEL_D(), root)
    # rear doors + decal + lock rods
    decal("DtlTrailerRear", (0, cy1+0.012, 2.42), (-1, 0, 0), (0, 0, 1),
          2.25, 1.95, "trailer_rear.png", root)
    tube("DtlRearDoorSplit", (0, cy1+0.02, cbot+0.06), (0, cy1+0.02, ctop-0.06),
         0.010, PANEL_GAP(), root, verts=6)
    for s in (-1, 1):
        for lx in (0.22, 0.86):
            tube(f"DtlLockRod{s}_{lx}", (s*lx, cy1+0.04, cbot+0.12),
                 (s*lx, cy1+0.04, ctop-0.12), 0.020, ALU(), root, verts=8)
        bevel_box(f"DtlLockHandle{s}", (s*0.54, cy1+0.07, 1.62),
                  (0.30, 0.05, 0.06), STEEL_D(), root, 0.015)
    # trailer chassis, landing gear, side guards
    for s in (-1, 1):
        box(f"DtlTrailerRail{s}", (s*0.44, (cy0+cy1)/2, 1.02),
            (0.15, cy1-cy0-0.3, 0.28), STEEL_D(), root)
        tube(f"DtlLandingLeg{s}", (s*0.92, -2.55, 1.05), (s*0.92, -2.55, 0.62),
             0.055, STEEL_D(), root, verts=12)
        bevel_box(f"DtlLandingFoot{s}", (s*0.92, -2.55, 0.58), (0.34, 0.34, 0.06),
                  STEEL_D(), root, 0.02)
    tube("DtlLandingCrank", (0.98, -2.55, 0.95), (1.22, -2.55, 0.95), 0.018,
         BLACK(), root, verts=8)
    side_guards(root, 1.16, -2.2, 3.1, z=0.72)
    truck_rear_lights(root, cy1+0.02, 1.02, z=0.86)
    # wheels: tractor front/rear + trailer tandem
    for nm, x, y, w in (("Wheel_FL", -(W-0.16), -4.85, 0.34),
                        ("Wheel_FR", W-0.16, -4.85, 0.34),
                        ("Wheel_RL", -(W-0.18), -3.55, 0.52),
                        ("Wheel_RR", W-0.18, -3.55, 0.52)):
        car_wheel(nm, (x, y, 0.52), 0.52, w, root, 'steel', 36)
    for i, ay in enumerate((3.95, 5.02)):
        for s in (-1, 1):
            car_wheel(f"Wheel_T{i}{'L' if s<0 else 'R'}", (s*0.98, ay, 0.50),
                      0.50, 0.46, root, 'steel', 34)
            bevel_box(f"DtlTrailerMudflap{i}{s}", (s*0.98, ay+0.58, 0.34),
                      (0.52, 0.04, 0.62), BLACK(), root, 0.015)
    for s in (-1, 1):
        pts = [(s*1.24, 4.48 + 1.28*math.sin(D(a)), 0.50 + 0.68*math.cos(D(a)))
               for a in range(-72, 73, 12)]
        tube_path(f"DtlTrailerGuard{s}", pts, 0.04, BLACK(), root, verts=8)
    return root

# ---------------------------------------------------------------- export/main
MODELS = [
    ("CarSedan", build_sedan, (0, 0, 0.78),
     [("front3q", (-4.6, -5.0, 2.2)), ("side", (-6.4, 0.1, 1.0)),
      ("rear3q", (4.6, 5.2, 2.2))]),
    ("CarHatch", build_hatch, (0, 0, 0.82),
     [("front3q", (-4.4, -4.8, 2.2)), ("side", (-6.0, 0.0, 1.05)),
      ("rear3q", (4.4, 4.8, 2.2))]),
    ("CarSUV", build_suv, (0, 0, 0.92),
     [("front3q", (-4.9, -5.3, 2.5)), ("side", (-6.7, 0.1, 1.15)),
      ("rear3q", (4.9, 5.5, 2.5))]),
    ("Taxi", build_taxi, (0, 0, 0.82),
     [("front3q", (-4.6, -5.0, 2.3)), ("side", (-6.4, 0.1, 1.05)),
      ("rear3q", (4.6, 5.2, 2.3))]),
    ("Police", build_police, (0, 0, 0.82),
     [("front3q", (-4.6, -5.0, 2.3)), ("side", (-6.4, 0.1, 1.05)),
      ("rear3q", (4.6, 5.2, 2.3))]),
    ("Pickup", build_pickup_gas, (0, 0, 0.95),
     [("front3q", (-5.0, -5.4, 2.5)), ("side", (-7.0, 0.1, 1.15)),
      ("rear3q", (5.0, 5.6, 2.6))]),
    ("PickupLoad", build_pickup_load, (0, 0, 0.95),
     [("front3q", (-5.0, -5.4, 2.5)), ("side", (-7.0, 0.1, 1.15)),
      ("rear3q", (5.0, 5.6, 2.6))]),
    ("PanelVan", build_van, (0, 0, 1.0),
     [("front3q", (-4.9, -5.2, 2.6)), ("side", (-6.6, 0.1, 1.2)),
      ("rear3q", (4.9, 5.4, 2.6))]),
    ("TruckBox", build_truck_box, (0, 0, 1.5),
     [("front3q", (-6.4, -7.0, 3.6)), ("side", (-9.2, 0.1, 1.7)),
      ("rear3q", (6.4, 7.2, 3.8))]),
    ("TruckTarp", build_truck_tarp, (0, 0, 1.5),
     [("front3q", (-6.4, -7.0, 3.6)), ("side", (-9.2, 0.1, 1.7)),
      ("rear3q", (6.4, 7.2, 3.8))]),
    ("TrailerTruck", build_trailer, (0, 0, 1.7),
     [("front3q", (-9.6, -10.6, 5.2)), ("side", (-15.5, 0.1, 2.2)),
      ("rear3q", (9.6, 11.0, 5.4))]),
]

KEEP_SEPARATE = {'SirenR', 'SirenB', 'TaxiSign'}
def optimize(root):
    """Join static meshes sharing (parent, material): 150+ draw calls ->
    ~25 per vehicle. Wheel pivots and siren toggles survive."""
    groups = {}
    for o in H.descendants(root):
        if o.type != 'MESH' or o.name in KEEP_SEPARATE:
            continue
        if len(o.data.materials) != 1 or not o.data.materials[0]:
            continue
        groups.setdefault((o.parent, o.data.materials[0].name), []).append(o)
    for (parent, mname), objs in groups.items():
        if len(objs) < 2:
            continue
        name = 'Body' if any(o.name == 'Body' for o in objs) else 'Dtl_' + mname
        join_objs(objs, name, parent=parent)
    bpy.context.view_layer.update()

def render_to(path, cam, target, lens=42, res=(880, 660)):
    H.PREV_DIR = PREV_DIR
    H.render(path, cam, target, lens=lens, res=res, samples=12)

def lineup():
    """All traffic models + hero microbus/tuk-tuk/bike in two rows."""
    H.setup_scene()
    spots = [  # (builder, x, y)
        (build_sedan, -7.5, -4.2), (build_hatch, -4.6, -4.2),
        (build_suv, -1.5, -4.2), (build_taxi, 1.6, -4.2),
        (build_police, 4.7, -4.2), (build_pickup_gas, 7.9, -4.2),
        (build_pickup_load, -8.6, 3.4), (build_van, -5.4, 3.4),
        (H.build_microbus, -2.2, 3.4), (H.build_tuktuk, 0.4, 3.4),
        (build_truck_box, 3.6, 3.4), (build_truck_tarp, 6.8, 3.4),
    ]
    for builder, x, y in spots:
        r = builder(); r.location = (x, y, 0)
    r = build_trailer(); r.location = (0, 10.5, 0)
    r.rotation_euler = (0, 0, D(90))
    bpy.context.view_layer.update()
    render_to(os.path.join(PREV_DIR, "Lineup_front.png"),
              (0, -17.5, 6.5), (0, 1.5, 0.8), lens=38, res=(1400, 800))
    render_to(os.path.join(PREV_DIR, "Lineup_aerial.png"),
              (-13.5, -13.5, 11.5), (0, 1.8, 0.5), lens=38, res=(1400, 800))

def main():
    only = os.environ.get("TRAFFIC_ONLY", "")
    stats = {}
    for name, builder, target, views in MODELS:
        if only and name not in only.split(","):
            continue
        H.setup_scene()
        root = builder()
        optimize(root)
        bpy.context.view_layer.update()
        st = H.model_stats(root)
        st["fbx"] = H.export_fbx(root, name)
        st["fbx_bytes"] = os.path.getsize(st["fbx"])
        bpy.ops.file.pack_all()
        blend_path = os.path.join(H.BLEND_DIR, name + ".blend")
        bpy.ops.wm.save_as_mainfile(filepath=blend_path)
        st["blend"] = blend_path
        stats[name] = st
        print("MODEL", name, json.dumps(st), flush=True)
        if not os.environ.get("TRAFFIC_NORENDER"):
            want = os.environ.get("TRAFFIC_VIEWS", "")
            for vname, cam in views:
                if want and vname not in want.split(","):
                    continue
                render_to(os.path.join(PREV_DIR, f"{name}_{vname}.png"), cam, target)
    if os.environ.get("TRAFFIC_LINEUP"):
        lineup()
    with open("/tmp/traffic_stats.json", "w") as f:
        json.dump(stats, f, indent=2)
    print("TRAFFIC DONE", json.dumps(
        {k: (v["triangles"], v["meshes"], v["dims_m"]) for k, v in stats.items()}))

if __name__ == "__main__":
    main()
