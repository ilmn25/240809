# Morimori codebase map

Entry points and ownership. Read this before opening source files.
Symbol + line index: `.github/CODEBASE_INDEX.txt` (grep it; regenerate with `python .github/tools/build_index.py Assets\\Script .github\\CODEBASE_INDEX.txt .cs`).

## Layout

- Unity opens `Desktop/unity/240809` (`master`); worktree branch work must be merged into `master` there before in-editor testing.

- `Assets/Script/Game/` gameplay; `Assets/Script/Utility/` shared helpers.
- ~160 machine subclasses live in `Brain/Machine/`; almost all are thin config/state subclasses. Read base classes first, then grep the subclass by name.
- Health scale: entity `HealthMax`, weapon/enemy `Damage`, healing and `Defense` are in half-heart points (2 = one heart; `GUIHealthBar` renders 2 units per icon with `GUIHeartHalf`). Structure `Health`/block `BreakCost`/`Breaking` and hunger are separate scales and are not half-hearts.
- Every `Info` subclass that can be saved (structures, containers/converters, loose items) must carry `[Serializable]`; `BinaryFormatter` throws `SerializationException` on `Saves.SaveGameNow` (and kills the caller, e.g. quit-to-menu) if any type in the save graph lacks it. The attribute is not inherited, so mark intermediate abstract bases and concrete leaves.
- Saved infos come back from `BinaryFormatter` without their constructors or field initializers, so a `[NonSerialized]` reference (`PlayerInfo._latchers`) is null on a continued load. A throw inside `Info.Initialize` aborts `EntityMachine.Initialize` before `AddModule(new StatusEffectModule())`, and every later update then NREs in `GetModule<StatusEffectModule>()`; re-init such fields in `Initialize`, as with `PlayerInfo.Backpack`.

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
| Net intents | `Game/Network/Intents.cs` | Client > host mutations (`PlaceStructure`, `SetBlock`, `DropItem`) |
| Net entity sync | `Game/Network/EntitySync.cs` | Batched entity spawn/state/unload |
| Net block sync | `Game/Network/BlockSync.cs` | Block edit replication |
| Net FX sync | `Game/Network/EffectSync.cs` | Batched particle replication |
| Other sync | `ItemSync.cs`, `PlayerSync.cs`, `SaveSync.cs`, `NavMapSync.cs`, `NetTick.cs` | Per-subsystem replication |
| Effects | `Game/Particle.cs`, `ParticleComponent.cs`, `SpriteDebris.cs`, `FloatingText.cs`, `ScreenShake.cs`, `HitStop.cs`, `Lightning.cs`, `EnvParticle.cs`, `Wind.cs` | Visual/audio feedback |
| Barks | `Game/Brain/Module/BarkModule.cs` | Player/NPC speech (`Notify`/`Warn`/`Alarm`, quota met/failed); hub players use `HubChatter` and skip weather pools since `World.IsHub` has no cycle/weather |
| Camera | `Game/ViewPort.cs` | Orbit rotation, `CurrentRotation` |
| Console | `Utility/Console.cs` | In-game command console: `/` opens, F2 toggles FPS/pos info, Tab completion over commands and spawnable IDs (Entity/Item registries); suggestions render as a fixed page grid (`SuggestionPageSize` items, up to `SuggestionColumns` columns, paging only when Tab leaves the page) using TMP `<mspace>` sized from the font's widest glyph so columns line up and stay put while cycling |
| Items | `Game/Item/Item.cs`, `ItemData.cs`, `ID.cs`, `Storage.cs`, `Loot.cs` | Item data, IDs, storage, drops |
| Inventory | `Game/Player/Inventory.cs`, `ItemSlot.cs` | Held item, inventory UI state |
| Shared | `Utility/Helper.cs`, `Utility/ScalePop.cs`, `Utility/Ballistics.cs`, `Game/Cache.cs`, `Audio.cs`, `Scene.cs`, `Session.cs`, `Event.cs` | Helpers (`Helper.EaseOutBack`), scale pop-in (`ScalePop`), ballistic arcs (`Ballistics.Launch`/`LaunchAtAngle`/`SolveAngle` — `RangedProjectileInfo.OnSpawn` uses it), global services |

## Reusable flows

**Set pieces**
`SetPiece.LoadSetPieceFile` (`Resources/Set/*.json`) > `SetPiece.Paste` > `GenBlocks.SetBlock`.
Block values: `0` clears cells to air, `-1` (`ID.OverlayBlock`) leaves terrain, positive places that block.
Exported air outside a structure's footprint must be `-1`, not `0`.

**Block placement**
`Terraform.Update` > `Aim.Cell` > `PlacementPreview.Show` > `Terraform.Place`
> `World.SetBlock` > `BlockSync.OnBlockChanged` (host broadcast / client `IntentKind.SetBlock`)
> `MapLoad.RefreshExistingChunk`; `PlacementEffect.Block` renders transient swing.
Block visuals are chunk meshes, not entities.

**Construction zone**
`ConstructionStationMachine` (`ID.ConstructionStation`, in the portable `PlayerPool` recipes) toggles
on with right-click (`GlowOn` + `LampSync`) and opens `ConstructionPalette` in `GUICraft`; right-click while the
palette is open only closes the palette menu back to the player pool (`GUICraft.CloseMenu`, shared with
`InCraftState`/`TradeState` exits, keeping the inventory open), clears the selection and consumes that click
(`ConstructionPalette.Leave` / `ClickConsumed`), while the station stays active for its zone.
Mining designation is placed only from the palette like a block:
`Terraform` calls `Aim.Cell(Target == ID.MiningBox)` so the mining aim offset works without holding a pickaxe.
`ConstructionPalette` (`TradeMode.Pick`) is a static
catalog of the mining entry plus craftable blocks (`IsPaletteItem`: craftable `Block` items, or `MiningBox`; `BackroomBlock`/`SandBlock` excluded, blocks ordered by `BlockTierOrder`: Mulch, Brick, Marble, then any remaining);
clicking picks `ConstructionPalette.Selected` (`MiningBox` selects mining designation), hovering shows item tooltip
plus `GUICraft.HoveredItemDetails` (recipe ingredients, or the description when no recipe). `Terraform.Update` places
the picked item (or the held one); picked blocks need no inventory — placement calls `ItemRecipe.TakeIngredients`
(`ConstructionPalette.Has`/`Consume`), and block/mining placement is gated through `Covers(cell)` (12-block horizontal
radius of an active station) and ignores the player reach while a palette item is selected; structures are exempt,
block previews hide outside a zone, and the HUD lists the selected recipe's remaining ingredients while placing.
`ConstructionPalette.Update` (from `GUIMain.Update`) closes the palette and resets the picker when the player
leaves the zone or the station is destroyed; the station stays active, so the zone survives walking away.
Mining markers (`ID.MiningBox`, a `BlockMachine`/`BlockInfo` over the terrain block) are cancelled with the mining
blueprint selected (left-click a marker cell inside an active zone; the wireframe turns yellow whenever hovering a
placed marker): `Terraform` finds the
marker via `FindMarker` and calls `BlockInfo.CancelMining`, which rescues partial progress (heal text, dust/spark),
clears `BlockDamage` and removes it from its chunk. Mining markers set `SpawnsRubble = false` so mining a block leaves no `ID.Rubble` structure at the cell. `ID.Rubble`/`ID.CharredRubble` are `HarvestableMachine`s (`HarvestableInfo`, `Health = 1`) registered in `HarvestableRegistry` with the `Loot`-keyed gravel tables (from `Entity`) and no `requiredTool`, so any held tool or weapon breaks them in one hit (like `Skeleton`). A block removed by any other path (`World.SetBlock` to air, e.g. explosions/console) clears its marker via `BlockInfo.ClearAt`; a marker whose block is already gone is discarded in `BlockInfo.Initialize`. `BlockMachine` re-applies its `BlockPreview` in `OnStart` because pooled machines reuse one component. Right-click on a marker also cancels (and right-click with the
palette open closes the palette). Marker readability: `BlockMachine.LateUpdate` pulses the overlay scale
(tighter/faster as `BlockInfo.MiningProgress` rises) plus a hit pulse on health drops and a `SwingIntoPlace` pop;
`BlockInfo.OnHit` emits a Spark+Smoke burst per 25% step; `BlockInfo.WorldStatus` shows `Mining <Block> <n>%` while
worked.
Construction picking holds the picked item like a hotbar item (`ConstructionPalette.SelectedSlot` feeds
`Inventory.RefreshHeldItem`, so blocks show their sprite and `MiningBox` shows the blueprint); while
`ConstructionPalette.Placing` is true `Control.HandleAttack`, `PlayerMachine.OnUpdate` and the GUI hover guards keep
clicks from also attacking/using the hotbar item, and `Terraform` skips placement while hovering the GUI.
Palette placement never plays the place swing (`Terraform.Place`: `!picked && !fromCursor`).


