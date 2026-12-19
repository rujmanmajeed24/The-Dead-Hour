# =====================================================================
#  THE DEAD HOUR  -  EC-301 Computer Graphics semester project
#  build_dead_hour.py   (Blender 5.2 LTS, bpy)
#
#  Location on Shamin's PC:  D:\CG-DEADHOUR\blender\build_dead_hour.py
#  Blend file:               D:\CG-DEADHOUR\blender\dead_hour.blend
#  FBX exports go to:        D:\CG-DEADHOUR\blender\export\
#
#  HOW TO RUN
#    1. Save the .blend first (File > Save As ... dead_hour.blend).
#    2. Scripting tab > Text > Open > this file.
#    3. Text > Run Script  (or the "play" triangle button).
#    Re-running wipes the scene and rebuilds everything from code.
#
#  FILE LAYOUT
#    PART A  helpers  (materials, mesh builder, UVs, bevel, export)
#    PART B  level shell (DeadHour_Level: walls, floors, ceilings, tubes)
#    PART C  props   (batch 1 + batch 2, each exported to its own FBX)
#    PART E  dressed scene (props placed in rooms) + report cameras
#    PART D  run block (bottom of file, choose what to build)
#
#  UNITS: 1 Blender unit = 1 metre. Z is up in Blender.
# =====================================================================

import bpy
import bmesh
import os
import math
from mathutils import Vector, Matrix


# =====================================================================
#  PART A  -  HELPERS
# =====================================================================

# ---------- A1. Scene reset ------------------------------------------

def clear_scene():
    """Delete every object, mesh, material and empty so a re-run starts clean."""
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.curves,
                  bpy.data.cameras, bpy.data.lights):
        for item in list(block):
            if item.users == 0:
                block.remove(item)
    # extra purge of anything still orphaned
    bpy.ops.outliner.orphans_purge(do_local_ids=True, do_linked_ids=True,
                                   do_recursive=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    print("[DeadHour] scene cleared")


# ---------- A2. Materials (names are the CONTRACT with Unity) --------
#   Never rename these. Add new names at the bottom if needed.
#   values: (base RGBA, metallic, roughness, emission RGB or None,
#            emission strength, alpha)

MATERIAL_DEFS = {
    "Steel":        ((0.62, 0.64, 0.66, 1), 1.0, 0.28, None, 0.0, 1.0),
    "Aluminium":    ((0.80, 0.81, 0.83, 1), 1.0, 0.40, None, 0.0, 1.0),
    "DarkPlastic":  ((0.04, 0.04, 0.05, 1), 0.0, 0.55, None, 0.0, 1.0),
    "Tile":         ((0.78, 0.82, 0.82, 1), 0.0, 0.25, None, 0.0, 1.0),
    "Wall":         ((0.72, 0.75, 0.74, 1), 0.0, 0.80, None, 0.0, 1.0),
    "Concrete":     ((0.42, 0.42, 0.41, 1), 0.0, 0.90, None, 0.0, 1.0),
    "Ceiling":      ((0.85, 0.86, 0.86, 1), 0.0, 0.85, None, 0.0, 1.0),
    "EmissiveTube": ((0.90, 0.95, 1.00, 1), 0.0, 0.30, (0.85, 0.93, 1.0), 6.0, 1.0),
    "Glass":        ((0.80, 0.90, 0.95, 1), 0.0, 0.05, None, 0.0, 0.25),
    "LabelWhite":   ((0.92, 0.92, 0.90, 1), 0.0, 0.60, None, 0.0, 1.0),
    "RedSeal":      ((0.60, 0.03, 0.03, 1), 0.0, 0.45, None, 0.0, 1.0),
    "BagPlastic":   ((0.90, 0.92, 0.95, 1), 0.0, 0.15, None, 0.0, 0.35),
    "Skin":         ((0.62, 0.47, 0.40, 1), 0.0, 0.60, None, 0.0, 1.0),
    "Shirt":        ((0.30, 0.36, 0.45, 1), 0.0, 0.80, None, 0.0, 1.0),
    "Trousers":     ((0.10, 0.10, 0.12, 1), 0.0, 0.80, None, 0.0, 1.0),
    "Screen":       ((0.02, 0.05, 0.08, 1), 0.0, 0.10, (0.20, 0.55, 0.80), 2.0, 1.0),
    "CrateBlue":    ((0.10, 0.25, 0.55, 1), 0.0, 0.60, None, 0.0, 1.0),
    "CrateGrey":    ((0.35, 0.36, 0.38, 1), 0.0, 0.60, None, 0.0, 1.0),
    "CrateYellow":  ((0.85, 0.65, 0.10, 1), 0.0, 0.60, None, 0.0, 1.0),
    # --- added in Part C (new names only, never rename the ones above)
    "SheetCloth":   ((0.82, 0.86, 0.88, 1), 0.0, 0.90, None, 0.0, 1.0),
    # --- added for batch 2 props
    "DoorPaint":    ((0.30, 0.38, 0.42, 1), 0.0, 0.55, None, 0.0, 1.0),
    "DeskLaminate": ((0.45, 0.38, 0.30, 1), 0.0, 0.50, None, 0.0, 1.0),
    "Cork":         ((0.55, 0.40, 0.25, 1), 0.0, 0.95, None, 0.0, 1.0),
    "BiohazardRed": ((0.70, 0.08, 0.05, 1), 0.0, 0.45, None, 0.0, 1.0),
    "Hoodie":       ((0.08, 0.09, 0.10, 1), 0.0, 0.90, None, 0.0, 1.0),
    "LanyardBlue":  ((0.05, 0.20, 0.60, 1), 0.0, 0.70, None, 0.0, 1.0),
    "NitrileBlue":  ((0.25, 0.45, 0.85, 1), 0.0, 0.50, None, 0.0, 1.0),
    "WarmBulb":     ((1.00, 0.85, 0.60, 1), 0.0, 0.30, (1.0, 0.80, 0.55), 8.0, 1.0),
    "CabinetWhite": ((0.85, 0.86, 0.85, 1), 0.0, 0.40, None, 0.0, 1.0),
    "EpoxyBlack":   ((0.03, 0.03, 0.03, 1), 0.0, 0.25, None, 0.0, 1.0),
}

MATS = {}   # name -> bpy material, filled by make_materials()


def make_materials():
    """Create every contract material once (call AFTER clear_scene)."""
    MATS.clear()
    for name, (col, metal, rough, emis, emis_str, alpha) in MATERIAL_DEFS.items():
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.diffuse_color = col                      # colour in Solid view
        nt = mat.node_tree
        bsdf = nt.nodes.get("Principled BSDF")
        if bsdf is None:                             # safety: rebuild nodes
            nt.nodes.clear()
            bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
            out = nt.nodes.new("ShaderNodeOutputMaterial")
            nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
        bsdf.inputs["Base Color"].default_value = col
        bsdf.inputs["Metallic"].default_value = metal
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Alpha"].default_value = alpha
        if emis is not None:
            bsdf.inputs["Emission Color"].default_value = (*emis, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emis_str
        if alpha < 1.0:
            mat.surface_render_method = 'BLENDED'    # Blender 4.2+ name
        mat.use_fake_user = True                     # keep even if unused
        MATS[name] = mat
    print(f"[DeadHour] {len(MATS)} materials ready")


# ---------- A3. Mesh builder -----------------------------------------
#   Every model is built in ONE bmesh (fast, no bpy.ops, no edit mode).
#   Each part gets a material slot. finish() makes the object,
#   cube-projects UVs (1 UV unit = 1 m) and optionally adds a bevel.

class Builder:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.mat_names = []          # slot order
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    # -- internal: material slot index for a name
    def _slot(self, mat_name):
        if mat_name not in MATS:
            raise KeyError(f"Material '{mat_name}' not in MATERIAL_DEFS")
        if mat_name not in self.mat_names:
            self.mat_names.append(mat_name)
        return self.mat_names.index(mat_name)

    def _tag(self, geom_faces, mat_name, smooth=False):
        idx = self._slot(mat_name)
        for f in geom_faces:
            f.material_index = idx
            f.smooth = smooth

    # -- BOX from min/max corners (easiest for architecture)
    def box(self, x0, x1, y0, y1, z0, z1, mat):
        sx, sy, sz = abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)
        if sx < 1e-5 or sy < 1e-5 or sz < 1e-5:
            return
        cx, cy, cz = (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res["verts"]
        bmesh.ops.scale(self.bm, vec=(sx, sy, sz), verts=verts)
        bmesh.ops.translate(self.bm, vec=(cx, cy, cz), verts=verts)
        faces = {f for v in verts for f in v.link_faces}
        self._tag(faces, mat)

    # -- BOX from centre + size (handy for props)
    def box_c(self, center, size, mat):
        cx, cy, cz = center
        sx, sy, sz = size
        self.box(cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2,
                 cz - sz / 2, cz + sz / 2, mat)

    # -- CYLINDER standing on z0, height h (axis 'Z', 'X' or 'Y')
    def cylinder(self, center, radius, height, mat, segments=16,
                 axis='Z', radius_top=None, smooth=True):
        r2 = radius if radius_top is None else radius_top
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False,
                                    segments=segments, radius1=radius,
                                    radius2=r2, depth=height)
        verts = res["verts"]
        # create_cone is centred on origin; put its base at local z=0
        bmesh.ops.translate(self.bm, vec=(0, 0, height / 2), verts=verts)
        if axis == 'X':
            bmesh.ops.rotate(self.bm, cent=(0, 0, 0), verts=verts,
                             matrix=Matrix.Rotation(math.radians(90), 3, 'Y'))
        elif axis == 'Y':
            bmesh.ops.rotate(self.bm, cent=(0, 0, 0), verts=verts,
                             matrix=Matrix.Rotation(math.radians(-90), 3, 'X'))
        bmesh.ops.translate(self.bm, vec=center, verts=verts)
        faces = {f for v in verts for f in v.link_faces}
        self._tag(faces, mat, smooth=smooth)
        # caps stay flat: mark the rim edges sharp
        for f in faces:
            if len(f.verts) > 4:
                f.smooth = False
                for e in f.edges:
                    e.smooth = False

    # -- SPHERE (or squashed sphere with scale)
    def sphere(self, center, radius, mat, segments=16, rings=10,
               scale=(1, 1, 1)):
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=segments,
                                        v_segments=rings, radius=radius)
        verts = res["verts"]
        bmesh.ops.scale(self.bm, vec=scale, verts=verts)
        bmesh.ops.translate(self.bm, vec=center, verts=verts)
        faces = {f for v in verts for f in v.link_faces}
        self._tag(faces, mat, smooth=True)

    # -- cube-projection UV: 1 UV unit = 1 metre (textures tile per metre)
    def _cube_uv(self):
        for f in self.bm.faces:
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                co = loop.vert.co
                if ax >= ay and ax >= az:
                    uv = (co.y, co.z)
                elif ay >= ax and ay >= az:
                    uv = (co.x, co.z)
                else:
                    uv = (co.x, co.y)
                loop[self.uv].uv = uv

    # -- make the Blender object
    def finish(self, bevel_width=0.0, bevel_segments=2, collection=None):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.normal_update()
        self._cube_uv()
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me)
        self.bm.free()
        for mn in self.mat_names:
            me.materials.append(MATS[mn])
        ob = bpy.data.objects.new(self.name, me)
        (collection or bpy.context.scene.collection).objects.link(ob)
        if bevel_width > 0:
            add_bevel(ob, bevel_width, bevel_segments)
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        print(f"[DeadHour] built {self.name}: {tris} triangles (before bevel)")
        return ob


