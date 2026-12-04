# Blender recipes for building styles

Python for Blender 4.x (`bpy`). Paste into Blender's Scripting tab, or run headless:
`blender -b MyStyle.blend --python my_script.py` (save with `bpy.ops.wm.save_mainfile()` at the end if the script changes the file).

Conventions used here: one Blender object per block, named after its slot (`s0_I`, far version `s0_I_LOD1`); anchors are empties named `SG_<type>_<space>`. How blocks and their empties are laid out for export is in `Docs/Blender.md`.

## Start clean and import the template

```python
import bpy, glob, os

TEMPLATE = r"C:\path\to\Mods\My Style\Source\Templates\building\<family> <template>"
bpy.ops.wm.read_factory_settings(use_empty=True)          # no default cube, camera or light
templates = bpy.data.collections.new("Templates")
bpy.context.scene.collection.children.link(templates)
for path in sorted(glob.glob(os.path.join(TEMPLATE, "*.obj"))):
    bpy.ops.wm.obj_import(filepath=path)                  # default settings: shows as in the game
    for o in bpy.context.selected_objects:
        o.name = "TPL_" + os.path.splitext(os.path.basename(path))[0]
        for c in o.users_collection: c.objects.unlink(o)
        templates.objects.link(o)
templates.hide_render = True                              # reference only: keep it out of every export (Limit to > Selected Objects)
```

## Triangles against the template and the LOD1 budget

```python
import bpy, json, os

contract = json.load(open(os.path.join(TEMPLATE, "contract.json")))
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
total0 = total1 = vanilla = 0
for slot in contract["slots"]:
    if slot["aliasOf"]: continue
    lod0, lod1 = bpy.data.objects.get(slot["id"]), bpy.data.objects.get(slot["id"] + "_LOD1")
    t0 = tris(lod0) if lod0 else 0
    t1 = tris(lod1) if lod1 else 0
    total0 += t0; total1 += t1; vanilla += slot["triangles"]
    print(f'{slot["id"]:8} {slot["label"]:28} LOD0 {t0:6} (template {slot["triangles"]:5})  LOD1 {t1:5} ({100 * t1 / max(t0, 1):.0f}%)')
print(f"style: LOD0 {total0} = {total0 / max(vanilla, 1):.1f}x the template, LOD1 {total1} = {100 * total1 / max(total0, 1):.1f}% of LOD0")
```

## LOD1 faces that cross a texture repeat

The game's test on the template atlas (5% tolerance after a whole-tile shift), per face:

```python
import bpy, math

def crossing_faces(o):
    uv = o.data.uv_layers[0].data                          # the FIRST UV map is the one the game uses
    bad = []
    for p in o.data.polygons:
        for axis in (0, 1):
            values = [uv[i].uv[axis] for i in p.loop_indices]
            if math.ceil(max(values) - 1.05) > math.floor(min(values) + 0.05):
                bad.append(p.index); break
    return bad

for o in bpy.data.objects:
    if o.type == 'MESH' and o.name.endswith("_LOD1"):
        bad = crossing_faces(o)
        if bad: print(o.name, len(bad), "faces cross a tile, e.g.", bad[:10])
```

## Texel density of an atlas (metres per UV unit)

Measure it on a template block before mapping your own faces at the same density:

```python
import bpy, bmesh, math

def metres_per_uv(o):
    bm = bmesh.new(); bm.from_mesh(o.data)
    uv = bm.loops.layers.uv[0]
    area3d = areauv = 0.0
    for f in bm.faces:
        if f.calc_area() < 0.25: continue                  # big faces only: trims are often scaled
        a = [l[uv].uv for l in f.loops]
        areauv += abs(sum(a[i].x * a[i - 1].y - a[i - 1].x * a[i].y for i in range(len(a)))) / 2
        area3d += f.calc_area()
    bm.free()
    return math.sqrt(area3d / areauv) if areauv else 0

print(metres_per_uv(bpy.data.objects["TPL_s2_I"]))
```

## A prop anchor

```python
import bpy, math

def anchor(block, kind, space, location, rotation_z_degrees):
    """kind: Balcony, Facade, Roof, Flora, Smoke or BrandSign. The prop faces the empty's -Y:
    Z 0 = faces -Y, 90 = +X, 180 = +Y, 270 = -X."""
    e = bpy.data.objects.new(f"SG_{kind}_{space}", None)
    e.empty_display_type = 'SINGLE_ARROW'
    e.empty_display_size = 0.5
    e.location = location
    e.rotation_euler = (0, 0, math.radians(rotation_z_degrees))
    for c in block.users_collection: c.objects.link(e)
    return e

block = bpy.data.objects["s2_I"]                           # wall facing -X at rotation 0
anchor(block, "Facade", 1, (-3.01, 1.5, 3.4), 270)         # AC unit 1 cm off the wall
```