**Structure placement**
`Terraform.Place` > host `Entity.Spawn` or client `IntentKind.PlaceStructure`
> `Entity.Spawn` (`Initialize`, swings via `StructureMachine.SwingIntoPlace`, `EntitySync.BroadcastEntitySpawn`)
> clients create new entity in `EntitySync.OnBatchEntityInfoMessageReceived` and swing too.
Structure visuals live in `StructureMachine` (`SpriteRenderer` child `Sprite`).
The player place swing (`PlayerMachine.PlayPlaceSwing`) is a coroutine that owns the animator
clips; `MobInfo.SetEquipment` must not enter `EquipSelectState` while `PlayerMachine.PlaceSwinging`,
because consuming a cursor-held stack re-equips the hotbar item and would cancel the swing.
Placement is never gated on the swing (`PlayPlaceSwing` no-ops while one runs): gating on
`PlaceSwinging` drops fast clicks because the telegraph clip runs slower than the click rate.
Placing an item pulled from the cursor (`Terraform.Place`: `!picked && !GUICursor.Data.isEmpty()`)
skips `PlayPlaceSwing`, and `Terraform.RemoveHeldItem` sets `PlayerMachine.SuppressEquipSelect` around
`Storage.NotifyChanged()` so re-equipping the selected hotbar item on cursor clear doesn't enter
`EquipSelectState` (neither animation plays on the hotbar tool).
`Terraform.ClickConsumed` latches from a placement or marker cancel until the primary button is released;
`Control.HandleAttack` and `PlayerMachine.OnUpdate` must honor it, otherwise the same click swings the
tool that just defaulted back to the hotbar slot. Hover alone can't gate the attack: a GUI click can remove
the widget under the pointer (the player-list status icon vanishes when the task is cancelled, and it sits
outside the slot's Panel rect), so the hover guard drops while the button is still held. `Control.PrimaryOnUi`
latches the press itself (`ActionPrimary.KeyDown()` while `GUIMain.IsHover`/`PointerOverInteractiveUI()`) for
the whole hold; `Control.HandleAttack` and `PlayerMachine.OnUpdate` must honor it.
Player-placed structures (`Terraform.SpawnStructure` / `Intents.PlaceStructure`) set
`StructureInfo.PlayerBuilt`; `PlayerMachine.IsResourceJob` rejects `PlayerBuilt` so allies never
take player-built structures as mining/chopping work orders (worldgen and mining markers stay jobs).
Machine outputs (crafting/converter/planter/shop drops) go through `StructureInfo.DropPosition(origin)`:
the random diagonal offset is used only when that cell is air over a floor at the machine's base level,
otherwise the drop lands straight on the machine, so items can't fall off the map edge or a cliff.

**Inventory stack**
`GUIMain` stacks windows in 82px steps: resting inventory `(0,-225)`, backpack `(0,-307)`. Opening storage slides inventory to `(0,-143)` and, when the player carries a backpack, slides the backpack to `(0,-225)` and the storage window down to `(0,-307)`; without a backpack storage stays `(0,-225)`. `SyncBackpack` owns all three positions; `SyncInventoryLift` owns the inventory rise.

**Inventory feedback**
Slot/cursor/transfer/craft animations use `GUIEffect` (`FlyItem`, `Punch`, `Scale`) on `GUIStorageSlot.Icon`
and `GUICursor.IconImage`. Crafting never flies items; crafting only punches the clicked recipe slot
and the result slot/cursor. Storage-to-storage travel animates; anything involving the cursor only punches.
Any cursor gain pops the cursor icon centrally from `GUICursor.UpdateCursorSlot`. `GUICraft.CanUseSlot` dims slots the player cannot use
(missing recipe ingredients, unaffordable shop price, nothing to sell, palette out of resources); craft/shop
windows (`GUIStorage.MarksUsable`) paint a faint green panel box on usable slots, and any `GUIStorageSlot` shows
the pulsing yellow panel glow on hover/selection; the craft window
refreshes every 0.2s while shown and on any storage change (all storages, not just mob storages), and an
unavailable>available transition punches the slot icon and bounces the whole craft window, and the reverse
transition does a weaker slot pop (`GUIStorage.OnUsableLost`, no window bounce).
`GUIPlayerSlot` (party list) mirrors the slot feedback: pulsing yellow `Panel` + pop on hover, icon punch on
click, and the currently controlled player's slot (`GUIPlayerSlot.IsCurrentPlayer`) keeps that yellow pulse
while the list is shown; `GUIPlayerList.HandleClick` drives clicks from `Control.ActionPrimary.KeyDown` (works
while the cursor holds an item) to `ContainerWindow.Toggle`, or `CancelTask` when the pointer is over the
status icon. World mouse actions are suppressed over UI by `GUIMain.IsHover` (a set of hovered GUI sources,
cleared when the pointer leaves all UI) **and** `GUIMain.PointerOverInteractiveUI()` (a synchronous
`EventSystem.RaycastAll` that only counts hits whose ancestor implements `IPointerEnterHandler`, i.e. real
widgets — never use `IsPointerOverGameObject` here: the cursor graphic sits under the mouse and HUD panels
raycast, so it is always true); `Control.HandleAttack`/`HandleInput`, `PlayerMachine.OnUpdate`, `Terraform`
and `Dialogue.Update` check it on the click path only. Never toggle `Main.GUICursor` active state per frame
(`GUIMain.UpdateMenu`/`Update`): deactivating it each frame suppresses `Update` on its components, so
effects attached to the cursor icon never animate.
HP/hunger bars: `GUIBar.Tick` (from `GUIMain.Update`) drives the heartbeat pulse, faster low-health pulse, low-state shiver, damage jolt, and heal pop/ring burst; `GUIPlayerSlot` mirrors health changes with red/green flash + `GUIEffect.Burst`, and hovering its `Status` icon pulses/highlights it with a burst.
Spending and crafting feedback: `ItemRecipe.RemoveFrom` aggregates what each player's
storage/backpack actually lost and calls `FloatingText.ShowSpentText` once per player (`-N <Item>` above them);
non-player sources (containers, stations) stay silent. `Trade.Spend` shows `-<credits> credit` above `Main.PlayerInfo`.

**World hover text**
`Control.HandleInput` raycasts `MouseTarget` and calls `FloatingText.SetHover(Info)` (`HoveredInfo`, within
`HoverRange`) each frame; `FloatingText.DrawName` draws `Info.HoverTitle` + `Info.HoverDetails` above the hovered
entity (falling back to the nearest named entity from `SetName`), revealing the title then details with a typewriter,
pop and fade (`FloatingText.HoverRevealCharsPerSecond`/`HoverPopTime`, reset per target uid + title). Right-click reach (`Control.HoveringWorld`) is the distance from the player to the target collider's `bounds.ClosestPoint`, not to the cursor's hit point, so the clicked face (e.g. the top of a tall 2x2 bell) never changes whether the target is in reach.
`GUIMain.UpdateHoveredTooltip` runs `TextScroller.HandleScroll` on `Main.GUIMenu` for both hover tooltips and the
`Tutorial.BuildHudText` line, restarting only on target change or `Tutorial.Progress` step change (the step flash
recolors the text in place without re-scrolling). Overrides: `BlockInfo` (mining markers/%
progress), `StructureInfo` (world status, construction-station hint, damaged HP), `ContainerInfo`/`CraftInfo`
(RMB hints), `PlanterInfo` (crop/water/harvest), `ItemInfo` (drop title + pick-up hint), `MobInfo`/`PlayerInfo`
(HP). Multi-item `TraderNPCMachine` (Merchant, Nomad, Collector) implement `IHoverText`: hovering one
makes it say its greeting as floating speech (`FloatingText.SetHover` > `Say`), and right-click opens the trade
window with no dialogue popup. Single-request buyers (`RequestNPCMachine`: ScrapTinker, Hunter, FamishedBeggar,
ShrineHermit) keep the dialogue menu; ScrapTinker buys 3 IronChunks for 30 credit like the other credit-paying
request buyers. `FloatingText.DrawLandmarks` draws off-screen edge arrows + distance labels for
`ID.OwlStatue` and `ID.DivingBell` (landmarks found in `Info.Dictionary`, which only holds loaded chunks);
the bell landmark is also sourced from `Dive.Bell`, so it stays visible at any distance after its chunk unloads.
`CollectionBellInfo` is a landmark only while `Landed`/`Ascending`.

**Enemy barks**
`MobBarkModule` (added in `EntityMachine.Initialize` for `EnemyInfo` ids present in its per-ID line table)
prints occasional local floating speech (`FloatingText.Say`, host-only like animal barks) every 20-45s.
Silent enemies (slime, mimics, maggots, spitters, machines) are simply absent from the table; animal barks
live in `AnimalMachine.BarkText`/`BarkRandomly`.

**Permanent upgrades**
Stat upgrades live in `Upgrades` (`Game/Upgrades.cs`): `UpgradeId`, bonus constants and `Apply`.
Consumable relics grant them permanently on eating: `CradleOfBlood` (+4 max HP), `HornOfPlenty`
(+4 max hunger), `Everlung` (+10 max stamina), `Windstep` (+3% move speed), `SecondWind` (+1 stamina
regen), applied in `MobConsume.Consume` from the item fields `MaxHpBonus`/`MaxHungerBonus`/
`MaxStaminaBonus`/`StaminaRegenBonus`/`MoveSpeedBonus`; the three new relics join `Loot.Jackpots`,
`Trade.FixedWorth` and `CraftInfo.RelicWants`. `OwlStatueMachine.OnActionSecondary` sells escalating
blessings: the next offering costs `10 * (OwlStatueInfo.BlessingCount + 1)` flowers of any kind
(`Orchids`/`Tulips`/`Daisies`) and grants that many random `Upgrades.RandomUpgrade` via
`UpgradeSync.Grant` (host) or one `RequestUpgrade` each > `ClientUpgradeRequestMessage` >
`OnServerRequest` > `UpgradeAppliedMessage`; `BlessingCount` increments per offering (unbounded). The
Guide instead takes 2 `Meat` for an escort: `ContractableNPCMachine` (`Guide`, `Mercenary`, `Pilgrim`,
`RenegadeCultist`) hires a non-persisted `DelverMachine` for `ContractDays` days (`ExpireDay = Save.day + days`);
it despawns instead of following the party to the hub once `Save.day >= ExpireDay`.

**Ship, diving bell and dive loop**
The Abyss is a dive: `GenTaskShip` (`Game/Ship.cs`) builds the ship platform at the spawn pad before
`GenTaskSpawnStatue`: a `Ship.Side`-square (6 + 2 * `Save.ShipLevel`, max 14; always even so the 2x2 bell centres in it) unbreakable `ID.PlatformBlock`
block pad (`breakCost`/`breakThreshold` 1e6) at the flat surface. In the **starting port world** (`GenType.Port`,
`GenPort`, 5x4x5 chunks, spawn `(37, 17, ChunkSize)`, pad floor y 16) `Ship.Build` also lays a
`PortWidth` (32) x `PortDepth` (26) `PlatformBlock` dock (`Ship.Layout.PortOrigin`, its z is the ship-adjacent edge) on the pad's +Z side (the
+X edge is `BroadcastBellCell`, the -X edge is `HubCollectionBellCell`) across a `PortGap` 16-cell gap, and moves
`world.SpawnPoint` onto it (`Layout.PortSpawn`), so the party spawns on the port and jumps to the ship; the pad is
also sits on one of two `PlatformBlock` berths at the pier end (`Ship.BuildPortApron`): each berth is a
`Ship.Side + 2 * PortApron` (8x8 at level 0) slab (`Ship.BuildPortBerth`, top at `Layout.FloorY` — the same
walk level as the dock deck, 4 corner pillars down to y 0 under each). Every support column is a 2x2
`Ship.BuildPortPillar` — a full 2x2 shaft whose top layer only adds the 4x4 ring around it minus the four outer
corner cells (a chamfered capital; the foot stays plain) — used under the dock grid (columns and rows inset so the
ring stays on the deck) and the berth corners; the pier pillars pass `bevel: false` because their arch does the
bevelling. The ship berth is the pad's apron (left of the pier);
`Ship.Layout.PortPierX` (`Origin.x + Side + PortApron`) starts the `PortPierWidth`-wide (4) `PlatformBlock` pier
(`Ship.BuildPortPier`, top at `Layout.FloorY` = dock level) that runs the whole `PortGap` from the berths to the
dock's first row: unbewelled 2x2 pillars (centred under the 4-wide bridge, `pillarX`) every `PortPierPillarStep` (8)
columns, and between them a `PortPillarWidth` (2) wide arch (`pillarX`, never the full bridge width) formed by
stepping corbel layers down from the deck (`PortPierArchHeight` 3: `PierPillarGap` distance 1/2/3 fills 3/2/1 layers
below the deck, closing the underside at the span centre), so the bridge underside arches between supports;
`Layout.PortOrigin.x` is centred on the
pier axis (`PortPierX - (PortWidth - PortPierWidth) / 2`), so the dock door, the pier and the berth pair line up. The
second, empty berth sits on the other side of the pier (`PortPierX + PortPierWidth`). `Layout.PortSpawn` sits on the dock deck at
the pier head, in front of the warehouse door. Every port surface (dock, pier, berths) shares `Layout.FloorY` as
its deck block level; only the chained ship pad is raised, its blocks at `Layout.PadTop - 1` (`PadTopFor`: port
`floorY + 2`, hub `floorY + 1`, so the port pad is 1 above the surrounding deck and the hub pad stays flush with
the bell cell / `Anchor` / `Capture` logic which now all read `Layout.PadTop`). The port
is laid out in a local Z measured from the far end (`Ship.PortZ` flips `origin.z + PortDepth - 1 - localZ`, so
local z 0..15 is the warehouse, 16 its facade, 17 the nook behind the crates, 18..19 the container row and 21
the ship edge). The whole port — dock, berths, pier, warehouse, containers and every support — is built from one
material, `ID.PlatformBlock` (the `deck` block id `Ship.Build` resolves once and threads through every builder; no
brick). All port filling goes through `Ship.FillRow` (world-coord axis-aligned box, the single write helper),
`FillPortLocal` (local X + `PortZ`-flipped Z + `TopY` height, for the warehouse/containers) and `BuildPortSlab`
(the 2-layer `PortDeckThickness` slab used by dock, berths and pier). The dock deck is carried by 2x2 pillars
(`Ship.BuildPortDeck`, a 5-column x 3-row grid) running down to y 0. The dock is built by `Ship.BuildPort`: a
warehouse 16 deep and 32 tall (`BuildWarehouse`: palindromic 4-wide pilaster bays — relief at the bay's two ends,
windows at the two middle columns — so the facade mirrors about the dock axis, cornice, 6x8 door alcove 3 deep, two
window-recess bands `PortBuildingWindowBand`/`PortBuildingUpperWindowBand` via `CarveWindows`), container stacks on
the walkway (`BuildContainers`, `leftEdges` looped and mirrored about the dock axis, one stacked crate each side),
`ID.Lamp` entities above the doorway (`BuildPortLamps`, `left` looped and mirrored at `PortWidth - 1 - left`, columns
`5/26` and `10/21`, each over a window), ship-edge corner posts. The port world is `GenPort`'s 4x4x4 chunks
(60 tall) so the pad sits at y 16, the dock pillars descend to y 0 and there is headroom for the 32-high
warehouse; the plain ship **hub** (`GenType.Ship`, `GenShip`) stays a small 2x1x2-chunk world holding only the
pad, so the dive drop-down runs with nothing built nearby. The dock is world geometry rebuilt on every port
generation (the port world is never saved: `Saves.LoadSave` always resumes at `GenType.Ship`) and is deliberately
outside ship capture, so it carries no lootable props (the lamps are furniture, so a mallet can still lift
them); the first `Ship.Build` of either home world (`Save.shipRemainsPlaced` false)
instead scatters crew remains on the pad (`Ship.PlaceCrewRemains`: one `CharredRubble` and one `Skeleton`, picked from
`Ship.RemainCells` — free cells ringing the bell inside the pad, outer rim excluded — with the deterministic
`Gen.CreateWorldRandom("crew-remains")`), which
ship capture then persists like any other pad loot. New Game starts at
the port (`GUIMenu.BeginNewGame` > `new Save(GenType.Port)`); the port terminal offers only `Extraction`
(`GUIMenu.RenderTerminal` / `SelectPortTerminal` > `Dive.DepartPort`, client > `IntentKind.DepartPort`) which
switches to the hub via `Scene.SwitchWorld(GenType.Ship, ..., resetDestination: true)`; `Dive.Launch` refuses
the port so a dive can only start from the hub, and extraction (`Dive.ReturnToHub`) lands at the hub, never the
port. `World.IsHub` is true for both home worlds (`GenType.Ship or GenType.Port`) so save, terminal, calm
weather, no wildlife/siege and `Scene.RecoverFallenPlayers` apply on the dock too; `World.IsPort` tells the dock
apart (`Ship.RebuildHub` and the `Scene.SwitchOut` upgrade notice only fire for `GenType.Ship`). Hidden on the dock is the `ID.TideLog` loose item
(`Ship.PlaceDockRelic`, local cell x `PortRelicX` 12 / z `PortRelicZ` 17 — the nook behind the
container stack against the warehouse wall): `Ship.NeedsDockRelic` re-places it on every port build while
`Save.Unlocked` lacks `DestinationUnlock.TideChart` and no party member carries the log. It is a consumable
(`AddConsumableDefinition`, `unlocks: DestinationUnlock.TideChart`); `MobConsume.Consume` unlocks the sixth
destination `Tidewreck` (hint "Read the logbook on the dock.") and shows the logbook's two chained pages through
`Dialogue.ShowEventChain` for the consuming player. The `Instructions` broadcast bell (`Save.broadcastShown`) only plays on the first
`GenType.Ship` landing (the dock's first arrival is the port, which shows nothing), and `BroadcastBell.ShowDestroyed`
covers every later home landing. A
2x2 `DivingBellMachine` sits dead centre; in the hub a 2x2 `CollectionBellMachine` hangs beside the pad (`Ship.Layout.HubCollectionBellCell`,
just off the platform edge, spawned/lowered only when called from the hub terminal's `Call Deposit Bell`
option — see below; excluded from ship capture); the bell's 4 footprint columns above it are unbuildable (`Ship.AboveBell`, checked by `Terraform.IsPlaceableCell`); `GenTaskSpawnStatue` places the `OwlStatueMachine`
just outside the pad (the Guide is leashed to the statue via `GuardModule`) and `GenTaskSpawnGarden` /
`GenTaskEntity` (`Ship.ColumnInside`) skip the pad columns so no scatter or boulders land on it. Corpse loot
(`GenCorpse.SpawnSkeleton`, used by `GenTaskSpawnGarden` and surface skeletons) picks from the free neighbour
columns' own surface air cells (`GenBlocks.FindSurfaceY`, never the corpse's Y), off the pad and not
occupied per `GenBlocks.IsOccupied` (the one static+dynamic, bounds-aware occupancy check that
`GenTaskScatter.IsOccupied` delegates to; `GenTaskEntity.HasEntity` checks the same lists so trees don't
stack on loot). Both the
bell and the terminal are `Main.IndexSemiCollide` (`NavMap.Semi`). Multi-cell structures: `Entity.FootprintOffset`
(`bounds * 0.5` in X/Z) is the structure `SpawnOffset`, so a structure registered with bounds NxN placed at
its min cell gets a transform centred on the footprint (sprite, `BoxCollider`, `PlacementPreview` all centre
on the transform); `Entity.MinCell` is the shared inverse used by `NavMap.SetEntity` and
`GenBlocks.Contains`, so 2x2/3x3+ structures behave like 1x1 ones.
Static-entity pitfall: `GenBlocks.PlaceEntity` files the info in the min-cell chunk, but
`EntityStaticLoad` indexes machines by `GetChunkCoordinate(transform.position)`. For an even-footprint
structure (the 2x2 bell sits exactly on a chunk boundary: cell 119 → centre 120) those are different
chunks, so the bell's `InviteEntity` can open the centre chunk's `ActiveEntities` entry early with a
throwaway list. `EntityStaticLoad.LoadEntitiesInChunk` therefore rebinds every existing entry's `Item1`
to the chunk's real `StaticEntity` list and merges orphans; without that, unloading the bell's chunk
dumped the info into the throwaway list and the bell vanished on return. `World.UnloadWorld` calls
`EntityStaticLoad.UnloadWorld` (unloads and clears every `ActiveEntities` entry, not just chunks in
`MapLoad.ActiveChunks`) so entries opened in unrendered chunks cannot leak across world switches;
`ForgetEntity`/`UnloadEntitiesInChunk` tolerate a missing entry.
The bell is a `BellMachine` (chain-rigged base, shared with the collection bell) and `DivingBellInfo` is a
plain `StructureInfo` (`PlayerBuilt`, `operationType None`, unbreakable-ish threshold 99). There is no
separate terminal structure: `DivingBellMachine.OnActionSecondary` barks `*click*` (`FloatingText.Say`)
on refused/no-op clicks and says nothing when it actually opens the terminal (the hub `Land` row carries
`Land on <Destination.Name> (<Destination.CurrentWeather>)`); it is the ship terminal, hub and dive both open the same HUD menu
screen `GUIMenu.OpenTerminal` (no dialogue), rendered per `World.IsHub`. Clicking the bell again while the terminal shows closes it
(`TerminalShowing` > `Show(false)`). The terminal closes itself once the player is farther from the
bell than `ItemRecipe.Reach` (`GUIMenu.TerminalInReach`, checked each `GUIMenu.Update`, same range as
`InContainerState`). `MobMachine.FindNearestAggroTarget` also targets the bell. `BellBreakerMachine`
(`ID.BellBomber` / `ID.BellDriller`, `BellBreakerInfo : EnemyInfo`) is the immune bell-besieger: it ignores
every hit (`ApplyDamage` no-op, `OnHitInternal` only shows `FloatingText.ShowImmune`), locks onto `Dive.Bell`
alone (`SiegeArchetypes.Spawn` skips `EnemyInfo.Hunt` so it is never Relentless, i.e. never a relic bearer),
and on reaching the bell either detonates (`BellBreakerMode.Explosive`, `EnvironmentOnly` blast) or drills
`ApplyEnvironmentalDamage(1)` every 0.5 s. Terminal option numbers
are fixed: a dive (`Dive.CanLeave` = live, unresolved, in gameplay, bell out — no siege gate) always offers `1 > Ping · Call Collection Bell` /
`2 > Ping · Extraction` (the bell-out status/countdown prints below the options), the hub always
`1 > Ping · Land` / `2 > Ping · Destination` / `3 > Ping · Upgrades` / `4 > Ping · Call Collection Bell`(every hub
action is a ping, including opening the Destination and Upgrades screens); the `BellSignal` block renders below the
options and the `ESC > Back` hint (`GUIMenu.RenderLive`) so acks/log lines never shift them. Words: the loot
bell is the *collection bell*, leaving a dive is *extraction* (the term is reserved for the platform leaving
the abyss; bell cargo is *banked*, `Dive.BankCargo`). `BellSignal` (`Game/BellSignal.cs`)
is the ping console behind every terminal action (Land / Call Collection Bell / Extraction):
every log line uses `<code> <Reason> · <detail>`. A ping is logged yellow as
`GET label (2100ms)` / `POST label (2100ms)` (no status code, expected wait; nothing else prints right of
the bars), counts as a response after a latency scaled by the 1..4 `SIGNAL` bars
with a single green line (chance `BaseSuccess + SuccessPerBar * bars`): `GET` pings (`post: false`,
submenu fetches Destination / Upgrades) log `200 OK · Data package received.`, `POST` pings
(`post: true`, Land / Call Collection Bell / Extraction / Travel / upgrades) log
`200 OK · ID <random 7-digit>, estimated queue <the settleDelay in ms>.`, then runs the action after `settleDelay` (default `AckResolveDelay` 0.2 s;
Land, Extraction, Call Collection Bell and the Upgrades purchases pass `CollectionBell.SettleDelay`, a random 5–10 s); or fails after the extra `TimeoutDelay` 1.2 s wait with
`504 Gateway Timeout · The response timed out.` and does nothing, so the player must ping again (the 504 line is deferred by `TimeoutDelay`, so a new `Send` drops any unlogged pending line alongside `Log.Clear` — otherwise a retry shows a stale 504 under the fresh request); more than `PingLimit` pings in `PingWindow` return `429 Too Many Requests ·
too many pings, retry/throttled N ms` and throttle for `RateCooldown` at `BellSignal`'s bar floor. Bars drift every few seconds and
a second ping while one is open returns `409 Conflict`; `BellSignal.MinBars` is the single bar floor shared by `Update`, drift, timeout and throttle: 3 while `BellSignal.Menu` is set or in the dock/hub (`World.IsHub`), else 1 — so menu, dock and hub bars only read 3 or 4 while a dive can still drop to 1; `GUIMenu.Ping` sets `BellSignal.Menu = !IsTerminalScreen` while a non-terminal screen (Main, Host, Join, Pause, Death, Load, Settings/Display/Audio/Gameplay/Keybinds, Confirm off a terminal) is pinging, so those pings succeed ~73–90% of the time; `BellSignal.Reset(menu: true)` from `ShowMain` starts it at 4 bars and `Dive.Reset` clears it. Pings survive the menu closing or navigating: `GUIMenu.CancelRead` (called from `Show(false)` and `TransitionTo`) calls `BellSignal.Cancel` (`499 Client Closed Request`) only when the in-flight ping is not a `POST` (`BellSignal.InFlightPost`), so GET screen reads die with the screen they belong to while POST actions (Land / Collection Bell / Extraction / Travel / Confirm / purchases / saves) always run when their ack resolves; POST ack handlers must therefore never depend on `Showing`/`_screen` (do not re-add a `!Showing` guard), and `Render`/`RenderNoScroll` no-op while hidden so a late ack cannot paint a closed menu. Every `BellSignal.Send` logs its `GET`/`POST` request line first, then the outcome. When `reject` is
non-null that outcome is `400 Invalid Request · <sentence>` instead of a ping — every
`!Save.Inst.CanAfford` check (Land, DestinationDetail's `1 > Travel`, upgrade purchase) passes a full
sentence ("You do not have enough credit ...") so unaffordable actions log an error instead of opening a screen. `BellSignal.Text(logLines)`
renders the bars plus the last `logLines` entries (default `LogLines` 4); `DestinationDetail` fits the menu box by
passing 1. `BellSignal.Changed` drives `GUIMenu.RenderLive` so the
terminal text (signal block + last log lines) refreshes without restarting the scroll, and the bars are
mirrored in `BellHud`. `CollectionBell` (`Game/CollectionBell.cs`; `CollectionBellMachine` / `CollectionBellInfo :
ContainerInfo`, right-click opens a chest storage) is the loot container: in the hub
the terminal shows `4 > Ping · Call Collection Bell` until one is called (`CollectionBell.Call` >
`Ship.TryGetHubBellCell(Ship.HubBellCenterIndex)`), then spawns it at `HubCollectionBellCell(HubBellCenterIndex)` and it descends from above; in a
dive Call Collection Bell (`IntentKind.CallCollectionBell` > `CollectionBell.ServerCall`) drops one at a random 2x2
ground cell about 7 blocks from the ship edge (`CollectionBell.MinShipDistance`/`MaxShipDistance`). Phase
(`BellDropPhase`: `Idle`/`Dropping`/`Landed`/`Ascending`) and `Remaining` live
on the info and host broadcasts them via `BellSync` (one handler for both bells); `SummonBellMachine`
(shared drop/land/ascend base of `CollectionBellMachine` and `BroadcastBellMachine`) drives the drop/rise visual
(`StructureMachine.SpriteOffset`; `DropDelay` parks the sprite at `HoverHeight` 120 (off screen) and `DropDuration` is the fall from `DropHeight` —
the collection bell has `DropDelay` 0 and slams down in `CollectionBell.DropDuration` 0.4 s; the 5–10 s wait is the terminal ping's
`CollectionBell.SettleDelay`, not the entity's; the broadcast bell keeps its 3 s `DropDelaySeconds`). `SyncPhase` resets `_phaseTime` on every phase change (so a `PullUp` from outside `OnUpdate` still plays the 1.3 s ascent), a pull-up while still `Dropping` routes through the `Dip` telegraph phase (0.3 s fall from the current height to `DipDepth` -1) before `Ascending`, and the bell collider is enabled only in `Landed` so a mid-air bell can't be interacted with. The shared landing bang every summon bell slams with (`ExplosionProjectileInfo` spawned by the host in the base, clients play thunder + shake; with
`EnvironmentOnly`, `Damage = 200`, `AffectsStructures = true`, `AffectsNatural = true`, `AffectsBells = false`, `BreaksBlocks = false`, no
`Ignites`: `AffectsNatural` bypasses the enemy-source immunity in `StructureInfo.ApplyEnvironmentalDamage` so the slam also wrecks worldgen trees/boulders, without cratering terrain or killing the ship bell; in the hub the base uses `HubLandingBang` with `AffectsStructures`/`AffectsNatural` false so it never wrecks the ship pad),
screen shake + thunder, a `FloatingText` landing bark (`Collection bell active. Thirty seconds. Load
cargo.`), warning barks at 15 s and 5 s remaining (`CollectionBellMachine.LateUpdate`, host and clients
from synced `Remaining`) and a `FloatingText` landmark while `Landed`/`Ascending`. `Dive.Cargo` is `CollectionBell.Cargo` and `Dive.QuotaProgress` adds it live while
unresolved, so depositing bumps the quota (`GUIMain.UpdateQuotaBounce` punches `GUISiege`/`GUIBell`).
`CollectionBell.CountdownSeconds` (30s, both hub and dive) -> host `FinishAscent` banks cargo minus the bank fee
(`Dive.BankFeeRate`: 25% in a dive, 10% in the hub); the collection bell is never pulled up
externally — it leaves only on its own countdown (`Dive.PullUpBells()` retracts only the broadcast bell);
`Dive.Leave` > host `Resolve` banks via `Dive.BankCargo()` (clients `IntentKind.LeaveDive` >
`Dive.ServerLeave`). `Dive` (`Game/Dive.cs`) values collection-bell contents with
`Trade.Worth(Storage)` (`Cargo`). `Resolve(bool, float penaltyRate = 0)` ends the landing: `Dive.Fail` (party wipe via
`PlayerInfo.Die`/`CheckAllDowned`, or `DivingBellMachine.OnUpdate` party-down host) loses the unbanked
cargo, extraction banks `BankFee`-deducted payout into
`Save.Credit`/`QuotaProgress`. Surviving a night siege drops a random relic at the last enemy's death
(`Siege.OnEnemyKilled` > `DropRelic`), which can be carried back and banked. `Ship` (`Game/Ship.cs`)
computes one `Layout` (origin/side, bell cell, hanging collection-bell cell, broadcast-bell cell) reused by `Build`, `Restore`, `Capture` and
`ColumnInside`: `Capture` (host, on `Saves.SaveGameNow` and in `Dive.Resolve`) snapshots every static
structure and persistent loose item on the pad into `Save.shipStructures` (per run, not global) relative to the ship anchor (`Ship.Kept`: any `ItemInfo` with no `DespawnTime`, so non-pickupable gore — blood pools, organs — stays too; timed debris drops);
`Ship.Build` restores clones on the next landing, so the ship persists across landings (anything off the
pad is lost). Buying the Ship or Bell armor upgrade from the terminal calls `Ship.RebuildHub` (`Capture` >
`Scene.SwitchWorld(GenType.Ship, resetDestination: true)`) so the wider pad and the re-armed bell appear immediately. `Scene.SwitchWorld` resets the destination world inside the
post-unload callback (`resetDestination` or `RegenerateOnVisit`), never before `SwitchOut`, so
`World.UnloadWorld` always writes active entities into the outgoing world's chunks. `Save` also runs the quota: every
`DaysPerQuota` (3) ended landings (extract or wipe) `CompleteDay` advances `day` and checks
`QuotaProgress >= QuotaFor(index)` (starts at `3 * Dive.BaseQuota`, ×1.5 per cycle); meeting it keeps
the company, missing it deletes the company (`Saves.DeleteSave`, `Dive.QuotaMissed`) and the `Save`
is abandoned (Next Dive creates a new `Save`). `Quota` and `DaysLeft` are derived from
`day` (`(day-1)/DaysPerQuota`), `Difficulty`/`Density` from `Destination`; no stored `QuotaIndex`/`DaysLeft`/
`difficulty`/`density` fields. Credit is a single abstract number on `Save.Credit` (no currency items, no enemy drops); `Trade.CanAfford`/`TryPay` and `Trade.Give` read/write it, and `Save.CanAfford`/`Spend`/`TryBuy*` operate on it directly. `BellHud`'s CREDIT line shows `Save.Credit` directly. `Resolve` broadcasts
`DiveResultMessage` to clients and both sides call `ShowResult` to show the death/results screen.
Ship hub (`GenType.Ship`, `GenShip`): between-dive world holding only the `Ship.Build` platform (no
terrain/scatter/mobs/weather/sieges; `Weather`, `Environment.Cycle`, `Siege`, `Wildlife` all gate on
`World.IsHub`, true for `GenType.Ship` and `GenType.Port`). A run starts at the port (`BeginNewGame` >
`new Save(GenType.Port)`, see the port section above), so a fresh company spawns on the dock and departs to the hub; loading a save always resumes in the hub (`Saves.LoadSave`). Debug Skip (`Settings.DebugSkip`, Gameplay settings row "Debug Skip", replaces the old title-screen skip): `GUIMain.Initialize` auto-starts a new game, `Intermission` skips the intro/fades, `Scene.DiveOutDeathSequence` skips the run report, and `GUIMenu.BeginNewGame` starts the save directly in `GenType.Abyss` at `Destinations.All[0]` (Shallows) with that destination's weather/umbra instead of the port, so the game boots into the first abyss landing (no port/hub, no company save until a hub return). Host menu shows `Continue` (loads the newest `Saves.Inst.List` entry) before New Game/Load when a save exists, and New Game then confirms (`ConfirmAction.NewGame`). Intermission on a new game shows a randomly generated archived report of the vessel's previous crew's dive (`DiveRecord.Generate`, outcome attributed to that crew) via `Dialogue.ShowEventChain`; it is requested explicitly: `BeginNewGame` → `Server.StartHost(newGame: true)` → `Scene.LoadWorld(newGame)` → `Scene.Start(playIntro, newGame)` → `Intermission.Start(..., newGame)`; load/continue pass false. `Server.StartHost` assigns `id` via `SaveGameNow` immediately, so it must not be inferred from `id == null`. On the first hub landing (`Intermission.Play`, `GenType.Ship` and `Save.broadcastShown` false) the host spawns a `BroadcastBell` (`Game/BroadcastBell.cs`; `BroadcastBellMachine` / `BroadcastBellInfo : StructureInfo`) at `Ship.Layout.BroadcastBellCell` (opposite side of the pad from the collection bell): it hovers for `DropDelay` 3 s before the 0.9 s drop, waits `SpeechStartDelay` 1.4 s after landing, barks its `Instructions` one per `LineStarts` (line read time + `LineGap` 1.2 s) via `FloatingText.Say` in corporate manual tone, then ascends and destroys itself. Phase lives on the info and is synced by `BellSync`; `Dive.Launch` calls `Dive.PullUpBells()` so a dive started mid-broadcast retracts it. It is excluded from ship capture. `BroadcastBellInfo.Script` (`BroadcastBellScript`: `Instructions`/`BellDestroyed`/`QuotaDeadline`, picked from `BroadcastBell.PendingScript` in `BroadcastBellMachine.CreateInfo`) swaps the bark list and end timing: when a dive's diving bell is destroyed, `Dive.CriticalFailure` sets `BroadcastBell.PendingDestroyed`; the next hub landing's `Intermission.Play` (non-newGame) calls `BroadcastBell.ShowDestroyed`, spawning a bell that barks the destroyed-bell line then ascends and destroys itself. In the hub, when the next landing is the quota deadline (`Save.QuotaDeadlineUnmet`: `DaysLeft == 0` and `QuotaProgress < Quota`, once per `Save.day`), interacting with the diving bell (`DivingBellMachine.OnActionSecondary`) runs `BroadcastBell.ShowQuotaDeadline` (plus a `BarkModule.Warn` bark when the bell spawns) instead of opening the terminal (nothing starts automatically on landing; a terminal press while another broadcast bell is up — e.g. the `BellDestroyed` report that still plays first on that landing — sets `BroadcastBell._quotaPending`, and `BroadcastBell.OnFinished` (called from `BroadcastBellMachine.OnFinishingAscent`) starts the quota bell once that bell leaves); it spawns the `QuotaDeadline` bell: after it starts talking (`SpeechStartDelay`), host `DropQuotaBells` drops three quota collection bells at `Ship.HubCollectionBellCell(i)` on the collection-bell side, one every 1.5 s; each quota bell runs its own `CollectionBell.QuotaDeadlineSeconds` 60 s countdown from its landing (so they expire and ascend one by one, staggered like the drops) and is silent (`Bell.QuotaDeadline` skips the landing announcement and the 15 s/5 s warnings). The quota broadcast bell stays `Landed` while `CollectionBell.HasQuotaDeadlineBell`, barks its `QuotaCountdown` table as `CollectionBell.Countdown` crosses 45/30/15/10 s, waits `VerdictDelaySeconds` 4 s after the last quota bell is gone, then picks `BroadcastBellInfo.Verdict` (`BroadcastBellVerdict` `Met`/`Unmet`, compared against `Save.Inst.QuotaProgress >= Quota` after the bells bank, synced through the `verdict` byte on `BellStateMessage`) and barks the matching `QuotaMetLine`/`QuotaUnmetLine`; `Met` runs `Save.CompleteDay` there (day advances, `QuotaProgress` resets, and the day-derived `Quota` target advances with it, so the hub HUD shows the next quota's days, not `0 left`; clients get both from `EnvironmentSync`), barks `BarkModule.QuotaMet`, then ascends as normal, while `Unmet` calls `Dive.QuotaDeadlineFailed` (runs `CompleteDay`, deletes the save, guarded by `World.IsHub && !Scene.Busy`); any `quotaMissed` `Dive.ShowResult` barks `BarkModule.QuotaFailed`. `ShowResult` on a hub `quotaMissed` runs `Scene.DiveOutDeath`: the same hub dive-out presentation as `Scene.SwitchOut` (pre-shake, `EnvParticles.Fall`, shake ramp, fade out) without the diving-bell chain-shuffle telegraph, pulling the broadcast bell up at the fall start and calling `BellMachine.StartChainShootUp` on the diving bell so its chain whips upward as the platform drops; `DiveOutDeathSequence` instead dims to the intermission lighting (`Environment.Force(Dim)`), gives players a gentle `DeathFloatGravity` 1 upward gravity (`MovementModule.HandleMove` supports either sign for terminal velocity) so they drift slowly up, and runs `DeathFallRumble` (escalating `DeathShakeScale` 1.5 shake + max fall emission) with no screen fade until the report ends; it then fades `DeathFadeOutDuration` 3 s (`Intermission.ShowRunReport` fades after its dialogue, or directly when `Settings.DebugSkip`), stops the rumble only when fully black, and calls `GUIMenu.ShowDeath(faded: true)`: dims the world, fades in and shows `DiveRecord.GenerateRun` (days survived, quota, credit) through `Dialogue.ShowEventChain` before `GUIMenu.ShowDeath()` tears the world down to the death screen ("The quota went unmet"), whose first row is now `Restart` (`StartNewGame`). The report stats ride the `day`/`quotaProgress`/`quota`/`credit` fields of `DiveResultMessage` so clients show the same run stats. `DivingBellMachine.OnActionSecondary` refuses the diving bell terminal (barking "Terminal locked for the quota audit." and swinging instead of opening) while `BroadcastBell.QuotaDeadlineActive` (quota broadcast bell `Dropping`/`Landed`, unlocking as soon as it ascends after a met verdict) or `Scene.Busy` (the unmet death fall), so the terminal is unusable during the quota-deadline sequence. `BroadcastBell.ResetPending` clears the pending flags on `Scene.LoadWorld`. `CollectionBell.Bells` is a list (hub quota event has three live bells; `HasBell`/`Cargo`/`Countdown` aggregate over live bells, `Dive.ClearCargo` clears every bell), while the single hub Call Collection Bell uses `Ship.TryGetHubBellCell(Ship.HubBellCenterIndex, out cell)` (middle of the three cells).
`DivingBellMachine` opens `GUIMenu.OpenTerminal`; in the hub that is the `Terminal` screen (Land /
Destination / Upgrades, with Bell armor and Ship rows in the `Upgrades` submenu; `Destination` and `Upgrades` return
to `Hub` on ESC). Every menu screen is the same ping console: rows render as `N > Ping · Label` through `GUIMenu.Row`/`Rows`, and every
numbered option (Main, Host, Hub, Destination, DestinationDetail, Upgrades, Pause, Settings, Display/Audio/Gameplay,
Keybinds, Load, Confirm, Death; plus Enter on Join and the key captured on the Keybind screen) dispatches through one helper
`GUIMenu.Ping(label, onAck, reject, post, settleDelay)` = `Audio.PlaySFX(Text)` + `BellSignal.Send`; mutations are POST, pure
screen fetches/navigation (including opening the Confirm dialog — `1 > Ping · Confirm` is the POST) are GET,
and `reject` sentences log `400 Invalid Request`. Only ESC (`Back`) and the Join text
cursor stay immediate. All screens render through `GUIMenu.RenderLive` in one order: `BuildText()` content, then `ESC > Back`
(`HasBack`, absent on Main/Death), then the signal block (`BellSignal.Text()`, one log line on `DestinationDetail`), then any
toast; `BellSignal.Update` is ticked from `GUIMain.UpdateMenu` so it also resolves outside gameplay, and `ShowMain` resets
`BellSignal` for a clean log. Choosing a destination row opens `DestinationDetail`, `1 > Travel`
pings (`travel · <destination>`, 429 when unaffordable) then selects it, and upgrades (`1 > Bell armor` / `2 > Ship`)
are bought after the ping's `CollectionBell.SettleDelay` (same ping wait as Land / Extraction, so an upgrade is not instant) — neither has a confirmation screen (`ConfirmAction` only covers Save / Load /
Keybind / NewGame / Locked); `Upgrades` also shows the signal block because buying is a ping; bank/quota/days live in the bottom-right `GUIBell` HUD (`BellHud.Text`, wired as `Main.GUIBell`; the QUOTA line reads `Dive.QuotaProgress` (banked + unbanked `Dive.Cargo` while the
dive is unresolved) so progress updates live, and `Save.QuotaProgress` itself is mirrored to clients by `EnvironmentSync` next to `day`) — no collection countdown line there, the bells bark it (see `CollectionBellMachine.LateUpdate` and `BroadcastBellMachine.QuotaCountdown`); `GUISiege`/`GUIBell` panels (and the whole inventory HUD via `GUIMain.SyncHudVisibility`) hide while `Scene.Busy` — no `BellSignal` line there
(signal lives only in the terminal menu), bell HP and the night/siege countdown + spawn bar live in the sibling
`GUISiege` HUD (`SiegeHud.Text` + `SiegeHud.Status`, the break countdown reads "Night arrives in Ns"); both stay visible on the terminal screens (`GUIMenu.TerminalShowing`), not in the
terminal menu; `Land` calls
`Dive.Launch(destination)` (spends travel `Cost`, reseeds, replaces `worlds[Abyss]` with a new `World`,
captures the hub pad via `Ship.Capture`, `Scene.SwitchWorld(Abyss, fullSaveToClients: true)`).
`Dive.Resolve`: extraction banks cargo, wipe loses it; `CompleteDay` quota miss deletes the save and
shows the Death screen (terminal). Otherwise `ReturnToHub` refills the party to `PartySize` and
switches to `Ship` with `resetDestination: true` (fresh hub world from `Save.shipStructures`) and a
full-save resend to clients (roster changes). `Ship.Build` places the hub spawn on a clear
pad corner and uses `spawn.y - 1` as the pad floor when `world.GenType == GenType.Ship`;
Fall-off-map: `GroundMovementModule` tracks each entity's `DynamicInfo.LastGroundPosition` (grounded, `Velocity.y == 0`, `y >= 0`) and, when `y < DynamicInfo.FallBackY` (`-15`, shared by players and entities), calls `DynamicInfo.FallBackToGround` (teleports to the centre of the last ground spot's cell (`Floor` + 0.5 on x/z, same y, so it lands mid-block instead of on the ledge edge), plays `HitSfx`, `-2` HP via `ApplyDamage`); `Scene.RecoverFallenPlayers` (hub) uses the same threshold and helper. Void damage has no `OnHitInternal`, so the SFX is played inside `FallBackToGround`, not by the hit path. `ViewPort.HandlePlayerFollow` clamps the viewport `y` to `MinDepth` (`0`, world bottom) so a falling entity leaves the screen before the fall-back fires. `Scene.Start`
calls `Dive.Reset` on every world entry; `Dive.InDive` guards `CanLeave`/`Fail`/`Resolve` to the
Abyss world. `Scene.SwitchWorld` generates the destination world synchronously before broadcasting.
Loadout (`MenuScreen.NewGame`): Destination picker (`Destinations.All`, `Game/Destination.cs`, travel `Cost` 0/200/400/600/800/1000 (0–25 `Item.ValueUnit`) paid from
`Save.Credit` in `Dive.Launch` plus `Difficulty`/`Loot` (`WorldDensity`) and `destinationIndex` filling
`Save`; each `Destination` carries an `EnemyTier` and a `Weathers` list, and `DestinationEnemyPool` builds the
weighted siege/boss pool from one shared tiered catalog (tiers below the destination attenuate by 0.55 per
tier, higher tiers by 0.1, min weight 0.02) so easier mobs still appear on harder moons; ambient
hostile `Wildlife` uses `DestinationEnemyPool.Allows` (tier <= destination+1); `Dive.Launch` rolls the landing's
fixed `WeatherPhenomena`), Bell armor (`BellHealthFor`) and Ship size (`ShipCost`, +1 block per side per level). Destination data
(`DestinationUnlock` flags on `Save.Unlocked`, cleared by `Save.Reset`): `Trench`←tune `OldRadio`
interact; `Bone Fen`←search `Bookshelf`; `Abyssal Deep`←inspect world-gen `CrashedBell`
(`GenTaskCrashedBell`); `Lantern Reef`←ask `Stargazer` NPC (`EncounterDirector` petitioner). `GUIMenu`
Destination list (unlocked moons only, `NthUnlockedDestination`; rows show name + coloured cost, `Weather.Current` on top
and the signal log below) →
`DestinationDetail` shows `Difficulty · travel cost` first, then `Destination.Flavor` unwrapped and `1 > Travel` (no
loot/enemy/weather-list rows); `RenderLive` trims trailing newlines so list pages don't gap before
`ESC > Back`; locked moons blocked in
`PickDestination`/`Dive.Launch`. Party size
is fixed (`Save.PartySize`). `Scene.Start` calls `Dive.Reset`; the Death
screen offers Next Dive/Load/Main Menu and reports the result. Company saves (`Saves`): binary
`Companies/<id>/Save` file per company; `Saves.List` holds the loaded `Save`s found by scanning
`Companies/` (no index file, no separate slot summary); company meta (credit/quota/upgrades/unlocks)
lives directly on `Save`. Worlds are runtime-only: `World.Cache` (in `World.cs`) holds visited
worlds, `World.Inst` = `World.Get(Save.Inst.current)`, `World.Reset` replaces a world
(`RegenerateOnVisit`, hub reset, dive launch), `World.Adopt` installs a client/console world,
`World.Clear` runs when the active save changes (`Save.Set`) or a session ends (`Session.End`);
only the current world is generated (`Gen.GenerateAllFor(World.Inst)` in `Intermission`).
Worldgen inputs are `Save.Inst` (`density`/`dungeonDepth`) plus the generated `World` itself; each
`World` instance rolls its own random `Seed` in its constructor (no company/save seed — a fresh
Abyss/hub/dungeon world means a fresh layout, Lethal Company style; cached worlds keep their seed
and are sent to clients inside the serialized `World`). `Gen` singletons cache their `IGenTask`
pipeline once (`Tasks` must not allocate per chunk), `Gen.GetDeterministicOffset`/`Create*Random`
derive from `World.Inst.Seed` and cache per (salt, seed), `GenSocketRooms.BuildLayout` derives its
full-entropy layout seed from `CreateWorldRandom(LayoutSalt)` and returns a `RoomLayout` instead of
storing per-run state on the shared `Gen` singleton, `IGenTask.RunChunk` takes the `World`, and
`GenTopology` caches on (seed, bounds) — only Abyss uses it (`GenHelpBiome.GetBiomeType` returns
`Grass` outside Abyss, so runtime biome queries in Backrooms/Dungeon cannot regenerate or clobber
Abyss topology).
`MapLoad` chunk mesh loads capture `World.Inst` before `Task.Run` and discard the result if the
world changed during the await.
Saving is hub-only and explicit: `SaveGameNow` ignores non-hub/non-host calls, captures the hub ship,
writes the company; called at host start (`Server.StartHost`), dive launch, hub return
(`Dive.ReturnToHub` `Scene.SwitchWorld` `onSwitched`), upgrade purchase, and
hub pause/autosave/quit; mid-dive pause Save is blocked; quit/Alt+F4 keeps the last hub save
(`Main.OnApplicationQuit`), quota miss deletes the company (`Saves.DeleteSave`). Multiplayer
`SaveSync` sends a `SaveSnapshot` (company `Save` + current `World`) via BinaryFormatter.

