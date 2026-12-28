# Rev Audio: package design

Status: approved

## Why

Unity's `AudioSource.pitch` speeds up a whole recording, so a revving car sounds like a chipmunk. Rev Audio repeats one short engine hit instead. How often it repeats and how high it sounds are separate, and each repeat lands at its exact time. A throwaway test with five cars proved this, and its sound was approved. **That test is the sound this package must match.**

## Goals

- Works in a game on PC, mobile, console and web, with 2 to 8 cars heard at once.
- Easy: a sounding car within five minutes, without reading about audio.
- Every feature and setting is documented.
- Installs from the GitHub link in Unity's Package Manager.

## Not goals

- Music, voices, crashes, tyre squeal or any general replacement for Unity audio.
- Car physics. The game says what the car is doing.
- Recordings of real cars. All included sounds are original.
- More than 8 live cars.

## It has failed if

- It sounds worse than the test.
- A newcomer has to understand the curves before hearing a good car.
- The same car sounds clearly different on web, unless we knowingly fall back (see Web).

## Approaches considered

| Approach | Trade-off | Decision |
|---|---|---|
| One C# sound engine on every platform, with a small browser add-on for web | Same sound everywhere. Web may lag slightly or crackle if the game freezes. | **Chosen** |
| Same, but web plays recorded loops | Very stable on web, less alive, re-record after each change | Fallback for web only |
| C++ plugin | Lowest processing cost. A build per platform and hard to fix. Not needed for 8 cars. | Rejected |

## What the user works with

**Rev Engine** (component). Add it to a car and choose a car sound.

```csharp
engine.Rpm = car.rpm;
engine.Throttle = car.throttle;  // 0 to 1
engine.Speed = car.speed;        // metres per second
engine.ShiftUp();                // or ShiftDown()
```

- **RPM source:** *From my game* (above), or *Estimate from speed*, which works out RPM and changes gear automatically from speed, top speed and the gear ratios.
- **Main Inspector controls:** car sound, volume, RPM source, distance, echo, randomize. Everything else sits under **Advanced**.
- **Test panel:** gear up, gear down, hold throttle and a rev slider, in Play mode.
- Wrong setup shows a plain message in the Inspector with the fix, such as a sound file Unity can't read.

**Rev Car Sound** (asset). Everything that makes one car: the hit, idle and redline, the loop speed, pitch and volume curves, tail, gain, cylinder levels, roughness, noise mix, gear ratios, shift time and per-gear RPM limit. Many cars can share one. Editing it in Play mode is heard at once **and is kept**, unlike the test, because it is an asset.

Idle and redline drive the curves, so changing idle always works. In the test, the curves could disagree with it.

**Included cars:** F1, LMH, GT3, NASCAR, Rally, tuned as in the approved test.

## Features carried over from the test

Randomize; exhaust, intake, turbo, gearbox, road and wind, pops and shift crack; distance; echo; gears, ignition cut and downshift blip; per-gear RPM limit. The Unity pitch comparison and the made-up placeholder sound are dropped.

## How it is built

1. **Sound core.** Plain C#, no Unity objects, no memory garbage while playing. Contains the engine repeater, noise layers, echo, muffling and position. Unity's own filters are not used because web lacks them.
2. **Position.** The core works out left/right, fading with distance, muffling and Doppler from the car and the Audio Listener. Unity does not place script-made sound in 3D reliably, and doing it here gives the same result everywhere. The camera inside the car can be set to stay close and full.
3. **Output, PC, mobile and console.** `OnAudioFilterRead` on an `AudioSource`, so mixer groups work.
4. **Output, web.** The core runs on the main thread and sends finished sound to an AudioWorklet through a `.jslib` file, keeping about 0.1 s ready. It starts after the first click or tap, which browsers require. Mixer groups don't apply on web; the volume control does.
5. **Quality.** *Auto* gives the nearest cars full quality. The rest use a light version with fewer overlapping repeats, no echo and only exhaust noise. Limits are 8 full on PC and console, 3 on mobile and web, and can be changed. Switches fade so they aren't heard.

Pausing, `Time.timeScale = 0`, disabling the car, and changing scene or audio device must all leave no stuck sound.

## GitHub repository

The repository root is the package, so this link installs it: `https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin.git`

```
package.json        name: com.jsrreddy.rev-audio, version 0.1.0, Unity 6000.0 or newer
README.md           what it is, install steps, quick start, link to the guide
CHANGELOG.md
LICENSE             MIT, already there
Runtime/            component, sound core, web output, car sounds
Editor/             Inspector and test panel
Tests/              checks for the sound core
Samples~/Demo/      demo scene
Documentation~/     the guide
```

No required dependencies, including the Input System. Built on Unity 6000.7 and checked on 6000.3. Commits and pushes happen only when the owner says so.

## Demo scene

Pick any of the five cars, with on-screen throttle, gear, distance, echo and randomize controls that work with mouse and touch. A second view drives 8 cars past the camera, for testing load and position.

## The guide

Plain English, readable on GitHub:

1. Quick start
2. Every setting: what it does, what you hear, values to try
3. Making a car from your own sound, including how to cut a good engine hit
4. Connecting your car script, with copy-paste examples
5. Platform notes and quality settings
6. Troubleshooting, by what you hear
7. Code reference

A setting without an entry in the guide counts as unfinished.

## Order of work

1. Web test: 8 cars in a real browser build. Decides whether web needs the fallback before anything depends on it.
2. Sound core with checks, compared against the approved test.
3. Component, car sounds and Inspector.
4. Quality levels, then PC and web builds.
5. Demo, guide and README.
6. Install from the GitHub link into an empty project, following only the guide.

## Done when

- The core matches the test at idle, mid and redline for all five cars: loudness within 1 dB, and the same balance of lows and highs.
- 8 cars run without crackling in PC and web builds on this computer.
- Playing creates no memory garbage.
- An empty project installs from GitHub and makes sound by following the quick start.
- **Checked by the owner:** a real phone. **Not checkable here:** consoles, which need developer kits. The guide says so until someone tests them.

## Left to the builder

Internal class layout, exact filter and echo design, light-version limits, and demo looks.
