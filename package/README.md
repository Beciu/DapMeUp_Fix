# DapMeUp_Fix

A fix for [Dharsi's DapMeUp](https://thunderstore.io/c/peak/p/Dharsi/DapMeUp/). It stops the dap
sounds from going silent partway through a run, usually from the second biome on.

This is **not** a copy of DapMeUp. It needs DapMeUp installed (your mod manager installs it
automatically) and plays DapMeUp's own sounds. All credit for the mod, its sounds and its icon goes to Dharsi; this mod's icon is
DapMeUp's icon with "FIX" added.

## What was wrong

DapMeUp played the sound on whichever character spawned last. In PEAK, mushroom zombies and the
Scoutmaster are characters too, so the sound got attached to a zombie. When the game removed that
zombie, every dap after that failed silently for the rest of the run. It could also break the
"helping hand" that pulls you up ledges.

## What this mod does

- Turns off DapMeUp's sound code and plays the sound on your own character instead.
- Never lets a sound error interfere with the game's grab code.
- Loads only DapMeUp's own sounds, and skips a sound file that fails to load.

Each player hears their own daps, as before. Install it on every player who wants the fix.
Players with and without it can play together.

## Check that it works

`BepInEx\LogOutput.log` in your profile should contain a line like:

```
DapMeUp_Fix 1.0.1 loaded: removed 2 DapMeUp patch(es), 7 sound(s), DapMeUp 1.0.1
```

`Dap failed:` should never show up.

Source code: https://github.com/Beciu/DapMeUp_Fix