**Adding feedback/effects**
Local player feedback belongs in `Terraform.PlaceFeedback`; replicated particles use `Particle.Create` (host enqueues via `EffectSync`). Don't emit synced particles from hooks that run on every peer (`World.SetBlock`, `EntitySync` receive) or they double-spawn.
Structure shakes share one spec (`HitSwayAngle`/`HitSwayTime`/`HitSwaySpeed` = get-hit = interaction = placement; `SwingIntoPlace`/`SwingFromInteraction` differ only in the `ScalePop` from). Right-click toggles (chest/shelf/bell/converter/station/lamp/terminal/sign/headstone/bed/radio/barrel/door/torch stand) call `SwingFromInteraction` (bounce only). `StructureMachine.InteractFeedback` adds `Smoke` and is only for item events: `ItemRecipe.CraftNow`, `CraftInfo.Update` on craft finish, `ConverterInfo.Update`/`BatchConverterInfo.Update` on payout, `Storage.NotifyStored` (deposits via `Storage.AddItem`/`TryStore` into a structure storage) and the cursor-slot deposits in `GUIChest.ActionPrimaryDown`. NPC talk/trade bounces with no smoke via `GroundMobMachine.InteractBounce` -> `GroundAnimationModule.Bounce` (called from `NPCMachine.BeginInteraction`/`ShowDialogue`/`ToggleStation`, `BoundNPCMachine.Rescue`). `ItemRecipe.Reach` (craft/container range) is 9. `PlayerInfo.AcquireTarget` calls `MarkHostile()` on any non-player mob a human hits, so allies (whose `IsThreat` is Enemy hitbox or `HostileToPlayers`) engage hit sheep/cows too.
Projectile landings shatter into local `SpriteDebris` shards (`RangedProjectileInfo.Land`, `ShardGrid` 2×2, 3×3 when `Radius >= 0.25`, egg 7×7; grenade/molotov/poop landings do the same) and ground hits add a `Spark` + `HitDust` puff.

