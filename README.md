# Rev Audio

Live car engine sound for Unity that revs like a real engine.

Unity's `AudioSource.pitch` speeds up a whole recording, so a revving car sounds like a chipmunk. Rev Audio repeats one short engine hit instead. How fast it repeats and how high it sounds are separate, just as in a real engine.

- Five cars included: F1, LMH, GT3, NASCAR and Rally
- Gears with shift crack, ignition cut and downshift blip
- Exhaust, intake, turbo, gearbox, road and wind, and pops
- Distance, echo, left/right and the pitch change as a car passes by
- PC, mobile, console and web, with 2 to 8 cars at once
- No memory garbage while playing, and nothing else to install

Needs Unity 6000.0 or newer.

## Install

Pick one way.

### Package Manager, with the Git link

1. In Unity, open **Window > Package Manager** (**Window > Package Management > Package Manager** in newer versions).
2. Click **+**, then **Install package from git URL**.
3. Paste this and click **Install**:

```
https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin.git
```

This needs [Git](https://git-scm.com/downloads) on your computer.

### Package file, without Git

1. Download the `.unitypackage` file from the [latest release](https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/releases/latest).
2. In Unity, choose **Assets > Import Package > Custom Package** and pick the file.
3. Leave everything ticked and click **Import**.

Updating and removing are covered in [Install](Documentation~/install.md).

## Quick start

1. Select your car and add the **Rev Engine** component.
2. Pick a car from the **Car** list.
3. Press Play. It idles straight away. Tick **Take Control** at the bottom of the component to rev it and change gears.

Then tell it what your car is doing:

```csharp
using RevAudio;
using UnityEngine;

public class MyCarSound : MonoBehaviour
{
    public RevEngine engine;
    public Rigidbody body;

    void Update()
    {
        engine.Speed = body.linearVelocity.magnitude; // metres per second
        engine.Throttle = 1;                          // 0 to 1, from your controls
    }
}
```

With **RPM Source** set to **Estimate from speed**, that is all it needs. If your car already works out its RPM, use **From my game** and set `engine.Rpm` too.

## Demo

With the Git link: in the Package Manager, select **Rev Audio**, open **Samples**, and import **Demo**. The package file already includes it, in *Assets/Samples*. Open the scene *Rev Audio Demo* and press Play.

## Guide

In Unity, choose **Help > Rev Audio Guide**. It opens in your browser and works offline.

**[Read it on GitHub](Documentation~/index.md)**: every setting, making your own car, connecting your car script, each platform, and fixing problems.

## Tested on

| | |
|---|---|
| Unity | 6000.3 and 6000.7 |
| Windows build | 8 cars for 60 seconds, no missed sound |
| Web build | Chromium browser on a PC, 8 cars for 60 seconds, no missed sound |
| Android | Builds. Not tried on a phone yet |
| iPhone, Safari, Firefox | Not tested yet |
| Consoles | Not tested. They need a developer kit. |

## License

[MIT](LICENSE). The included car sounds were made for this package and are covered by the same license.
