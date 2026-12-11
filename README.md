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
| Reinforcement System | yes | the candidate list is read from `RS_Core` at runtime |

## Install

1. Copy the `Bannerlord.ReinforcementTracker` folder into the game's
   `Modules` directory.
2. Enable it in the launcher, after `Bannerlord.Harmony` and after
   `Reinforcement System`.
3. Start a battle.

## Usage

The patch adds no reinforcements of its own. Once Reinforcement System has
candidates queued, open the panel with the hotkey and it shows:

- One row per candidate party: index, party name, side
  (`Attacker` / `Defender`) and the remaining arrival timer as `mm:ss`
- Up to 20 rows; anything beyond that is summarised as `(N more)`
- The title carries the total number of candidates
- The text is rebuilt every 0.5 seconds while the panel is open

The panel is read-only. It never changes who joins a battle, the arrival
delay or any other Reinforcement System setting.

### Hotkey

Default: `[` (`InputKey.OpenBraces`). The category `Reinforcement Tracker`
appears in Options > Keybindings, so the key can be rebound in game, and
the footer of the panel always shows the key that is currently bound.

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

## Compatibility notes

Candidate data is read from `RS_Core.candidateParties` by reflection, so a
Reinforcement System update that renames or removes that field makes the
panel show `read failed` and the reason is written to the log instead of an
exception being thrown.

## Author

- **Author**: yinlb (yinlb3@foxmail.com)

Last Updated: 2026-12-11
