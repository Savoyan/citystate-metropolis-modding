using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

// A namespace of your own: the game's types are global (Utils, Settings...), and a type of yours with the same name
// would be confused with the game's in error reports.
namespace PinsExample
{
    // Example code mod for Citystate Metropolis: "Pins". A tool (button in the mods panel above the demand panel) drops pins on the ground where
    // you click, with a preview marker under the cursor (SGModDraw) that shows the speed of a vehicle there (the traffic hook);
    // a key the player can rebind opens and closes the tool; a window sets their size and visibility; the pins are saved with
    // the city; a monthly event and a Harmony patch show the other two ways to react to the game.
    // Build: dotnet build (see README.md), then copy the DLL into a mod folder.
    public class PinsMod : SGCodeMod
    {
        [Serializable]
        public class Settings { public float size = 4; public bool visible = true; }

        [Serializable]
        class SavedPins { public List<Vector3> positions = new(); }

        public static PinsMod Instance;
        public Settings settings;
        public SGModDraw preview;       // The tool's marker under the cursor
        public float vehicleSpeed = -1; // km/h of a vehicle under the cursor while the tool runs, -1 for none
        public SGModKey toolKey;        // Opens and closes the tool
        readonly List<Vector3> positions = new();
        readonly List<GameObject> pins = new();
        PinTool tool;
        Material pinMaterial;

        public override void OnLoad()
        {
            Instance = this;
            settings = SGModSettings.Load<Settings>(this);
            // A key the player can rebind in Settings > Input (under Mods, labelled "Pins Tool"), P until they do
            toolKey = SGModAPI.RegisterKey(this, "tool", "Pins Tool", KeyCode.P);
            Harmony.PatchAll(typeof(PinsMod).Assembly); // The [HarmonyPatch] classes of this DLL
            SGModAPI.MonthStarted += () => Log("A new month: " + World._.population + " residents.");
            // Every frame the traffic runs, once its jobs are done: the only moment to read (or change) TrafficManager's agents
            SGModAPI.TrafficUpdated += () =>
            {
                vehicleSpeed = -1;
                if (SGModAPI.ActiveTool != tool || TrafficManager.agentsNearCursor.Length == 0) return;
                vehicleSpeed = TrafficManager.allAgents[TrafficManager.agentsNearCursor[0]].speed * 3.6f; // m/s to km/h
            };
        }

        // Every scene start: build this scene's UI and objects (the previous scene's are gone). Per-city state is reset here
        // too: OnLoadData only runs for a save that holds data for this mod.
        public override void OnSceneReady()
        {
            // A clone of a game material: only shaders the game uses are in the build (a primitive's default material is not).
            // .color and .mainTexture name the shader's own colour and texture, whatever it calls them (here _Tint and _AlbedoMap).
            pinMaterial = new Material(Assets._.construction) { name = "Pin", color = new Color(1f, 0.35f, 0.2f), mainTexture = Texture2D.whiteTexture };
            preview = new SGModDraw(); // Drawings belong to the scene: the game clears them when it unloads
            GameObject host = new("Pins tool");
            tool = host.AddComponent<PinTool>();
            tool.enabled = false;
            host.AddComponent<PinKey>().tool = tool;
            Sprite icon = SGModAPI.LoadSprite(Path.Combine(Folder, "icon.png")); // Shipped next to the DLL
            // A general tool. One that belongs to a category of the tool bar uses SGModAPI.AddMenuButton(SGToolMenu.Transports, ...) instead
            // (Docs/CodeMods.md, "Where your buttons go"). Never add buttons to the game's bars yourself
            SGModAPI.AddToolButton(icon, "Pins: click the ground to drop a pin", () => SGModAPI.OpenTool(tool));
            positions.Clear();
            pins.Clear();
        }

        public override void OnLoadData(string folder)
        {
            string path = Path.Combine(folder, "pins.json");
            if (File.Exists(path)) foreach (Vector3 position in JsonUtility.FromJson<SavedPins>(File.ReadAllText(path)).positions) AddPin(position);
        }

