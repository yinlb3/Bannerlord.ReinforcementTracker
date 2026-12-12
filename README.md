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
| `Share` | battle strength share the party's side would hold after it joins |
| `Chance` | estimate of whether the party is likely to join |

`Share` is taken from Reinforcement System's own join rule
(`RS_Calculate_Join`): a side receives the parties that already passed the
individual check only while its share of the battle strength stays at or
below the system's limit, 40% in field battles and 35% in sieges. The value
turns green while the party's side is under that limit and red when it is
over. The real check is made for the whole side at once, so the per-party
value is an indication rather than a guarantee.

`Chance` is an estimate built from Reinforcement System's own score
functions: balance, relation and trait scores, the two MCM bias values and
the current side strength. It calls the same functions as RS, so a formula
change in RS is picked up at runtime; the random 0-10% component cannot be
known in advance and is replaced by its average. `very likely`, `likely`,
`maybe` and `unlikely` only indicate how the party is likely to be judged
when it arrives.

The panel is a plain overlay layer and never takes the mouse, so the player
keeps controlling the character and the camera. Page it with the two
rebindable keys (default PageUp/PageDown); the footer shows the current
keys and the page number.

The panel is read-only. It never changes who joins a battle, the arrival
delay or any other Reinforcement System setting.

## Settings

The columns after `Party` can be turned off in Options > Mod Options >
Reinforcement Tracker.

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
