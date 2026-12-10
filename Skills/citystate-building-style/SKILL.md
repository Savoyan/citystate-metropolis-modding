---
name: citystate-building-style
description: Use when making, fixing or reviewing a building style mod for Citystate Metropolis in Blender - the blocks (U, L, H, I, O shapes on the 6 m grid) that replace a vanilla template style of an existing family, their LOD1 far versions, UVs on the template atlas or custom maps, prop anchor empties (SG_<type>_<space>), the export for the game's mod creator, and the art direction that makes a style fit the game.
---

# Building styles for Citystate Metropolis, in Blender

A building style mod gives an existing family (homes, shops, offices, industry or a service) one more style. The game's generator builds every building from **blocks**: one 6 x 6 m tile of one storey row each. Your style supplies one block per **slot** of a vanilla **template style**, plus an optional far version (LOD1) per block, and the generator assembles them like any vanilla style. Nobody needs Unity.

The modding docs are the reference and win over this skill wherever they differ: `Docs/Content.md` (section "Building style": keys, slots, anchors, budgets), `Docs/Blender.md` (axes, units, export, templates), `AGENTS.md` (item files, command line, build report). Read them first. Blender Python helpers for the steps below: [blender-recipes.md](blender-recipes.md).

## Workflow

1. Write the item file `Source/<Style>.json` with `category` `building`, the `family` and the `template` style (or use Mods > Create > Add in the game).
2. Run Export template (or `-modtemplate`). It writes the template's blocks (`<slot>.obj`, `<slot>_LOD1.obj`), its maps (`albedo.png`, `normal.png`, `mask.png`, `tint.png`) and `contract.json` (every slot's label, bounds, triangle counts and the template's anchors, in Blender values) under `Source/Templates/building/`. Read contract.json and look at the maps before designing anything.
3. Design ONE sub-set (one row: its I, L, H and U blocks, plus O for a roof row), assemble test buildings from it, and only then do the other rows.
4. Model every LOD0 block and review the whole style in test buildings. Then LOD1. Then the prop anchors.
5. Export, `-modbuild`, read the report's `details` line by line (they are the review), fix, repeat. Preview shows a small building of your blocks; Save and Reload City shows the style in its share of new buildings.

## How the game assembles a building

**Grid and origin.** A building is a grid of 6 m tiles. A block's origin is its tile's centre at the block's floor level: in Blender the footprint spans X and Y from -3 to +3 and the block stands on Z = 0, the world origin. Blocks are placed by their origin and turned by multiples of 90 degrees about Z; they are never stretched.

**Heights.** One block = one row:

| Family | Block height |
|---|---|
| Homes, offices, industry: mid-rise families | 6 m (two 3 m storeys) |
| Homes, offices: high-rise families | 12 m (four 3 m storeys) |
| Shops (BR, AR) | 5 m (one storey) |
| Services | 6 m; schools (EDU) 3.5 m |

The template's bounds in contract.json give the exact wall height. Roof blocks start at Z = 0 and may be any height.

**Shapes.** A tile's shape comes from which of its four sides face open air:

| Shape | Exposed sides | At rotation 0 in Blender (check one template OBJ) |
|---|---|---|
| I | one | wall facing -X |
| L | two adjacent (an outside corner) | walls facing -X and -Y |
| H | two opposite (a wing one tile wide) | walls facing -X and +X |
| U | three (the end of a wing one tile wide) | walls facing -X, -Y and +Y |
| O | none (inside the building) | roof rows only: wall rows have no O block (houses build their O blocks: a roof over an inner cell) |

Every block must work on any side of a building, next to the other shapes of its row. Which shapes show most depends on the family: apartment wings are at least 2 tiles wide (I and L dominate, H and U appear in narrow wings); shops are at least 3 tiles deep and industry wings at least 4 (I, L and O roofs dominate, H and U are rare). Spend effort where the shapes repeat.

**Sub-sets (rows).** A template has up to 8 sub-sets (0-7). Slot ids are `s<sub-set>_<shape>` (`s0_U` ... `s7_O`). The game picks one sub-set per whole floor row of a lot, so a design runs all round the building at that height. Which sub-sets serve which rows depends on the family:

| Family | Ground row | Upper rows | Roof |
|---|---|---|---|
| Apartments (LC, MC, UC) and offices (BO, AO) | 0-1 | 2-5; apartments over 4 floors also use 4-5 for the row under the roof | 6-7 |
| Shops (BR, AR) and industry (BI, AI) | 0-3 (four ground designs) | 4-5 | 6-7 |
| Houses | 0-3, picked per block; 4-5 are entrance blocks | none | none: every block carries its own roof |
| Services | 0; 2 is the entrance block | 1 | 3 |

contract.json labels each slot with the template's field name (Ground0, Middle0...); the table says how the game uses it. A building may also use a second upper design for one middle row or every other row, so any upper row must stack on any ground or upper row, and any roof on any row. Slots marked `aliasOf` reuse another slot's block: nothing to model.

**Podiums, setbacks, roofs under towers.** Tall buildings may stand on a podium and end in a setback: high-rise apartments get a podium from 16 floors and a setback from 40, shops a podium from 4 floors and a setback from 6. Roof blocks are then placed on the podium tiles **also under the tower**, inside its first row (except inner O tiles of the podium). See Roofs.

**Far versions.** The game switches a whole building between LOD0 and LOD1 about 560-1040 m from the camera, so LOD1 blocks only ever stack with LOD1 blocks.

## Seams: the contract between blocks

- Each shape has ONE outline at the stacking planes, identical in every sub-set: upper rows at their bottom and top, ground rows at their top, roofs at their bottom. Build it from one shared outline per shape (a function or a reference curve) so it holds by construction. A ground row may leave the outline below its top (a corner cut back for a door).
- A slot left empty keeps the template's block, so your blocks must then match the template's outline where they meet it. Replace every slot of the style and you are free to define your own outline (chamfered or round corners on L and U, for example).
- Facade planes sit exactly on the outline. Nothing crosses a tile edge shared with another building tile. Relief (balconies, cornices, canopies) may leave the tile on exposed sides only, up to about 1.8 m (industry and utilities keep free ground round their buildings and may reach farther).
- Walls are single-sided: the game culls back faces. Model no inside faces. Close the open ends of hollow trims (cornice and quoin ends) or they show as holes.
- Never move a face a few centimetres off its plane to stop a flicker: it opens a visible slit.
- Profiles that meet across blocks (cornices, gutters, pipes) get no flat horizontal face (a 1 cm fall is enough), so two runs meeting in a corner crease instead of flickering.

## Concave corners

Where the outline turns inward, two blocks' walls meet at 90 degrees and anything projecting from both collides (balconies or terraces crossing into "little cubes").