Attach the empty to its block the way Docs/Blender.md asks (for example as a child, `e.parent = block`, when its location is in the block's own space).

## Test buildings from your blocks

The game's own assembly is in the creator's Preview and in `-modpreview` (AGENTS.md): after a build, check those pictures; the recipe below is for quick looks inside Blender.

Places linked copies of your blocks as the game does: shape from the open sides of each tile, turned in 90 degree steps. `BASE` is each shape's open sides at rotation 0 as the template OBJs show them (W = -X, S = -Y, E = +X, N = +Y): check one template block and fix the table if it differs. The game's rotation k turns a block -90 k degrees about Blender Z (clockwise seen from above); `k` here is the same number, so the game's street door block is an I or U at rotation 2, or an L at rotation 2 (sub-set 4) or 3 (sub-set 5).

```python
import bpy, math

BASE = {"I": {"W"}, "L": {"W", "S"}, "H": {"W", "E"}, "U": {"W", "S", "N"}}
TURN = {"W": "N", "N": "E", "E": "S", "S": "W"}            # the game's rotation step: -90 degrees about Z

def shape_of(cells, i, j):
    open_sides = {s for s, (di, dj) in {"N": (0, 1), "E": (1, 0), "S": (0, -1), "W": (-1, 0)}.items() if (i + di, j + dj) not in cells}
    if not open_sides: return "O", 0
    for shape, sides in BASE.items():
        for k in range(4):
            if sides == open_sides: return shape, k
            sides = {TURN[s] for s in sides}
    return None, 0                                         # a lone tile: the game never builds it

def place(name, x, y, z, k, collection, lod1=False):
    src = bpy.data.objects.get(name + ("_LOD1" if lod1 else ""))
    if src is None: print("missing", name); return
    o = src.copy()                                         # linked copy: edits to the block show everywhere
    o.location = (x, y, z); o.rotation_euler = (0, 0, -k * math.pi / 2)
    collection.objects.link(o)
    for child in src.children:                             # anchors parented to the block
        c = child.copy(); c.parent = o; collection.objects.link(c)

def building(name, cells, rows, height, origin=(0, 0), level=0, lod1=False):
    """cells: set of (i, j) tiles; rows: sub-sets from the ground up, the last one a roof row."""
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    for r, sub in enumerate(rows):
        roof = r == len(rows) - 1
        for i, j in cells:
            shape, k = shape_of(cells, i, j)
            if shape is None or (shape == "O" and not roof): continue
            place(f"s{sub}_{shape}", origin[0] + 6 * i, origin[1] + 6 * j, (level + r) * height, k, col, lod1)

H = 6                                                      # the family's block height
L_SHAPE = {(0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (0, 2), (1, 2)}
COURT = {(i, j) for i in range(4) for j in range(4)} - {(1, 1), (2, 1)}
STAIRS = {(0, 0), (1, 0), (1, 1), (2, 1), (2, 2), (3, 2)}
building("Test L", L_SHAPE, [0, 2, 3, 6], H, origin=(0, 0))
building("Test court", COURT, [1, 4, 5, 7], H, origin=(40, 0))
building("Test stairs", STAIRS, [0, 3, 6], H, origin=(80, 0))

# Podium: base row on the wide footprint, its roof on every base tile except inner (O) tiles under the tower,
# the tower's rows from the second row up. The roof under the tower must not show inside the tower's first row.
BASE_CELLS = {(i, j) for i in range(5) for j in range(4)}
TOWER = {(i, j) for i in range(1, 4) for j in range(1, 3)}
col = bpy.data.collections.new("Test podium"); bpy.context.scene.collection.children.link(col)
for i, j in BASE_CELLS:
    shape, k = shape_of(BASE_CELLS, i, j)
    if shape != "O":
        place(f"s0_{shape}", 120 + 6 * i, 6 * j, 0, k, col)
    if not ((i, j) in TOWER and shape == "O"):
        place(f"s6_{shape}", 120 + 6 * i, 6 * j, H, k, col)
building("Test podium", TOWER, [2, 3, 7], H, origin=(120, 0), level=1)
```

Render or look at the test buildings with two clearly different wall and accent colours, and from about 560 m with the LOD1 copies (`lod1=True`) next to the LOD0 ones.

## Export one block per file

```python
import bpy, os, re

SOURCE = r"C:\path\to\Mods\My Style\Source"
SLOT = re.compile(r"s\d_[ULHIO](_LOD1)?")                 # the blocks themselves, not the test-building copies (s0_I.001)
for block in [o for o in bpy.data.objects if o.type == 'MESH' and SLOT.fullmatch(o.name)]:
    bpy.ops.object.select_all(action='DESELECT')
    block.select_set(True)
    for child in block.children: child.select_set(True)    # its SG_ anchors
    saved = block.location.copy(); block.location = (0, 0, 0)   # the world origin is the block's origin in the game
    bpy.ops.export_scene.fbx(filepath=os.path.join(SOURCE, block.name + ".fbx"), use_selection=True)
    block.location = saved
```

When Docs/Blender.md accepts one FBX holding every block, export the blocks (and their anchors) as it describes instead.
