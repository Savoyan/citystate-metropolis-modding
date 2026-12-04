# Content types

Each content item is one package (`<name>.csmpkg`) built from one item file (`Source/<name>.json`). The creator edits the item file; you (or an AI agent) can also write it by hand and build from the command line (see [../AGENTS.md](../AGENTS.md)). The keys below are the item file's `values`.

General rules for every type:
- Models: FBX from Blender, default export ([Blender.md](Blender.md)). Paths are relative to `Source/`.
- Textures: PNG, JPG or TGA, compressed when the item is built. A picture larger than the type allows, or whose sides are no multiple of 4, is resized (the build report says so): powers of two are best. Normal maps as Blender bakes them (OpenGL, green up). Mask maps pack PBR data in channels, listed per type.
- **Export template** writes the vanilla model(s), textures and `contract.json` (sizes, origins, budgets) to `Source/Templates/<type>/<target>/`. The OBJ files import into Blender textured (a `template.mtl` next to them points at the colour map); building styles also get one `.glb` with every block.
- **A build only stops when there is nothing it can use** (no model for a prop, a file that isn't an FBX or a picture, a fence segment with no length). Everything else is your choice: sizes, triangle counts, origins, a block or map left out. The build goes through and the report notes what looks unusual, or what it did instead (a block without a model keeps the template's, an unknown name is skipped, a lane off the road moves to its edge).
- **Try in city** (prop, fence, prop atlas, terrain, road texture, bridge deck, vehicle) shows the item's last build in the loaded city at once; Stop trying, or loading a city, restores it. Build again and press Try to see a change.
- Content loads at the next city load. A package that fails to load is skipped with its reason in the Mods window; the rest of the game is unaffected.

## Prop (`prop`)

A decoration object players place with the prop tool, and/or that lots use as decoration.

| Key | Value |
|---|---|
| `mesh` | The model (FBX). Pivot at the base of the object, front facing Blender -Y. |
| `far` | Optional lighter model drawn from afar (same pivot and axes). |
| `size` | `0` to `6`: size class (tiny to giant). Sets how far it is drawn and which lot spots it fits. |
| `noShadows` | `true`/`false` |
| `placeable` | `true` (default): in the prop tool. |
| `decoration` | `true`: lots may place it. Then also: |
| `estates` | Comma list of building types: LC, MC, UC, BO, AO, BR, AR, BI, AI, EDU, HOS, POL, FIR, WAS, REL, WAT, POW, LEI, INF, TRA |
| `spots` | Comma list: LotCell, Billboard, Balcony, Facade, Sidewalk, Roof, Parking |
| `houseOnly` | `true`: only on houses. |
| `template` | The vanilla prop Export template writes (its prefab name; the creator lists them). Only for the template: the build doesn't use it. |

Texture: **the shared Prop_0 atlas**. Props have no texture of their own: their UVs pick texels of the atlas (wood, metal, paint, glass... areas). Export template writes the atlas and a vanilla prop as reference. Footprint: the parts less than 0.3 m above the pivot are what stands on the ground; a model floating higher above its pivot builds with a note, and its lowest parts are then its footprint.

Try in city adds the last build as the first button of the prop tool. Props placed while trying keep its content ID: after Save and Reload City they are the real item, or cardboard placeholders while the mod is off. Stop trying removes them (refunded). An item already loaded in the city shows the new build on its button and placed copies instead.

## Fence (`fence`)

| Key | Value |
|---|---|
| `mesh` | One fence segment running along Blender's Y axis, pivot at its base. Repeated along the fence line. |
| `template` | The vanilla fence Export template writes (the creator lists them). Only for the template: the build doesn't use it. |

Texture: the shared Prop_0 atlas, as for props. Try in city: as for props, in the fence tool.

## Prop atlas (`propatlas`)

Replaces the texture of every prop and fence. Only one atlas mod runs at a time (the first in load order).

| Key | Value |
|---|---|
| `albedo` | Colour map, up to 8192 px. Keep the vanilla layout (Export template) and its alpha channel: it cuts out fences, railings, grates and leaves. |
| `normal` | Optional normal map (missing: the vanilla one stays). |
| `mask` | Optional mask: R metallic, G ambient occlusion, B detail mask, A smoothness. |

