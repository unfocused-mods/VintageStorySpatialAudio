# ADR 0025: A sound can be turned down, and the weather rumble is by default

**Status:** Proposed, 29 Nov 2026.

## Context

The weather rumble is far too loud. On Linux with stereo speakers or headphones it dominates the
mix: rain and wind are a background, and the low bed under them is the loudest thing in the scene.
A player reported that it needs to come down from 100% to about 30%.

Two recordings make it. Vanilla's continuous rain rumble is `verylowtremble.ogg`, which
`WeatherSimulationSound` keeps at up to full volume while it rains. The effects mod also replaces
`lowgrumble.ogg` with its own 5.1 `rumble-low.ogg`. Their levels are not the rain and wind's:

| Recording | Mean | Peak |
|---|---|---|
| `verylowtremble.ogg` (vanilla) | -27.0 dB | -12.0 dB |
| `lowtremble.ogg` (vanilla) | -27.1 dB | -12.0 dB |
| `rumble-low.ogg` (effects mod, stereo downmix) | -23.4 dB | -3.2 dB |
| `rain-leafy.ogg` (vanilla) | -27.9 dB | -10.5 dB |
| `wind-leafy.ogg` (vanilla) | -36.6 dB | -21.8 dB |

The rumble is not one recording that can be fixed at the source. It is a continuous bed whose
level the game changes with the rainfall, and other mods can replace or add to it. A player who
wants it quieter should not have to re-encode assets or lose the sound entirely.

This belongs in the engine, not in Spatial Audio Effects, for the same reason as the high-pass
filter (ADR 0024): the effects mod decides *where* a sound is and plays it through the game's
sound API, which has a volume but no per-sound trim of its own. Giving it one would mean shipping
quieter copies of recordings the mod does not own, and it would miss sounds other mods add.

## Decision

- A voice's gain may be **trimmed by asset path**: `VolumeDbBySound`, in dB, with the rules of
  `OcclusionFloorBySound` (ADR 0022) and `HighPassHzBySound` (ADR 0024). `*` matches anything, the
  first match wins so the file's order is the priority, and a sound matching nothing plays at the
  level the game asks for. A trim of 0 dB exempts what it matches from the rules after it.
- The trim is applied to the **voice gain**, after the game's `SoundParams.Volume` and before the
  bus and master gains. It therefore holds for positioned sounds, head-locked sounds, beds and
  streams alike.
- It also holds through **fades**: a fade's target is trimmed, and the game's `Params.Volume` keeps
  the untrimmed value the game asked for, so a later `SetVolume` does not compound the trim.
- **The default turns the weather rumble down by 10.5 dB (30%)**:
  - `*weather/*tremble*` (`verylowtremble`, `lowtremble`);
  - `*weather/*grumble*` (`lowgrumble`);
  - `*weather/*rumble*` (the effects mod's `rumble-low`).
  Nothing else is trimmed. Rain, wind, hail and lightning keep their levels.
- No ABI change: the engine already has `vsa_voice_set_gain` and `vsa_voice_fade`, and the trim is
  a managed multiplication.

## Consequences

- The weather rumble is 30% as loud out of the box, on every platform. A player who wants the old
  level can empty `VolumeDbBySound`, or put a 0 dB rule above the defaults for the sounds they want
  untouched.
- A file written before this has no `VolumeDbBySound` and takes the defaults; a file with the key,
  even empty, is left as the player wrote it.
- Like the high-pass and occlusion-floor tables, this is a rebalance by ear, not a propagation
  model. The value is a starting point from one report and should be revisited if more players
  report the rumble too quiet or too loud.
- The trim is per sound, not per category: `Weather` also carries rain, wind, hail and thunder,
  which were not the complaint.