**Cooking**
Station recipe lists are the `PoolDefs` entries in `CraftInfo` (shared `RandomCount == 0` pools must fit the 2x6 grid, max 12): `Desk` lists `Anvil`, `Anvil` lists `LightningRod`; `Campfire` cooks charcoal, skewers (`MeatSkewer`/`VeggieSkewer`/`MixedSkewer`/`ChickenSkewer`) and `CookedDeathcap`; `Grill` (`GrillMachine`, crafted at the Workbench) is the only station listing `CookedMeat`/`CookedChicken`/`CookedEgg`; `CrockPot` runs batch dish recipes in `CrockPotInfo`. Skewer recipes live in `ItemData` and tutorial step 5 advances on eating any skewer. `CampfireMachine.HealRoutine` ticks the `Cozy` heal status on `DynamicInfo.IsNonHostile` entities (players, friendly NPCs, pets) within 6 blocks every second; structures are never repaired.

**Spiders and webs**
`SpiderMachine` (and `Viper`) lobs `WebProjectileInfo` via `MobLob` every 3.5s at 2–9 cells: it damages the player (2, `HitEffect = StatusEffects.Webbed`) and, only when it lands on the map (not on a target hit, tracked by `OnHitTarget`), spawns `ID.SpiderWeb` in the air cell it lands in. `SpiderWebMachine` (`HarvestableMachine`, `SpiderWebInfo`) harvests with an empty `HarvestableDefinition` (drops nothing, breaks down); stepping within 1.2 applies `Webbed` (50% slow, 1s), alerts spiders within 20 and breaks the web through `SpiderWebInfo.Break` (same harvest path as swinging).

