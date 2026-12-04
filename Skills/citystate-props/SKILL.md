---
name: citystate-props
description: Use when making, fixing or reviewing prop or fence mods for Citystate Metropolis in Blender - modelling, origin and footprint, size class, far model, UV mapping on the game's shared Prop_0 texture atlas (props have no textures of their own), lot decoration spots and building anchors, fence segments, the export for the game's mod creator, and the modelling and UV rules that make a prop look like the game's own.
---

# Props and fences for Citystate Metropolis, in Blender

Props are decoration objects: players place them with the prop tool, and lots place them as decoration (yards, sidewalks, parkings, roofs, balconies, facades). Fences are segments the fence tool repeats along a line. **Every prop and fence is textured by one shared atlas, Prop_0**: a prop has no texture of its own, its UVs pick areas of the atlas (wood, metal, paint, concrete, plastic, foliage...). That keeps thousands of props in one draw path. One `propatlas` mod can replace the whole atlas, keeping its layout.

The modding docs are the reference and win over this skill wherever they differ: `Docs/Content.md` (sections Prop, Fence, Prop atlas), `Docs/Blender.md` (axes, units, export, templates), `AGENTS.md` (item files, command line, build report). Read them first. Atlas map: [atlas.md](atlas.md).

## Workflow

1. Write the item file `Source/<Prop>.json` (`category` `prop` or `fence`), or use Mods > Create > Add in the game.
2. Export template (or `-modtemplate`) with a vanilla prop or fence chosen in the item's `template` key. It writes that model as OBJ, the atlas maps (`Prop_0_albedo.png`, `Prop_0_normal.png`, `Prop_0_mask.png`) and `contract.json` to `Source/Templates/<prop|fence>/<name>/`. Import the OBJ with the default settings to see the size, origin and texel density of a real prop, and assign `Prop_0_albedo.png` to your material to see the atlas in Blender (the game ignores materials: only the UVs matter).
3. Model, UV-map on the atlas, export (below), Build or `-modbuild`, read the report, Preview, then Save and Reload City (placeable props show in the prop tool; decoration props show on new and rebuilt lots).

## Axes, origin, footprint

- Blender metres, Z up, the prop's front facing -Y (the Front view looks at it). Game (x, y, z) = Blender (-x, z, -y).
- Keep the object at the world origin with its origin there: object transforms are applied on import, so the world origin is the prop's pivot.
- The origin is where the prop stands: the centre of its base, on the ground. The parts less than 0.3 m above the origin are its footprint (what the prop tool checks against roads, lots and other props). A model floating above its origin looks wrong in game: put the origin at its base.
- A concrete base or plinth may go below the origin (down to about 0.9 m): it fills sloped ground and hides when the prop stands on a roof.
- Decoration props on building anchors: a `Facade` prop hangs on a wall, so its origin is at the bottom of its back face (the side touching the wall), front -Y; `Balcony` and `Roof` props sit centred on their anchor.

## Size class and decoration spots

`size` (0-6, tiny to giant) sets how far the prop is drawn and casts shadows, and which spots it fits: a spot or anchor of space S takes props of size up to S, a space-6 spot takes only sizes 3-6, and size 0 props only go where the spot offers space 0. Pick the smallest class that holds the prop. Vanilla references: an air-conditioning unit (1.34 m wide) is size 1, restaurant terraces up to about 5 x 4.5 m are size 4, the big roof units are size 6.

