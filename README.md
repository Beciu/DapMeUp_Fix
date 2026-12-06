# DapMeUp_Fix

[![Thunderstore](https://img.shields.io/thunderstore/v/Beciu/DapMeUp_Fix?label=Thunderstore)](https://thunderstore.io/c/peak/p/Beciu/DapMeUp_Fix/)

A fix for [Dharsi's DapMeUp](https://thunderstore.io/c/peak/p/Dharsi/DapMeUp/), a PEAK mod that
plays a dap sound when you pull someone up a ledge or get pulled up. It stops the dap sounds from
going silent partway through a run, usually from the second biome on.

**Install it from Thunderstore: https://thunderstore.io/c/peak/p/Beciu/DapMeUp_Fix/**
A mod manager (r2modman, Gale, Thunderstore Mod Manager) installs DapMeUp along with it.

This is not a copy of DapMeUp. It needs DapMeUp 1.0.1 installed and plays DapMeUp's own sounds.
All credit for DapMeUp and its sounds goes to Dharsi.

## What was wrong

DapMeUp played the sound on whichever character spawned last. In PEAK, mushroom zombies and the
Scoutmaster are characters too, so the sound got attached to a zombie. When the game removed that
zombie, every dap after that failed for the rest of the run, and the exception could also break
the "helping hand" that pulls you up ledges.

## What this mod does

- Removes DapMeUp's Harmony patches at startup and plays the sound on the local player instead.
- Wraps the sound code so an error can never interfere with the game's grab code.
- Loads only DapMeUp's own sounds, and skips a sound file that fails to load.

The sound is not networked: each player hears their own daps. Players with and without the fix
can play together.

Tested on PEAK with BepInExPack_PEAK 5.4.75301 and DapMeUp 1.0.1, in multiplayer.

## Check that it works

`BepInEx\LogOutput.log` should contain:

```
DapMeUp_Fix 1.0.0 loaded: removed 2 DapMeUp patch(es), 7 sound(s), DapMeUp 1.0.1
```

## Repository layout

| Path | Contents |
|---|---|
| `src/` | Plugin source (`DapMeUpFixPlugin.cs`) and project file |
| `package/` | The Thunderstore package: manifest, icon, README, changelog, license, built DLL |

The Thunderstore zip is the contents of `package/`, with `manifest.json` at the top level.
Each GitHub release has the same zip attached.

## Building

Needs the .NET SDK (8 or newer), PEAK, and a BepInEx profile. Override the paths if yours differ:

```powershell
dotnet build src\DapMeUp_Fix.csproj -c Release -p:GameManaged="<PEAK>\PEAK_Data\Managed" -p:BepInExCore="<profile>\BepInEx\core"
```

The DLL is written to `src\bin\Release\netstandard2.1\DapMeUp_Fix.dll`.

## License

MIT for this mod's code (see `LICENSE`). DapMeUp, its sounds and its icon belong to Dharsi;
`package/icon.png` is DapMeUp's icon with "FIX" added.
