# Morimori codebase map

Entry points and ownership. Read this before opening source files.
Symbol + line index: `.github/CODEBASE_INDEX.txt` (grep it; regenerate with `python .github/tools/build_index.py Assets\\Script .github\\CODEBASE_INDEX.txt .cs`).

## Layout

- Unity opens `Desktop/unity/240809` (`master`); worktree branch work must be merged into `master` there before in-editor testing.

- `Assets/Script/Game/` gameplay; `Assets/Script/Utility/` shared helpers.
- ~160 machine subclasses live in `Brain/Machine/`; almost all are thin config/state subclasses. Read base classes first, then grep the subclass by name.

## Core files

| Area | File | Owns |
|---|---|---|
| Lifecycle | `Game/Main.cs` | Update order, layer constants, scene refs |
| World | `Game/World/World.cs` | Chunk grid, `GetBlock`/`SetBlock`, coordinate helpers |
| World mesh | `Game/Map/MapLoad.cs`, `Map/MeshLoadData.cs` | Chunk mesh build/refresh |
| Worldgen | `Game/World/Gen*.cs`, `SetPiece.cs`, `Chunk.cs` | Generation and saves |
| Blocks | `Game/Block/Block.cs` | Block registry, atlas, `ConvertID(int/string)`, `GetBlock` |
| Block visuals | `Game/Block/BlockPreview.cs` | Procedural block mesh, preview + solid materials |
| Block damage | `Game/Block/BlockDamage.cs` | Break progress + removal |
| Placement | `Game/Map/Terraform.cs` | Aim, reach, snap, place loop, feedback |
| Placement preview | `Game/Map/PlacementPreview.cs` | Ghost block/structure |
| Placement FX | `Game/Map/PlacementEffect.cs` | Transient block swing, pools/updates |
| Entities | `Game/Entity/Entity.cs` | Entity registry, `Spawn`, `SpawnFromInfo`, `CreateInfo`, `Acquire` |
| Entity loading | `EntityStaticLoad.cs`, `EntityDynamicLoad.cs`, `EntityItemLoad.cs`, `ObjectPool.cs` | Chunk/range/item lifecycle |
| Machine base | `Game/Brain/Machine/Machine.cs` | Modules, states, `OnStart`/`OnUpdate`/`LateUpdate` |
| Entity machine | `Game/Brain/Machine/EntityMachine.cs` | `Info`, `Initialize`, `Update`, `Unload` |
| Structure base | `Game/Brain/Machine/StructureMachine.cs` | Sprite, orbit, sway/pop, light, convert visuals |
| Info models | `Game/Brain/Module/Info/Info.cs`, `StructureInfo.cs`, `DynamicInfo.cs`, `MobInfo.cs`, `PlayerInfo.cs` | Replicated entity state |
| Modules | `Game/Brain/Module/Module.cs` (+ siblings) | Per-entity behaviors, host/client update modes |
| States | `Game/Brain/State/State.cs` (+ sibling states) | Mob/AI state machine |
| Net bootstrap | `Game/Network/Server.cs` | Host/client start, handler registration |
| Net intents | `Game/Network/Intents.cs` | Client → host mutations (`PlaceStructure`, `SetBlock`, `DropItem`) |
| Net entity sync | `Game/Network/EntitySync.cs` | Batched entity spawn/state/unload |
| Net block sync | `Game/Network/BlockSync.cs` | Block edit replication |
| Net FX sync | `Game/Network/EffectSync.cs` | Batched particle replication |
| Other sync | `ItemSync.cs`, `PlayerSync.cs`, `SaveSync.cs`, `NavMapSync.cs`, `NetTick.cs` | Per-subsystem replication |
| Effects | `Game/Particle.cs`, `ParticleComponent.cs`, `SpriteDebris.cs`, `FloatingText.cs`, `ScreenShake.cs`, `HitStop.cs`, `Lightning.cs`, `EnvParticle.cs`, `Wind.cs` | Visual/audio feedback |
| Camera | `Game/ViewPort.cs` | Orbit rotation, `CurrentRotation` |
| Items | `Game/Item/Item.cs`, `ItemData.cs`, `ID.cs`, `Storage.cs`, `Loot.cs` | Item data, IDs, storage, drops |
| Inventory | `Game/Player/Inventory.cs`, `ItemSlot.cs` | Held item, inventory UI state |
| Shared | `Utility/Helper.cs`, `Game/Cache.cs`, `Audio.cs`, `Scene.cs`, `Session.cs`, `Event.cs` | Helpers and global services |

## Reusable flows