`decoration` with `estates` and `spots` lets lots place it. The spots: `LotCell` (the lot's free ground), `Sidewalk`, `Parking`, `Billboard`, `Roof` (vents, extract units, condensers; big units on space 6), `Balcony` (tables, chairs, plants, AC units; restaurant terraces on shop roofs), `Facade` (units hung on walls). Service lots borrow some other types' props: their sidewalks use BR props, their parkings MC props, their roofs AO props, power, water and waste plants BI props, high schools and universities BO props. `houseOnly` props go only on houses, and houses take only `houseOnly` props (except on balconies and facades).

## The Prop_0 atlas

- An 8 x 8 grid of cells (the vanilla atlas is 8192 px, so 1024 px cells). [atlas.md](atlas.md) maps what each cell holds; the exported `Prop_0_albedo.png` is the truth.
- Untinted: the colours in the atlas are the colours in game.
- Alpha cut-out at 0.5: the albedo's alpha cuts fences, mesh, railing bars, laundry and leaves. A face on a cut-out area shows only where alpha is opaque.
- Single-sided: faces are drawn, and cast shadows, from their front only. A sheet seen from both sides (a fence panel, a sign, a leaf card) needs a second face turned the other way, 1-2 mm behind the first (Blender's Merge by Distance would weld them if they touched).
- Mask: R metallic, G ambient occlusion, B detail mask, A smoothness. Normal map OpenGL (green up), like Blender bakes.
- Texel density of vanilla props: about 220 px per metre on big surfaces (one tiling cell covers about 4.6 m), about twice that on trims and small parts. Keep a prop's surfaces at a consistent density.

## UV rules

These rules are what make a prop look like the game's own, judged from the city camera.

- **Texture edges on mesh edges.** The atlas's worn, rusty, chipped or framed edges land on the edges of the face, so the texture reads as if baked for this object. Bars, rails and thin faces get one whole worn strip across their width (chipped edges on both long sides), picked by the face's width. Compact faces (box sides, hatches, junction boxes) get one whole framed panel. World-tiled UVs on small parts look fake.
- **Never squeeze.** Scale a texture uniformly as far as needed; never change its aspect ratio much (aim for 1:1, at most about 1.3, a few faces up to 2). Use the densest strip that still covers the member's length in one piece (a 1 m rail takes a short strip, a 2.5 m rail a long thin one) instead of stretching a short one.
- **Straight and at one scale** on gratings and catwalks: no wedge-shaped panels round curves.
- **One material family per object** (one metal, one paint): a duct mixing four materials looks like a patchwork.
- **No repeated stain**: the same rust stain at the same height on two faces of one pipe or post gives the trick away. Slide the crop along the strip per face, run it the other way on some faces, or mirror it.
- **Pipes**: thin square tubes (about 0.1-0.13 m) with a full pipe-photo strip on every face, 2-3 m of strip per repeat; big pipes as octagons on painted panels, with two-step 45-degree elbows.
- **Stickers and signs** (DANGER, warnings, brand plates): crop them exactly on their own borders.
- **Variants for free**: the same mesh with its UVs shifted to another region (another pipe colour, galvanised instead of painted) makes a second prop without modelling.
- Respect what a region is: cell 0,0 is painted wood boards (not metal cladding), cell 5,3 is a black trash bag (never on equipment); use the plain black strip for black plastic.

## Modelling rules

- **Real 3D where the eye stops.** Props are where the player's eye stops in a city, so their detail sells the whole scene: build real frames, louvres, fan blades, doors and handles. A photo of equipment stretched on a box does not pass.
- **Everything attaches.** Pipes land on a kerb, a plate or the ground; chutes start in a bolted hatch; bracing runs column to column; nothing floats and the parts of one duct leave no gap. Where two materials meet (a pipe into a wall or the ground, a cable onto a surface), add a connection frame: collar, wall plate, base plate or kerb.
- **Stairs**: two quads per step (tread and nosing). Handrail posts stop under the rail, never through it. Rails about 0.07-0.10 m thick so they read from the game camera.
- **Louvre blades** slope down and out: the camera looks down at them.
- **Closed and outward**: check the back of every thin sheet and every cap (a missing or inverted face shows at once). Ring caps share the corners of the sides they close. Blender's Face Orientation overlay must show blue everywhere the camera can see.
- **No faces nobody sees**: buried faces, faces against a wall, undersides of rails and posts.
- **Diversity**: a new kind of object is worth more than a variant of a vanilla prop.
- Hollow containers (planters, bins, tubs) are open with something inside at a sensible depth: a flat lid where an opening should be looks odd.

## Far model (`far`)

Optional, drawn from afar (same origin and axes): about 150 triangles or fewer, the silhouette only (no rails, rungs, cages, collars, thin faces), on the same atlas. A real low-poly shape, never billboards or crossed cards. Without it the full model is drawn at every distance; worth it on anything above a few hundred triangles that cities will repeat.

## Budgets

Vanilla props run about 600 to 3,000 triangles, heavy industrial equipment up to about 6,000. The game draws thousands of props: keep small and repeated props light, and add a far model to big ones. `noShadows` for flat or tiny props (decals, rugs, stickers) saves shadow cost.

## Fences

- One segment, running along Blender's Y axis, origin at its base. The fence tool repeats it end to end and bends it along curved lines: give long rails and panels a few cuts along Y so they bend smoothly.
- Match the ends: look at how the template segment handles its posts so that posts neither double nor go missing where segments meet.
- Cut-out fences (mesh, picket, railing bars: the bottom row of the atlas) are two faces back to back, 1-2 mm apart, so they show from both sides. A tiling fence texture repeats along U; keep its scale true (the mesh fence cell is a 2 x 2 m panel).

## Export

- File > Export > FBX with the default settings into the mod's `Source/` folder. Every mesh object in the file is merged with its transforms applied: delete the imported template first, or select your objects and tick Limit to > Selected Objects.
- Every mesh needs a UV map; the game uses the first one in Object Data > UV Maps.
- Build, then read the report: objects merged, triangles, size in metres (a prop 100 times too big is a unit problem), whether the origin sits at the bottom.

## Checks before every build

- Front facing -Y, origin at the centre of the base on the ground, object at the world origin, size in metres.
- UVs: edges on edges, nothing squeezed, one material family, no repeated stains, no cut-out region on a solid face by accident.
- No floating parts; connection frames where materials meet; normals out; thin sheets two-sided.
- Triangles in the vanilla range; a far model for heavy or repeated props; the right size class and spots.

## Common mistakes

1. Whole pictures squeezed onto thin bars or tiny cylinder faces.
2. World-tiled UVs on small parts; texture seams through the middle of a panel.
3. A flat photo of a fan or a grille on a box instead of modelled frames and blades.
4. Pipes and chutes ending in mid-air; no collar or base plate where a pipe meets a wall or the ground.
5. Single-sided fence panels and signs that vanish from behind; a missing face behind a cap.
6. Wedge-shaped grating panels round a vessel.
7. Painted wood (cell 0,0) used as metal cladding; the trash bag (cell 5,3) on equipment.
8. A leftover template or the default cube in the exported file.
9. The origin left at the object's centre instead of its base, or the object moved away from the world origin.
