# Rev Audio guide

1. **Quick start** (this page)
2. [Install](install.md)
3. [Every setting](settings.md): what it does and what you hear
4. [Make your own car](your-own-car.md)
5. [Connect your car script](connect-your-car.md)
6. [Platforms and quality](platforms.md)
7. [Fix a problem](troubleshooting.md)
8. [Code reference](code.md)

In Unity, **Help > Rev Audio Guide** opens all of this as one searchable page. It works offline.

## Quick start

Not installed yet? See [Install](install.md).

### 1. Hear a car

1. Select your car, or any object, and choose **Add Component > Audio > Rev Engine**. You can also use **GameObject > Audio > Rev Engine** to make a new one.
2. Pick a car from the **Car** list: F1, GT3, LMH, NASCAR or Rally.
3. Press Play. The car idles.

Your scene needs an **Audio Listener**. The Main Camera has one already.

### 2. Rev it by hand

While playing, select the car and tick **Take Control** in the **Test** panel at the bottom of the component.

- Drag **Throttle**, or click **Full Throttle** and **Lift Off**.
- Click **Gear Up** and **Gear Down**.

Low gears stop below redline, and a downshift that would over-rev the engine is refused. Both are on purpose.

Untick **Take Control** to hand the car back to your game.

### 3. Connect it to your game

Choose one **RPM Source**:

| Your game knows | Choose | Set from your script |
|---|---|---|
| The engine's RPM | From my game | `Rpm`, `Throttle`, `Speed`, and `ShiftUp()` / `ShiftDown()` |
| Only how fast the car goes | Estimate from speed | `Speed`, `Throttle` |
| Only the throttle, such as a garage or menu | Rev from throttle | `Throttle` |

The simplest working script, for **Estimate from speed**:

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

Set **Top Speed** to your car's real top speed, so it reaches the last gear at the right moment.

More examples, including wheel colliders and AI cars, are in [Connect your car script](connect-your-car.md).

### 4. Make it fit your scene

- **Distance**: 0 is an ear on the engine, 1 is far off. Start at 0.35.
- **Echo**: 0.1 for open desert, 0.35 for a track, 1 for a tunnel.

## How it works, in short

Every time a cylinder fires, a real engine makes one short bang. Rev Audio plays one such bang, the **engine hit**, again and again, each at its exact moment. More RPM means more hits per second. How high each hit sounds is set separately. That is why it doesn't turn into a chipmunk.

Everything that makes one car lives in a **Car Sound** file. The **Rev Engine** component plays it.
