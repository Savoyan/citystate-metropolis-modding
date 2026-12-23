![Citystate Metropolis on the Steam Workshop](https://shared.fastly.steamstatic.com/community_assets/images/apps/2828020/37f99a2a53371c186e97f22689190603875c2d31.jpg)

# Citystate Metropolis modding kit

Documentation, an example code mod and AI-agent skills for modding [Citystate Metropolis](https://store.steampowered.com/app/2828020/), a city builder on Steam.

## What the modding tools let you do

Citystate Metropolis lets you make every kind of content (props, fences, complete building styles, roads and bridges, vehicles, terrain textures, maps and C# code mods) from plain Blender files and pictures, without installing Unity, learning an editor or tracking down a plugin. Every mod is a folder of plain files that the game builds in one step and publishes to the Steam Workshop. Every step also runs from the command line, so you can script your own pipeline, or let an AI assistant handle the repetitive parts.

- **An in-game creator**: export any vanilla model as a template, model over it, build, then preview a whole building or try your item live in your city.
- **A command line for scripts and agents**: `-modtemplate`, `-modbuild` and `-modcheck` write a JSON report and an exit code. A build never refuses an artistic choice: it notes what looks unusual and builds anyway.
- **Real code mods**: Harmony, an API for tools, windows, events, saving, settings, rebindable keys, road and object editing, drawing in the world and translation packs, plus a console that shows each mod's messages and which game methods mods patch.
- **Safe for players**: cities remember the mods they use, keep their content while a mod is off, and offer to download missing ones from the Workshop.

## A note on AI

**From the dev**

Citystate Metropolis is my game: I design it, direct it and play-test it myself. For the modding tools I worked with Claude, Anthropic's AI assistant, on the code and this documentation, following my design and under my review. Without that help, modding at launch would have been far more limited. I checked the UX and tested the tools carefully myself. If you run into an error or a quirk, please report it: that's how the tools get better.

**For modders**

Everything here is written for people first: every kind of mod can be made by hand, with Blender and an image editor. If you like working with an AI assistant, the kit supports that too (AGENTS.md and the skills). Either way, please publish mods you've tested and polished yourself: items that don't work, or are clearly unfinished, may be removed from the Workshop.

## How it works

You don't need Unity. Content mods (props, fences, building styles, roads, bridges, vehicles, terrain and atlas textures) are built **inside the game**, or from the command line, out of FBX models exported from Blender and PNG, JPG or TGA textures. Maps are heightmap PNGs. Code mods are C# DLLs with Harmony. Everything is published on the Steam Workshop from the game.

## Start here

1. Read the overview below: where mods live, the steps of a content mod, maps, code mods, saves.
2. Making models: [Docs/Blender.md](Docs/Blender.md) (axes, units, export, templates), then the content type you want in [Docs/Content.md](Docs/Content.md).
3. Writing code: [Docs/CodeMods.md](Docs/CodeMods.md) and the example project in [CodeExample/](CodeExample/).
4. Publishing: [Docs/Workshop.md](Docs/Workshop.md).

## What's here

| Path | What it is |
|---|---|
| [AGENTS.md](AGENTS.md) | The guide for AI coding agents: file formats, item files, the command-line build loop (`-modtemplate`, `-modbuild`, `-modcheck`) and its JSON report |
| [Docs/Blender.md](Docs/Blender.md) | How a Blender model maps to the game, what the importer does, templates |
| [Docs/Content.md](Docs/Content.md) | Every content type, its keys and its rules |
| [Docs/CodeMods.md](Docs/CodeMods.md) | C# mods: project setup, the `SGCodeMod` class, events, tools, UI kit, saving, settings |
| [Docs/Workshop.md](Docs/Workshop.md) | Publishing and updating on the Steam Workshop |
| [CodeExample/](CodeExample/) | "Pins", a complete example code mod (tool button, tool, options, saved data, Harmony patch) |
| [Skills/citystate-building-style/](Skills/citystate-building-style/SKILL.md) | AI-agent skill: modeling a building style in Blender (blocks, LOD1, UVs, prop anchors, art direction) |
| [Skills/citystate-props/](Skills/citystate-props/SKILL.md) | AI-agent skill: props and fences in Blender on the shared Prop_0 atlas |

## Working with an AI assistant

- **AGENTS.md first.** It tells an agent everything it needs to write a mod's files and build them without clicking through the game: the mod folder, item files, the command line, the report, the pitfalls. Many agents read an `AGENTS.md` at the root of the folder they work in: open your agent in a clone of this repository, copy AGENTS.md (and the Docs folder it links to) into your work folder, or tell the agent to read it.
- **Skills for Blender work.** `Skills/` holds two skills in the Claude Code format (a folder with a `SKILL.md`). For Claude Code, copy both folders into `%USERPROFILE%\.claude\skills\` (every project) or into `.claude\skills\` of your work folder: Claude loads one when the task matches its description. For other agents, give them the `SKILL.md` (plain Markdown) as instructions. An agent that drives Blender (through Python or a Blender connection) follows them the same way.
- **The docs win.** Where a skill and the docs differ, the docs describe the game as it is.
- Tell the agent where the game is installed and where your mod folder is (`%USERPROFILE%\AppData\LocalLow\Andy Sztark\Citystate Metropolis\Mods\<your mod>`). It builds and checks with the game itself (`-modbuild`, `-modcheck`) and reads the report: it never needs Unity.

---

## Modding Citystate Metropolis

You don't need Unity to mod the game. Content mods are made **inside the game** (or from the command line) out of **FBX models from Blender** and **PNG, JPG or TGA textures**. Code mods are **C# DLLs** with Harmony. Everything can be shared on the **Steam Workshop** from the game.

- [Blender.md](Docs/Blender.md): exporting models (axes, units, origin, UVs, templates).
- [Content.md](Docs/Content.md): every content type, its fields and its rules.
- [CodeMods.md](Docs/CodeMods.md): C# mods, the mod API, the UI kit, the example project.
- [Workshop.md](Docs/Workshop.md): publishing and updating your mods.
- [AGENTS.md](AGENTS.md): the same, written for an AI coding agent working on your mod (file formats, commands, the build loop).

### Where mods live

`%USERPROFILE%\AppData\LocalLow\Andy Sztark\Citystate Metropolis\Mods\` (the Mods window has an **Open Folder** button). Each subfolder is one mod:

```
Mods/
  My Street Furniture/
    mod.json            title, description, author, version, id (created by the game: keep it)
    preview.png         square picture for the Workshop and the Mods window (under 1 MB)
    Bench.csmpkg        built content items (one package per item)
    Lamp.csmpkg
    MyMod.dll           a code mod (optional)
    Loc/French.json     translations for a code mod (optional)
    Heightmaps/*.png    maps (optional)
    Source/             your work files: FBX, PNG, one <item>.json per content item. Never uploaded.
  disabled.txt          the mods you turned off
```

Subscribed Workshop mods live in Steam's own folder and appear in the same list.

### Making a content mod

1. Open the game, **Mods > Create**, type a name, **New mod**. The game creates the folder with its `mod.json` and `Source/`.
2. Put your FBX and PNG files in `Source/` (subfolders are fine).
3. **Add** a content item: choose its type (prop, building style, road, vehicle...) and a name.
4. Fill its form. **Export template** writes the vanilla model and textures to start from.
5. **Build** writes `<item>.csmpkg` and reports what it found. **Preview** shows it. **Try in city** (where offered) shows it in the loaded city right away.
6. Content loads at the next city load: **Mods > Installed > Save and Reload City**.
7. Give the mod a preview picture and a description, then **Publish on the Workshop**.

### Maps

A map mod is a mod folder with black-and-white heightmap PNGs in `Heightmaps/`. Black is 0 m and white is 1500 m (the game's height limit); 1 px is 1 m, and the top of the image is the top of the new-map preview.

- **Best: a square 16-bit grayscale PNG, 8193 x 8193 px** (the map is 8192 m wide). Make it in any terrain tool (Gaea, World Machine, World Creator, Blender) or from real elevation data.
- **Any other PNG is read too:** other sizes are resampled to 8193 x 8193 (a non-square image is stretched square); 8-bit works but its 256 height steps (5.9 m each) show as terraces; RGB and RGBA are read as their gray level (alpha ignored); palette, interlaced and 1-4 bit PNGs go through Unity's image decoder at 8 bits. What the game changed is noted in `Player.log` (lines starting with `[MOD] Heightmap`). Only a file that can't be read as an image at all is refused, with the reason on the panel's status line.
- PNGs in the game's own `Heightmaps\` folder are listed too (handy for tests before making a mod). Press **Refresh** in the panel after adding or saving a file there or in a mod's `Heightmaps/` folder. A file is decoded once (a second or two at 8193 px) and again whenever it is saved again.

In the new-map panel, turn on the custom heightmap mode and pick the file: the preview shows it at the panel's sea level. The **Sea** slider sets the sea height (40 m by default, up to 50 m higher or lower); **Forest density** and the **seed** still apply (the game grows the flora and paints the ground on your heights). The procedural controls (map type and style, mountains, mountain height, rivers, river size, coastline, erosion, roughness) are greyed out: the heightmap is used as it is, without erosion. A heightmap gets no rivers of its own: players draw them with the river tool, and valleys you carve for them are where rivers look best.

### Code mods

A DLL in a mod folder with one public class deriving from `SGCodeMod`. See [CodeMods.md](Docs/CodeMods.md) and the example project in `CodeExample/`. The game has a place for mod buttons in each category of the tool bar, and one for general tools: [Where your buttons go](Docs/CodeMods.md#where-your-buttons-go). Code mods run like any program on the player's computer: the game shows a "Contains code" badge and a warning, and the Workshop page gets a notice.

### Saves and missing mods

Cities remember which mods their content comes from. Loading a city without one of them works: the missing pieces show as stand-ins (and keep their identity, so they come back when the mod returns), and the Mods window lists what's missing with a Subscribe button.
