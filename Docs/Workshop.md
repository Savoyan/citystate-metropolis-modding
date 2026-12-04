# Publishing on the Steam Workshop

Publishing happens in the game: **Mods > Create**, pick your mod, then the **Steam Workshop** section. Steam must be running.

## Before the first upload

- **Title** and **Description**: the Workshop page shows them. Every update replaces the page's title and description with the ones in the creator, so edit them there (BBCode works in the description).
- **preview.png** in the mod folder: square, 512 to 1024 px. **Use the last item preview** saves the creator's preview render as preview.png. A picture over 1 MB is converted to a JPG of at most 1024 px for the upload.
- **Visibility**: Private (only you), Friends only, Unlisted (anyone with the link) or Public. Start Private, check the page, then switch to Public, here or on the Steam page. An update sends the visibility only when you changed it in the creator since the last upload: otherwise the page keeps what you set on Steam (and the creator shows it).
- Build every content item: only built packages are uploaded.

## What is uploaded

A clean copy of the mod folder, made in `ModStaging/` next to the Mods folder: every file in the mod folder and its subfolders (`lib\`, `Loc\`, `Heightmaps\`, a code mod's own asset folders) of these types: `.csmpkg`, `.dll`, `.json`, `.png`, `.jpg`, `.txt`, `.md`, `.ogg`, `.wav`, `.fbx`. **Never `Source/`**: your item files and their FBX/PNG inputs stay on your computer. Other file types (a code mod's `.pdb`, work files) are left out.

Tags are set from what is uploaded: Props, Fences, Buildings, Roads, Vehicles, Terrain, Textures, Maps, and **Code** when the upload holds a DLL. A mod with code also gets a notice at the top of its description: "Contains code. It runs on your computer like any program: install it only if you trust its author. Code mods are not made or checked by the developer of Citystate Metropolis."

## First upload, updates

- The first **Publish** creates the Workshop item and writes its id into `mod.json` (`workshopId`) at once, so a failed upload never leaves an empty item behind: press Publish again and it updates the same item.
- Later uploads update that item. Write a **Change note** each time: subscribers see it.
- Keep `mod.json`: its `id` is what cities remember for your content (renaming a package file changes its identity, renaming the folder doesn't). Copying a mod folder to start a new mod keeps the old id: give the copy a new mod instead (New mod, then move your Source files). A first upload whose id is not a GUID gets a new GUID. A folder whose `workshopId` belongs to another account's item can update it only if you are one of its contributors on Steam; otherwise the upload is refused (make a New mod and move your Source files there).
- Steam asks new creators to accept the Workshop legal agreement once: the game opens the page. Until then your items stay hidden.

## Your copy and the Workshop copy

If you subscribe to your own mod, the local folder (same `id` and `workshopId`) runs instead of the downloaded one, so you can keep working on it. The Mods window shows the Workshop copy as "Replaced by the local copy". Disable your local copy to run the published one.

## Dependencies

List the Workshop ids your mod needs in `mod.json` (`"dependencies": ["123456789"]`). Each upload makes the page's required items match the list: new ids are added, removed ones are taken off.

## If an upload fails

The creator shows Steam's reason in plain words: account limits, Steam Cloud space, a password change in the last days, a timeout (try again)... A Steam error while checking an existing item stops the upload (it never creates a second item). Steam's own log: `Steam\logs\workshop_log.txt`.

## Players

The Mods window's **Get Missing Mods** button (shown when a loaded city uses mods that are not active) turns on the missing mods the player has, and subscribes to the others; an item the player turned off in the Steam client is turned back on.

- The window opens by itself once, at the first load of a city after one of its mods went missing; once the city is saved it stays closed for that mod (the missing line and the button stay in the window).
- Until the mod is back, its placed props and fences show as cardboard placeholders and its buildings use their family's first style. They keep their identity: when the mod returns, so does its content.
- If a mod stops a city from loading, start the game with the launch option `-nomods` (Steam > Properties > Launch Options): every mod is off for that launch and the Mods window says so. Turn the faulty mod off, then start the game normally.