**Scav camps**
`GenTaskScavCamp` scatters camps of 3–5 `ScavTent` around a `ScavCampChest`; `ScavTentMachine.MaxUnits` 2 leashes a scavenger/scavenger archer per slot (leash 8), so a camp fields 6–10 scavs.

**Planter farm**
`PlanterMachine.OnActionSecondary` plants seeds / harvests; `Water()` runs from water splash or sprinkler.
`PlanterInfo` + `PlanterSync` replicate planted/watered/grown state; attachment shows Seedling then crop sprite;
`StructureInfo.WorldStatus` floats status labels like furnace crafting; grown planters harvest on hit via `PlanterInfo.OnHitInternal`.

**Mimics**
`Wildlife` spawns both mimics in Grass/Forest, day or night: `TreeMimicMachine` (`ID.TreeMimic`) roots in
`MobIdle` during the day (passing for a tree) and stalks at night; a hit starts its `FleeThrow` `MobFleeDespawn`
(loot on startle), which lobs `ThrownItemProjectileInfo(drop: false)` sticks/wood/acorns at the target while
running. `FlowerMimicMachine` (`ID.FlowerMimic`) disguises itself as an Orchids/Tulips/Daisies
sprite chosen from `Info.uid` (must match on host and client) and stays passive until `FlowerMimicInfo.OnHit`
wakes it and every still-disguised `FlowerMimicInfo` within `RevealRadius` (flip to `HitboxType.Enemy` +
`MarkHostile`, target the attacker). Revealed ones reuse the `MoleMachine` brain instead of melee: hold range,
lob mud/seed `ThrownItemProjectileInfo(drop: false)` through `MobLob` (`SeedLob`) on a quick cooldown, then `MobBurrow` away;
any hit burrows them too (`FlowerMimicInfo.OnHitInternal`). `Wildlife.GroupSize` spawns flower mimics as a
scattered patch.

