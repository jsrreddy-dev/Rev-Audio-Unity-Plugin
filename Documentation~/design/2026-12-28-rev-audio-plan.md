# Rev Audio Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Unity package, installable from GitHub, that makes live engine sound for 2 to 8 cars on PC, mobile, console and web.

**Architecture:** A plain C# core turns a car's state into stereo sound. `RevEngine` feeds it from the game. Native platforms play it through `OnAudioFilterRead`; web pushes finished buffers to an AudioWorklet.

**Tech Stack:** Unity 6000.0+, C#, Unity Test Framework (tests only), JavaScript (`.jslib`).

**Spec:** `Documentation~/design/2026-12-28-rev-audio-design.md`

**Reference:** the approved test, `E:\JSR Unity Projects\RevSoundTest\Rev-Sound-Test\Assets\RevTest`.

## Global Constraints

- Package `com.jsrreddy.rev-audio`, version `0.1.0`, Unity `6000.0`, namespace `RevAudio`. The repository root is the package.
- No required dependencies, including the Input System.
- `Runtime/Core` uses no Unity objects and allocates nothing while playing.
- No Unity audio filters: web lacks them.
- Plain English in the Inspector and guide. Every setting has a tooltip and a guide entry.
- Commit and push only when the owner says so. "Commit" steps mean: stop and offer.
- Develop with the package referenced as `file:` from the Rev-Sound-Test project, so Unity writes the `.meta` files.

## Review Focus

- A car sound with no samples, or an empty gear or cylinder list: silence and a message, never an exception. (Task 4)
- Game sends NaN, negative or huge RPM or speed: clamped, and sound recovers on the next good value. (Task 3)
- Car disabled, destroyed, or scene changed while loud: no stuck sound, no click. (Task 4)
- No Audio Listener, or the listener changes: centred sound, no exception. (Task 4)
- Web page not clicked yet, or the tab hidden and shown: starts or resumes by itself, with no burst of old sound. (Task 5)

## Files

| File | Job |
|---|---|
| `Runtime/Core/EngineVoice.cs` | Repeats the hit (from `RevSynth`) |
| `Runtime/Core/NoiseLayers.cs` | Noise layers (from `RevNoise`) |
| `Runtime/Core/Space.cs` | Muffling, echo, left/right, fading |
| `Runtime/Core/CarMixer.cs` | One car: voice + noise + space + soft limit |
| `Runtime/Core/Drivetrain.cs` | RPM, gears, shifts, estimate from speed |
| `Runtime/RevCarSound.cs` | Car asset |
| `Runtime/RevEngine.cs` | Component and public API |
| `Runtime/RevAudioSettings.cs` | Quality limits, picks full or light |
| `Runtime/Web/RevWebOutput.cs`, `Runtime/Web/RevAudio.jslib` | Web output |
| `Editor/RevEngineEditor.cs`, `Editor/RevCarSoundEditor.cs` | Inspectors, test panel, sample import |
| `Tests/Editor/*.cs` | Checks |

---

### Task 1: Web test (throwaway)

**Files:** scratch project only. Nothing from it is kept.

- [x] Build 8 full-quality cars from the reference `RevSynth` and `RevNoise`, at varying RPM, mixed to one stereo stream and pushed to an AudioWorklet.
- [x] In a real browser measure: processing time per second of sound, frames missed by the worklet, delay, and recovery after 50, 100 and 250 ms freezes.
- [x] Decide. **Pass:** no missed sound over 60 s of normal running, and 8 cars use under 25% of the main thread. **Fail:** Task 5 becomes recorded loops; stop and tell the owner.

**Result, 2026-12-28: PASS. Web uses the live engine.** Chrome 156 on the owner's PC, 8 full-quality cars, 60 s:

| Measured | Result | Limit |
|---|---|---|
| Missed sound | 0 ms | 0 ms |
| Main thread used | 10.5% (1.74 ms per frame at 60 FPS) | 25% |
| Sound kept ready | 83 to 104 ms, plus 32 ms browser delay | |

| Freeze | Silence with 100 ms ready | Silence with 150 ms ready |
|---|---|---|
| 50 ms | none | none |
| 100 ms | 18 ms | none |
| 250 ms | 169 ms | 119 ms |

It recovered after every freeze with no extra delay building up. Not measured: phones, Safari, Firefox, echo cost.

### Task 2: Package and sound core

**Files:** `package.json`, two runtime/editor `.asmdef`s, a test `.asmdef`, `EngineVoice.cs`, `NoiseLayers.cs`, `Space.cs`, `CarMixer.cs`, `Tests/Editor/CoreTests.cs`.