**Block placement**
`Terraform.Update` → `Aim.Cell` → `PlacementPreview.Show` → `Terraform.Place`
→ `World.SetBlock` → `BlockSync.OnBlockChanged` (host broadcast / client `IntentKind.SetBlock`)
→ `MapLoad.RefreshExistingChunk`; `PlacementEffect.Block` renders transient swing.
Block visuals are chunk meshes, not entities.

**Construction zone**
`ConstructionStationMachine` (`ID.ConstructionStation`, in the portable `PlayerPool` recipes) toggles
on/off with right-click (`GlowOn` + `LampSync`). While on it opens `ConstructionPalette` in `GUICraft`
(`TradeMode.Pick`): a catalog of the mining entry plus craftable blocks (`IsPaletteItem`: craftable `Block` items,
or `MiningBox`; zero-count ones dimmed), showing owned counts; clicking picks `ConstructionPalette.Selected`
(`MiningBox` selects mining designation). Palette slots render any non-null `ItemSlot.ID`
(slot `Stack` is the owned count; 0 = dimmed), so `ItemSlot.clear()` must reset `ID` to `ID.Null`.
`Terraform.Update` places the picked item (or the held one) from player storage and gates mining-box and
all placement through `Covers(cell)` (10-block horizontal radius of an active station); previews hide
outside a zone, and placing the station itself is exempt. `ConstructionPalette.Update` (from `GUIMain.Update`)
keeps the list synced with inventory and closes/deactivates when the player leaves the zone or another
menu takes over.

**Structure placement**
`Terraform.Place` → host `Entity.Spawn` or client `IntentKind.PlaceStructure`
→ `Entity.Spawn` (`Initialize`, swings via `StructureMachine.SwingIntoPlace`, `EntitySync.BroadcastEntitySpawn`)
→ clients create new entity in `EntitySync.OnBatchEntityInfoMessageReceived` and swing too.
Structure visuals live in `StructureMachine` (`SpriteRenderer` child `Sprite`).
The player place swing (`PlayerMachine.PlayPlaceSwing`) is a coroutine that owns the animator
clips; `MobInfo.SetEquipment` must not enter `EquipSelectState` while `PlayerMachine.PlaceSwinging`,
because consuming a cursor-held stack re-equips the hotbar item and would cancel the swing.

**Inventory feedback**
Slot/cursor/transfer/craft animations use `GUIEffect` (`FlyItem`, `Punch`, `Scale`) on `GUIStorageSlot.Icon`
and `GUICursor.IconImage`. Crafting flies ingredients from visible source slots into the clicked recipe
slot; the result only punches the destination slot. Storage-to-craft and storage-to-storage travel
animate; craft results and anything involving the cursor only punch. Any cursor gain pops the cursor
icon centrally from `GUICursor.UpdateCursorSlot`. Never toggle `Main.GUICursor` active state per frame
(`GUIMain.UpdateMenu`/`Update`): deactivating it each frame suppresses `Update` on its components, so
effects attached to the cursor icon never animate.

**Adding feedback/effects**
Local player feedback belongs in `Terraform.PlaceFeedback`; replicated particles use `Particle.Create` (host enqueues via `EffectSync`). Don't emit synced particles from hooks that run on every peer (`World.SetBlock`, `EntitySync` receive) or they double-spawn.

**Planter farm**
`PlanterMachine.OnActionSecondary` plants seeds / harvests; `Water()` runs from water splash or sprinkler.
`PlanterInfo` + `PlanterSync` replicate planted/watered/grown state; attachment shows Seedling then crop sprite;
`StructureInfo.WorldStatus` floats status labels like furnace crafting; grown planters harvest on hit via `PlanterInfo.OnHitInternal`.

**Machine subclass**
Find base (`Machine`/`EntityMachine`/`StructureMachine`), check `OnSetup`/`OnStart`/`OnUpdate`/`LateUpdate` overrides, modules in `AddModule`, info in `Info/*`. Grep exact class name; never read all machine files.

**Net mutation**
Client calls `Intents.Send`; host validates/applies in `Intents.OnServerIntent`; replication goes through the owning sync system. Host also applies locally.

## Terms

- **block**: grid cube stored in `World` chunks; rendered in chunk meshes.
- **structure**: static entity with `StructureInfo` + `StructureMachine`; rendered as sprite.
- **swing**: damped rotation wobble + scale pop-in (see `PlacementEffect` and `StructureMachine.SwingIntoPlace`).
- **machine**: behavior component on an entity; **info**: replicated entity data.
- **ally brain**: `PlayerMachine.UpdateAllyBrain`; unmatched actions fall through to `FollowLeader`. Never gate `TryAcquireLootTarget` on `Info.IsTired` — chopping drains stamina to 0, so a tired gate makes allies walk back to the leader before looting.
