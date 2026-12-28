# Platforms and quality

The same sound code runs everywhere, so a car sounds the same on every platform.

| | PC | Mobile | Console | Web |
|---|---|---|---|---|
| Live engine sound | Yes | Yes | Yes | Yes |
| Full quality cars on *Auto* | 8 | 3 | 8 | 3 |
| Audio Mixer group | Yes | Yes | Yes | No |
| Extra delay | None | None | None | About 0.1 s |

What has really been tested is listed in the [README](../README.md#tested-on). Consoles have not been tested, because that needs a developer kit.

## Quality

A **Full** car has everything. A **Light** car repeats fewer hits at once, and has no echo and only exhaust noise. It uses less than half the processing. At a distance you can't tell.

On *Auto*, the cars nearest to the Audio Listener get full quality. A car changes over smoothly when it comes closer or falls back.

Change how many:

```csharp
RevAudioSettings.FullQualityCars = 4;
```

Set your player's car to **Quality: Full** if it must never drop to light.

Rev Audio is made for 2 to 8 cars. For a bigger grid, turn off the Rev Engine on cars too far away to hear.

## Web

- **Sound starts after the first click, tap or key.** Every browser requires it. A "Click to start" screen solves this for your whole game.
- **The page must be served over https** (or localhost). That is normal on itch.io, Unity Play and similar.
- **Mixer groups don't apply.** Use each car's `Volume` and `RevAudioSettings.MasterVolume`. `AudioListener.volume` and `AudioListener.pause` do work.
- **Long freezes make a short gap.** Loading a scene is the usual reason. If you hear gaps while driving, raise the delay:

```csharp
RevAudioSettings.WebDelay = 0.2f; // more safety, reacts a little later
```

- **A hidden tab goes quiet** and picks up again when the player comes back.

## Mobile

- Test on a real, cheap phone. Lower `FullQualityCars` if it crackles or gets hot.
- iPhones: the ring switch on the side can mute the whole game.

## Pausing

`Time.timeScale = 0` and `AudioListener.pause = true` both fade the engines out, and they come back when you undo it. Disabling or destroying a car fades it out too, so it doesn't click.
