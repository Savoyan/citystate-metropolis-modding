# Making models in Blender for Citystate Metropolis

The game imports **FBX files exported from Blender with the default export settings** (File > Export > FBX (.fbx), change nothing). No Unity, no special exporter, no "Apply Transform".

## How a Blender model maps to the game

| Blender | Game |
|---|---|
| Front view (looking along +Y): the side facing **-Y** | The model's front, facing the game's forward (+Z) |
| **+Z** up | Up |
| **+X** (right in Front view) | Still on the right when you face the model's front in the game (the game's -X): nothing is mirrored |
| 1 Blender unit with the default scene units (metric, scale 1) | 1 metre |
| The **world origin** (0, 0, 0) | The model's pivot (where it is placed), for a file that holds one model |
| A block object's **own origin** | That block's pivot, for a building file that holds every block ([below](#building-blocks-in-one-file)) |

Exactly: game (x, y, z) = Blender (-x, z, -y), in metres. Other unit settings (centimetres, unit scale) are converted automatically.

## What the importer does for you

- **Every mesh object in the file is merged** into one model, each with its location, rotation and scale applied, around the **world origin**: what you see in the viewport is what the game gets, measured from (0, 0, 0). An object's own origin doesn't matter, its place does: a model moved 2 m to the right in Blender stands 2 m to the right of its pivot in the game. No need to apply transforms or join objects. Linked duplicates and collection instances count. Delete what you don't want exported (the default Cube, an imported template), or export the selection only (Limit to > Selected Objects).
- Building styles are the exception: one file can hold every block, each read around its own origin ([below](#building-blocks-in-one-file)).
- **Quads and n-gons are triangulated** like Blender does (a non-planar quad folds along the same diagonal), concave ones and n-gons with holes included. Loose edges are skipped.
- **Normals**: your smooth/flat shading and custom normals are kept. Tangents are computed, mirrored UVs (a Mirror modifier) included.
- **Identical vertices are merged** (welded), so the game draws as few vertices as possible.
- **Materials are ignored**: what matters is the UV map. Each content type says which texture your UVs point into.
- **Empties** (Add > Empty) are read as anchor points where a content type uses them (building prop anchors), also inside collection instances. An empty's front is its -Y axis, like a model.

## Requirements

- A **UV map** on every mesh (UV > Unwrap, or your own mapping). Without one the mesh still imports, every face on one spot of the texture, and the report names the object (glass panes need none). With several, the game uses the **first** in Object Data > UV Maps (not the active one): the report warns.
- **Binary FBX** (Blender always writes it). Text FBX files from other programs are refused.
- At most 1,000,000 vertices after welding. Keep content light: the game draws thousands of copies.

## Templates: start from the game's own models

Every content type has **Export template** in the creator (or `-modtemplate` on the command line). It writes the vanilla model(s) as OBJ, the textures as PNG and a `contract.json` with the measurements, into `Source/Templates/` of your mod. Import an OBJ with File > Import > Wavefront (.obj) and the **default settings**: it shows **textured** (its `template.mtl` points at the colour map next to it) and exactly as in the game (front -Y, Z up, its pivot on the world origin), as one connected mesh you can edit. Model over it (or edit it), then export FBX with the defaults: it comes back in the same place with the same vertex count.

## How building blocks fit together

The game builds every building from blocks on a **6 m grid**: one block per grid cell and per row. Each cell gets a **shape** from the sides it has open to the street (no neighbour there), and the game turns the block in 90° steps so its facades face out. You model each shape once, in the orientation below, centred on the origin:

![The five block shapes, top view](images/block-shapes.svg)

On a footprint, the game gives every cell the shape that matches its open sides:

![How the game picks shapes on a footprint](images/block-footprint.svg)

Then it stacks the rows: a ground row, upper rows (repeated for taller buildings) and a roof row. Each row uses the same shape per cell, taken from the sub-set the family uses for that row (which sub-set is which row: [Content.md](Content.md#building-style-building) and the slot labels of `contract.json`):

![The rows stacked](images/block-stack.svg)

What this means for your model:
- **Walls meet at the cell edges** (±3 m from the origin): a facade may stand out past the edge (cornices, balconies), but the side where a block joins its neighbour must line up with the next block's, shape after shape, row after row.
- **Every sub-set keeps the same outline per shape**, so a ground block sits under any upper block of the same shape.
- **Row height is fixed per family** (6 m for mid-rises): wall blocks are that tall, roofs can be any height.
- **What stands behind the cell edge runs past the joints**: a plinth or a cornice set back from the edge must continue past the block's sides by its setback, or the inner corners of a footprint show a hole.
- **Faces laid over another one** (a window or trim picture on a wall) stand off it so they don't flicker: about 5 mm on the near version (more shows a gap), 1 cm on the far version (LOD1). On far versions such picture quads are the cheapest way to show windows and doors: prefer them to cutting the wall.
- **Don't model below the origin inside the cell**: the game puts a foundation under every ground block's 6 m cell (it reaches down on slopes). Parts that step outside the cell (porch steps, a patio) get none: take them about 1 m below the origin, or they hang in the air on a slope.
- The whole-building **Preview** in the creator builds your blocks with the game's own code: pick a layout (a corner, inner roofs, a one-cell wing, a tall building with setbacks), the floors, the far versions or open doors, turn it and Shuffle for other designs. `-modpreview` writes the same pictures from the command line. Check the joins there before building.

### How the game assembles a building

The rows, from the ground up:
- **Ground row** (row 0), then **upper rows**, then a **roof row** whose blocks stand on top of the last wall row (a roof block's origin is the top of the walls below it). Inner cells (shape O) have no walls, only a roof.
- **Row height** depends on the family: mid-rise homes, offices, industry and most services 6 m (2 floors); high-rise homes 12 m (4 floors, MC from 20 floors, UC from 24); shops 5 m (1 floor); schools 3.5 m (1 floor); bus depots 6 m (1 floor).
- **One design per row and building**, picked among the family's sub-sets (roles: [Content.md](Content.md#building-style-building)). A home over 2 floors may use a second upper design on every other row, or on one row in the middle. Homes and shops over 4 floors take sub-set 4 or 5 for their top wall row.
- **Houses** have one row: every block carries its own roof, every cell picks one of sub-sets 0-3 at random (so any two designs meet at a shared edge), and inner cells (O) are built too. One street-facing block is the front door: sub-set 4 or 5 at random for an I or U facing the street, and for an L corner 4 or 5 depending on which of its two facades faces the street, as in the template's own entrance blocks.
- **Services** have one ground design, one upper design and one roof (sub-sets 0, 1, 3); one street-facing ground block is the entrance (sub-set 2: an I or U facing the street, or an L corner turned like the template's).

Tall buildings **step back**: a podium on the whole footprint, a middle section on a smaller one, a top section smaller still (homes from 16 and 40 floors, offices from 16 and 30, shops from 4 and 6, services from 3 and 8; industry, gas stations, landfills and water pumps never step back). Each section gives its cells their own shape, so a cell can be an I in the podium and an L above. Roof blocks then cap each lower section, and where the section above changes the cell's shape they also stand under its walls, on the same cell, inner (O) roofs included: keep roofs low at the cell edges and their raised parts away from the cell's sides, so nothing pokes through or out of the walls above. A cell that keeps its shape gets no roof under the section above, and intermediate roofs get no props (shop signs excepted).

Special cases:
- A cell with no neighbour at its level is never built: it drops to the section below (on the ground row, it becomes garden).
- Buildings with underground parking get the game's ramp block on one street-facing ground cell. With your own maps it keeps the family's first style's atlas.
- Industry and utility walls may reach over the cell edge: the game keeps a walkway around them free of trees. A landfill is blocks on every cell of its lot.

## Building blocks in one file

A building style has up to 34 blocks, each with a far version (LOD1). You don't need 68 files:

1. **Export template**, then File > Import > glTF 2.0 (.glb) with the **default settings**: the `.glb` in `Source/Templates/building/<template>/`. Every block comes in textured, as an object named after its slot (`s0_U`, its far version `s0_U_LOD1`), spread on a grid: sub-sets along Y, shapes U, L, H, I, O along X, far versions on the right. The template's prop anchors come in as empties named `SG_<type>_<size>`, parented to their block. (The glTF import gives these empties quaternion rotations: in the N panel, switch the rotation mode to XYZ Euler to read their Z angle.)
2. **Model over each block object** and keep its name and its origin: the origin is where the block joins its neighbours on the game's 6 m grid. Edit its mesh, join your parts into it (select the parts, then the block last, Ctrl+J), or parent them to it (Ctrl+P > Object). The far versions the same way, with far fewer faces.
3. **Prop anchors**: keep, move or delete the template's; add your own (Add > Empty) named `SG_<type>_<size>` and parent them to their block (Ctrl+P > Object, Keep Transform). Types and sizes: [Content.md](Content.md#building-style-building).
4. **Glass and doors** (optional): window panes as mesh objects named `<slot>_Glass` and opening doors as `<slot>_Door`, each parented to its block (Ctrl+P > Object, Keep Transform). A door's origin is its hinge, at floor level. The rules: [Content.md](Content.md#building-style-building).
5. File > Export > FBX with the default settings: **one file**, any name (`Blocks.fbx`), into the mod's Source folder. Build.

How the importer reads such a file: each mesh object named after a slot (`s0_U`, `s0_U_LOD1`) or a template block (`G0U`, `G0U_LOD1`) is that slot's model, **in its own space**: its origin is the block's pivot wherever the object sits in the file, its rotation and scale apply as Blender shows them. Mesh objects parented to it are part of it (unless the item uses them for another slot, like a far version parented to its block, or their name ends in `Glass` or `Door`: the block's window panes and opening doors); `SG_` empties parented to it, or to its parts, are its anchors. Objects with other names (the default Cube, a reference you imported) belong to no block and are ignored, and so are `SG_` empties that are not parented to a block.

One block per file still works: import the slot's OBJ (it sits on the world origin), model over it, export `s0_U.fbx` (`s0_U_LOD1.fbx`); every mesh object of such a file is merged around the world origin.

## The importer's report

Every import reports what it found: objects merged, triangles and vertices, n-gons triangulated, size in metres, whether the origin sits at the bottom, materials seen and empties. Read it after each Build: a model 100 times too large or lying on its side shows up there.
