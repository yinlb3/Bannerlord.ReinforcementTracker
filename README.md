# Bannerlord.ReinforcementTracker

<p align="center" style="font-size: 24px; border: none;">
  <a href="README_cn.md">中文</a> | <strong>English</strong>
</p>

A Mount & Blade II: Bannerlord patch for the mod Reinforcement System that
lists queued reinforcement candidates in battle.

## Requirements

| Module | Required | Why |
|---|---|---|
| Mount & Blade II: Bannerlord | yes | singleplayer only |
| Bannerlord.Harmony | yes | the mod patches the options screen so its key category is listed |
| Bannerlord.MBOptionScreen | yes | provides the settings page |
| Reinforcement System | yes | the candidate list is read from `RS_Core` at runtime |

## Install

1. Copy the `Bannerlord.ReinforcementTracker` folder into the game's
   `Modules` directory.
2. Enable it in the launcher **after** `Bannerlord.Harmony` and after
   `Reinforcement System`. This order is required: the candidate list is
   read from `Reinforcement System` at runtime, and the Simplified Chinese
   overrides only win because RT is loaded after it.
3. Start a battle.

## Usage

The patch adds no reinforcements of its own. Once Reinforcement System has
candidates queued, open the panel with the hotkey. Candidates are listed as
a table, nearest arrival first:

| Column | Meaning |
|---|---|
| `#` | row number |
| `Side` | clan (blue), friendly (green) or enemy (red), seen from the player |
| `Clan` | clan name |
| `Party` | party name |
| `Type` | lord, patrol, villager, militia, caravan or bandit; other kinds show as party |
| `Men` | troops in the party |
| `Dist` | map distance to your party |
| `ETA` | time left before the party arrives |
| `State` | whether RS would let the party join, from the current battle |

`State` follows Reinforcement System's own decision: parties are walked in
arrival order, no deaths are assumed, and a party that would join adds its
strength before the next one is judged. It reads `Reinforce` or
`No reinforcement`. The balance gate and every score function are called on
Reinforcement System itself; only its scoring literals have to be read back
from the assembly. If that scan fails, the header shows a `*` and the footer
says the built-in constants are used, so a degraded value is never mistaken
for a live one.

The panel is a plain overlay layer and never takes the mouse, so the player
keeps controlling the character and the camera. Page it with the two
rebindable keys (default PageUp/PageDown); paging wraps around at both ends,
and the footer shows the current keys and the page number.

The panel is read-only. It never changes who joins a battle, the arrival
delay or any other Reinforcement System setting.

## Settings

- `Men`, `Distance` and `Countdown` each have three modes: `Value`
  (number), `Grade` (large/medium/small and similar), or `Hidden`.
- `Show reinforcement state` toggles the state column; it never changes
  the simulation.
- The `Sides` group filters rows: all, family, friendly, enemy.
  Selecting `All sides` selects the three below it.
- The `Types` group filters rows: all, lords, patrols, villagers, militia,
  caravans, bandits, other. Selecting `All types` selects every type.

### Hotkeys

Default: `[` (toggle), `PageUp` / `PageDown` (previous/next page). All three
appear in Options > Keybindings under `Reinforcement Tracker` and can be
rebound in game.

### If the panel cannot be drawn

When the Gauntlet prefab fails to load, pressing the hotkey writes the
same report to the information feed (the top-left messages) instead, and
the prefab is retried in the next mission.

### Log

`%USERPROFILE%\Documents\ReinforcementTracker.log` records timestamps, the
bound `RS_Core` type, which timer member was resolved, and up to 30 errors
per session.

## Building

Requires only the .NET SDK: the `net472` reference assemblies come from the
`Microsoft.NETFramework.ReferenceAssemblies` package and Harmony is pulled from
NuGet (`Lib.Harmony`, compile-only), so a machine without the game installed
can still build.

The game install root is `GameFolder`, which falls back to the
`BANNERLORD_GAME_DIR` environment variable and then to the default Steam path:

```
dotnet build -c Release
dotnet build -c Release -p:GameFolder="D:\Games\Mount & Blade II Bannerlord"
```

`dist\` is the module root: the build assembles `SubModule.xml` (its
`$version$` is taken from the project's `<Version>`), `bin\Win64_Shipping_Client`,
`GUI\Prefabs` and `ModuleData` into it.

`-p:DeployToGame=true` also copies the assembled folder into
`<GameFolder>\Modules`; override `DeployRoot` to test the copy elsewhere.

## Localisation

- `ModuleData\Languages\CNs` - Simplified Chinese
- `ModuleData\Languages\CNt` - Traditional Chinese
- English text lives in `src\Texts.cs` as the fallback used when the active
  language has no matching entry
- `ModuleData\Languages\CNs\LOC-rs-cns.xml` carries the Simplified Chinese text
  of Reinforcement System (copied from RS V3.0.9), so the RS battle lines stay
  translated when RS is deployed without its own `LOC-cns.xml`. RT loads after
  RS, so these entries take precedence; re-check the file after updating RS.

## Compatibility notes

Candidate data is read from `RS_Core.candidateParties` by reflection, so a
Reinforcement System update that renames or removes that field makes the
panel show `read failed` and the reason is written to the log instead of an
exception being thrown.

## Author

- **Author**: yinlb (yinlb3@foxmail.com)

Last Updated: 2026-12-13
