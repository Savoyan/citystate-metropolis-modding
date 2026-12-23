# Pins: example code mod

A small but complete code mod: a tool button in the game's mods panel (above the demand panel), a tool that drops pins where you click, a key the player can rebind (P opens and closes the tool), options (size, visibility) saved for the player, pins saved with the city, a monthly event and a Harmony patch. Read `Mod.cs` top to bottom; [../Docs/CodeMods.md](../Docs/CodeMods.md) explains every part.

## Build and install

```
dotnet build -c Release -p:Deploy=true
```

- Needs the .NET SDK (6 or newer). The project references the game's own assemblies from your installation; if the game isn't in the default Steam library, add `-p:GameDir="D:\SteamLibrary\steamapps\common\Citystate Metropolis"`.
- `-p:Deploy=true` copies `PinsExample.dll` and `icon.png` to `Mods\Pins Example\` in the game's data folder. Start the game (code mods load at launch), load a city, open the demand panel and its mods button, click the pin button or press P (Settings > Input lists it under Mods). The game writes a `mod.json` with a new GUID into that folder the first time it sees it: keep it.
- To make your own mod from it: rename `AssemblyName` and `ModFolder` in the csproj (two mods with one assembly name can't both load), and the class names.
- To publish it: Mods > Create, pick your mod, give it a title, a description and a preview picture, then Publish on the Workshop.