Try in city repaints the loaded city with it (tool button pictures keep the vanilla look).

## Terrain texture (`terrain`)

Replaces the textures of one ground layer. One mod per layer (the first in load order).

| Key | Value |
|---|---|
| `layer` | The layer: WildGrass, Lawn, DirtLayer, Sand, Gravel, Cliffs |
| `albedo` | Colour map (seamless tile), up to 8192 px |
| `normal` | Optional normal map |
| `mask` | Optional mask: R metallic, G ambient occlusion, B height (blending with neighbour layers), A smoothness |
| `normalScale` | Normal strength, 0 to 4 |
| `tileSize` | Metres covered by one repeat of the texture |

WildGrass and Lawn take a wetness tint near water, the first three layers take the lots' ground tint, Cliffs is projected on three axes, Sand darkens when wet. **Try in city** swaps the layer on the loaded city immediately.

## Building style (`building`)

A complete new style for an existing family (residential, commercial, industrial, office or a service): the generator builds lots with it like any vanilla style, in its share of new buildings.

| Key | Value |
|---|---|
| `family` | The family, e.g. `estate:MC:MidRise`, `estate:BR:Any`, `service:Pump` (the creator lists them; `-modtemplate` writes the chosen one into contract.json) |
| `template` | The vanilla style whose blocks yours replace: its 0-based index (`0` = the creator's "Style 1") |
| `s<subset>_<shape>` | One block slot of the template, e.g. `s0_U`, `s2_L`, `s6_O`: its model. Either an object of one FBX that holds every block, written `<file> > <object>` (`Blocks.fbx > s0_U`: that object, around its own origin), or a file of its own (`s0_U.fbx`: every mesh object of the file merged around the world origin). Filled automatically from an object named after the slot (`s0_U`) or the template block (`G0U`, the name in brackets in the creator and in contract.json's labels) in a file holding two or more such objects, else from a file named that way anywhere in `Source/`. Empty: the template's block stays (with your own maps it wears them on its own UVs, so model every slot) |
| `s<subset>_<shape>_LOD1` | Optional far version of that block (about 10% of its triangles). Filled the same way from `s0_U_LOD1` / `G0U_LOD1` (objects or file names), or from a file named like the block in a folder whose name ends in `_LOD1` |
| `keepMaterial` | `true` (default): your UVs use the template's texture atlas (cheapest, LOD1 included). `false`: your own maps: |
| `albedo`, `normal`, `mask`, `tint` | Custom maps, the sizes of the game's own atlases: colour and normal up to 4096 px, mask up to 2048, tint up to 1024 (larger is resized). Without a usable colour map the style keeps the template's material. Mask: R metallic, G ambient occlusion, A smoothness. Tint: R accent, G roof, B wall (the city's colour variations) |
| `copyAnchors` | `true`: also use the template blocks' prop anchors (signs, balconies, roof units at the template's places) |
| `previewSlot` | What Preview shows: `building` (default: a building the game assembles from your blocks with its own rules) or one slot id |
| `previewLayout`, `previewFloors` | The previewed building: `small` (default), `corner`, `block` (inner roofs), `wing` (one cell wide) or `tall` (podium and setbacks), and its floors (0: a usual height for the family) |
| `previewLod1`, `previewDoors` | `true`: Preview shows the far versions; the doors open |

- **Slots**: the template's blocks by sub-set (0-7) and shape (U, L, H, I, O). What a sub-set is for depends on the family; the creator's labels and contract.json's say it for each slot. Each building picks one design per row among the variants:
  - Homes (mid- and high-rise) and offices: 0-1 ground floor, 2-5 upper floors, 6-7 roof. A home may alternate two upper designs, and homes over 4 floors take 4 or 5 for their top floor.
  - Shops and industry: 0-3 ground floor, 4-5 upper floors (shops over 4 floors also take 4 or 5 for their top floor), 6-7 roof.
  - Houses (one floor): every block picks one of 0-3 at random and carries its own roof; 4-5 are the street door block; 6-7 unused.
  - Services: 0 ground floor, 1 upper floors, 2 the entrance (one ground block), 3 roof; 4-7 unused.
  - Roofs also cap the lower levels of buildings that step back. Slots that repeat another slot's block are filled automatically and need no model: contract.json marks them `aliasOf` (in houses, every H after `s0_H`, and the inner O of the door rows, which reuse their I). How the rows, setbacks and door blocks are put together: [Blender.md](Blender.md#how-the-game-assembles-a-building).
- **Templates**: `-modtemplate` or Export template writes `<family> <template>.glb` (every block as an object named after its slot, far versions `<slot>_LOD1`, textured, with the template's anchors as `SG_` empties parented to their block), every block as `<slot>.obj` / `<slot>_LOD1.obj`, the template's maps and `contract.json` (each slot's role, bounds, triangle counts and prop anchors, all in Blender values).
- **One FBX for every block** (recommended): import the `.glb` in Blender (default settings), model over each block object keeping its name and origin, export one FBX with default settings into `Source/` ([Blender.md](Blender.md#building-blocks-in-one-file)). Each object named after a slot or block is read around its own origin, wherever it sits in the file, with its rotation and scale as Blender shows them; mesh objects parented to it are part of it (unless the item uses them for another slot); `SG_` empties parented to it (or to its parts) are its anchors. Other objects are ignored.
- **Or one FBX per block**: import `<slot>.obj` (it sits on the world origin), model over it and export `<slot>.fbx` (and `<slot>_LOD1.fbx`): every mesh object of such a file is merged around the world origin, so delete the template first, or select the block and its empties and export with Limit to > Selected Objects. The template block names work too (`G0U.fbx`, LOD1 in a `..._LOD1` folder).
- **Sizes**: any size is accepted. Blocks join by their pivot on the 6 m grid; a block whose longest side is more than twice or under half its template's, or whose centre moved far, is noted (often a wrong scale, a moved origin or a leftover object). Thin I blocks differ a lot between styles (0.3 m deep in LC MidRise, 2.6 m in UC MidRise).
- **LOD1 with keepMaterial**: keep every LOD1 face's UVs inside one 0-1 tile (no tiling across a face): far buildings draw from a reduced copy of the template atlas, so a face that crosses a tile shows another part of it from afar. The build notes how many faces cross, per slot. LOD0 has no such rule, nor do your own maps.
- **Prop anchors**: Blender empties named `SG_<type>_<size>`, parented to their block object (one FBX for every block) or anywhere in a block's own FBX; a far version's empties are ignored. The prop faces the empty's -Y, and only its rotation around Blender Z counts. Duplicate names are fine (Blender's `.001` endings are ignored). Types:
  - `Balcony` (the prop's centre on the empty), `Facade` (the prop's back on the empty, against the wall), `Roof` (units, antennas): size 0-6 = the size of prop that fits.
  - `Flora`: a bush or small tree, size 0.
  - `Smoke`: a plume outlet, size 1-3 vapour, 4-6 smoke, small to large.
  - `BrandSign`: shop, office, industry and service signs (never on homes), only on street-facing blocks; size = the sign kind: 0 special, 1 swing 1x1, 2 square 2x2, 3 door stickers, 4 title 4x1, 5 parking board (stands on the ground), 6 title 6x2.
  - An empty starting with `SG_` with any other name is skipped, with a note. Each anchor rolls a random prop that fits; some stay empty.
  - Blocks without anchors get no props. `copyAnchors` ("Use the template's prop places") adds the template blocks' anchors.
- **Glass and doors** (any family, for styles with interiors): real window glass and front doors that open. The game draws them with the building, so they cost no more than any other block.
  - **Glass**: mesh objects whose name ends in `Glass` (`s0_U_Glass`, Blender's `.001` endings are fine), parented to their block object (one FBX for every block) or anywhere in a block's own FBX: the window panes, any number of faces. Model the window openings as real holes in the block. The game draws all glass with one transparent glass material of its own, seen from both sides and casting no shadow, so the panes' UVs don't matter.
  - **Doors**: mesh objects whose name ends in `Door` (`s4_I_Door`), parented or placed like the glass, modelled closed and UV-mapped on your atlas like the block: they are tinted and weathered like the walls. A door's **origin is its hinge**: put it on the hinge axis at floor level (Object > Set Origin > Origin to 3D Cursor). The game turns it 90 degrees around that vertical axis, counter-clockwise seen from above, so the hinge goes on the side where that swing goes into the house.
  - In the city, a door opens while a walker of the lot goes in or out, and closes behind them. Walkers use the door of the street door block (houses: sub-sets 4-5, services: 2); without one, the lot's first door. They walk straight to its middle, up to the height of its origin (so a raised porch needs steps or a ramp in front of the door).
  - Glass and doors show with the block's near version. A block with a far version (LOD1) shows neither from afar: paint the windows and the closed door on the far version. Without a far version they show at every distance. Preview shows the doors closed, the glass only in the city.
- **Budget**: 1 to 5 times the template's triangles (the vanilla sets are deliberately light; more is noted), and a far version (LOD1, about 10% of the block) for every block: distant buildings without one draw full detail. A family whose template has no far versions (houses, services) still uses yours.
- A family holds at most 256 styles. Cities remember which style each building uses: removing the mod shows the family's first style instead, and the building gets its style back when the mod returns. If a game update changes the template style, the package refuses to install ("rebuild it") and its lots show the first style until you rebuild.

## Road style (`road`)

Replaces how one road style looks and drives: its four 4 m pieces, its lanes and its pictures in the road designer. Roads of that style built before keep their saved lanes; new ones take yours.

| Key | Value |
|---|---|
| `target` | The road, `<width>/<lane type>/<name>`, e.g. `18/Default/s18wide` (the creator lists them; widths 6, 12, 18 and 24 m) |
| `slot0` ... `slot3` | Optional pieces (FBX), each 4 m long along Blender Y, Z up, with the vanilla piece's pivot; an empty slot keeps the vanilla piece. Slot 0: one side (curb, sidewalk), centred at Blender X +offset (the side of negative lane offsets; it also shapes dead ends). Slot 1: the other side, at -offset. Slot 2: the junction curb, a strip whose cross-section the game sweeps around junction corners (curb at X 0, sidewalk toward +X). Slot 3: the middle (lanes, markings). Filled automatically from `Source/<item name>/slot0.fbx` ... `slot3.fbx` |
| `lane0` ... `lane9` | Optional lane offsets in metres from the road's middle, positive toward slot 1, `-100` = no lane. Empty keeps the vanilla lane (and follows game updates) |
| `commute0` ... `commute9` | Optional lane traffic: `Car`, `Walker`, `Bus` or `Bike`; empty keeps the vanilla lane's |
| `sidewalkPicture`, `lanePicture` | Optional road designer pictures, PNG up to 512 px |

- On two-way roads lanes 0-4 drive one way and 5-9 the other. Lanes 0 and 9 are the sidewalks linking lots to the road: keep them `Walker` and move them with your sidewalk.
- **UVs**: U picks a column of the shared road atlas (`road_albedo.png` in the template; contract.json gives each vanilla piece's U range); the game replaces V with the distance along the road (one atlas repeat per 4 m).
- **Sizes**: roads repeat each piece end to end, so the length should match the vanilla piece (4 m); another length is noted, and only a piece under a tenth of it is refused (it would freeze city loads). Width, height and more than 4x the vanilla vertices are noted: every 4 m of every road of that style repeats the piece.
- **Lanes** the simulation can't use are corrected, with a note: an offset off the road moves to its edge, a removed sidewalk lane (0 or 9) comes back, a sidewalk lane stays `Walker`, an unknown traffic name keeps the vanilla one. A slot 2 that is no junction profile gives way to the vanilla curb.
- **Templates**: `slot0.obj` ... `slot3.obj`, `deck.obj` (the deck this road wears on bridges), `piece.obj` (the four pieces assembled as the game places them), the road atlas maps, the two pictures and `contract.json` (each piece's bounds, vertex limit, place across the road and atlas U range, in Blender values; the lanes).
- No Try in city: lanes changed live would reset the players' junction lane edits. Roads show the new style after Save and Reload City. One mod per road style (the first in load order).

## Bridge deck (`bridge`)

Replaces the middle piece roads wear on bridges; the sides stay each road's slots 0 and 1.

| Key | Value |
|---|---|
| `target` | The deck (the creator lists them with the roads that use each one) |
| `deck` | The deck (FBX, required): one 4 m piece along Blender Y with the vanilla deck's pivot, UVs on the road atlas. Filled automatically from `Source/<item name>/deck.fbx` |

Same size rule as road pieces. Templates: `deck.obj`, `piece.obj` (with a road's sides), the road atlas maps, `contract.json`. A deck serves every road listed with it. One mod per deck. Try in city puts the deck on every bridge wearing it.

## Road texture (`roadtexture`)

Replaces the shared road atlas: every road, junction and lot parking ground. Only one road texture mod runs at a time (the first in load order).

| Key | Value |
|---|---|
| `albedo` | Optional colour map; its alpha cuts holes |
| `normal` | Optional normal map |
| `mask` | Optional mask: R metallic, G ambient occlusion, B detail mask, A smoothness. Roads and junctions only: lot parking grounds keep their speckled mask |
| `tint` | Optional tint mask: B marks the bus lane paint |
| `previewRoad` | The road Preview shows |

Keep the vanilla layout and proportions (every road piece points into it): Export template writes the maps to paint over. Up to 4096 px (larger is resized). A missing or unreadable map stays vanilla. Try in city repaints the loaded city with it (tool button pictures keep the vanilla look).

## Vehicle (`vehicle`)

Replaces how one vehicle looks; its length, speed, capacity and colours in traffic stay the game's. Vehicle types that share a body prefab all take the replacement.

| Key | Value |
|---|---|
| `target` | The vehicle, `sgiii:vehicle:<prefab>`: the vanilla body prefab's name in lower case, anything not a letter or digit turned into `_`, e.g. `sgiii:vehicle:techno`, `sgiii:vehicle:schoolbus` (the creator lists them with their length; the build report and contract.json name the target). Vanilla: `southpole`, `optimium`, `uranus`, `deceiver`, `martian`, `techno`, `gorilla`, `disavoia_coupe`, `akio`, `schoolbus`, `ambulance`, `garbagetruck`, `police` |
| `body` | The body (FBX), in the vanilla body's space: front facing Blender -Y, wheels on the ground |
| `lod1` | Optional far body (seen from afar and in shadows). Without it the full body is drawn at every distance |
| `frontWheels`, `rearWheels` | Optional wheel pairs (both or neither), each centred on its axle (pivot at the axle's centre, axle along Blender X). Only for vehicles with separate wheels (the creator shows these keys only then) |
| `frontY`, `frontZ`, `rearY`, `rearZ` | Optional axle height and position in metres; empty keeps the vanilla axle. Z counts forward from the body's pivot: a front axle Blender shows at Y -2.9 is `frontZ` 2.9. contract.json gives the vanilla axles in the same terms |
| `albedo` | Colour map (required), up to 2048 px |
| `mask` | Mask map (optional): R metallic, G ambient occlusion, B clear coat, A smoothness. Without it: metallic 0, AO 1, clear coat 0, smoothness 0.3 |
| `normal` | Optional normal map |
| `colorMask` | Optional: red marks the paint that takes the vehicle's palette colour. Without it the albedo's colours stay |
| `emissive` | Optional lights (glowing while the vehicle drives). Without it, no lights |

- **Wheels use your maps**: body and wheels share one material, so UV-map new wheels on your albedo and mask like the body (the vanilla wheel UVs point at the vanilla maps).
- The build warns when a wheel's radius doesn't match its axle height (the wheels would float or sink).
- Export template (or `-modtemplate`) writes `body.obj`, `body_LOD1.obj`, `frontWheels.obj`, `rearWheels.obj`, the maps (`albedo.png`, `mask.png`, `normal.png`, `colorMask.png`, `emissive.png`, those the vehicle has) and `contract.json` (length, axle positions, triangle counts).
- Budget: about 2x the vanilla body's triangles, LOD1 around 10% of the body. One mod per vehicle (the first in load order; the Mods window names the winner). Try in city puts the new build on the vehicle's traffic.
