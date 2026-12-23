# Citystate Metropolis modding: guide for AI coding agents

You are helping someone make a mod for Citystate Metropolis (a Unity city builder; players don't need Unity to mod it). Everything below is file-driven and scriptable: you can write a whole content mod without clicking through the in-game creator, export the vanilla templates, build from the command line, read a JSON report, and iterate.

Human docs: [README.md](README.md), [Docs/Blender.md](Docs/Blender.md), [Docs/Content.md](Docs/Content.md), [Docs/CodeMods.md](Docs/CodeMods.md), [Docs/Workshop.md](Docs/Workshop.md).

## Paths

- Game data: `%USERPROFILE%\AppData\LocalLow\Andy Sztark\Citystate Metropolis\`
  - `Mods\<ModFolder>\`: one mod per folder. `Mods\disabled.txt`: one mod key per line (`local:<folder>` or `ws:<workshop id>`) to turn mods off.
  - `ModSettings\<mod id>\`: where a code mod stores its settings.
  - `Player.log`: the game's log (the previous run: `Player-prev.log`). Mod lines start with `[MOD]` or `[Code Mod]`.
- Game install: `<Steam library>\steamapps\common\Citystate Metropolis\`, executable `Citystate Metropolis.exe`, managed assemblies in `Citystate Metropolis_Data\Managed\`.
  - `Modding\`: this kit, shipped with the game: this guide, `README.md`, `Docs\`, the example code mod `CodeExample\` and `Skills\` (when present). Copy `CodeExample` somewhere writable before building it.
- Launch option `-nomods` (Steam > Properties > Launch Options, or on the command line): the game starts with every mod off (no package, heightmap or code loads); the Mods window still lists them. Use it when a mod stops a city from loading, then turn that mod off.

## A mod folder

```
<ModFolder>/
  mod.json          {"id": "...", "title": "...", "description": "...", "author": "...", "version": "1.0", "workshopId": "", "visibility": "private", "dependencies": []}
  preview.png       square, 512 to 1024 px, under 1 MB (-modcheck lists it under "warnings" when missing)
  <item>.csmpkg     built packages (binary; never write them yourself: build them)
  *.dll             code mod (optional)
  Loc/<Language>.json   code mod texts (optional)
  Heightmaps/*.png  map heightmaps (optional)
  Source/
    <item>.json     one file per content item (below)
    *.fbx, *.png    the item's inputs, referenced by path relative to Source/
    Templates/      what -modtemplate / Export template writes (vanilla models, maps, contract.json)
```

`id` must be unique and stable: generate a random 32-hex-digit GUID once when you create a mod and never change it (saved cities reference content as `<id>/<item name>`). A local folder without an id gets a GUID written into its mod.json the first time the game sees it: keep that file. Item names: letters, digits, spaces, `-` and `_`.

## Item files

```json
{
  "name": "Bench",
  "category": "prop",
  "values": [
    { "key": "mesh", "value": "bench.fbx" },
    { "key": "size", "value": "1" },
    { "key": "placeable", "value": "true" }
  ]
}
```

- **The file name (without `.json`) is the item's name and identity**: `Source/Bench.json` builds `Bench.csmpkg`, content id `<mod id>/Bench`. The `name` field is ignored.
- `category` is one of `prop`, `fence`, `propatlas`, `terrain`, `building`, `road`, `bridge`, `roadtexture`, `vehicle`. The keys of each category are in [Docs/Content.md](Docs/Content.md).
- Every value is a JSON string: numbers with a dot (`"0.45"`), booleans exactly `"true"` / `"false"` (anything else reads as the default).
- A key left out takes its default, the same one the creator shows: a choice key takes its default or first option (a vehicle's `target`, a building's `family` and `template`...), and a building's slot keys are filled from files named `<slot>.fbx` / `<slot>_LOD1.fbx` (or the template block's name, see Docs/Content.md) anywhere in `Source/`, else from mesh objects named that way in an FBX holding several blocks (value `"Blocks.fbx > s0_U"`). Required keys left empty (a prop's model, a vehicle's body) fail the build with `"<label>" is required.`
- A build fails only when it has nothing to use. Everything else (sizes, budgets, a missing block or optional map, unknown names, lanes off the road) builds, with lines in `details` saying what looks unusual or what the build did instead: read them, they are the review.
- A value a required choice key doesn't offer (a typo in a `target`, `layer` or `family`) fails `-modbuild` and `-modtemplate` with `"<label>": "<value>" is not one of: ...` (the list is the valid values): the build report is where to find valid ids.
- An item file the game can't read (invalid JSON, unknown category) is reported as a failed item by `-modbuild`.

## Command line

```
"Citystate Metropolis.exe" -modtemplate "<full path to the mod folder>" [-modreport "<file.json>"]
"Citystate Metropolis.exe" -modbuild    "<full path to the mod folder>" [-modreport "<file.json>"]
"Citystate Metropolis.exe" -modcheck    "<full path to the mod folder>" [-modreport "<file.json>"]
"Citystate Metropolis.exe" -modpreview  "<full path to the mod folder>" [-modreport "<file.json>"]
```

- `-modtemplate` exports the vanilla template of every item (its target: a prop, a vehicle, a building style...) to `Source/Templates/<category>/<target>/`: OBJ models (they import textured, as in the game), PNG maps, `contract.json` (sizes, origins, axles, slot ids, sub-set roles, anchors, budgets). Building styles also get `<family> <template>.glb`: import it with `bpy.ops.import_scene.gltf(filepath=...)` (defaults), model over each block object (keep their names and origins), then export once with `bpy.ops.export_scene.fbx(filepath=...)`. Write the item files first (category + target keys: `template` for props and fences), run it, then model over the templates.
- `-modpreview` renders every item as the creator's Preview shows it, into `Source/Previews/` (never published), 1024 px PNGs listed in the report: a building style in five layouts (`small`, `corner`, `block`, `wing`, `tall`) from four sides each, plus each layout's far version (`<item>_<layout>_<angle>.png`, `<item>_<layout>_far.png`); any other item from four sides. The game assembles the buildings with its own rules (rows, setbacks, roofs, the door block): open the pictures to check joins, glass, doors and far versions yourself.
- `-modbuild` builds every `Source/*.json` item into packages. A mod with only code or heightmaps has nothing to build and passes with no items.
- `-modcheck` loads every package of the mod the way a city load does. An item passes only when it decodes **and** installs in this game version; a disabled mod fails (its install isn't checked). A mod with DLLs gets one `code` line: ok when its code loaded at this launch (`OnLoad` ran without error), else the reason.
- All three start the game (its catalogs are needed to validate against vanilla content), do the work, write the report and quit: about 10 to 60 s (the first launch after an update is the slowest). Start the game normally: never with `-batchmode` (texture compression and template exports use the GPU).
- The mod folder must sit in the game's `Mods` folder.
- **The game is a GUI program: wait for it.** Bash and other POSIX shells wait when you call the exe directly. From PowerShell: `$p = Start-Process -FilePath "<install>\Citystate Metropolis.exe" -ArgumentList '-modbuild','"<mod folder>"' -Wait -PassThru; $p.ExitCode`. From cmd: `start "" /wait "<install>\Citystate Metropolis.exe" -modbuild "<mod folder>"`, then `%ERRORLEVEL%`.
- Exit code 0 = everything passed, 1 = something failed. **Delete the report before each run** and treat a missing report as a failed run (a crash writes none, and an old one would read as this run's).
- Report (default `<mod folder>\build-report.json`):

```json
{ "ok": false, "mode": "build", "modFolder": "...", "gameVersion": "0.8c", "error": "",
  "items": [ { "name": "Bench", "category": "prop", "ok": false, "error": "bench.fbx: file not found.", "details": "" },
             { "name": "Lamp", "category": "prop", "ok": true, "error": "", "details": "The model floats 0.42 m above its origin: if that's not intended, put the origin at its base in Blender.\n1 mesh object(s) merged: Lamp ..." } ] }
```

The loop: write the item files, `-modtemplate`, model over the templates, `-modbuild`, read the report (errors, and the warnings in `details`), `-modpreview` and look at the pictures, fix, repeat. Then `-modcheck` (or start the game and load a city) to see it run.

## Models

FBX exported from Blender. Convention: game (x, y, z) = Blender (-x, z, -y), metres; the model's front faces Blender -Y; **the world origin is its pivot**: every mesh object in the file is merged with its location, rotation and scale (an object's own origin doesn't matter), and every empty is read. Building styles may put every block in ONE FBX: each mesh object named after a slot or template block is read around its own origin, with the meshes and `SG_` empties parented to it; mesh objects whose name ends in `Glass` or `Door` are its window panes and opening doors (Docs/Content.md, Building style). For single-model files: start from an empty scene (`bpy.ops.wm.read_factory_settings(use_empty=True)`), or delete the default Cube, Camera and Light, or export with `bpy.ops.export_scene.fbx(filepath=..., use_selection=True)`. Otherwise export with `bpy.ops.export_scene.fbx(filepath=...)` and no other argument. Check the report's "mesh object(s) merged" line. Each mesh needs a UV map (the first map is used; a mesh without one imports on one spot of the texture, with a report line). Details: [Docs/Blender.md](Docs/Blender.md).

To match vanilla content, start from the templates: `bpy.ops.wm.obj_import(filepath=...)` with defaults shows a template OBJ as in the game; `contract.json` gives the exact sizes, origins, anchors and budgets.

## Code mods

See [Docs/CodeMods.md](Docs/CodeMods.md): a .NET DLL referencing the game's managed assemblies, one public class deriving from `SGCodeMod`, Harmony available. Build with `dotnet build`, copy the DLL into a mod folder, relaunch the game (code loads once per launch), read `Player.log`.

**Buttons: always use the game's two places for mods.** This is the rule AI-written mods break most often, and it clutters every player's screen.

- A tool that belongs to a category of the tool bar: `SGModAPI.AddMenuButton(SGToolMenu.Transports, icon, "Tooltip", onClick)`, with `Transports`, `Zoning`, `Services`, `Utilities`, `Recreation` or `Landscaping`.
- Everything else (general tools, windows, cheats, statistics): `SGModAPI.AddToolButton(icon, "Tooltip", onClick)`.
- Don't clone the game's buttons, don't parent anything to `ToolManager._.transportParent`, `zoningParent`, `eduHealthParent`, `utilityParent`, `leisureParent`, `terrainParent` or `toolsSpriteGroup`, and don't put a floating button on the screen. If the user asks for a button "next to" a game button, use `AddMenuButton` with that button's category and tell them why.
- When you update a mod that places its own buttons, replace that code with these calls.
- `AddMenuButton` needs Early Access v1.3. If `SGModAPI.AddMenuButton` doesn't compile, the installed game is older: use `AddToolButton`.

The table of what goes where: [Docs/CodeMods.md, "Where your buttons go"](Docs/CodeMods.md#where-your-buttons-go).

## Pitfalls

- Buttons added to the game's bars by hand overlap other mods and break with game updates: use `AddMenuButton` or `AddToolButton` (Code mods, above).
- Content changes apply at the next city load (in the creator, Try in city shows most types at once; not building or road styles); code changes at the next launch.
- A Workshop copy of a mod is replaced by an enabled local folder with the same `id` and `workshopId` in its mod.json (the creator's working copy). Disable the local copy to run the published one.
- Don't rename items or change `id` after publishing: cities would lose the content. They keep its identity and show stand-ins: placed props and fences of a mod that isn't active show as cardboard placeholders, buildings of a missing style use their family's first style. The Mods window opens on a missing mod once, at the first load after it went missing (the city's next save remembers it was shown).
- Never put anything in `Source/` that must ship: it is not uploaded.
