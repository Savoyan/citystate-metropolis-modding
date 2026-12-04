# Editing the city by code

`SGModEdit` lets a code mod edit what the player built, the way a "Move It" tool does: read the road network, move junctions, reshape, add and remove roads, move, turn, add and remove props and fences, remove lots. Every edit is checked with the rules of the game's own tools and returns `false` with a plain English reason when refused. Read [CodeMods.md](CodeMods.md) first (mod class, tool slot, input).

```csharp
if (!SGModEdit.TryMoveJunction(junction, target, out string error)) SGModAPI.Notify(error);
SGModEdit.Commit(); // Finishes the road edits: traffic, colliders, ground
```

No edit charges or refunds money. The bulldozer's prices are `Bulldozer.DemolitionCost(target)` and a road's construction cost is its length x `RoadManager._.GetRoadUpkeepRate(roadData)` x `Budget.ROAD_COST` (x `Budget.BRIDGE_COST` for a bridge); charge with `Budget._.Charge(amount)` (negative refunds) if your tool should.

## The road network

Each road is **one cubic Bezier curve** from its start junction to its end junction: four control points `start, startHandle, endHandle, end`, with `start` and `end` at the junction centres. The road drawn stops short of each junction by the junction's cut; junctions are rebuilt around their roads automatically. A junction with one road is a dead end, with two roads that continue each other a plain joint (no surface).

```csharp
for (int i = 0; i < SGModEdit.RoadSlots; i++)
    if (SGModEdit.TryGetRoad(i, out SGModEdit.Road road)) { /* road.start, road.startHandle, road.endHandle, road.end, road.width... */ }
for (int i = 0; i < SGModEdit.JunctionSlots; i++)
    if (SGModEdit.TryGetJunction(i, out SGModEdit.Junction junction)) { /* junction.center, junction.roads... */ }
```

| Member | |
|---|---|
| `Road` | `index`, `start`, `startHandle`, `endHandle`, `end`, `startJunction`, `endJunction`, `width` (6/12/18/24 m), `style` (index in `Assets._.RoadMeshes(width)`), `bridge`, `tunnel`, `length` (drawn plan length, metres; -1 until the commit after a new road), `spline` (the game object) |
| `Junction` | `index`, `center`, `roads` (road indices; a road with both ends here is listed twice), `surface`, `bridge`, `tunnel`, `intersection` (the game object) |
| `RoadSlots`, `JunctionSlots` | Slots run 0..n-1; some are empty (`TryGet...` returns false) |
| `RoadAt(point)` | The road whose drawn curve passes within 1 m of a point (3D: a bridge and the road under it differ), -1 when none |
| `JunctionAt(point, radius = 2)` | The junction nearest a point within radius (3D), -1 when none |
| `PointOn(road, t)` | A point of a road's curve, t from 0 to 1 |
| `StraightHandles(start, end, out h0, out h1)` | The handles of a straight road, as the road tool lays them (an even grade) |
| `GroundHeight(point)` | The terrain height under a point |
| `TryGetProp(prop, out PropData)`, `TryGetFence(fence, out FenceData)` | A placed prop's or fence's saved data |

Under the cursor: `Raycaster.targetObject` is the road (a `SplineComputer` with `roadData`), fence (a `SplineComputer` without), prop (a `GameObject`) or lot (`LotUnit`); `road.allRoadsIndex` is its index. All props: `DataManager._.allProps` (`.data`, `.go`); all fences: `DataManager._.allFences`; all lots: `LotManager.lots`. A lot's road: `lot.data.accessAllRoadsIndex`.

## Road edits

| Call | What it does |
|---|---|
| `TryMoveJunction(junction, position, out error)` | Moves a junction and its roads' ends there, `y` included (`GroundHeight` gives the ground). Each road keeps its far end and the handle there; the handle at this end moves with it; a straight road stays straight. An end that changes level becomes what the road tool would make there: a tunnel node under the ground, a bridge end more than 1.5 m above it or over water, else a ground end. Moving onto another junction does not join them. |
| `TrySetRoadCurve(road, startHandle, endHandle, out error)` | Reshapes a road with new handles; its ends stay at their junctions. |
| `TryAddRoad(start, startHandle, endHandle, end, width, style, out Road added, out error)` | Builds a road of a style. Each end connects like the road tool's anchors: to a junction whose centre is within 1 m, else onto a road passing within 1 m (split there), else as a new dead end. It never merges into a dead end it meets (the road tool does): it stays its own road, so removing it undoes it. No ramps or lane anchors. |
| `TryRemoveRoad(road, out Road removed, out error)` | Removes a road as the bulldozer does (its lots lose their road; two roads left continuing each other join). Commits at once. |
| `Commit()` | Finishes the road edits made so far. |

