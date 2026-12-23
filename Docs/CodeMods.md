# Code mods

A code mod is a .NET DLL in a mod folder. The game loads it at launch, creates its one public class deriving from `SGCodeMod`, and gives it [Harmony](https://harmony.pardeike.net/) to change any game method. Start from the example project: [../CodeExample](../CodeExample) (`Mod.cs`). To build or change roads by code, see [Editing.md](Editing.md).

Code mods run like any program on the player's computer. The game shows a "Contains code" badge and a warning in the Mods window; the Workshop page gets a notice. Players can turn each code mod off (it takes effect at the next launch). If a code mod breaks the game at launch: in Steam, right-click the game > Properties > General > Launch Options, type `--no-code-mods` (code mods off) or `-nomods` (every mod off), start the game from Steam, turn the mod off in the Mods window, then clear the launch option.

## Project setup

- Target `netstandard2.1`, C# 9. Reference the game's assemblies from `<game>\Citystate Metropolis_Data\Managed\` (all `*.dll` except `System*`, `mscorlib`, `netstandard`, `Microsoft.*`) with `Private=false`: the example csproj does it with one wildcard.
- The game's code is in `Assembly-CSharp.dll` (global namespace, nearly everything public). Read it with ILSpy or dnSpy. Put your own types in a namespace (the example uses `PinsExample`): a type named like a game type (`Utils`, `Settings`...) would be confused with it in error reports, so the game ignores such names when it attributes exceptions. Separate assemblies: `0Harmony` (Harmony 2.2.2), Unity's modules, `Unity.TextMeshPro`, `UnityEngine.UI`, `Unity.Mathematics`, `Unity.Collections`, `Dreamteck.Utilities`, `MemoryPack`.
- One mod = one folder; every top-level DLL is loaded. Exactly one public non-abstract class may derive from `SGCodeMod`. Give your assembly its own name (rename `AssemblyName` in the example's csproj).
- Third-party libraries go in `lib\`: they load when your code first needs them. A library already loaded by another mod is shared (the first copy wins). Never ship the game's own assemblies (`Assembly-CSharp.dll`, `UnityEngine.*.dll`, `0Harmony.dll`...): the game skips them with a warning. Native DLLs are skipped too.
- Your DLL is loaded from memory: `Assembly.Location` is empty. Use `Folder` for your files.
- Changes to a DLL take effect at the next launch. The file is not locked while the game runs.
- A mod folder without `mod.json` gets one with a new GUID the first time the game sees it (the example's `-p:Deploy=true` folder, for instance): keep it, the id is your mod's identity (settings folder, saved city data, Workshop).

## The SGCodeMod class

```csharp
public class MyMod : SGCodeMod
{
    public override void OnLoad() { }                        // Once per launch, before any scene: install Harmony patches here (Harmony.PatchAll(typeof(MyMod).Assembly))
    public override void OnSceneReady() { }                  // Every scene start, before a saved city is rebuilt: build your UI and objects here, reset per-city state
    public override void OnLoadData(string folder) { }       // A loaded city's folder for this mod (what OnSave wrote), before OnCityReady; only when the save has one
    public override void OnCityReady(bool loadedFromSave) { } // The city runs (false = a new city)
    public override void OnSave(string folder) { }           // Write files into folder: they are saved with the city, atomically
    public override void OnSceneUnloading() { }              // The scene is going (every city load reloads the scene)
    public override void OnSettingsUI(SGModSettingsUI ui) { } // Your options in Mods > Installed > Options
}
```

Properties: `Mod` (title, folder, manifest), `Folder` (read-only for Workshop items: never write there), `SettingsFolder` (writable, kept across updates), `Harmony` (id `sgiii.<mod id>`), `Log` / `LogWarning` / `LogError` (to `Player.log` prefixed with your mod's name, and to the mod console).

The calls above, the events and your settings callbacks are wrapped: an exception is logged with your mod's name, shown in the mod console and counted in the Mods window, the game keeps running. **Your Harmony patches and MonoBehaviours are not**: an exception in a patch breaks the game method it patches (a patch on a simulation method can stop the city's days). Keep patch bodies in a `try`/`catch` (the example does), or add a Harmony `Finalizer`. Exceptions from your code still count against your mod in the Mods window. If `OnLoad` throws, your Harmony patches, event handlers, Escape handlers, keys and content types are removed and the mod shows as failed.

## Saving data with the city

`OnSave(folder)` writes into `<save>\core\mods\<mod id>\`; `OnLoadData(folder)` gets it back. A city saved with your mod loads fine without it, and its later saves keep your folder (also while your mod is disabled or failed to load), so the data is there when your mod returns. If your `OnSave` throws, the save keeps your data from the previous save instead of a half-written folder. `OnSave` runs in the same frame the game captures its lots and date, so data keyed by lot index matches the saved city. Write small files; use `JsonUtility` or your own format.

`OnLoadData` runs only when the save holds your folder, and your `SGCodeMod` instance lives for the whole launch: reset per-city state in `OnSceneReady`, or city A's data leaks into city B.

## Settings

```csharp
[Serializable] public class Settings { public float size = 4; public bool visible = true; }
Settings settings = SGModSettings.Load<Settings>(this);   // In OnLoad (defaults when the file is missing or unreadable)
SGModSettings.Save(this, settings);                       // After a change (written safely: never leaves an empty file)

public override void OnSettingsUI(SGModSettingsUI ui)
{
    ui.AddHeader("My mod");
    ui.AddSlider("Size", 1, 20, settings.size, v => { settings.size = v; SGModSettings.Save(this, settings); });
    ui.AddToggle("Visible", settings.visible, on => { ... });
    ui.AddDropdown("Mode", new[] { "A", "B" }, 0, i => { ... });
    ui.AddInput("Name", "", text => { ... });
    ui.AddButton("Reset", () => { ... });
}
```

## Events (SGModAPI)

`PassCompleted` (each simulation pass over every lot), `DayPassed` (`World._.day` is 0-29; on the first day of a month `MonthStarted` comes first), `MonthStarted`, `LotBuilt(LotUnit)` (a building finished: not during a city load), `LotRemoved(LotUnit)` (just before a lot is destroyed), `RoadNetworkChanged` (roads/junctions changed and the traffic network was rebuilt: not during a city load), `TrafficUpdated` (every frame, see [Traffic](#traffic)). Each handler runs in its own try/catch. Subscribe once in `OnLoad`.

For anything else, Harmony: a `Postfix` on a game method runs after it. Burst-compiled code (the traffic jobs) cannot be patched. Coroutines (`IEnumerator` methods such as `LotUnit.ConstructBuilding`) run their body later: patch the moment you need with `AccessTools.EnumeratorMoveNext`, or use the events above.

## Traffic

The vehicles and walkers move in Burst jobs that run during the frame: their data is safe to touch only between the end of those jobs and the next frame's schedule. `SGModAPI.TrafficUpdated` is raised exactly there, on the main thread, once per frame while the city's traffic runs (also while the game is paused):

```csharp
SGModAPI.TrafficUpdated += () =>
{
    for (int i = 0; i < TrafficManager.agentsNearCursor.Length; i++)
    {
        TrafficAgent agent = TrafficManager.allAgents[TrafficManager.agentsNearCursor[i]];   // A struct: a copy
        Log(agent.speed * 3.6f + " km/h");
    }
};
```

At that moment (static fields of `TrafficManager` unless noted):

- **Read freely**: `allAgents` (the first `TrafficManager._.allAgents_nextAvailableIndex` entries; `lanePosition`, `rotation`, `speed` in m/s, `state`, `agentTypeIndex`, `homeLotIndex`, `isVisible`...), this frame's lists `visibleAgents`, `agentsNearCursor` (visible agents within 2 m of the cursor), `agentsForMainThread`, `busesAtStop`, `TrafficManager._.GetTrafficData()` (agent indices per lane node, this frame's), `allNodes`, `allNodeCongestion`, `allPaths`, `signals`, `gameTick`.
- **Change with care**: an agent is a struct, so copy it, change it and write it back (`TrafficManager.allAgents[i] = agent`). The jobs own its motion: `percentTraveled`, `speed`, `start`/`destination`, `state` are rewritten next frame or can strand the agent. `maxSpeed` holds until the agent's next road (the game sets it per road from `TrafficNetwork.roadDrivingSpeeds`).
- **Never**: resize or dispose the native arrays and lists, or keep them across frames (`ResizeAllAgentsArray` replaces `allAgents`); add or remove agents yourself (households own them). Outside `TrafficUpdated` (in `Update`, a coroutine, another thread) any access races the jobs.

The handlers run every frame: keep them short and allocation-free, and loop over lists like `visibleAgents` rather than all 200,000 agents.

## Drawing over the city (SGModDraw)

Selection outlines, previews, markers and short labels in world space, in the game's line style (the lot outlines' and road guides' shader: soft edges, never thinner than a few pixels when zoomed out, dimmed where buildings or terrain cover them):

```csharp
SGModDraw preview = new SGModDraw();                       // In OnSceneReady: one per thing you show
preview.Clear();                                           // Then add shapes; they stay on screen until the next Clear
preview.Line(a, b, Color.yellow, 1);                       // Width in metres
preview.Polyline(points, Color.cyan, 0.5f, closed: true);  // An outline
preview.Circle(center, 30, Color.white);
preview.Marker(point, Color.red, 8);                       // A ring with a dot, 8 m across
preview.Label(point + Vector3.up * 5, "Selected", Color.white);
preview.visible = false;                                   // Hidden, content kept
preview.Dispose();                                         // Gone for good
```

- Lines are flat ribbons whose width lies across the ground: draw them on or above the terrain (`Raycaster.hit.point`, lot corners...). A vertical line shows edge-on.
- A drawing costs one draw call; its mesh is rebuilt once, in the frame after you change it, so a static selection costs almost nothing, and a cursor preview can be cleared and refilled every frame (`Update` of your tool, as the example does). Nothing runs while no drawing has content.
- Labels use the game's UI font, centred above their point, and hide behind the camera. Keep them short and few (each is a UI text placed every frame).
- Drawings belong to the scene: the game clears all of them when the scene unloads. Create yours in `OnSceneReady`, and clear a tool's preview in its `OnDisable`.

## Where your buttons go

The game keeps two places for mod buttons. Use them for every button that opens your mod: they never cover the game's buttons or another mod's, they scroll when many mods are installed, and they stay valid when an update adds buttons to the game.

```csharp
// In OnSceneReady
Sprite icon = SGModAPI.LoadSprite(Path.Combine(Folder, "icon.png"));
SGModAPI.AddMenuButton(SGToolMenu.Utilities, icon, "My parking lots", () => SGModAPI.OpenTool(tool));   // In a category (Early Access v1.3 or later)
SGModAPI.AddToolButton(icon, "My tool", () => SGModAPI.OpenTool(tool));                                  // In no category (every version)
```

| Your mod adds | Call | Where the player finds it |
|---|---|---|
| Roads, road editing, traffic, transit | `AddMenuButton(SGToolMenu.Transports, ...)` | Transports bar > mods button |
| Zones, lots, homes, shops, offices, industry | `AddMenuButton(SGToolMenu.Zoning, ...)` | Zoning bar > mods button |
| Schools, health, police, other public services | `AddMenuButton(SGToolMenu.Services, ...)` | Services bar > mods button |
| Power, water, waste, public parking | `AddMenuButton(SGToolMenu.Utilities, ...)` | Utilities bar > mods button |
| Parks, sports, props, fences, paths | `AddMenuButton(SGToolMenu.Recreation, ...)` | Recreation bar > mods button |
| Terrain, water, plants | `AddMenuButton(SGToolMenu.Landscaping, ...)` | Landscaping bar > mods button |
| Anything else: a general tool (move, copy), a window, statistics, cheats | `AddToolButton(...)` | Demand panel > mods button |

- **Never place a button in the game's bars or panels yourself**: no `Instantiate` of a game button, no `CreateIconButton` under `ToolManager._.transportParent`, `utilityParent` and the like, no floating button on the screen, no section button of your own in the main bar. The bars are nearly full: with a few mods, or after a game update, such buttons end up off the screen or on top of each other.
- One button per tool. A mod with many options opens one [window](#ui-kit-sgmoduiresources) instead of adding many buttons.
- An option that only makes sense inside a game panel (a setting of the road panel, for instance) may stand in that panel. Everything that opens a tool or a window goes through the two calls above.
- The icon: a square PNG with a transparent or dark background, 128 x 128 px or more. It is shown at 128 (category) or 104 (mods panel) canvas units; the game sets the size and the place. The text is the button's tooltip.
- Both calls return the `Button`: hide it with `SetActive(false)` or destroy it later. The game shows a mods button only where at least one mod has a visible button.
- A tool opened with `OpenTool` from a category's list leaves the bar and the list open, and a gold frame marks its button while it runs. If your button turns on the game's lot tool or road tool, the list closes by itself: their panels use the same place.
- `AddMenuButton` and `SGToolMenu` exist since **Early Access v1.3**. If the compiler doesn't find them, the installed game is older: use `AddToolButton` until the update. In v1.2 and earlier, `AddToolButton` shows its buttons in a strip above the bottom bar.
- **Your mod already adds buttons to the game's bars?** Replace that code (cloning, measuring the last button, anchoring) with one `AddMenuButton` call per button and delete the rest. Keep your tool and window code.

## Tools

```csharp
PinTool tool = new GameObject("My tool").AddComponent<PinTool>(); tool.enabled = false;   // In OnSceneReady
SGModAPI.AddToolButton(SGModAPI.LoadSprite(Path.Combine(Folder, "icon.png")), "My tool", () => SGModAPI.OpenTool(tool));
```

`SGModAPI.OpenTool(behaviour)` closes the game's tools and enables yours; the game's tools, Escape and `SGModAPI.CloseTool()` disable it. While it runs the camera's left-drag rotation and the building inspector stay off. Stop on right click like the game's tools: `if (SGInput._.GetSecondaryClick()) SGModAPI.CloseTool();`. The buttons show once a city runs (not on the new-map panel), and `OpenTool` does nothing before that. Which call to use for the button: [Where your buttons go](#where-your-buttons-go).

Input: `SGInput._.GetActionDown(PlayerInputAction.PrimaryAction)` (the player's left click), `SGInput._.GetSecondaryClick()`, `SGInput._.GetUndoDown()` (the game's Undo, Ctrl+Z by default), your own keys ([Keys](#keys)). The mouse: `Raycaster.hit` (terrain point under the cursor), `Raycaster.ray`, `Raycaster.overUI`, `Raycaster.targetLot`, `Raycaster.targetObject` (lot, road or prop under the cursor).

## Keys

```csharp
SGModKey toolKey = SGModAPI.RegisterKey(this, "tool", "Pins Tool", KeyCode.P);   // In OnLoad: id, label, default key
if (toolKey.Down) { ... }                                                         // In an Update of yours, every frame
```

- Each key gets a row in Settings > Input, under **Mods** (after the game's Mod Console key), in registration order, with your label. The player rebinds it there like the game's keys (click the row, press a key; Escape or a left click cancels, so the left mouse button can't be bound), and Reset Input Bindings brings back your default. As for the game's keys, nothing stops two actions from sharing a key: pick a default the game doesn't use (its keys are listed on that screen), and a label that says which mod it belongs to.
- `Down` (pressed this frame), `Held` and `Up` (released this frame) follow the game's keys: always false while the player types in a text field or the Mods window is open. `key` is the player's binding, `defaultKey` yours; `SGInput._.FormatInputKey(toolKey.key)` names it in the player's language (for a tooltip).
- `id` is yours, unique within your mod (the game prefixes it with your mod's id). Keep it: the player's binding is saved under it with the game's settings (not with cities), and stays while your mod is off or uninstalled.
- Register in `OnLoad`. The rows are made when a scene starts, so a key registered later shows from the next city load; registering an id again returns the same key. The label is shown as written (the game's texts don't exist yet in `OnLoad`).
- A `MonoBehaviour` of yours reads it: a disabled tool doesn't run its `Update`, so the example adds a small always-on component that opens and closes its tool.

## UI kit (SGModUIResources)

The game's own controls, created by code. **Placement**: every control is anchored at its parent's top-left; x, y, width, height are in canvas units of a 3840 x 2160 screen (any resolution scales), y going down. Backgrounds, buttons, fields, dropdowns and lists are 9-sliced: any size keeps their borders. Standard height 64, text 30.

```csharp
SGModUIResources kit = SGModUIResources._;
RectTransform window = kit.CreateWindow("My mod", 1200, 800, out RectTransform content);  // Draggable, close button, Escape closes it
kit.CreateLabel(content, "Hello", 0, 0, 600, 64);
kit.CreateButton(content, "Do it", 0, 80, 400, 64, () => { });
kit.CreateToggle(content, "Option", true, 0, 160, 600, on => { });
kit.CreateSlider(content, 0, 10, 5, 0, 240, 600, v => { });
kit.CreateDropdown(content, new[] { "One", "Two" }, 0, 0, 320, 600, i => { });
kit.CreateInput(content, "text", 0, 400, 600, 64, TMPro.TMP_InputField.ContentType.Standard, text => { });
kit.CreateScrollList(content, 0, 480, 1100, 200, out RectTransform rows);
RectTransform row = SGModUIResources.AddRow(rows, 64);                                        // Rows stack from the top
kit.CreateIconButton(content, sprite, 1040, 0, 64, () => { }, "Tooltip text");                // In your windows only: see "Where your buttons go"
SGModUIResources.SetTooltip(anyControl, "Tooltip text");
SGModUIResources.Place(control, x, y, width, height);                                        // Move or resize later
```

Windows have their own canvas (changes don't rebuild the game's UI). `SGModAPI.Notify("text")` shows a short message at the cursor.

## Texts in the player's language, and translations of the game

Put `Loc\<Language>.json` files in your mod folder: `{"entries":[{"key":"mymod.title","text":"Pins"}]}`, one file per language, named exactly: English, French, Portuguese Brazil, Simplified Chinese, Russian, German, Spanish, Japanese, Italian, Polish, Korean, Turkish, Dutch, Thai. `Loc._.Text("mymod.title")` returns the text in the player's language, else English. Prefix your keys with your mod's name. `Loc._.Language` is the current language.

**Translation packs.** A mod's text in the player's language replaces the game's own text for the same key, so a mod can translate the game, or reword it, one language at a time: `Loc\Polish.json` with the game's keys and your texts. No DLL is needed: a mod folder with only `mod.json` and `Loc\` is a translation pack (publish it like any mod). A mod's English file only fills keys the game doesn't have (it can't replace the game's English in another language). Two mods with the same key: the later one in load order wins (local folders alphabetically, then Workshop items).

- The game's texts: start the game once with the launch option `-modexporttexts "C:\path\My Pack"` (Steam > Properties > Launch Options; remove it afterwards). It writes every language's file, with every key, into `My Pack\Loc\` and quits; keys not yet translated hold the English text. Keep the file of your language, delete the others, translate. Keep `{0}`, `{1}` placeholders and rich-text tags such as `<b>` exactly as they are.
- Texts load at launch (also with `--no-code-mods`; not with `-nomods`): restart the game after enabling a pack or changing its files.
- A file that can't be read is reported in the mod console under your mod; the rest still loads.

## Assets

`SGModAPI.LoadTexture(path)`, `SGModAPI.LoadSprite(path)`, `SGModAPI.LoadMesh(path)` (an FBX from Blender, game space), `SGModAPI.LoadAudio(path, clip => ...)` (OGG or WAV). Materials: clone a game material (for example `new Material(Assets._.construction)`; set its colour and texture with `material.color` and `material.mainTexture`, which name whatever the shader calls them) rather than `Shader.Find` or a primitive's default material: only shaders the game uses are in the build, and `GameObject.CreatePrimitive` objects are invisible in the released game until you give them a game material (the example does).

## Your own content type

Subclass `SGModCategory` (see the game's `SGModProp.cs` and friends in ILSpy) and call `SGModCategories.Register(new MyCategory())` in `OnLoad`: the creator offers it and packages of that category load like the game's. Only the game's own categories are found automatically. Give it an `Id` of your own (prefix it with your mod's name): an Id that already exists, the game's or another mod's, is refused with a warning in `Player.log`. Override `Tags` to give its packages Workshop tags (from the game's list: Props, Fences, Buildings, Roads, Vehicles, Terrain, Textures, Maps); without tags, the Mods window names the type with your `Label`.

## The mod console

Mods > Installed > **Console**, or the Mod Console key anywhere in the game (**F7** unless the player changed it in Settings > Input), opens the mod console: one place for everything about mods this launch.

- **Log tab**: what each code mod logged (`Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, exceptions, and `Log`/`LogWarning`/`LogError`), the game's mod-loading lines, and each mod's load problems (content that didn't load, a code mod that failed to start). A line belongs to your mod when its stack trace runs through your code (any type of your DLLs: name them in your own namespace), so a game method your patch calls is logged under your mod too. Filter by mod and by severity; the same line repeated shows once with a count (a mod throwing every frame doesn't flood it). Click a line for its full text and stack trace. **Copy** puts the shown lines (with stack traces for warnings and errors) on the clipboard for a bug report; **Clear** empties the log. The last 2000 lines are kept; lines logged from other threads are only in `Player.log`.
- **Harmony Patches tab**: every game method patched with Harmony, each prefix, postfix, transpiler and finalizer with the mod that owns it (the mod whose DLL holds the patch method, else the Harmony id), its priority when not the default, and prefixes that can skip the original (they return `bool`). Methods patched by 2 or more mods are highlighted; likely conflicts come first in red: two mods' transpilers on one method, or a skipping prefix on a method another mod patches too. Patches that failed (a `HarmonyException` in `OnLoad` or later) are listed under the summary. **Copy Report** puts the whole report, with the list of code mods and their state, on the clipboard.
- The loading screen only counts mod problems and points at the console; each mod's row in the Mods window shows its own.

## Rules of thumb

- **Scale**: the game runs 10,000 lots and 200,000 vehicles. Never loop over all lots or vehicles every frame; spread work over frames; avoid allocations in patches of methods called per lot.
- **Threads**: game objects only on the main thread. The traffic data (`TrafficManager.allAgents`) is written by jobs during the frame: touch it only in `SGModAPI.TrafficUpdated` ([Traffic](#traffic)).
- **Updates**: game updates can change any method your patches rely on. The API on this page is kept stable; Harmony patches are yours to maintain.
- **Logs**: `%USERPROFILE%\AppData\LocalLow\Andy Sztark\Citystate Metropolis\Player.log`.