def add_bevel(ob, width=0.005, segments=2):
    """Small bevel so edges catch light (real objects are never razor sharp)."""
    mod = ob.modifiers.new("Bevel", 'BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = math.radians(30)
    mod.harden_normals = True
    return mod


def add_empty(name, location, parent=None, size=0.25, collection=None):
    """Marker for Unity (light spots, spawn points). Exported as a GameObject."""
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = size
    e.location = location
    (collection or bpy.context.scene.collection).objects.link(e)
    if parent:
        e.parent = parent
    return e


def get_collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def count_triangles(obj):
    """Triangles AFTER modifiers (what Unity will really get)."""
    if obj.type != 'MESH':
        return 0
    deps = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(deps)
    me = ev.to_mesh()
    t = sum(len(p.vertices) - 2 for p in me.polygons)
    ev.to_mesh_clear()
    return t


# ---------- A4. FBX export -------------------------------------------

def export_dir():
    """//export/ next to the saved .blend (D:\\CG-DEADHOUR\\blender\\export)."""
    if not bpy.data.filepath:
        return None
    d = bpy.path.abspath("//export/")
    os.makedirs(d, exist_ok=True)
    return d


def export_fbx(objects, filename):
    """Export the given objects (plus their child empties) as one FBX.
    Settings agreed with Unity: scale all, forward -Z, up Y,
    bake space transform (so Unity shows rotation 0,0,0)."""
    d = export_dir()
    if d is None:
        print("[DeadHour] !! .blend not saved yet - skipped export of", filename)
        return
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:
        ob.select_set(True)
        for ch in ob.children_recursive:
            ch.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    path = os.path.join(d, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'MESH', 'EMPTY'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='AUTO',
    )
    bpy.ops.object.select_all(action='DESELECT')
    print(f"[DeadHour] exported {path}")


# =====================================================================
#  PART B  -  LEVEL SHELL  (one mesh: DeadHour_Level)
# =====================================================================
#  Plan (metres, Blender X/Y, Z up):
#    Corridor        x 0..22,  y -1.5..1.5   lobby/intercom end at x=0,
#                                             back door at x=22 (CAM-03)
#    Lab 2 (north)   x 0..10,  y 1.5..7.5    door at x=5
#    Cold Room (N)   x 10..16, y 1.5..7.5    door at x=13  (CRIME SCENE)
#    Security (S)    x 0..8,   y -7.5..-1.5  door at x=4
#    Interrogation(S)x 8..16,  y -7.5..-1.5  door at x=12
#  Walls 3.0 high, 0.2 thick. Door openings 1.2 wide x 2.1 high.

WALL_H = 3.0
WALL_T = 0.2
DOOR_W = 1.2
DOOR_H = 2.1

ROOMS = {
    # name:          (x0, x1, y0, y1, floor material)
    "Corridor":      (0.0, 22.0, -1.5, 1.5, "Concrete"),
    "Lab2":          (0.0, 10.0, 1.5, 7.5, "Tile"),
    "ColdRoom":      (10.0, 16.0, 1.5, 7.5, "Tile"),
    "Security":      (0.0, 8.0, -7.5, -1.5, "Concrete"),
    "Interrogation": (8.0, 16.0, -7.5, -1.5, "Concrete"),
}


def wall_along_x(b, y, x0, x1, doors=(), mat="Wall"):
    """Wall on the line y = const from x0 to x1. doors = list of door centre x."""
    t = WALL_T / 2
    xa, xb = x0 - t, x1 + t                  # overlap corners so no gaps
    cuts = sorted(doors)
    cur = xa
    for dc in cuts:
        d0, d1 = dc - DOOR_W / 2, dc + DOOR_W / 2
        b.box(cur, d0, y - t, y + t, 0, WALL_H, mat)          # solid part
        b.box(d0, d1, y - t, y + t, DOOR_H, WALL_H, mat)      # lintel above
        cur = d1
    b.box(cur, xb, y - t, y + t, 0, WALL_H, mat)


def wall_along_y(b, x, y0, y1, doors=(), mat="Wall"):
    """Wall on the line x = const from y0 to y1. doors = list of door centre y."""
    t = WALL_T / 2
    ya, yb = y0 - t, y1 + t
    cur = ya
    for dc in sorted(doors):
        d0, d1 = dc - DOOR_W / 2, dc + DOOR_W / 2
        b.box(x - t, x + t, cur, d0, 0, WALL_H, mat)
        b.box(x - t, x + t, d0, d1, DOOR_H, WALL_H, mat)
        cur = d1
    b.box(x - t, x + t, cur, yb, 0, WALL_H, mat)


def light_tube(b, x, y, along='X', length=1.2):
    """Ceiling fixture: aluminium housing + emissive tube under it."""
    hz0 = WALL_H - 0.06                      # housing 6 cm deep
    if along == 'X':
        b.box(x - length / 2 - 0.05, x + length / 2 + 0.05, y - 0.12, y + 0.12,
              hz0, WALL_H, "Aluminium")
        b.box(x - length / 2, x + length / 2, y - 0.05, y + 0.05,
              hz0 - 0.03, hz0, "EmissiveTube")
    else:
        b.box(x - 0.12, x + 0.12, y - length / 2 - 0.05, y + length / 2 + 0.05,
              hz0, WALL_H, "Aluminium")
        b.box(x - 0.05, x + 0.05, y - length / 2, y + length / 2,
              hz0 - 0.03, hz0, "EmissiveTube")


# Light positions: (room, x, y, along). Also exported as empties
# "Light_<room>_<n>" so Rujman can drop Unity lights exactly there.
LIGHTS = [
    ("Corridor", 2.0, 0.0, 'X'), ("Corridor", 6.5, 0.0, 'X'),
    ("Corridor", 11.0, 0.0, 'X'), ("Corridor", 15.5, 0.0, 'X'),
    ("Corridor", 20.0, 0.0, 'X'),
    ("Lab2", 3.0, 4.5, 'Y'), ("Lab2", 7.0, 4.5, 'Y'),
    ("ColdRoom", 13.0, 4.5, 'Y'),
    ("Security", 4.0, -4.5, 'X'),
    ("Interrogation", 12.0, -4.5, 'X'),
]

# Markers for Unity (name, location). z = 0 is the floor.
MARKERS = [
    ("PlayerStart",        (1.2, 0.0, 0.0)),
    ("Spot_Intercom",      (0.12, 0.8, 1.5)),     # on west wall of lobby end
    ("Spot_BackDoor",      (22.0, 0.0, 0.0)),     # door frame 2.10 m (height ref)
    ("Spot_CAM03",         (19.5, 1.3, 2.7)),     # CCTV looking at back door
    ("Spot_AutopsyTable",  (5.0, 5.0, 0.0)),
    ("Spot_LabFridge",     (9.4, 6.8, 0.0)),
    ("Spot_ToxBench",      (1.0, 5.0, 0.0)),
    ("Spot_BiohazardBin",  (8.8, 2.2, 0.0)),
    ("Spot_Body",          (13.0, 5.5, 0.0)),
    ("Spot_ColdShelving",  (15.5, 4.5, 0.0)),
    ("Spot_ColdInsideHandle", (13.0, 1.75, 1.0)),
    ("Spot_SecurityDesk",  (4.0, -6.5, 0.0)),
    ("Spot_InterrogTable", (12.0, -4.5, 0.0)),
    ("Spot_EvidenceBoard", (15.85, -4.5, 1.5)),
    ("Spot_FrostLanyard",  (0.6, -7.0, 0.0)),     # security shelf corner (tbc)
]


def build_level():
    col = get_collection("Level")
    b = Builder("DeadHour_Level")

    # --- floors (10 cm slab, top at z=0) and ceilings (top of walls)
    for name, (x0, x1, y0, y1, fmat) in ROOMS.items():
        b.box(x0, x1, y0, y1, -0.1, 0.0, fmat)
        b.box(x0, x1, y0, y1, WALL_H, WALL_H + 0.1, "Ceiling")

    # --- long corridor walls (doors cut in)
    wall_along_x(b, 1.5, 0.0, 22.0, doors=[5.0, 13.0])     # north side
    wall_along_x(b, -1.5, 0.0, 22.0, doors=[4.0, 12.0])    # south side
    # --- outer walls of the rooms
    wall_along_x(b, 7.5, 0.0, 16.0)                         # north outer
    wall_along_x(b, -7.5, 0.0, 16.0)                        # south outer
    wall_along_y(b, 0.0, -7.5, 7.5)                         # west outer (lobby end)
    wall_along_y(b, 16.0, 1.5, 7.5)                         # cold room east
    wall_along_y(b, 16.0, -7.5, -1.5)                       # interrogation east
    wall_along_y(b, 22.0, -1.5, 1.5, doors=[0.0])           # back door (CAM-03)
    # --- dividers
    wall_along_y(b, 10.0, 1.5, 7.5)                         # Lab2 | Cold room
    wall_along_y(b, 8.0, -7.5, -1.5)                        # Security | Interrog.

    # --- skirting strip (dark, 10 cm) along corridor walls for realism
    for y, side in ((1.5, -1), (-1.5, 1)):
        yi = y + side * (WALL_T / 2)
        yo = yi + side * 0.015
        y0, y1 = sorted((yi, yo))
        b.box(0.1, 21.9, y0, y1, 0.0, 0.10, "DarkPlastic")

    # --- ceiling light fixtures
    for room, x, y, along in LIGHTS:
        light_tube(b, x, y, along)

    level = b.finish(collection=col)

    # --- empties for Unity (children of the level -> exported with it)
    counters = {}
    for room, x, y, along in LIGHTS:
        counters[room] = counters.get(room, 0) + 1
        add_empty(f"Light_{room}_{counters[room]}", (x, y, WALL_H - 0.15),
                  parent=level, collection=col)
    for name, loc in MARKERS:
        add_empty(name, loc, parent=level, collection=col)

    print(f"[DeadHour] DeadHour_Level triangles: {count_triangles(level)}")
    return level


# =====================================================================
#  PART C  -  PROPS
# =====================================================================
#  Rules for every prop: built at world origin, base at z = 0,
#  real-world size in metres, pivot = bottom centre.
#  Each build_* function returns the object (plus its hotspot empties
#  as children). Part D exports each one to its own FBX.

# ---------- C1. Autopsy table (hero prop, stainless steel) -----------

def build_autopsy_table():
    b = Builder("AutopsyTable")
    L, W = 2.2, 0.8                      # tray size
    top = 0.90                           # body lies at this height
    b.box_c((0, 0, 0.025), (0.70, 0.45, 0.05), "Steel")          # floor plate
    b.cylinder((0, 0, 0.05), 0.09, 0.73, "Steel", segments=20)   # pedestal
    b.box_c((0, 0, 0.82), (1.10, 0.32, 0.08), "Steel")           # support beam
    b.box(-L/2, L/2, -W/2, W/2, top - 0.04, top, "Steel")        # tray base
    lip, lh = 0.03, 0.05                                          # raised rim
    b.box(-L/2, L/2, W/2 - lip, W/2, top, top + lh, "Steel")
    b.box(-L/2, L/2, -W/2, -W/2 + lip, top, top + lh, "Steel")
    b.box(-L/2, -L/2 + lip, -W/2, W/2, top, top + lh, "Steel")
    b.box(L/2 - lip, L/2, -W/2, W/2, top, top + lh, "Steel")
    b.cylinder((-0.98, 0, top), 0.035, 0.003, "DarkPlastic", segments=16)  # drain
    b.cylinder((-0.98, 0, top - 0.30), 0.02, 0.30, "Steel", segments=10)   # drain pipe
    b.box_c((0.92, 0, top + 0.03), (0.14, 0.22, 0.06), "DarkPlastic")     # head block
    # side instrument shelf under the tray
    b.box_c((0.55, 0, 0.40), (0.60, 0.50, 0.02), "Steel")
    b.cylinder((0.55, 0, 0.41), 0.02, 0.41, "Steel", segments=10)
    ob = b.finish(bevel_width=0.006, bevel_segments=2)
    add_empty("Spot_BodyOnTable", (0, 0, top), parent=ob)
    add_empty("Spot_Tablet", (0.55, 0.15, 0.42), parent=ob)
    return ob


# ---------- C2. Sample crates + steel shelving (cold room) -----------

CRATE_SIZE = (0.36, 0.40, 0.24)
CRATE_COLOURS = ["CrateBlue", "CrateGrey", "CrateYellow"]


def crate(b, cx, cy, z0, mat):
    """One sample crate with a white label on its front (-Y) face."""
    sx, sy, sz = CRATE_SIZE
    b.box_c((cx, cy, z0 + sz / 2), (sx, sy, sz), mat)
    b.box_c((cx, cy - sy / 2 - 0.002, z0 + sz * 0.6), (0.16, 0.004, 0.07),
            "LabelWhite")
    b.box_c((cx - sx / 2 - 0.01, cy, z0 + sz - 0.05), (0.02, 0.12, 0.03), mat)  # handle
    b.box_c((cx + sx / 2 + 0.01, cy, z0 + sz - 0.05), (0.02, 0.12, 0.03), mat)


def build_sample_crate():
    b = Builder("SampleCrate")
    crate(b, 0, 0, 0, "CrateBlue")
    return b.finish(bevel_width=0.008)


def build_shelving():
    """1.2 m wide, 0.5 m deep, 2.0 m tall steel rack, crates included."""
    b = Builder("ColdShelving")
    w, d, h, post = 1.2, 0.5, 2.0, 0.04
    for x in (-w/2 + post/2, w/2 - post/2):
        for y in (-d/2 + post/2, d/2 - post/2):
            b.box_c((x, y, h / 2), (post, post, h), "Steel")
    levels = [0.15, 0.60, 1.05, 1.50, 1.95]
    for z in levels:
        b.box_c((0, 0, z), (w, d, 0.03), "Steel")
    # crates on the lower 4 shelves (some gaps so it looks used)
    pattern = [(0, 1, 2), (1, None, 0), (2, 0, None), (None, 2, 1)]
    xs = (-0.38, 0.0, 0.38)
    for lvl, row in enumerate(pattern):
        for x, c in zip(xs, row):
            if c is not None:
                crate(b, x, 0.0, levels[lvl] + 0.015, CRATE_COLOURS[c])
    return b.finish(bevel_width=0.004)


# ---------- C3. Insulin vial (E06 evidence, hero) ---------------------

def build_insulin_vial():
    b = Builder("InsulinVial")
    # 10 ml vial: about 2.4 cm wide, 4.5 cm tall
    b.cylinder((0, 0, 0), 0.012, 0.033, "Glass", segments=20)                # body
    b.cylinder((0, 0, 0.008), 0.0122, 0.018, "LabelWhite", segments=20)      # label band
    b.cylinder((0, 0, 0.033), 0.012, 0.004, "Glass", segments=20,
               radius_top=0.006)                                              # shoulder
    b.cylinder((0, 0, 0.037), 0.0065, 0.004, "Aluminium", segments=16)       # crimp
    b.cylinder((0, 0, 0.041), 0.0068, 0.003, "RedSeal", segments=16)         # cap
    return b.finish()


# ---------- C4. Syringe (lies along X, base at z=0) -------------------

def build_syringe():
    b = Builder("Syringe")
    r = 0.0065
    z = r                                   # axis height so it rests on z=0
    b.cylinder((-0.040, 0, z), r, 0.075, "Glass", axis='X', segments=14)       # barrel
    b.cylinder((-0.040, 0, z), r * 0.8, 0.004, "DarkPlastic", axis='X',
               segments=14)                                                  # plunger seal
    b.box_c((-0.042, 0, z), (0.004, 0.030, 0.010), "Glass")                  # finger flange
    b.cylinder((-0.090, 0, z), 0.0018, 0.050, "LabelWhite", axis='X',
               segments=8)                                                   # plunger rod
    b.cylinder((-0.094, 0, z), 0.007, 0.004, "LabelWhite", axis='X',
               segments=14)                                                  # thumb press
    b.cylinder((0.035, 0, z), 0.003, 0.008, "Glass", axis='X', segments=10)  # tip
    b.cylinder((0.043, 0, z), 0.0004, 0.022, "Steel", axis='X', segments=6)  # needle
    return b.finish()


# ---------- C5. Evidence bag (clear, sealed, labelled) ----------------

def build_evidence_bag():
    b = Builder("EvidenceBag")
    w, l, t = 0.23, 0.30, 0.008
    b.box_c((0, 0, t / 2), (w, l, t), "BagPlastic")                          # bag
    b.box_c((0, l / 2 - 0.02, t + 0.0005), (w, 0.025, 0.001), "RedSeal")   # tamper seal
    b.box_c((0, -0.05, t + 0.0005), (0.15, 0.10, 0.001), "LabelWhite")      # custody label
    return b.finish(bevel_width=0.002)


# ---------- C6. Stylised body (1.8 m, lying on its back) ---------------
#  Head points to +X, face up (+Z). Person's LEFT side is -Y.
#  Hotspot empties for the autopsy/crime-scene inspection are children.

def build_body():
    b = Builder("Body")

    def X(s):                     # s = distance from heel along the body
        return s - 0.90

    for side in (-1, 1):          # side -1 = person's LEFT
        y = 0.10 * side
        b.box(X(0.0), X(0.09), y - 0.045, y + 0.045, 0.0, 0.20, "DarkPlastic")   # shoe
        b.cylinder((X(0.06), y, 0.07), 0.052, 0.44, "Trousers", axis='X', segments=12)   # shin
        b.cylinder((X(0.48), y, 0.08), 0.072, 0.44, "Trousers", axis='X', segments=12)   # thigh
        ya = 0.25 * side
        b.cylinder((X(1.12), ya, 0.06), 0.045, 0.30, "Shirt", axis='X', segments=10)     # upper arm
        b.cylinder((X(0.86), ya, 0.05), 0.040, 0.27, "Shirt", axis='X', segments=10)     # forearm
        b.box(X(0.70), X(0.87), ya - 0.04, ya + 0.04, 0.0, 0.04, "Skin")             # hand
    b.box(X(0.86), X(1.00), -0.17, 0.17, 0.0, 0.19, "Trousers")                      # hips
    b.box(X(0.98), X(1.46), -0.20, 0.20, 0.0, 0.22, "Shirt")                         # torso
    b.cylinder((X(1.43), 0, 0.10), 0.05, 0.13, "Skin", axis='X', segments=10)         # neck
    b.sphere((X(1.675), 0, 0.115), 0.115, "Skin", scale=(1.08, 0.86, 1.0))           # head
    ob = b.finish(bevel_width=0.015, bevel_segments=2)

    add_empty("Hot_ThighPuncture", (X(0.72), -0.10, 0.155), parent=ob, size=0.05)  # E01
    add_empty("Hot_Heels",         (X(0.0), 0.0, 0.03), parent=ob, size=0.05)      # E02
    add_empty("Hot_CoreTemp",      (X(1.10), 0.0, 0.22), parent=ob, size=0.05)     # E03
    add_empty("Hot_Eyes",          (X(1.72), 0.0, 0.21), parent=ob, size=0.05)     # E04
    return ob


def build_body_sheet():
    """Separate sheet so Unity can show/hide it (keeps the demo tasteful)."""
    b = Builder("BodySheet")
    b.box(-0.88, 0.56, -0.31, 0.31, 0.0, 0.26, "SheetCloth")
    return b.finish(bevel_width=0.06, bevel_segments=3)


# Order = export order. (function, fbx file name)
PROPS_BATCH_1 = [
    (build_autopsy_table, "AutopsyTable.fbx"),
    (build_shelving,      "ColdShelving.fbx"),
    (build_sample_crate,  "SampleCrate.fbx"),
    (build_insulin_vial,  "InsulinVial.fbx"),
    (build_syringe,       "Syringe.fbx"),
    (build_evidence_bag,  "EvidenceBag.fbx"),
    (build_body,          "Body.fbx"),
    (build_body_sheet,    "BodySheet.fbx"),
]


# ---------- C7. Door frame + door leaf (opening exactly 1.20 x 2.10) --
#  Frame: centred on origin, wall runs along X, wall thickness along Y.
#  The CLEAR opening stays 1.20 m wide and 2.10 m high: this is the
#  height reference for the CCTV measurement (E13), so never scale it.

def build_door_frame():
    b = Builder("DoorFrame")
    hw, t, cas = DOOR_W / 2, WALL_T / 2, 0.07        # casing 7 cm wide
    for side in (-1, 1):                             # both wall faces
        y0, y1 = sorted((side * t, side * (t + 0.02)))
        b.box(-hw - cas, -hw, y0, y1, 0, DOOR_H + cas, "Aluminium")   # left casing
        b.box(hw, hw + cas, y0, y1, 0, DOOR_H + cas, "Aluminium")     # right casing
        b.box(-hw - cas, hw + cas, y0, y1, DOOR_H, DOOR_H + cas, "Aluminium")  # head
    # thin lining inside the opening (outside the 1.2 x 2.1 clear size)
    b.box(-hw - 0.01, -hw, -t, t, 0, DOOR_H, "Aluminium")
    b.box(hw, hw + 0.01, -t, t, 0, DOOR_H, "Aluminium")
    b.box(-hw - 0.01, hw + 0.01, -t, t, DOOR_H, DOOR_H + 0.01, "Aluminium")
    ob = b.finish(bevel_width=0.004)
    add_empty("Ref_DoorTop", (0, 0, DOOR_H), parent=ob, size=0.1)     # 2.10 m
    add_empty("Ref_DoorBottom", (0, 0, 0), parent=ob, size=0.1)
    add_empty("Hinge_Left", (-hw, 0, 0), parent=ob, size=0.1)
    return ob


def build_door_leaf():
    """Pivot = HINGE (bottom of the left edge) so Unity rotates it around Y."""
    b = Builder("DoorLeaf")
    w, h, th = DOOR_W - 0.02, DOOR_H - 0.015, 0.045
    b.box(0.0, w, -th / 2, th / 2, 0.01, h, "DoorPaint")
    b.box(0.02, w - 0.02, -th / 2 - 0.002, th / 2 + 0.002, 0.01, 0.25, "Steel")  # kick plates
    b.box(w * 0.3, w * 0.7, -th / 2 - 0.001, th / 2 + 0.001, 1.45, 1.85, "Glass")  # vision panel
    for side in (-1, 1):                                                # lever handles
        y = side * (th / 2 + 0.03)
        b.box_c((w - 0.10, side * (th / 2 + 0.015), 1.00), (0.05, 0.03, 0.05), "Steel")
        b.box_c((w - 0.16, y, 1.00), (0.14, 0.02, 0.02), "Steel")
        for hz in (0.25, 1.05, 1.85):                                   # hinges
            b.box_c((0.0, 0, hz), (0.02, th + 0.006, 0.10), "Steel")
    ob = b.finish(bevel_width=0.004)
    add_empty("Handle_Front", (w - 0.16, -(th / 2 + 0.03), 1.0), parent=ob, size=0.05)
    add_empty("Handle_Back", (w - 0.16, th / 2 + 0.03, 1.0), parent=ob, size=0.05)  # E09 on cold-room side
    return ob


# ---------- C8. Security desk + monitor + keyboard -------------------

def build_security_desk():
    b = Builder("SecurityDesk")
    L, D, H = 1.8, 0.8, 0.75
    b.box(-L / 2, L / 2, -D / 2, D / 2, H - 0.03, H, "DeskLaminate")         # top
    b.box(-L / 2, -L / 2 + 0.03, -D / 2 + 0.03, D / 2 - 0.03, 0, H - 0.03, "DarkPlastic")   # left panel
    b.box(L / 2 - 0.42, L / 2, -D / 2 + 0.05, D / 2 - 0.03, 0, H - 0.03, "DarkPlastic")     # drawer unit
    for dz in (0.12, 0.36, 0.58):
        b.box_c((L / 2 - 0.21, -D / 2 + 0.04, dz), (0.12, 0.02, 0.02), "Aluminium")         # drawer pulls
    b.box(-L / 2 + 0.03, L / 2 - 0.42, D / 2 - 0.05, D / 2 - 0.03, 0.25, H - 0.03, "DarkPlastic")  # modesty panel
    for x in (-0.45, 0.35):                                                  # keyboards + mice
        b.box_c((x, -0.18, H + 0.012), (0.44, 0.14, 0.024), "DarkPlastic")
        b.box_c((x + 0.32, -0.18, H + 0.015), (0.06, 0.10, 0.03), "DarkPlastic")
    b.box_c((0.75, 0.20, H + 0.05), (0.20, 0.25, 0.10), "LabelWhite")        # log book stack
    ob = b.finish(bevel_width=0.005)
    add_empty("Spot_MonitorA", (-0.45, 0.12, H), parent=ob, size=0.1)    # cloud log + CCTV
    add_empty("Spot_MonitorB", (0.35, 0.12, H), parent=ob, size=0.1)     # local log + admin
    add_empty("Spot_Chair", (0.0, -0.75, 0), parent=ob, size=0.1)
    return ob


def build_monitor():
    """Screen faces -Y. Screen face uses material 'Screen' so Unity can put
    a RenderTexture/UI on it per monitor."""
    b = Builder("Monitor")
    w, h = 0.56, 0.34
    b.box_c((0, 0, 0.006), (0.22, 0.16, 0.012), "DarkPlastic")              # foot
    b.box_c((0, 0.03, 0.17), (0.05, 0.03, 0.32), "DarkPlastic")             # neck
    b.box(-w / 2, w / 2, -0.02, 0.025, 0.12, 0.12 + h, "DarkPlastic")       # bezel/body
    b.box(-w / 2 + 0.015, w / 2 - 0.015, -0.023, -0.02, 0.135, 0.105 + h, "Screen")
    ob = b.finish(bevel_width=0.003)
    add_empty("ScreenCentre", (0, -0.025, 0.12 + h / 2), parent=ob, size=0.05)
    return ob


def build_office_chair():
    b = Builder("OfficeChair")
    b.cylinder((0, 0, 0.0), 0.30, 0.03, "DarkPlastic", segments=10)         # star base (simplified)
    b.cylinder((0, 0, 0.03), 0.03, 0.38, "Aluminium", segments=10)          # gas lift
    b.box_c((0, 0, 0.45), (0.48, 0.46, 0.07), "DarkPlastic")                # seat
    b.box_c((0, 0.22, 0.75), (0.44, 0.05, 0.50), "DarkPlastic")             # back
    b.box_c((0, 0.20, 0.47), (0.05, 0.04, 0.10), "Aluminium")               # back post
    return b.finish(bevel_width=0.015)


# ---------- C9. Lab fridge with inventory screen (E07) ----------------

def build_lab_fridge():
    """0.7 x 0.7 x 1.9 m, glass door faces -Y, screen top-front."""
    b = Builder("LabFridge")
    w, d, h, t = 0.70, 0.70, 1.90, 0.04
    hw, hd = w / 2, d / 2
    b.box(-hw, hw, -hd, hd, 0, 0.10, "DarkPlastic")                         # plinth
    b.box(-hw, -hw + t, -hd, hd, 0.10, h, "Steel")                          # left side
    b.box(hw - t, hw, -hd, hd, 0.10, h, "Steel")                            # right side
    b.box(-hw, hw, hd - t, hd, 0.10, h, "Steel")                            # back
    b.box(-hw, hw, -hd, hd, h - 0.22, h, "Steel")                           # top unit
    b.box(-hw, hw, -hd, hd, 0.10, 0.10 + t, "Steel")                        # floor
    b.box(-hw + t, hw - t, -hd + 0.03, hd - t, 0.14, 0.16, "LabelWhite")    # inner floor liner
    for z in (0.55, 0.95, 1.35):                                            # wire shelves
        b.box(-hw + t, hw - t, -hd + 0.06, hd - t, z, z + 0.015, "Aluminium")
        for i in range(4):                                                  # vial trays
            b.box_c((-0.22 + i * 0.15, 0.0, z + 0.045), (0.12, 0.25, 0.06), "LabelWhite")
    b.box(-hw, hw, -hd - 0.03, -hd, 0.10, h - 0.22, "DarkPlastic")          # door frame (front)
    b.box(-hw + 0.05, hw - 0.05, -hd - 0.032, -hd - 0.028, 0.15, h - 0.27, "Glass")  # glass (in front of frame)
    b.box_c((hw - 0.06, -hd - 0.06, 1.0), (0.03, 0.03, 0.50), "Aluminium")  # handle
    b.box_c((0.0, -hd - 0.003, h - 0.11), (0.20, 0.006, 0.12), "Screen")   # inventory screen
    b.box_c((-0.22, -hd - 0.003, h - 0.11), (0.04, 0.006, 0.04), "RedSeal")  # alarm light
    ob = b.finish(bevel_width=0.004)
    add_empty("Spot_FridgeScreen", (0.0, -hd - 0.01, h - 0.11), parent=ob, size=0.05)
    return ob


# ---------- C10. Interrogation table, metal chair, hanging lamp -------

def build_interrogation_table():
    b = Builder("InterrogationTable")
    L, D, H = 1.4, 0.8, 0.75
    b.box(-L / 2, L / 2, -D / 2, D / 2, H - 0.04, H, "Steel")
    b.box(-L / 2 + 0.05, L / 2 - 0.05, -D / 2 + 0.05, D / 2 - 0.05, H - 0.10, H - 0.04, "Steel")  # apron
    for x in (-L / 2 + 0.06, L / 2 - 0.06):
        for y in (-D / 2 + 0.06, D / 2 - 0.06):
            b.box_c((x, y, (H - 0.04) / 2), (0.05, 0.05, H - 0.04), "Steel")
    b.box_c((0, 0, H + 0.02), (0.08, 0.03, 0.04), "Steel")                  # cuff ring
    ob = b.finish(bevel_width=0.005)
    add_empty("Spot_SuspectSeat", (0, 0.75, 0), parent=ob, size=0.1)
    add_empty("Spot_PlayerSeat", (0, -0.75, 0), parent=ob, size=0.1)
    return ob


def build_metal_chair():
    b = Builder("MetalChair")
    s, H = 0.44, 0.46
    for x in (-s / 2 + 0.02, s / 2 - 0.02):
        for y in (-s / 2 + 0.02, s / 2 - 0.02):
            b.box_c((x, y, H / 2), (0.03, 0.03, H), "Steel")
        b.box_c((x, s / 2 - 0.02, H + 0.22), (0.03, 0.03, 0.44), "Steel")  # back posts
    b.box_c((0, 0, H + 0.015), (s, s, 0.03), "DarkPlastic")                # seat
    b.box_c((0, s / 2 - 0.02, H + 0.35), (s, 0.025, 0.22), "DarkPlastic")  # backrest
    return b.finish(bevel_width=0.005)


def build_hanging_lamp():
    """PIVOT AT THE TOP (ceiling mount, z = 0); lamp hangs down to z = -1.0.
    In Unity place it at ceiling height (y = 3.0)."""
    b = Builder("HangingLamp")
    b.cylinder((0, 0, -0.03), 0.06, 0.03, "DarkPlastic", segments=12)       # ceiling cup
    b.cylinder((0, 0, -0.80), 0.006, 0.77, "DarkPlastic", segments=6)       # cable
    b.cylinder((0, 0, -1.0), 0.25, 0.20, "Aluminium", segments=24,
               radius_top=0.06)                                              # shade (cone)
    b.sphere((0, 0, -0.95), 0.05, "WarmBulb", segments=12, rings=8)          # bulb
    ob = b.finish()
    add_empty("Light_Bulb", (0, 0, -0.97), parent=ob, size=0.08)
    return ob


# ---------- C11. Evidence board (cork, pins, 4 claim slots) ----------

def build_evidence_board():
    """Wall board 1.8 x 1.2, front faces -Y. Pivot bottom centre: place it
    on the wall with its bottom at about 0.9 m."""
    b = Builder("EvidenceBoard")
    W, H, T = 1.8, 1.2, 0.03
    f = 0.04
    b.box(-W / 2, W / 2, 0, T, 0, H, "Cork")
    b.box(-W / 2 - f, W / 2 + f, -0.01, T + 0.01, -f, 0, "Aluminium")      # frame bottom
    b.box(-W / 2 - f, W / 2 + f, -0.01, T + 0.01, H, H + f, "Aluminium")    # frame top
    b.box(-W / 2 - f, -W / 2, -0.01, T + 0.01, 0, H, "Aluminium")
    b.box(W / 2, W / 2 + f, -0.01, T + 0.01, 0, H, "Aluminium")
    xs = [-0.675, -0.225, 0.225, 0.675]
    for x in xs:                                                            # claim cards
        b.box_c((x, -0.002, H - 0.15), (0.34, 0.004, 0.16), "LabelWhite")
        b.sphere((x, -0.008, H - 0.08), 0.008, "RedSeal", segments=8, rings=6)
    for i, (x, z) in enumerate([(-0.7, 0.5), (-0.3, 0.35), (0.1, 0.55), (0.5, 0.3), (0.75, 0.6)]):
        b.box_c((x, -0.002, z), (0.15, 0.004, 0.10), "LabelWhite")         # loose note cards
        b.sphere((x, -0.008, z + 0.04), 0.007, "RedSeal", segments=8, rings=6)
    ob = b.finish(bevel_width=0.003)
    for name, x in zip(("WHO", "HOW", "WHEN", "WHY"), xs):
        add_empty(f"Slot_{name}", (x, -0.01, H - 0.08), parent=ob, size=0.05)   # string anchors
    return ob


# ---------- C12. CCTV camera CAM-03 ----------------------------------

def build_cctv_camera():
    """Wall mount at origin (wall behind = +Y), camera looks along -Y and
    tilts down a little. Pivot at the wall bracket."""
    b = Builder("CCTVCamera")
    b.box_c((0, 0.0, 0), (0.10, 0.02, 0.14), "LabelWhite")                  # wall plate
    b.box_c((0, -0.08, 0), (0.03, 0.16, 0.03), "LabelWhite")                # arm
    b.box(-0.055, 0.055, -0.36, -0.12, -0.06, 0.05, "LabelWhite")           # housing
    b.box(-0.07, 0.07, -0.38, -0.10, 0.05, 0.065, "LabelWhite")             # sun hood
    b.cylinder((0, -0.36, -0.005), 0.032, 0.012, "Glass", axis='Y', segments=16)   # lens
    b.box_c((0.04, -0.365, 0.035), (0.008, 0.004, 0.008), "RedSeal")        # rec LED
    ob = b.finish(bevel_width=0.003)
    add_empty("Lens", (0, -0.38, -0.005), parent=ob, size=0.05)
    return ob


# ---------- C13. Biohazard bin (holds the empty vial, E06) -----------

def build_biohazard_bin():
    b = Builder("BiohazardBin")
    b.cylinder((0, 0, 0), 0.17, 0.48, "BiohazardRed", segments=24, radius_top=0.18)
    b.cylinder((0, 0, 0.48), 0.19, 0.04, "BiohazardRed", segments=24)       # lid
    b.box_c((0, -0.20, 0.025), (0.16, 0.10, 0.03), "DarkPlastic")           # pedal
    b.box_c((0, -0.172, 0.28), (0.16, 0.006, 0.12), "LabelWhite")           # warning label
    ob = b.finish(bevel_width=0.004)
    add_empty("Spot_VialInside", (0, 0, 0.30), parent=ob, size=0.05)
    return ob


# ---------- C14. Keycard and Frost's lanyard (E16) --------------------

def build_keycard():
    b = Builder("Keycard")
    b.box_c((0, 0, 0.0004), (0.054, 0.0856, 0.0008), "LabelWhite")         # ISO card size
    b.box_c((0, 0.03, 0.0009), (0.054, 0.02, 0.0002), "LanyardBlue")        # colour stripe
    b.box_c((-0.012, -0.01, 0.0009), (0.022, 0.028, 0.0002), "Skin")       # photo patch
    return b.finish()


def build_lanyard():
    """Lanyard lying in a loose loop on a shelf, card attached at -Y."""
    b = Builder("Lanyard")
    s = 0.015
    b.box_c((0, 0.20, 0.001), (0.22, s, 0.002), "LanyardBlue")              # far side
    b.box_c((-0.11, 0.07, 0.001), (s, 0.26, 0.002), "LanyardBlue")          # left strap
    b.box_c((0.11, 0.07, 0.001), (s, 0.26, 0.002), "LanyardBlue")           # right strap
    b.box_c((-0.05, -0.06, 0.001), (0.12, s, 0.002), "LanyardBlue")
    b.box_c((0.05, -0.06, 0.001), (0.12, s, 0.002), "LanyardBlue")
    b.box_c((0, -0.075, 0.003), (0.012, 0.03, 0.006), "Aluminium")          # clip
    b.box_c((0, -0.135, 0.0006), (0.054, 0.0856, 0.0012), "LabelWhite")     # card
    b.box_c((0, -0.105, 0.0014), (0.054, 0.02, 0.0004), "LanyardBlue")
    return b.finish()


# ---------- C15. Hooded figure, EXACTLY 1.85 m (CCTV frame, E13) -----

HOODED_HEIGHT = 1.85


def build_hooded_dummy():
    """Standing, faces -Y (towards the camera). Top of hood = 1.85 m."""
    b = Builder("HoodedDummy")
    for side in (-1, 1):
        x = 0.10 * side
        b.box_c((x, -0.04, 0.04), (0.10, 0.27, 0.08), "DarkPlastic")        # shoe
        b.cylinder((x, 0, 0.08), 0.065, 0.92, "Trousers", segments=12)      # leg
        b.cylinder((0.25 * side, 0, 0.82), 0.05, 0.62, "Hoodie", segments=10)   # arm
        b.box_c((0.25 * side, 0, 0.78), (0.07, 0.06, 0.09), "Skin")         # hand
    b.box_c((0, 0, 0.95 + 0.30), (0.44, 0.26, 0.60), "Hoodie")             # torso
    b.cylinder((0, 0, 1.53), 0.07, 0.08, "Hoodie", segments=10)             # neck
    hood_r, hood_sz = 0.13, 1.05
    b.sphere((0, 0.01, HOODED_HEIGHT - hood_r * hood_sz), hood_r, "Hoodie",
             segments=16, rings=10, scale=(0.95, 1.0, hood_sz))              # hood
    b.box_c((0, -0.11, 1.66), (0.12, 0.04, 0.14), "DarkPlastic")            # face in shadow
    ob = b.finish(bevel_width=0.01)
    add_empty("Ref_HeadTop", (0, 0, HOODED_HEIGHT), parent=ob, size=0.1)
    add_empty("Ref_Feet", (0, 0, 0), parent=ob, size=0.1)
    return ob


# ---------- C16. Lab counter / tox bench -----------------------------

def build_tox_bench():
    """2.4 x 0.7 x 0.9 m counter, front faces -Y."""
    b = Builder("ToxBench")
    L, D, H = 2.4, 0.7, 0.90
    b.box(-L / 2, L / 2, -D / 2 + 0.05, D / 2, 0, 0.08, "DarkPlastic")      # kick base
    b.box(-L / 2, L / 2, -D / 2 + 0.03, D / 2, 0.08, H - 0.03, "CabinetWhite")  # cabinets
    for i in range(4):                                                      # doors + handles
        x0 = -L / 2 + i * (L / 4)
        b.box(x0 + 0.01, x0 + L / 4 - 0.01, -D / 2 + 0.02, -D / 2 + 0.03, 0.10, H - 0.06, "CabinetWhite")
        b.box_c((x0 + L / 4 - 0.06, -D / 2 + 0.01, H - 0.15), (0.02, 0.02, 0.12), "Aluminium")
    b.box(-L / 2, L / 2, -D / 2, D / 2, H - 0.03, H, "EpoxyBlack")          # epoxy top
    b.box(-L / 2, L / 2, D / 2 - 0.02, D / 2, H, H + 0.6, "Tile")           # splash back
    b.box(-L / 2, L / 2, D / 2 - 0.25, D / 2 - 0.02, H + 0.45, H + 0.47, "Aluminium")  # reagent shelf
    cols = ["Glass", "BiohazardRed", "Glass", "CrateYellow", "Glass", "LanyardBlue"]
    for i, m in enumerate(cols):                                            # reagent bottles
        b.cylinder((-1.0 + i * 0.13, D / 2 - 0.13, H + 0.47), 0.035, 0.14, m, segments=12)
        b.cylinder((-1.0 + i * 0.13, D / 2 - 0.13, H + 0.61), 0.015, 0.025, "DarkPlastic", segments=8)
    # benchtop centrifuge (Tier 2 mini-game uses it; static here)
    b.box_c((0.75, 0.05, H + 0.13), (0.40, 0.42, 0.26), "LabelWhite")
    b.cylinder((0.75, 0.05, H + 0.26), 0.15, 0.01, "Aluminium", segments=20)
    b.box_c((0.75, -0.17, H + 0.15), (0.16, 0.004, 0.06), "Screen")
    # test-tube rack
    b.box_c((-0.2, -0.05, H + 0.04), (0.30, 0.08, 0.08), "Aluminium")
    for i in range(6):
        b.cylinder((-0.325 + i * 0.05, -0.05, H + 0.01), 0.008, 0.11, "Glass", segments=8)
    ob = b.finish(bevel_width=0.004)
    add_empty("Spot_Centrifuge", (0.75, 0.05, H), parent=ob, size=0.05)
    add_empty("Spot_SampleTray", (-0.2, -0.05, H), parent=ob, size=0.05)
    return ob


# ---------- C17. Surgical lamp over the autopsy table ----------------

def build_surgical_lamp():
    """PIVOT AT THE TOP (ceiling mount, z = 0). Head is 1.1 m below.
    In Unity place it at y = 3.0 above the autopsy table."""
    b = Builder("SurgicalLamp")
    b.cylinder((0, 0, -0.05), 0.08, 0.05, "Aluminium", segments=16)         # ceiling mount
    b.cylinder((0, 0, -0.70), 0.025, 0.65, "Aluminium", segments=10)        # drop tube
    b.box_c((0.25, 0, -0.72), (0.50, 0.05, 0.05), "Aluminium")              # arm
    b.cylinder((0.50, 0, -1.10), 0.025, 0.38, "Aluminium", segments=10)     # yoke
    b.cylinder((0.50, 0, -1.18), 0.30, 0.10, "LabelWhite", segments=28,
               radius_top=0.22)                                              # head
    b.cylinder((0.50, 0, -1.185), 0.26, 0.006, "EmissiveTube", segments=28)  # light disc
    ob = b.finish(bevel_width=0.004)
    add_empty("Light_Surgical", (0.50, 0, -1.20), parent=ob, size=0.08)
    return ob


# ---------- C18. Intercom (lobby, Marsh's voice) ---------------------

def build_intercom():
    """Wall unit, back on the wall at origin, faces -Y. Bottom at z = 0;
    place it on the wall at about 1.3 m."""
    b = Builder("Intercom")
    b.box(-0.08, 0.08, -0.045, 0, 0, 0.26, "Aluminium")
    b.box(-0.06, 0.06, -0.047, -0.045, 0.12, 0.23, "DarkPlastic")           # speaker grille
    for i in range(5):
        b.box(-0.05, 0.05, -0.049, -0.047, 0.135 + i * 0.02, 0.140 + i * 0.02, "Aluminium")
    b.box_c((0, -0.048, 0.085), (0.08, 0.004, 0.03), "Screen")              # tiny display
    b.cylinder((0, -0.045, 0.04), 0.015, 0.012, "RedSeal", axis='Y', segments=12)  # talk button
    ob = b.finish(bevel_width=0.003)
    add_empty("Speaker", (0, -0.06, 0.18), parent=ob, size=0.05)
    return ob


# ---------- C19. Gloves box (gloves required for evidence) -----------

def build_gloves_box():
    b = Builder("GlovesBox")
    b.box_c((0, 0, 0.045), (0.24, 0.125, 0.09), "LabelWhite")
    b.box_c((0, 0, 0.0905), (0.10, 0.05, 0.002), "NitrileBlue")             # opening
    b.sphere((0.0, 0.0, 0.10), 0.03, "NitrileBlue", segments=10, rings=6,
             scale=(1.4, 0.8, 0.6))                                          # glove poking out
    b.box_c((0, -0.0635, 0.05), (0.16, 0.002, 0.04), "NitrileBlue")         # print on box
    return b.finish(bevel_width=0.002)


PROPS_BATCH_2 = [
    (build_door_frame,          "DoorFrame.fbx"),
    (build_door_leaf,           "DoorLeaf.fbx"),
    (build_security_desk,       "SecurityDesk.fbx"),
    (build_monitor,             "Monitor.fbx"),
    (build_office_chair,        "OfficeChair.fbx"),
    (build_lab_fridge,          "LabFridge.fbx"),
    (build_interrogation_table, "InterrogationTable.fbx"),
    (build_metal_chair,         "MetalChair.fbx"),
    (build_hanging_lamp,        "HangingLamp.fbx"),
    (build_evidence_board,      "EvidenceBoard.fbx"),
    (build_cctv_camera,         "CCTVCamera.fbx"),
    (build_biohazard_bin,       "BiohazardBin.fbx"),
    (build_keycard,             "Keycard.fbx"),
    (build_lanyard,             "Lanyard.fbx"),
    (build_hooded_dummy,        "HoodedDummy.fbx"),
    (build_tox_bench,           "ToxBench.fbx"),
    (build_surgical_lamp,       "SurgicalLamp.fbx"),
    (build_intercom,            "Intercom.fbx"),
    (build_gloves_box,          "GlovesBox.fbx"),
]


def layout_for_viewing(objs, y=-11.0, gap=0.6):
    """AFTER export: line props up south of the level so you can see them.
    (Only moves them in Blender; the FBX files keep pivot at origin.)"""
    x = 0.0
    for ob in objs:
        dims = ob.dimensions
        low = min(v[2] for v in ob.bound_box)      # hanging lamps start below 0
        ob.location = (x + dims.x / 2, y, -low)
        x += dims.x + gap


def build_and_export(batch, collection_name, exported, view_y):
    col = get_collection(collection_name)
    objs = []
    for fn, fbx in batch:
        ob = fn()
        for o in [ob] + list(ob.children_recursive):       # move into collection
            for c in o.users_collection:
                c.objects.unlink(o)
            col.objects.link(o)
        print(f"[DeadHour]   {ob.name}: {count_triangles(ob)} tris, "
              f"size {ob.dimensions.x:.3f} x {ob.dimensions.y:.3f} x "
              f"{ob.dimensions.z:.3f} m")
        if EXPORT:
            export_fbx([ob], fbx)
            exported.append(fbx)
        objs.append(ob)
    layout_for_viewing(objs, y=view_y)
    return objs


# =====================================================================
#  PART E  -  DRESSED SCENE  (all props placed in their rooms)
# =====================================================================
#  Makes linked copies (same mesh, new position) of the props and puts
#  them in the level. Exported as ONE file DeadHour_Dressed.fbx so
#  Rujman gets the finished lab in one drag. Each copy is a child
#  GameObject in Unity named P_<Prop>_<Room>, so scripts can go on it.
#  Also adds Blender-only point lights + 3 cameras for report renders.

# (copy name, source prop, (x, y, z), rotation about Z in degrees)
#  Facing rules of the props: their FRONT faces -Y.
#  rot  90 -> front faces +X,  rot -90 -> front faces -X,
#  rot 180 -> front faces +Y.
PLACEMENTS = [
    # ---- doors (frames keep the 1.20 x 2.10 opening; leaves open into rooms)
    ("P_DoorFrame_Lab2",      "DoorFrame", (5.0, 1.5, 0), 0),
    ("P_DoorLeaf_Lab2",       "DoorLeaf",  (4.41, 1.5, 0), 90),
    ("P_DoorFrame_Cold",      "DoorFrame", (13.0, 1.5, 0), 0),
    ("P_DoorLeaf_Cold",       "DoorLeaf",  (12.41, 1.5, 0), 90),
    ("P_DoorFrame_Security",  "DoorFrame", (4.0, -1.5, 0), 0),
    ("P_DoorLeaf_Security",   "DoorLeaf",  (4.59, -1.5, 0), -90),
    ("P_DoorFrame_Interrog",  "DoorFrame", (12.0, -1.5, 0), 0),
    ("P_DoorLeaf_Interrog",   "DoorLeaf",  (12.59, -1.5, 0), -90),
    ("P_DoorFrame_Back",      "DoorFrame", (22.0, 0.0, 0), 90),
    ("P_DoorLeaf_Back",       "DoorLeaf",  (22.0, -0.59, 0), 90),   # closed (CAM-03 door)

    # ---- corridor / lobby
    ("P_Intercom_Lobby",      "Intercom",     (0.10, 0.8, 1.30), 90),
    ("P_CCTV_CAM03",          "CCTVCamera",   (18.0, 0.0, 2.80), 90),  # looks straight at back door
    ("P_HoodedDummy_CCTV",    "HoodedDummy",  (21.2, 0.0, 0), -90),    # only for the CCTV frame render

    # ---- Lab 2 (autopsy + tox + fridge)
    ("P_AutopsyTable",        "AutopsyTable", (5.0, 4.8, 0), 0),
    ("P_SurgicalLamp",        "SurgicalLamp", (4.5, 4.8, 3.0), 0),
    ("P_Body_Autopsy",        "Body",         (5.0, 4.8, 0.90), 0),    # disable in Unity until body is moved
    ("P_BodySheet_Autopsy",   "BodySheet",    (5.0, 4.8, 0.90), 0),
    ("P_Syringe_Tray",        "Syringe",      (5.55, 4.9, 0.41), 0),
    ("P_ToxBench",            "ToxBench",     (2.2, 7.05, 0), 0),
    ("P_GlovesBox_Lab",       "GlovesBox",    (3.1, 6.95, 0.90), 0),
    ("P_EvidenceBag_Lab1",    "EvidenceBag",  (1.3, 6.9, 0.90), 10),
    ("P_EvidenceBag_Lab2",    "EvidenceBag",  (1.55, 6.85, 0.909), -5),
    ("P_LabFridge",           "LabFridge",    (9.45, 7.03, 0), 0),     # E07
    ("P_BiohazardBin",        "BiohazardBin", (8.8, 2.2, 0), 180),
    ("P_InsulinVial_Bin",     "InsulinVial",  (8.8, 2.2, 0.30), 0),    # E06

    # ---- Cold room (CRIME SCENE)
    ("P_Body_ColdRoom",       "Body",         (13.0, 5.0, 0), 90),     # heels towards the door (E02)
    ("P_ColdShelving_E1",     "ColdShelving", (15.63, 3.4, 0), -90),
    ("P_ColdShelving_E2",     "ColdShelving", (15.63, 5.2, 0), -90),
    ("P_ColdShelving_N",      "ColdShelving", (11.6, 7.15, 0), 0),
    ("P_SampleCrate_1",       "SampleCrate",  (10.6, 2.3, 0), 15),
    ("P_SampleCrate_2",       "SampleCrate",  (10.6, 2.3, 0.24), 5),
    ("P_GlovesBox_Cold",      "GlovesBox",    (11.4, 6.9, 0.615), 0),

    # ---- Security room (digital evidence)
    ("P_SecurityDesk",        "SecurityDesk", (4.0, -7.0, 0), 180),
    ("P_Monitor_A",           "Monitor",      (4.45, -7.12, 0.75), 180),  # cloud log + CCTV
    ("P_Monitor_B",           "Monitor",      (3.65, -7.12, 0.75), 180),  # local log + admin
    ("P_OfficeChair",         "OfficeChair",  (4.0, -6.25, 0), 0),
    ("P_Keycard_Desk",        "Keycard",      (4.9, -6.8, 0.75), 20),
    ("P_ArchiveShelf",        "ColdShelving", (0.35, -6.5, 0), 90),
    ("P_Lanyard_Frost",       "Lanyard",      (0.35, -6.5, 0.615), 90),   # E16 (middle gap of shelf 2)

    # ---- Interrogation room
    ("P_InterrogationTable",  "InterrogationTable", (12.0, -4.5, 0), 0),
    ("P_Chair_Suspect",       "MetalChair",   (12.0, -3.75, 0), 0),
    ("P_Chair_Player",        "MetalChair",   (12.0, -5.25, 0), 180),
    ("P_HangingLamp",         "HangingLamp",  (12.0, -4.5, 3.0), 0),
    ("P_EvidenceBoard",       "EvidenceBoard", (15.86, -4.5, 0.9), -90),
]

# Report cameras: (name, location, look-at point, lens mm)
REPORT_CAMERAS = [
    ("Cam_ColdRoom",  (10.6, 2.0, 1.7), (13.3, 5.2, 0.3), 20),
    ("Cam_Autopsy",   (7.6, 2.4, 1.8),  (5.0, 4.8, 0.9),  24),
    ("Cam_Corridor",  (1.0, 0.0, 1.65), (22.0, 0.0, 1.2), 24),
]


def copy_prop(src, new_name, loc, rot_deg, col):
    """Linked duplicate of a prop (shares the mesh) plus copies of its
    child empties (hotspots/markers keep their local position)."""
    ob = src.copy()                       # object copy, same mesh data
    ob.name = new_name
    ob.parent = None
    ob.location = loc
    ob.rotation_euler = (0, 0, math.radians(rot_deg))
    col.objects.link(ob)
    for ch in src.children:
        c = ch.copy()
        c.name = ch.name.split("_src")[0]   # clean name (Blender adds .001 if taken)
        c.parent = ob
        c.matrix_parent_inverse = Matrix.Identity(4)
        c.location = ch.location.copy()
        col.objects.link(c)
    return ob


def build_dressed_scene(level):
    col = get_collection("Dressed")
    # originals' child empties get a "_src" suffix so the copies can use
    # the clean names (Hot_Heels, Slot_WHO ...) - first copy wins.
    for coll_name in ("Props", "Props2"):
        c = bpy.data.collections.get(coll_name)
        if c:
            for o in c.objects:
                if o.type == 'EMPTY' and not o.name.endswith("_src"):
                    o.name = o.name + "_src"
    copies = []
    for new_name, src_name, loc, rot in PLACEMENTS:
        src = bpy.data.objects.get(src_name)
        if src is None:
            print(f"[DeadHour] !! {src_name} not built, skipped {new_name}")
            continue
        copies.append(copy_prop(src, new_name, loc, rot, col))
    print(f"[DeadHour] dressed scene: {len(copies)} props placed")
    return copies


def add_report_lights_and_cameras(level):
    """Blender-only (NOT exported): point lights at every Light_* marker and
    cameras for report screenshots. Unity gets its own lights."""
    col = get_collection("ReportRender")
    for e in level.children:
        if e.name.startswith("Light_"):
            ld = bpy.data.lights.new(e.name + "_L", 'POINT')
            ld.energy = 120 if "Corridor" in e.name else 180
            ld.color = (0.85, 0.92, 1.0)
            ld.shadow_soft_size = 0.3
            lo = bpy.data.objects.new(e.name + "_L", ld)
            lo.location = e.matrix_world.translation
            col.objects.link(lo)
    # warm interrogation bulb + cool surgical light
    for name, loc, col_rgb, energy in (("Bulb_Interrog", (12.0, -4.5, 2.0), (1.0, 0.8, 0.55), 80),
                                       ("Surgical_L", (5.0, 4.8, 1.75), (0.95, 0.97, 1.0), 120)):
        ld = bpy.data.lights.new(name, 'SPOT' if name == "Surgical_L" else 'POINT')
        ld.energy = energy
        ld.color = col_rgb
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        col.objects.link(lo)
    for name, loc, target, lens in REPORT_CAMERAS:
        cd = bpy.data.cameras.new(name)
        cd.lens = lens
        cd.clip_start = 0.05
        co = bpy.data.objects.new(name, cd)
        co.location = loc
        direction = Vector(target) - Vector(loc)
        co.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        col.objects.link(co)
    sc = bpy.context.scene
    sc.camera = bpy.data.objects.get("Cam_ColdRoom")
    world = sc.world or bpy.data.worlds.new("World")
    sc.world = world
    bg = world.node_tree.nodes.get("Background") if world.node_tree else None
    if bg:
        bg.inputs["Color"].default_value = (0.01, 0.012, 0.015, 1)
        bg.inputs["Strength"].default_value = 0.2
    sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
    print("[DeadHour] report lights + cameras added (Blender only)")


# =====================================================================
#  PART D  -  RUN BLOCK   (keep this at the very bottom)
# =====================================================================

BUILD_LEVEL = True
BUILD_PROPS_1 = True   # autopsy table, shelving, crate, vial, syringe, bag, body
BUILD_PROPS_2 = True   # doors, desk, monitor, fridge, interrogation, board, CCTV, ...
BUILD_DRESSED = True   # Part E: place props in rooms -> DeadHour_Dressed.fbx
EXPORT = True          # writes FBX files into blender\export\


def main():
    clear_scene()
    make_materials()

    exported = []
    level = None
    if BUILD_LEVEL:
        level = build_level()
        if EXPORT:
            export_fbx([level], "DeadHour_Level.fbx")
            exported.append("DeadHour_Level.fbx")

    if BUILD_PROPS_1:
        build_and_export(PROPS_BATCH_1, "Props", exported, view_y=-11.0)
    if BUILD_PROPS_2:
        build_and_export(PROPS_BATCH_2, "Props2", exported, view_y=-14.0)

    if BUILD_DRESSED and level and BUILD_PROPS_1 and BUILD_PROPS_2:
        copies = build_dressed_scene(level)
        if EXPORT:
            export_fbx([level] + copies, "DeadHour_Dressed.fbx")
            exported.append("DeadHour_Dressed.fbx")
        add_report_lights_and_cameras(level)

    # -- scene total
    total = sum(count_triangles(o) for o in bpy.context.scene.objects)
    print(f"[DeadHour] SCENE TOTAL: {total} triangles (budget 400,000)")

    if bpy.data.filepath:
        bpy.ops.wm.save_mainfile()
        print("[DeadHour] saved", bpy.data.filepath)
    else:
        print("[DeadHour] !! Save the file as dead_hour.blend first, then re-run.")
    print(f"[DeadHour] DONE. Exported {len(exported)} files:", exported or "nothing")


main()