Road edits are **applied at once** (curves, junctions, lots and bus stops measured again on the new curves) and **finished by `Commit()`**: stubs shorter than a lot cell join the road they continue, the traffic network is rebuilt (`SGModAPI.RoadNetworkChanged` is raised), colliders are made, the ground is shaped, bridges over a moved or new road lose the pillar standing in it. If you don't call `Commit()`, it runs at the end of the frame. The game's own tools end with the same commit (`RoadManager._.CommitRoadEdits`).

### Rules checked (the road tool's own)

| Rule | Refused when |
|---|---|
| City | No city runs yet (edit from `OnCityReady` on), or the road tool is still building a road (try again next frame) |
| Length | A road's ends lie less than a lot cell (6 m) apart in plan |
| Curve | Its radius drops under half the road's width somewhere (the road would fold over itself) |
| Grade | Its steepest 4 m climbs more than 30% (streets), 45% (footpaths, pedestrian streets), 15% (high-speed roads): `RoadTool._.maxGrade`, `maxGradeWalkway`, `maxGradeHighspeed` |
| Water | A new or moved end on open ground stands less than 1 m above water near it (`endWaterClearance`). A road crossing water becomes a bridge, as with the road tool |
| Tunnels | An approach dug more than 15 m deep; a tunnel tube out of the ground for more than 12 m |
| Space | A road, junction, building, lot, sidewalk, prop or fence overlaps it by more than 1 m (roads and junctions only when their decks are less than 5 m apart in height; a tunnel passes 3 m under buildings). The roads being reshaped never block their new shape, the junctions it connects to never block it |
| Capacity | `TryAddRoad`: the city has reached the road limit |

Steepness and space are checked on every road a move reshapes, also roads built before those rules: an old road steeper than the limit can't be moved until it gets gentler. A wider style clearing lots (Change Style) is not offered.

## Props, fences, lots

| Call | |
|---|---|
| `TryMoveProp(prop, position, rotation, out error)` | Moves and turns a placed prop (`rotation`: Y angle in degrees; `position.y` is its ground level), levels the ground under it. Refused where its footprint touches a road, lot, sidewalk, building, fence or another prop, as with the prop tool. |
| `TryAddProp(PropData data, out GameObject prop, out error)` | Places a prop from saved data (`position`, `rotation`, `contentID` = `SGModManager.GetPropID(index)` for `PropsLibrary._.playerProps[index]`). A prop of a mod that isn't installed shows as the cardboard and keeps its ID. |
| `TryRemoveProp(prop, out PropData removed, out error)` | As the bulldozer. |
| `TryMoveFence(fence, offset, turn, pivot, out error)` | Each point turned by `turn` degrees about `pivot`, moved by `offset`, set on the ground, with points added where the ground strays from the line. Refused where a road, sidewalk, building, lot or prop is in the way (fences never block fences). |
| `TryAddFence(FenceData data, out SplineComputer fence, out error)` | Builds a fence from saved data (`bezierPoints` in world space, `contentID` = `SGModManager.GetFenceID(index)`). |
| `TryRemoveFence(fence, out FenceData removed, out error)` | As the bulldozer. |
| `TryRemoveLot(lot, out error)` | As the bulldozer: the building collapses, its people and jobs go (`SGModAPI.LotRemoved`). Lots can't be moved. |

Props and fences apply at once; they need no commit.

## Saving and undo

Edits change the city itself: the next save keeps them, a mod needs no save data for them, and a city edited by your mod loads without it.

For undo, keep **what things were and where they are now, not indices**: roads and junctions change slots when roads split, merge or go (a commit may join a stub). Read the snapshot (`TryGetRoad`, `TryGetJunction`, `TryGetProp`, `TryGetFence`) before an edit; removals hand you the removed data.

| Edit | Undo |
|---|---|
| `TryMoveJunction(j, to)` from `before.center` | `TryMoveJunction(JunctionAt(to, 1), before.center)` |
| `TrySetRoadCurve(r, ...)` | `TrySetRoadCurve(RoadAt(PointOn(after, 0.5f)), before.startHandle, before.endHandle)` (or `before.spline.allRoadsIndex`: a road object survives moves and reshapes; it is gone when `allRoadsIndex < 0`) |
| `TryAddRoad(...)` gives `added` | `TryRemoveRoad(RoadAt(PointOn(added, 0.5f)))`: the roads it split join back |
| `TryRemoveRoad(r)` gives `removed` | `TryAddRoad(removed.start, removed.startHandle, removed.endHandle, removed.end, removed.width, removed.style)` (its lots and their buildings are gone) |
| `TryMoveProp(p, ...)` | `TryMoveProp(p, before.position, before.rotation)` (the object stays) |
| `TryRemoveProp` / `TryRemoveFence` | `TryAddProp(removed)` / `TryAddFence(removed)` |