**Chicken flock**
`ChickenNestMachine` spawns Rooster, Hens, Chicks and pins them with `INestDweller.SetNest`;
`NestDwellerMachine` owns the shared nest anchor, leash and `AttackOrChase`. Only `RoosterMachine`
scans for player intruders and interposes (`MobInterpose`) or attacks when the player nears the nest.
`HenMachine` roams its nest and only retaliates when attacked (`Info.Target` set, disengages past `DistDisengage`);
`ChickMachine` follows hens and never attacks, though `ChickInfo.OnHit` rallies nearby hens and roosters.

**Gnome and rats**
`GnomeMachine` throws instead of stealing or fleeing. It mounts the nearest free rat whenever it is
unmounted (`GnomeMachine.TryMount`, which claims `rat.Gnome`) and stays a rider: the gnome's seat follows
the rat and the rat's brain chases and bites. Armed (`Info.Equipment`) it lobs the held item at the
nearest player (`MobThrowItem` > `MobLob` > `ThrownItemProjectileInfo`, which drops the item back into the
world where the shot lands); unarmed and on foot it walks to any loose collectible item
(`GnomeMachine.FindLooseItem`) through `MobFetchItem`/`IItemFetcher.PickUp`. `RatMachine` is an
`IItemThief` (its bite can disarm the player) that binds itself to the nearest gnome within `BindRange`
and fetches loose items, carrying them to the gnome (`PickUp` > `GnomeMachine.Receive` within
`DeliverDistance`) for the gnome to throw; mounted, the pair has both abilities (bite to drop, grab,
throw) and shares damage — a hit on a ridden rat also lands on the gnome (`RatInfo.OnHitInternal`). Gnomes and rat packs both spawn from `Wildlife` at night. The pair is two entities, not a rider
entity: the rat's death leaves the gnome standing and it claims another rat, and a rat outliving its gnome
hunts on its own. The gnome drops its held item on death (`GnomeInfo.DropHeld`).

