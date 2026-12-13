# Project instructions

Unity 2022.3 project; gameplay code lives in `Assets/Script`.

- Never build or compile: no `dotnet build`, `msbuild`, `csc`, `Unity.exe -batchmode`, no
  `FrameworkPathOverride`, no retargeting the generated `.csproj`s, no polling `Editor.log`.
- Instead, **tell the user to recompile** and stop. They report any `error CS` output.
- No build, lint, or test tooling here.

## Internal notes

- Interaction reach: `ItemRecipe.Reach` (4) drives craft/trade/container windows and nearby chest/party craft sources.
- Party AI: `PlayerMachine.UpdateAllyBrain`; work orders take resources only (`FurnitureInfo`/`CraftInfo`/`ContainerInfo` excluded).
- Player control switching: `Control.BindPlayer` cancels the bound player's AI target.
- Ranged mobs: `ScoutMachine` (`AmmoMax`, `KeepAwayRange` virtual) with `ScavengerArcherMachine` override.
- Intermission pauses `Environment.Cycle`.
- Player spotlight: `Main.SpotLight` has fixed intensity 4000 and takes `Mood.Spot`; keep daytime `Mood.Spot` near Day's (157,140,136) or the spot glares.
- Raid loop: `Raid.Run` coroutine per `Save`; `Raid.Wave` reads `Save.wave`; quota scales with `PlayerCount`; boss waves (every 5th) are one boss from `Bosses`.
- Raid spawns: `RaidArchetypes` uses `SpawnPlacement.OffScreen` for fighters/fliers, burrow cells for burrowers/worms.
- Quests: `Questmaster.Offers()`/`Accept()` feed `QuestmasterState` dialogue choices; only one active quest, state in `Save.quest`. `Saves.SaveGameNow` calls `Questmaster.Reset()` (autosave too).
- Upgrades: `UpgradeCacheMachine` already offers pick-1-of-3 via `Upgrades.RollOffers`; don't re-propose.
- `rtk` is not on PATH in this environment; PowerShell commands run unprefixed.
- "Bark" = floating-text speech line (`FloatingText.Say` / `BarkModule.Warn`), not tree bark. "Farm shit" = crop structures (planter tiers, `FieldStation`, `Sprinkler`, `Scarecrow`, `ChickenNest`).
- Structure hover label = `StructureInfo.ToString()` (HUD + `PlayerTooltip`); add status via the virtual `StructureInfo.Status` (crafting progress uses it).
- Power: `GeneratorMachine` flags nearby `StructureMachine.Powered` on every peer; `SprinklerMachine` only waters while powered and barks when the player is near an unpowered one.
 