The ground is never restored: dug or raised ground stays, as with the game's own undo. Commit before reading roads for your undo record.

## Example: a small Move-It tool

Click a junction or a prop, drag, release to move it; Ctrl+Z undoes; right click closes.

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace MoveItExample
{
    public class MoveItMod : SGCodeMod
    {
        public override void OnSceneReady()
        {
            MoveTool tool = new GameObject("Move It").AddComponent<MoveTool>();
            tool.enabled = false;
            SGModAPI.AddToolButton(SGModAPI.LoadSprite(System.IO.Path.Combine(Folder, "icon.png")), "Move It", () => SGModAPI.OpenTool(tool));
        }
    }

    public class MoveTool : MonoBehaviour
    {
        struct Move { public GameObject prop; public Vector3 from, to; public float rotation; }
        readonly Stack<Move> undo = new();
        int junction = -1;   // What the button holds
        GameObject prop;
        Vector3 from;
        float rotation;

        void Update()
        {
            if (SGInput._.GetSecondaryClick()) { SGModAPI.CloseTool(); return; }
            if (SGInput._.GetUndoDown()) { Undo(); return; } // The game's own Undo key
            Vector3 cursor = Raycaster.hit.point;

            if (SGInput._.GetActionDown(PlayerInputAction.PrimaryAction) && !Raycaster.overUI)
            {
                prop = null;
                junction = SGModEdit.JunctionAt(cursor, 6);
                if (SGModEdit.TryGetJunction(junction, out SGModEdit.Junction held)) from = held.center;
                else if (Raycaster.targetObject is GameObject picked && SGModEdit.TryGetProp(picked, out PropData data))
                {
                    prop = picked; from = data.position; rotation = data.rotation;
                }
            }
            if (!SGInput._.GetActionUp(PlayerInputAction.PrimaryAction) || (junction < 0 && prop == null)) return;

            // Released: moved on the ground, a bridge junction keeping its height above it
            Vector3 to = cursor;
            to.y = SGModEdit.GroundHeight(to) + from.y - SGModEdit.GroundHeight(from);
            string error;
            bool moved;
            if (prop != null) moved = SGModEdit.TryMoveProp(prop, to, rotation, out error);
            else moved = SGModEdit.TryMoveJunction(junction, to, out error);
            if (moved) undo.Push(new Move { prop = prop, from = from, to = to, rotation = rotation });
            else SGModAPI.Notify(error);
            SGModEdit.Commit();
            junction = -1;
            prop = null;
        }

        void Undo()
        {
            if (undo.Count == 0) return;
            Move last = undo.Pop();
            string error;
            bool done;
            if (last.prop != null) done = SGModEdit.TryMoveProp(last.prop, last.from, last.rotation, out error);
            else done = SGModEdit.TryMoveJunction(SGModEdit.JunctionAt(last.to, 1), last.from, out error);
            if (!done) SGModAPI.Notify(error);
            SGModEdit.Commit();
        }
    }
}
```

A real tool shows a preview while dragging (your own line or ghost) and edits once on release, as above.

## Traps

- **Main thread only.** Never call `SGModEdit` from a job, a thread or a Burst-compiled method. The commit waits for the traffic jobs itself.
- **When to commit.** Checks see the roads' colliders as they were at the last commit: commit between edits that depend on each other (a road moved, then another checked against it). Read roads again after a commit, not before: a commit can join a stub shorter than a lot cell into the road beyond it, freeing an index. Several unrelated moves (a multi-selection) can share one commit.
- **Performance.** Each road edit runs the road tool's checks (physics boxes every 4 m) and rebuilds a few junctions; each commit rebuilds the traffic network of the changed junctions and starts the ground shaping. Fine for clicks and releases, never every frame: a tool dragging 50 junctions edits on release, not while the mouse moves. `TryMoveProp` and `TryMoveFence` look the object up in the city's list (linear): fine for selections of hundreds.
- **Moves leave lots in place.** Lots and buildings never move with a road; a road can't be moved onto them (refused). A road moved away leaves its lots a little further from it, still served by it.
- **No money, no sound, no notice.** Charge, play `SFX._.PlayUI("...")` and notify yourself.
- **Indices are not identities.** See Saving and undo.
- **While the player draws a road**, road edits wait (`The road tool is building a road`): retry next frame.
- **Events.** `RoadNetworkChanged` is raised once per commit (also the game's own builds); `LotRemoved` for each lot removed. Don't edit roads from a `RoadNetworkChanged` handler without a guard: your edit commits and raises it again.

## Test in the Editor

`SGIII > Modding > Test Edit API (Play Mode, city loaded)` (the `SGModEditTest` editor script) shows a refusal, moves a dead end 4 m and back, adds a 30 m road from it and removes it, moves the first prop 2 m (turned 15°) and back, and logs before and after in the Console (`[SGModEdit test]`).