        public override void OnSave(string folder)
        {
            if (positions.Count == 0) return; // Nothing written: no folder in the save
            File.WriteAllText(Path.Combine(folder, "pins.json"), JsonUtility.ToJson(new SavedPins { positions = positions }));
        }

        public override void OnSceneUnloading() => UnityEngine.Object.Destroy(pinMaterial); // The pins go with the scene; the material is ours

        public override void OnSettingsUI(SGModSettingsUI ui)
        {
            ui.AddHeader("Pins");
            ui.AddSlider("Size (m)", 1, 20, settings.size, value => { settings.size = value; Refresh(); });
            ui.AddToggle("Show pins", settings.visible, on => { settings.visible = on; Refresh(); });
            ui.AddButton("Remove all pins", () => { foreach (GameObject pin in pins) UnityEngine.Object.Destroy(pin); pins.Clear(); positions.Clear(); });
        }

        public void AddPin(Vector3 position)
        {
            positions.Add(position);
            GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.Destroy(pin.GetComponent<Collider>()); // Pins must not block the game's raycasts
            pin.GetComponent<MeshRenderer>().sharedMaterial = pinMaterial;
            pin.transform.position = position + Vector3.up * settings.size;
            pin.transform.localScale = Vector3.one * settings.size;
            pin.SetActive(settings.visible);
            pins.Add(pin);
        }

        void Refresh()
        {
            SGModSettings.Save(this, settings);
            for (int i = 0; i < pins.Count; i++)
            {
                pins[i].transform.position = positions[i] + Vector3.up * settings.size;
                pins[i].transform.localScale = Vector3.one * settings.size;
                pins[i].SetActive(settings.visible);
            }
        }
    }

    // The tool: enabled by SGModAPI.OpenTool, disabled by SGModAPI.CloseTool (the game's other tools and Escape call it).
    public class PinTool : MonoBehaviour
    {
        void Update()
        {
            if (SGInput._.GetSecondaryClick()) { SGModAPI.CloseTool(); return; } // Right click stops the tool, like the game's
            // The preview, redrawn each frame: a marker the size of a pin, and the speed of a vehicle under the cursor
            PinsMod mod = PinsMod.Instance;
            mod.preview.Clear();
            if (Raycaster.overUI) return;
            Vector3 point = Raycaster.hit.point;
            mod.preview.Marker(point, new Color(1f, 0.35f, 0.2f), mod.settings.size * 2);
            if (mod.vehicleSpeed >= 0) mod.preview.Label(point + Vector3.up * 3, Mathf.RoundToInt(mod.vehicleSpeed) + " km/h", Color.white);
            if (!SGInput._.GetActionDown(PlayerInputAction.PrimaryAction)) return;
            mod.AddPin(point);
            SGModAPI.Notify("Pin dropped");
        }

        void OnDisable() => PinsMod.Instance.preview.Clear(); // The tool closed: no preview
    }

    // Always on, unlike the tool: the Pins key opens the tool, or closes it while it runs. Down follows the game's own keys
    // (nothing while the player types in a text field).
    public class PinKey : MonoBehaviour
    {
        public PinTool tool;

        void Update()
        {
            if (!PinsMod.Instance.toolKey.Down) return;
            if (SGModAPI.ActiveTool == tool) SGModAPI.CloseTool();
            else SGModAPI.OpenTool(tool);
        }
    }

    // A Harmony postfix: runs after the game's monthly budget, without any special hook in the game.
    // Patches run inside the game's code, unguarded: an exception here would break the patched method (this one runs in the
    // coroutine that advances the days). Keep patch bodies in a try/catch.
    [HarmonyPatch(typeof(Budget), nameof(Budget.CashIn))]
    static class CashInPatch
    {
        static void Postfix()
        {
            try { PinsMod.Instance.Log("Budget cashed in."); }
            catch (Exception exception) { PinsMod.Instance.LogError(exception.ToString()); }
        }
    }
}