- Walk along the outline with the outside on your right (anticlockwise round the building in Blender's Top view). Each wall STARTS at one joint and ENDS at the other; at a concave corner the arriving wall ends and the leaving wall starts. Example: an I block at rotation 0 (wall facing -X) starts at Y = +3 and ends at Y = -3.
- A projection may reach the joint where its wall starts, but stops at least (the deepest projection it can meet + 0.1 m) before the joint where its wall ends. Or stagger by storey: the lower storey clear of the end joint, the upper one clear of the start joint. Put deep parts (balconies, porches) on the start-side bay of a wall.
- Projections up to about 0.6 m deep that start at least their own depth away from the joint are safe without either rule.
- Fronts that taper to nothing at their ends (bow or lens shaped balconies leaving the wall at 45 degrees or less) never cross.
- Roof solids (parapets, mansards) may continue past both joints as a slightly thinner capped copy (2 cm inside the main solid, the two copies of different thickness so they don't flicker where they cross): hidden in the neighbour on straight walls, they close concave corners like a valley. This is the one exception to the tile-edge rule.
- Test: assemble L, courtyard, staircase, podium and setback footprints from your blocks (recipe in blender-recipes.md) and look into every concave corner, LOD0 and LOD1.

## Roofs

- Roofs are what the city camera sees most, and a roof is drawn once per building: they may carry the most geometry.
- Landmarks (domes, pylons, lanterns, spires, raised false fronts, pergolas) only on U blocks: repeated on every L or I they read as battlements or rows of chimneys.
- Inner (O) roof tiles repeat across the whole roof: give them detail that joins from tile to tile (and still joins when the surrounding tiles turn). Keep at least one O roof bare (a deck with one `SG_Roof_6` anchor) so the game's big roof props fit.
- Roofs under towers (only where the tower changes a cell's shape) sit inside the tower's first row on the sides that continue up: anything on the outline there shows through its windows or flickers against its walls. Keep parts on the outline low (under about 1 m) with their outer faces leaning 1-2 cm inward; start taller parapets, rails and rooftop rooms inside the outline, farther in than the deepest recess of your upper rows. The game drops the props of roofs under a tower.
- Inner (O) roofs also stand under a tower cell whose shape changes (an inner podium cell under the tower's side or corner): they close what round or chamfered corners and recesses leave open, but their raised parts (skylights, rooftop rooms) show at the tower's foot. Keep an O roof's raised parts in the middle of the cell, away from its sides.
- A raised deck only inside its parapet or mansard, with the kerb higher than the deck. A mansard round a deep sunken roof looks hollow from above: raise the deck to about 0.5 m under the mansard's top.
- Roof guardrails are seen from both sides: model both sides. Balcony rails may stay single-sided (outer faces).

## Modelling rules

- **Windows**: one quad per pane or window, with a frame on every joint and on every vertical element (pier, rib, mullion). Never stretch one window picture across a wall: its frames will not meet the piers. Window bottoms on neighbouring facets line up. Near a corner, check the window against both ends of the wall.
- **Balconies and handrails** end on a joint, a mullion or a pier, never in the middle of a window. Balconies may be big (the game's richer sets reach 2.4 m out); fewer, bigger balconies look better than many small ones.
- **Glass guards** need a metal shoe, stanchions about every metre and a handrail; panels join only at corners and on the mullions behind. A bare pane of the glass picture looks wrong. Metal bar railings are a good alternative.
- **Planters** are hollow (rim, inner walls, soil about 0.25 m below the rim): plants do not always spawn. Flower pots, small planters, stone cubes, AC units, roof vents and stacks, and furniture are props: give them anchors (`SG_Roof_0` for vents) instead of modelling them.
- **Doors**: nothing in front of a door (no post or pillar in the way). No garage doors on residential blocks. No balcony with a balustrade on the ground floor.
- **Real glass and opening doors** (optional, for styles with interiors): window holes in the block plus pane objects named `<slot>_Glass` (the game's transparent glass, no UVs needed), and a closed door object `<slot>_Door` on the street door block with its origin on the hinge at floor level, opening 90 degrees counter-clockwise seen from above. Both are parented to their block, LOD0 only: paint them on LOD1. Docs/Content.md (Building style) has the rules.
- **Supports** (knee braces, posts) never land on a window; every part visibly attaches, nothing floats.
- Louvre blades slope down and out (the camera looks down at them).
- Parts of a ground row that stand outside the walls (steps, plinths) may reach about 0.3 m below Z = 0 to meet uneven ground.
- Drop faces nobody sees: buried faces, backs against walls, undersides of rails. Keep a single quad under canopies and soffits seen from the street.

## UVs and textures

With `keepMaterial` (the default) your UVs point into the template's atlas: cheapest to draw, and LOD1 works with it. With your own maps you supply albedo, normal, mask and tint (Content.md).

- **Read the atlas first.** The tint mask (`tint.png`) decides how the city colours each region: R = accent colour, G = roof colour, B = wall colour, black = untinted (usually the window sheet). Vanilla atlases are mostly four quadrants: a wall material, an accent material, a floor and roof material, and a window sheet.
- **Own maps**: keep a strip of plain painted board and a strip of plain frame colour for trims. A seamless cell repeats only if the UVs cover its exact pixel rectangle: any inset breaks the repeat.
- **Scale**: vanilla building atlases map about 12.1 m per UV unit (a quadrant is about 6 m of wall); window sheets hold one 3 m storey per row. Measure on the template (a face's size in metres against its UV size) and keep that texel density. Planar mapping from block coordinates keeps walls continuous across faces and blocks.
- **The floor and roof material is for roof decks, terraces and balcony floors only**, never on walls: use the accent material for trim.
- **Texture borders on quad borders**: weathered edges, frame edges, rust lips and joints in the picture land on geometry edges. A crop from the middle of a band makes the join look fake. Metal panels and fins show the band between its seams; a seam across the middle of a panel or fin is a defect.
- **Never squeeze**: scale a picture uniformly; never change its aspect ratio more than about 2x nor enlarge a crop more than 2x. A window picture may be stretched up to 2x in height for a double-height window; its width then stays 1:1.
- Plain glass is mapped at one scale in both directions (the part of the pane picture with the face's own proportions).
- No identical stain at the same height on two faces of one bar, pipe or post: shift the crop per face.
- Render previews with two clearly different wall and accent colours: the game tints them differently (often a darker trim), so every accent-coloured part reads as a loud stroke. Relief, not colour, carries the design.

## LOD1

Budget: at most about 10% of the LOD0 triangles. Build it by hand from the same design: automatic decimation gives shards, and UVs that cross texture tiles.

- Keep what reads at 20-40 px (a block seen from 560 m): wall planes and the outline, colour zones, the window rhythm (one quad per storey window so the storeys still read), balcony slab tops and railings as single quads, glazed boxes, roof outlines (parapet caps, cornice fronts).
- Drop bands, quoins, frame depth, reveals, doors, slab edges and small parts; columns become 3- or 4-sided prisms; round corners take 2 facets per quarter.
- Cheats: one quad per wall plane with window, door and colour-zone picture quads 1 cm in front of it (closer flickers; on LOD0, faces laid over another stand about 5 mm off, more shows a gap); a recess becomes glass set back; extend recessed glass up behind a beam instead of modelling a soffit; faces turned down are dropped. A curtain of fins stays real fins at half density: a flat surface in its place reads as a blank wall.
- With `keepMaterial`, far buildings draw from a shrunken copy of the template atlas: **every LOD1 face's UVs stay inside one 0-1 tile** (no tiling across a face; stretch one region or crop per face). The build counts the faces that cross, per slot.
- Compare LOD0 and LOD1 side by side from 560 m (vertical field of view about 32 degrees): the switch should not show.

## Prop anchors

Empties named `SG_<type>_<space>` in a block's LOD0 (Content.md lists the types and spaces; Blender's `.001` suffixes on duplicates are fine). The prop faces the empty's -Y and only the rotation about Z counts: Z 0 = faces -Y, 90 = +X, 180 = +Y, 270 = -X (a wall facing -X takes 270). contract.json's `templateAnchors` give the template's anchors (Blender location and Z rotation): copy their heights and offsets. `copyAnchors` adds the template's anchors as they are, which only fits blocks that keep its balconies and roofs where they were.

| Anchor | Placement |
|---|---|
| `Balcony` | Centred on a balcony or terrace floor (a floor within 0.4 m below, nothing within 0.8 m above), -Y out of the wall. Space = the largest prop that fits, 1-3 on balconies. On shop roof terraces, space 6 brings restaurant terraces up to about 5 x 4.5 m. |
| `Facade` | 1 cm in front of a plain wall at the bottom of the prop, -Y out. The facade prop is an air-conditioning unit about 1.34 m wide, 0.97 m tall and 0.6 m deep: it needs 1.4 m of free wall. Space 1. |
| `Roof` | 5 mm above the deck. Space 6 where about 5 m is free (large units only, and only on taller buildings), smaller spaces in tighter spots. |
| `BrandSign` | Never on homes. Shops show signs on ground rows of street-facing blocks only (plus roofs seen from the street from 3 floors), one brand per block column, some anchors empty. Anchor at the sign's bottom centre: 3 mm in front of a flat face, 1 cm in front of the deepest relief for titles. Nothing of the facade may poke through a sign: a 6 x 2 title is up to 5.9 m wide, hangs from 0.36 m below its anchor to 2 m above it, stands 0.4 m out and has struts 1.4-2.5 m behind (parapets, deep fascias); a swing sign sticks out about 1.9 m; door stickers go at the door's centre, 0.3 m up on the glass; the parking board stands on the ground. No backing panel. Signs high on the facade (the camera looks down), never under a canopy. |
| `Flora` | In a hollow planter with about 4 m free above: the game grows a young tree (up to about 6 m wide and 5 m tall) on most of them. Rich classes only (see Art direction). |
| `Smoke` | At the outlet of a stack or vent: 1-3 vapour, 4-6 smoke, small to large. |

## Art direction

The game aims at photorealism. Its textures are seamless, mostly colourless and tinted per building from the city's colour sets. A style fits the game when it:

- **Never reads as a richer class than its family.** Class ladders: LC < MC < UC homes, BO < AO offices, BR < AR shops, BI < AI industry. MC, the most common building, is contemporary "American mid-rise inner city": real detail, but no flora, plain roofs (a proper lift and stair head with a door and coping, a simple cornice), no ground-floor arches, temple porches or giant pilasters. UC is the player's late reward: big glass, double-height windows, large balconies (some at least 2 x 2 m with 4 m free above for trees), planters for big bushes, ornament; small punched windows and stacked balconies read dated. BR is strip malls and plain shopping streets ("bland does not mean devoid of details"): awnings, corrugated sheet, brick, signs on the plaster. AR is premium malls: glass, slender verticals (fins, columns), depth, sweeping slabs and shells; walls with punched arches read as a cheap strip mall. Only UC, AO and AR carry planters with Flora anchors.
- **Is diverse on two levels**: every sub-set has its own design, and inside a sub-set each shape has its own composition and window sizes (identical L and U blocks look cheap). One element changing shape per block reads well (a canopy straight on I and H, swept round the corner on L, half round on U). Two rows never share the same cornice. To raise the perceived diversity further: strip the signature element from some shapes of some rows, vary the window scale between rows, prefer fewer and bigger balconies.
- **Gets "felt detail" cheaply**: colour blocking with wall zones, several window types, balconies and recesses, projections that cast shadows. Fine geometry adds little.
- **Hides the 6 m grid**: pilasters on every joint and a band on every block make a visible panel grid. Prefer a 3 m window rhythm that runs across joints.
- **Shows an entrance** (door, lobby) on the common blocks (I and L), not only on U.

## Budgets

Content.md: 1 to 5 times the template's triangles (the vanilla sets are deliberately light; more is your choice, and noted in the report), and a LOD1 for every block (distant buildings without one draw full detail). I blocks repeat the most: keep them light; ground rows, roofs, L and U may cost more. LOD1: at most 10% of LOD0. The game draws thousands of buildings.

## Export

Docs/Blender.md has the exact rules; in short:

- File > Export > FBX with the default settings (scale 1, metres) into the mod's `Source/` folder. Every mesh object in a file is merged with its transforms applied, and every empty is read: keep only what belongs in the file (delete the imported templates).
- Name blocks after their slot (`s0_U`, far version `s0_U_LOD1`) or after the template block named in contract.json's labels (`G0U`, `G0U_LOD1`). Docs/Blender.md says how to lay them out: one FBX per block (each block at the world origin), or one FBX holding every block as an object with that name, and how each block's `SG_` empties go with it.
- Build, then read every line of the report: a block much larger or smaller than the template (wrong scale or a leftover object), off-centre (moved origin), LOD1 faces crossing a texture repeat, skipped empties, missing LOD1.

## Checks before every build

- Each shape's outline identical in every sub-set; nothing past a shared tile edge (roof valley copies excepted); the facade on the outline.
- Test buildings: L, courtyard, staircase, podium and setback footprints, LOD0 and LOD1: no crossings in concave corners, no holes under towers, no roof parts in the tower's first row.
- UVs: no floor/roof material on walls, no squeezed or 2x-enlarged crops, texture edges on geometry edges, LOD1 faces inside one tile.
- Normals face out (Blender's Face Orientation overlay shows blue); no open ends; no inside faces.
- Triangles per block against the template; LOD1 at most 10%.
- Anchors: named `SG_<type>_<space>`, -Y out of the wall, clear space round them, none on homes for signs.
- Previews rendered with two clearly different wall and accent colours.

## Common mistakes

1. The roof/floor material on facades (a whole style had to be redone with the accent material).
2. Seams through the middle of metal panels or fins.
3. A window placed from one end of its wall, half past the corner at the other end.
4. Terraces and galleries running joint to joint, crossing in concave corners.
5. A landmark on every roof (pergolas, pylons, raised fronts) instead of on U only; a feature repeated on every inner roof tile.
6. Testing only rectangles: courtyards, staircases, podiums and setbacks show the corner and roof bugs.
7. Previews with near-identical wall and accent colours, then a gaudy style in game.
8. A leftover template or another block in the exported file (merged into the block: doubled geometry, wrong anchors).
9. LOD1 made by decimating LOD0: shards, and tiling UVs that sample the wrong part of the atlas from afar.
10. Small props modelled in the mesh (pots, AC units, cubes) instead of anchors; solid planters that look odd when no plant spawns.
11. A sign zone crossed by a pipe, pilaster or cornice; a sign under a canopy.
12. A style that looks like the next class up (arches and flora on MC, ornament on BR).