**Produces:**
```csharp
public struct CarState { public float Rpm, Throttle, Speed, Volume, Distance, Echo, Pan, Doppler; public bool Lifting, Light; }
public sealed class EngineVoice { public EngineVoice(float[] mono, int hitRate, int outRate, float[] cylinders);
  public void Render(float[] data, int channels, float loopsPerSecond, float pitch, float tail, float gain, float roughness, int maxVoices); }
public sealed class CarMixer { public CarMixer(CarSoundData sound, int outRate);
  public void Render(float[] data, int channels, in CarState state); public void Crack(float level); }
```
`CarSoundData` is a plain class holding every value in `RevCarSound`.

- [ ] Port the reference checks as failing tests: `RepeatsAtRequestedRate` (26.7 and 233.3 per second, within 1.5), `ToneFollowsPitchNotRepeatRate`, `TimingIsEven`, `EachNoiseLayerIsAudibleAlone`, `AllNoiseOffIsSilent`, `RenderAllocatesNothing`.
- [ ] Add `MatchesApprovedTest`: for all five cars at idle, mid and redline, loudness within 1 dB and each octave band within 2 dB of values recorded from the reference with echo and distance at 0.
- [ ] Add `DistanceMufflesAndQuiets`, `EchoWidensAndNeverClips`, `PanMovesSound`, `LightUsesUnderHalfTheTimeOfFull`.
- [ ] Implement until all pass. Echo: four delay lines feeding back into each other, darkened on each pass.
- [ ] Commit.

### Task 3: Drivetrain

**Files:** `Drivetrain.cs`, `Tests/Editor/DrivetrainTests.cs`.

**Produces:**
```csharp
public sealed class Drivetrain { public Drivetrain(CarSoundData sound);
  public int Gear { get; } public float Rpm { get; } public float MaxRpm { get; } public bool Cutting { get; } public bool Lifting { get; }
  public bool Shift(int step); public void FollowRpm(float rpm, float dt);
  public void FollowSpeed(float speed, float topSpeed, float throttle, float dt); public void FreeRev(bool throttle, float dt); }
```

- [ ] Failing tests: `UpshiftDropsRpmByRatio`, `DownshiftRefusedWhenItWouldOverRev`, `FirstGearStopsAtLimit` (0.65 of redline), `TopGearReachesRedline`, `EstimateShiftsUpAndDownWithoutHunting`, `BadNumbersAreClampedAndRecover` (NaN, -1, 1e9), `EmptyGearListBehavesAsOneGear`.
- [ ] Implement until all pass.
- [ ] Commit.

### Task 4: Car asset, component and Inspector

**Files:** `RevCarSound.cs`, `RevEngine.cs`, `RevAudioSettings.cs`, both editors, five cars in `Runtime/Cars/`, `Tests/Editor/EngineTests.cs`.

**Produces:** `RevEngine` with `Rpm`, `Throttle`, `Speed`, `Sound`, `Volume`, `Distance`, `Echo`, `Randomize`, `RpmSource { FromGame, EstimateFromSpeed }`, `bool ShiftUp()`, `bool ShiftDown()`, `int Gear`.

- Samples are stored inside `RevCarSound` when a clip is chosen in the Inspector. Unity re-compresses clips for web and limits reading them, so clips are never read in a running game.
- Curves run from 0 at idle to 1 at redline, so changing idle always works.
- Position, fading and Doppler come from the active Audio Listener.

- [ ] Failing tests: `NoSoundAssignedIsSilentWithMessage`, `DisablingFadesOut`, `MissingListenerPlaysCentred`, `ChangingIdleChangesIdleSound`, `NearestCarsGetFullQuality`.
- [ ] Implement, then make the five cars from the reference prefabs.
- [ ] Play each car in Unity and compare with the reference.
- [ ] Commit.

### Task 5: Web output

**Files:** `RevWebOutput.cs`, `RevAudio.jslib`.

**Consumes:** `CarMixer.Render`. **Produces:** `internal static class RevWebOutput { void Add(RevEngine e); void Remove(RevEngine e); }`

- [ ] Rebuild from what Task 1 learned: 0.1 s ready by default and adjustable, start only once the scene has loaded (the test missed 3.4 s during loading), fade out and in around a gap instead of cutting, starts on first click or tap, drops old sound after a hidden tab, respects `AudioListener.pause` and `AudioListener.volume`.
- [ ] Build for web, repeat the Task 1 measurements, and check click-to-start and hide/show.
- [ ] Commit.

### Task 6: Demo and builds

**Files:** `Samples~/Demo/`.

- [ ] Demo scene as in the spec: five cars, touch-friendly controls, and an 8-car pass-by view.
- [ ] Windows and web builds run 8 cars for 60 s without missed sound. Android build made for the owner to try.
- [ ] Commit.

### Task 7: Guide and GitHub

**Files:** `README.md`, `CHANGELOG.md`, `Documentation~/*.md`.

- [ ] Write the seven guide parts from the spec.
- [ ] Add `EverySettingIsDocumented`: every serialized field of `RevEngine`, `RevCarSound` and `RevAudioSettings` appears in the settings page.
- [ ] With the owner's go-ahead, push, then install from the GitHub link into an empty 6000.3 project and follow only the quick start.
