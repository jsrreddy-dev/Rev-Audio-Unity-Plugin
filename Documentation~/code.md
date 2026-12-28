# Code reference

Everything is in the `RevAudio` namespace. If your scripts use an assembly definition, add **RevAudio** to its references.

## RevEngine

| Member | Type | What it is |
|---|---|---|
| `Sound` | `RevCarSound` | Which car. Can be changed while playing. |
| `Rpm` | `float` | Set it with *From my game*. 0 is engine off. In the other modes setting it does nothing. Reads back the RPM being played. |
| `Throttle` | `float` | 0 to 1. |
| `Speed` | `float` | Metres per second. Negative counts as forward. |
| `ShiftUp()` | `bool` | Plays an upshift. False when it was refused: no higher gear, or a change is under way. |
| `ShiftDown()` | `bool` | Plays a downshift. Also refused when it would over-rev the engine. |
| `Gear` | `int` | Current gear, from 1. Read only. |
| `GearCount` | `int` | Number of gears. Read only. |
| `MaxRpm` | `float` | Highest RPM in the current gear. Read only. |
| `Volume` | `float` | 0 to 1. |
| `Distance` | `float` | 0 to 1. |
| `Echo` | `float` | 0 to 1. |
| `Randomize` | `bool` | |
| `RpmSource` | `RevRpmSource` | `FromGame`, `EstimateFromSpeed` or `FromThrottle`. |
| `TopSpeed` | `float` | Metres per second. |
| `Placement` | `RevPlacement` | `InTheWorld` or `AlwaysClose`. |
| `Quality` | `RevQuality` | `Auto`, `Full` or `Light`. |

With *From my game*, every gear change is accepted unless one is still playing, because your game decides. With *Estimate from speed*, gears change by themselves and a change you make by hand may be undone.

## RevCarSound

A ScriptableObject. Its fields are the settings listed in [Every setting](settings.md#car-sound), with the same names in code: `hitsPerTurn`, `idleRpm`, `redline`, `pitch`, `volume`, `ring`, `gain`, `engineLevel`, `cylinderLevels`, `roughness`, `gearRatios`, `shiftTime`, `revSpeed`, `limitRpmPerGear`, `firstGearLimit` and `noise`.

| Member | Type | What it is |
|---|---|---|
| `SetHit(float[] mono, int rate)` | | Uses your own hit: mono, values from -1 to 1. |
| `HasHit` | `bool` | False means it is silent. |

Changing a car sound from code changes every car that uses it. In the Editor the change stays after you stop playing. To change only one car, use a copy:

```csharp
engine.Sound = Instantiate(engine.Sound);
engine.Sound.gain = 9;
```

## RevNoiseMix

The type of `RevCarSound.noise`. Fields from 0 to 1: `exhaust`, `intake`, `turbo`, `gearbox`, `roadAndWind`, `pops`, `shiftCrack`.

## RevAudioSettings

Static, for the whole game: `MasterVolume`, `FullQualityCars` and `WebDelay`. See [Whole game](settings.md#whole-game).

```csharp
RevAudioSettings.MasterVolume = slider.value;
```