**Mortar / burrower enemies**
`MobLob` is the arcing "mortar" attack state (telegraphed lob, `RangedProjectileInfo` with `Gravity`);
it drives `EquipSwingTelegraph` > `EquipSwing` > `EquipSwingCooldown` clip-by-clip (no `WaitForSeconds` holds,
telegraph played at animator speed 0.3 like `MobAttackSwing`) and resets `EquipIdle` in `OnExitState` (every
throwing mob — mole, gnome, flower mimic, tree mimic — must play that full sequence or the sprite freezes/skips
the cooldown or sticks in the rotated swing pose);
`ArtilleryMachine` (`ID.Acolyte`) is the pure artillery brain, holding the 4–14 range band and firing on a cooldown.
`MoleMachine` (`ID.Mole`) reuses `MobLob` and adds `MobBurrow`: `MoleInfo.OnHitInternal` calls `BurrowAway`
on any damaging hit, which sinks the mole, tunnels to a fresh surface spot 4–8 blocks around its target and pops
back out with dust. `MobBurrow` owns `SpriteCharRenderer.enabled`, the collider and `Info.Burrowing`
(GroundMovementModule skips movement while true) and only moves on the host; its optional `emergeTelegraph`
waits under a dust-warned spot before popping (`RisenMachine` passes 0.9s). `RisenMachine` (`ID.Risen`) keeps its
`HostileMeleeMachine` brain plus a `MobRise` intro and re-burrows via `MobBurrow` after `SurfaceDuration` with a
target. `UndeadMachine` (`ID.Undead`) is the risen-style fodder: slow `MobRise` intro, never burrows again
(no `MobBurrow` state) and always spawns as a group of 5 (`SiegeArchetypes.GroupSize`, shared by `Wildlife`
packs and siege packs), mapped to `SiegeArchetype.Burrower`. `MobRise` leaves the collider enabled and sets
`Info.Burrowing`, so `MobInfo.Retaliate` only retargets while burrowing — a hit mid-rise must not switch
state (that drops the mob underground with gravity + knockback restored, so it slides off across the map);
`MobRise.OnExitState` also snaps back to surface Y if exited before surfacing. `SiegeArchetypes.Spawn` gives
each group member its own angle around the player, and `Wildlife` scatters each group spot sideways along the
spawn arc (`SpawnPlacement.OffScreen`, one chunk out, so packs never pop in on screen). Burrowing mobs
(`Info.Burrowing`, set by `MobRise`/`MobBurrow`) are never valid targets for AI players (`PlayerMachine.IsThreat`)
or friendly NPCs (`NPCMachine.UpdateThreat`) — they drop a target that digs in instead of swinging at the spot.
`BurrowSpot.Pick` chooses the emerge cell: `NavMap.TryFindSurface` around the target (4–8, ±6 height)
rejecting spots too close to where it dug in, so burrowers never resurface at the same spot; the
`GiantWormMachine` boss uses the same pick for its tunnel-then-leap and tramples along its leap arc. Its body is a chain of
`GiantWormSegmentMachine` entities (`ID.GiantWormSegment`, own HP equal to the head's `BodyPartHealth`, shake/flash/gore on hit) driven by `WormBodyModule`, which spawns them on the host and
adopts them when a segment dies and splits the tail into a new worm. Both `Mole` and `Risen` map to
`SiegeArchetype.Burrower`; `Mole` sits at index 3 so burrowers reach the day-5 siege pool.

**Suicide bombers**
`SuicideBomberMachine` (abstract `GroundMobMachine`) chases its target and, inside `TriggerDistance`,
calls `Halt` (`PathingStatus.Reached` + zero direction, back to `DefaultState`) and counts down
`FuseDuration` before spawning its `Blast` with `HitboxType.All` (friendly fire hits other enemies)
and setting its own health to 0. `WitnessedMachine` (`ID.Witnessed`, siege difficulty 8) is the plain blast; `BloaterMachine` (`ID.Bloater`, difficulty 9) is the acid
variant: no fire particles, `SplashParticle = Particles.Acid`, and `HitEffect = StatusEffects.Acid`
(damage-over-time `ID.Acid`, visual `Particles.Acid`). `ParticleAcid` animator state/clip and
`ParticleAcid.png` sheet live under `Resources/Texture`; `Sprite/Witnessed.png` and the green
`Sprite/Bloater.png` are separate sprites.

**Latching**
`ILatcher` is the enemy-side contract (`LatchingMachine` base owns the shared pounce/latch AI, `LatcherMachine` = `ID.Latcher`,
`TickMachine` = `ID.Tick`); `RestrainsVictim` marks whether a latch takes control. `PlayerInfo`
owns the latch set (`AttachLatcher`/`DetachLatcher`/`ReleaseLatches`), the synced `Latched`/`Restrained`/`Carried` flags
(`PlayerSyncMessage.latched`/`restrained`/`carried`), and the removal rules: swinging a weapon (`PlayerMachine.Attack` >
`PlayerInfo.SwingOffLatches`; remote clients send `PlayerLatchSwingMessage`) or taking external damage (override of
`DynamicInfo.ApplyDamage`; latcher self-drain uses `ApplyLatchDamage` so it doesn't break the latch). Only `IsRestrained`
blocks the player (`PlayerInfo.OnUpdate` freezes movement, `Control`/`Terraform`/`Inventory` gate interactions,
`PlayerMachine.OnUpdate` only allows the escape swing, `PlayerMachine.UpdateAllyBrain` idles) and cancels its AI target.
`MobLatched` is the reusable riding state (follows `Info.Target`, zeros knockback, detaches on exit); `MobLatchPounce` is the
leap-and-latch attack that calls `ILatcher.Latch` on contact. A latched `EnemyInfo` skips `Retaliate` so other players can
damage it without knocking it off; death/unload exits `MobLatched` and clears the victim. `LatchingMachine.Release` flees for
a short cooldown; `TickMachine` drains 1 HP/s while latched without restraining. Both spawn ambiently at night via `Wildlife`
and in sieges via the current destination's `Destination.Enemies` pool; Tick uses `Maggot.png` copied as `Tick.png` as a placeholder sprite.
`HarpyMachine` also implements `ILatcher` for its grab: its melee is `MobHarpyGrab` (telegraph at animator speed 0.3,
then swing calls `Latch`; getting hit during the wind-up drops it into `MobHit` and cancels the grab) instead of the old
talon projectile. `MobHarpyCarry` climbs ~14 blocks carrying the restrained victim (`PlayerInfo.Carried`; host is
position-authoritative while carried — `PlayerSync.ApplyClientState` ignores a carried client's position and the client
adopts the broadcast position), then lets go so they fall; swinging a weapon while carried (`SwingOffLatches`) releases
early. Fall damage lives in `PlayerInfo.OnUpdate`: it tracks the peak downward `Velocity.y` and the seconds spent faster
than -10, and on landing after >0.3s applies `ApplyDamage((int)(_fallSpeed*6/Gravity))` (was previously reading the
already-zeroed landing velocity and inverting the sign so falls healed).

**Squad-pressure enemies**
These attack the ally brain instead of HP; each is a plain `EnemyInfo` + a small machine.
- **Panic** (`PlayerInfo.Panic`/`IsPanicked`/`PanicUntil`, host-only, `[NonSerialized]`): the ally brain
  (`PlayerMachine.UpdateAllyBrain`) hands over to `MobPanic`, which re-rolls `PathingTarget.Roam` every 0.8s
  (random running) until `PanicUntil`; any damage clears it in `PlayerInfo.ApplyDamage` and `MobHit` takes over.
  `ScreamerMachine` (`ID.Screamer`, no attack) panics every AI player (`PlayerInfo` with a `PlayerMachine`,
  never `Main.PlayerInfo`/delvers) inside `ScreamRadius` on a 6s cooldown. Panic ignores `IsRestrained` victims.
- `AllyLatcherMachine` (`ID.AllyLatcher`): `LatchingMachine.UpdateLatchTarget()` is the target hook — default is
  the nearest player, this one only accepts `PlayerInfo != Main.PlayerInfo && !IsDelver`. Latch rules are the
  shared ones, so the leader frees the ally by killing/hitting the latcher or the ally.
- `PocketThiefMachine`/`PocketThiefInfo` (`ID.Thief`): walks to the nearest AI ally, steals a whole stack out of
  their `Storage` (`slot.Clone()` then `slot.clear()`), holds it in `Equipment` so `PocketThiefInfo` drops it on
  death, and flees via `MobFleeDespawn`; getting away destroys the stack.
- `ScavengerScoutMachine` (`ID.ScavengerScout`): phases `Roaming > Fleeing > Waiting > Fighting`.
  Roaming: spots a player inside `SpotRadius`, barks (`FloatingText.Say`) and runs (`MobEscape
  { StopDistance = OffscreenDistance }`, re-entered while closer than that). Waiting: off screen,
  counts `SummonDelay` (a player coming back inside `SpotRadius` restarts the flight). Fighting:
  `CallPack` spawns the pack with `SiegeArchetypes.Spawn` around the player (scavengers only, size
  `MinPack + Siege.Wave / 4`, cap 6), `EnemyInfo.Hunt`
  makes the scout itself come back and pelt the party with `JunkThrow` (`MobLob` +
  `ThrownItemProjectileInfo(drop: false)`, sticks/flint/acorn/shell, no melee). Killed before the call = no summon. It is slower than
  a player on foot (`SpeedGround 5`) so the party can run it down. `PathRandom`'s escape target is
  flat (`dest.y = 0`); a vertical term there made every Escape path climb and hop.
- `HealerTotemMachine` (`ID.HealerTotem`, `StructureInfo`, `OperationType.Chopping`, threshold 1,
  `SpawnsRubble = false`): heals `EnemyInfo` in radius every 2s. Allies never target structures, so only the
  player chops it; it removes itself from the chunk's `StaticEntity` and `Destroy()`s at daybreak. Sieges spawn it
  through `SiegeArchetype.Structure` (`SiegeArchetypes` places it on a surface near the player).

**Ambient gameplay lifecycle**
`Main.InGameplay` (`SceneMode.Game && !Intermission.Blocking`) gates `Main.Update` world simulation (ambient environment,
terraforming, HUD, inventory, `Control`, wildlife, sieges, FX) and `Siege.Run` — but not the player: a landing or extraction
sequence only blacks the screen out, so `Main.Update` keeps `ViewPort.Update` running while `Intermission.Blocking` (camera
follow) and `PlayerInfo` keeps control in every `PlayerStatus` except `Incapacitated`, the only state that drops the input
direction (`HandleMovement` otherwise recomputes `Direction` from live keys each frame). `PlayerStatus.Respawn` is pure
invulnerability (`GrantWorldSwitchProtection`, `IframesCurrent`), never an input lock, and `GroundAnimationModule` only
skips downed players. `Main.GameOver` (death fade) sets `SceneMode.GameOver`; `Main.LeaveGame` (teardown, disconnect) sets `SceneMode.Menu`.
Both call `Environment.Stop`; `Intermission.Start` also calls `Weather.Stop` to deactivate rain/snow/leaf.
The hub (`World.IsHub`) hides ambient `EnvParticle`s; `Scene.SwitchOut` activates `EnvParticles.Fall` only for a hub→dive departure (`falling = leavingHub && diveTransition`), ramping emission 0→250 until the fade to black completes, then hiding it (so the hub→hub `Ship.RebuildHub` upgrade switch shows no fall particle). `Scene.SwitchOut` first runs `Scene.DispatchNotice`, which barks a `FloatingText.Say` line on `Dive.Bell` and holds `NoticeHoldTime` 2 s before the first screen shake (`ScreenShake.PreShakeSequence`): `DiveNotice` for a dive, `ExtractionNotice` for an extraction and for the port departure (`Save.Inst.current == GenType.Port`, followed by `PreShakeSequence`), `UpgradeNotice` for the hub upgrade rebuild (no pre-shake there); `Scene.DiveOutDeathSequence` dispatches `DisposalNotice` ("Please hold tight. ... process initiated.") before its pre-shake. A departure to the hub is gated on boarding before anything is resolved: `Dive.Leave`/`ServerLeave` (abyss extraction) and `Dive.DepartPort` both call `Dive.BeginBoarding`, which runs `Scene.GatherPartyOnPlatform` (host): it sets `PlayerMachine.RallyParty(Dive.Bell)` (a static `_rally` that `PlayerMachine.TryRally` enforces in `UpdateAllyBrain` over work/loot/leader, chasing the bell with `IActionType.Follow` so allies huddle within `DistFollow` on the pad; only AI allies within `RallyRange` 15 of the bell rally; the controlled diver keeps their own controls until they have stood on the pad during the rally (`PlayerMachine.EnforceBoarding` sets `_playerBoarded`) — from then on stepping off for longer than `OffPadLeeway` 0.75 s hands control to the rally (`Info.Target = _rally` follow, `IsRallyDriving` makes `Info.HandleMovement` skip input and `MobChaseAction` keep the follow) until they are back on `Ship.OnPlatform`, where the target is cancelled and control returns — rallied AI allies still fight via `TryRallyFight`/`Fight`, which only engage threats within the 1-block `RallyFightMargin` around the pad (`InRallyZone`) so they never wander off it, and `MobChaseAction` holds the reached follow at the bell instead of cancelling it — barks `BoardNotice` ("...within 10 seconds.") and `BoardWarnNotice` at the 5 s mark on `Dive.Bell` (`Scene.BarkAboard` also makes the AI party members already on the pad bark `BoardGetOnBark` at the stragglers, `BarkStragglers` makes the stragglers bark `BoardWarnBark`), and if every standing party member isn't `Ship.OnPlatform` within `BoardTimeout` 10 s it clears the rally (cancelling the target of any player still following it), barks `CancelNotice` ("Extraction cancelled...") and leaves `Scene.PartyBoarded` false so `Dive` skips `Resolve(true)`/`SwitchToHub` — the extraction is simply cancelled and can be pinged again. Only when everyone is aboard does `Dive` resolve and `Scene.SwitchOut` play the hold-tight notice, pre-shake, shake ramp and fade to black — a plain fade with no pad/bell/party despawn or dedicated bang (the pad is simply unloaded with the world). Just before the unload `Scene.SwitchOut` (host) calls `Dive.CaptureStowaways`, which stashes up to `StowawayCount` 2 hostile mobs (`MobInfo`, not `IsNonHostile`, `HitboxType.Enemy` or `HostileToPlayers`) standing on the pad in a static `Dive.Stowaways` list; `Intermission.Play` calls `Dive.SpawnStowaways(Ship.PlatformCenter)` at the fade-in (after the black 3.5 s hold) so 1-2 enemies ride the pad into the hub, appearing in the middle of the pad rather than on the party.
`Environment.Update` only blends lighting. Skip-title intermission waits 2s before fade-in. `Environment.Cycle` runs daytime prep (day → dusk → first night) once per landing then stays night forever; `Save.day` advances once per resolved landing (`CompleteDay`: `day++`, `DaysLeft--`, quota check), and `Environment.BeginDay` rolls `_dayType` + `DayTriggered` once when the next landing's prep starts. `Siege.Run` chains sieges with a `BreakDuration` (54s) break between waves (`Siege.BreakRemaining`, `Siege.Active` only during the wave); `Dive.CanLeave` has no siege gate, so players can extract anytime including mid-siege; `Siege.Visible`/`SiegeHud.Text` show the break countdown. `Siege.WaveLoop` only spawns: a wave ends the moment `_spawned` reaches `Quota` (no kill gate, no timeout) and spares stay alive into the break/next wave; pacing is per spawned mob (`BaseSpawnInterval` 4s each, `WaveLoop` waits `BaseSpawnInterval * spawned` after a pack, first pack at 8s) so a wave never dumps its quota at once; the HUD bar is spawn progress only (no "left" count); `PickRelicBearer` marks one random living relentless enemy whose death drops the relic (`Siege.OnEnemyKilled`). `EntityDynamicLoad.Update`'s farthest-raider despawn is gone, so raiders are only culled by chunk unload or `DespawnRaiders` when sieges are off. A bell that hits 0 health never breaks: `StructureInfo.Damage`'s lethal branch asks `AbsorbLethalDamage` first, and `DivingBellInfo` answers true once — firing `DivingBellMachine.Burst` (host `ExplosionProjectileInfo`, `EnvironmentOnly`, `Damage` 200, `AffectsStructures`, `AffectsBells = false`, `BreaksBlocks = false`, `Ignites`: thunder, fire particles, screen shake, sets flammables in radius alight, wrecks structures on the pad; no entity damage because of `EnvironmentOnly`) and then `Dive.CriticalFailure` (sets `Save.PayoutPenalty = CriticalPenaltyRate` 0.5 and resolves as `Resolve(extracted: true)`, so the bell leaves like a normal extraction; `Dive.BankCargo` applies and clears `Save.PayoutPenalty`, so the dock lands on the next payout even if the diver had no collection-bell cargo at the break, and is skipped when `Dive.Resolved` is already true); health clamps at 0 and `DivingBellInfo.OnHit` barks "THE BELL IS GIVING OUT!" in `BarkModule.SiegeWarnColor` from the bell itself (`FloatingText.Say(this, ...)`) on every hit taken below `WarningHealthFraction` 35% health. `CyclePaused` (hub/creative/peaceful) bails the night loop and clears `NightCountdown`; console `time <type>` calls `Environment.Snap` (mood only) plus `Environment.AlignCycle` to reset `NightCountdown` to `CycleLength` (day-like), `DuskLength` (sunset), or 0 (night-like) so the HUD countdown matches the forced phase; `Siege.Visible` excludes `World.IsHub`.
`Weather` is fixed per landing: `Dive.Launch` picks one entry from the destination's `Weathers` array (`CurrentWeather`, `hash % Weathers.Length`, so list length changes the pick) and `Weather.Set` applies it (console `weather` overrides). `WeatherPhenomena.Miasma` (Bone Fen, Lantern Reef) and `WeatherPhenomena.Umbra` (Trench, Abyssal Deep: a darkened daytime sky blended in `Environment.Atmosphere` via `UmbraMood`) remove the daytime enemy lull (`Weather.DaySwarm`): `Wildlife.DayCap` drops the day half-cap and `CanSpawn` allows hostile wildlife in daylight, while `Siege.TrySpawnDayRaider` halves its delay (`NextDaySpawnDelay`) and packs start one larger. An umbra sky (`Weather.Umbra`, whether a landing rolled it or the console forced it) also sends the `UmbraHorde` 30-pick horde: `Siege.UpdateUmbraHorde` spawns it inline off the live weather once a ready player exists (`_umbraHordeArmed` re-arms when the sky clears, sieges are disabled or play stops), not off the `Save.umbra` snapshot, because `Siege.Run` starts once per save instance and never restarts across `Scene.SwitchWorld`. `Environment.CalmDays` (day <= 3) suppresses NewMoon;
siege mob pool comes from `DestinationEnemyPool.For(destination)` over one shared tiered catalog (tier below destination ×0.55 each, above ×0.1 each, min 0.02); siege names still band by wave (`TierOf`). Daytime: `Siege.TrySpawnDayRaider` spawns a pack (`min(MaxDayPack, 1 + day / 3)`, +1 under Miasma) every 45–120s from the same destination pool (no kill quota), but only when no `EnemyInfo.Relentless` enemy is alive (`HasRelentlessEnemy`); while one is alive the timer resets so packs never stack and the player keeps a breather after clearing them; `EndSiege` spawns no bonus structures.

**Daily encounters and friendly NPCs**
`EncounterDirector.OnDay` rolls one of Survivor/Petitioner/Caravan per day and spawns it off-screen via `Entity.Spawn`; every entry is an `AddMob` (dynamic, not saved). `EntityDynamicLoad.ScanAndUnload` never distance-culls `DynamicInfo.IsNPC` entities or `CowMachine` with `Caravan` (same exemption as `CarriageMachine`), and `TravellerNPCMachine.ShouldLeave` keeps travellers until dusk or `Depart()` (served/recruited/refused), then `EncounterDirector.MarkLeft` frees the slot. Merchants/Questmasters (bed/bulletin board homes) are NPCs too, so they persist off-screen rather than respawning.

**Resident NPC respawn**
The dead Guide waits 3 days via `SpawnerStructureMachine.RespawnDelayDays` (OwlStatue override) with the pending day in `StructureInfo.UnitRespawnDay`. Currency is abstract credit on `Save` (`ID.Copper`/`ID.Silver`/`ID.Gold`/`ID.Exchanger` are unused enum slots, never reuse them).

**Ally loot storing**
`PlayerMachine.TryStoreLootInContainer` sends carried loot to the party `Carriage` first, then to the nearest chest/wagon storage (`ID.Chest`, `ID.WoodenCrate`, `ID.Shelf` — never the collection bell,
which stays player-loaded); `StoreLoot` accepts loot for any non-tool-rack container. `TryHandOffSurplus` passes eligible extra items to another ally, and the giver barks “Take this.”
**Tool sharing**: `TryShareTool` (runs ahead of `TryContinueWork`, interval-gated, host-only) finds a spare tool (`IsSpareTool`) another party member needs (`ToolNeedScore`: party intent from the leader's working job, the ally's own `WorkOrder`, or a missing weapon) and walks it over as `ActionType.Store` → `HandOver`, which gives a needed spare tool before material gifts. `IsToolDeliveryClaimed` dedups concurrent deliveries; the tool rack is the fallback store.
**Idle gathering**: `TryGatherNearby` (before `FollowLeader`, interval-gated, party-range, host-safe) sends a free ally to the nearest unclaimed `StructureInfo` with `IsGatherable` (harvestables like MudPile/RockPile/FallenTree via `HarvestableInfo` are prioritized over trees/boulders via `GatherableInfo`; no-tool plants such as grass are excluded) that `CanWork` says it can break. `TryAssistLeaderWork` runs ahead of `TryContinueWork`, so the leader's current work target always preempts an idle-gathered node. `EquipToolFor` is the harvest-aware tool check (`HarvestableDefinition.RequiredTool`), reused by `EnsureToolForTarget`/`TryContinueWork`/`TryAssistLeaderWork`/`OrderIdleAllies`.

**Machine subclass**
Find base (`Machine`/`EntityMachine`/`StructureMachine`), check `OnSetup`/`OnStart`/`OnUpdate`/`LateUpdate` overrides, modules in `AddModule`, info in `Info/*`. Grep exact class name; never read all machine files.
Mob animation clips go through `MobAnim` (`Play`, `Idle`, `IsDone`, `Wait`, clip-name consts); play/telegraph/swing/cooldown/hit/shoot/reload/consume states all use it.

**Net mutation**
Client calls `Intents.Send`; host validates/applies in `Intents.OnServerIntent`; replication goes through the owning sync system. Host also applies locally.

## Terms

- **block**: grid cube stored in `World` chunks; rendered in chunk meshes.
- **structure**: static entity with `StructureInfo` + `StructureMachine`; rendered as sprite.
- **natural structure**: `StructureInfo` with `PlayerBuilt == false` (worldgen trees, fallen logs, boulders, nests, dungeon doors). Enemies must never damage it: enemy contact-damage projectiles are rejected in `StructureInfo.OnHitInternal` (`IsEnemyContactHit`), enemy weapon swings require `!Natural` in `CanBreak`, and `ApplyEnvironmentalDamage` ignores enemy attackers on natural structures (so `DoorBashModule` and enemy explosions can't hurt them; `DoorBashModule` also skips natural targets). Player-built structures and `DoorMachine` remain enemy-damageable. Static structures are absent from the periodic entity batch, so `StructureInfo.Damage` pushes `EntitySync.BroadcastStructureHealth` (`StructureHealthMessage`) to keep client `Health` (bell HUD, hover HP) in sync.
- **swing**: damped rotation wobble + scale pop-in (see `PlacementEffect` and `StructureMachine.SwingIntoPlace`).
- **machine**: behavior component on an entity; **info**: replicated entity data.
- **ally brain**: `PlayerMachine.UpdateAllyBrain`; unmatched actions fall through to `FollowLeader`. Never gate `TryAcquireLootTarget` on `Info.IsTired` — chopping drains stamina to 0, so a tired gate makes allies walk back to the leader before looting.
- **latcher**: enemy that attaches to a player (`ILatcher`).
- **flying enemy**: `FlyingEnemyMachine.OnUpdate` calls `AttackTarget` every frame the target is inside `DistAttack`; subclasses must rate-limit the attack (e.g. `DemonEyeMachine.BiteInterval`) or contact-damage spheres hit the target and nearby player-built structures every frame.

- **walk-through floor traps**: SpikeTrapMachine (wood/metal) is registered with `Main.IndexNoCollide` and no nav value. `Main.IndexSemiCollide` is NOT walk-through: `DynamicInfo.OnUpdate` shoves entities off any SemiCollide collider every 3 frames and `NavMap.SetEntity` marks SemiCollide cells `NavMap.Semi` (fully solid to pathfinding). Its tick scans `DynamicInfo` in a 0.55 sphere, applies `StatusEffects.Snared` (ID.TrapSlow) to everyone, and directly `ApplyDamage`s only non-`IsNonHostile` creatures (mobs/animals, not players/NPCs/pets); each damaged creature costs 1 durability via `ApplyEnvironmentalDamage`, so the trap breaks after 30 (wood) / 70 (metal) damaging hits and drops itself.
