# Make your own car

## The fast way: change an included car

1. On a **Rev Engine**, pick the car closest to what you want.
2. Click **Customize This Car**. Your copy opens.
3. Press Play, tick **Take Control**, and change things while you listen. Changes are kept.

Change these first, in this order:

1. **Hits Per Turn**: half the number of cylinders.
2. **Idle Rpm** and **Redline**.
3. **Ring**: longer for a deep, full car, shorter for a screaming one.
4. **Cylinder Levels**: uneven for growl, all 1 for smooth.
5. **Pitch**: raise the right end a little if it feels flat at high revs.

| To make it | Change |
|---|---|
| Deeper | Lower the whole **Pitch** curve, raise **Ring** |
| Angrier | Raise **Gain**, make **Cylinder Levels** more uneven |
| Smoother | Set **Cylinder Levels** to 1, lower **Roughness** |
| More like a turbo car | Raise **Turbo** and **Intake** |
| More like a race car | Lower **Shift Time**, raise **Pops** and **Shift Crack** |

## Use your own sound

Rev Audio needs **one single engine hit**: one bang from one cylinder. Not a recording of a revving engine.

### Cut a good hit

These steps use [Audacity](https://www.audacityteam.org/), which is free. Any sound editor works.

1. Open a recording of an engine at **low, steady revs**. The lower the revs, the easier it is to see single bangs. Use a recording you are allowed to use in your game.
2. Zoom in until you see the same shape repeat. Each repeat is one hit.
3. Select from just before one bang to just before it has died away. That is usually **30 to 110 ms**.
4. Fade out the end of the selection so that it finishes in silence. A sudden end clicks on every hit.
5. Mix to mono and export as WAV.

No recording? One drum hit, a cough or a hit on a metal bin can work too. Short, with a sharp start, is what matters.

### Put it in a car

1. Drag the WAV into your project.
2. Open your car sound and choose the WAV as its **Engine Hit**.
3. Press Play and tune it as above.

The hit is copied into the car sound and made as loud as it can go, so **Gain** means the same for every car. The clip itself isn't added to your game. If Unity can't read it, turn off **Load In Background** and any platform override in the clip's import settings. If you change the WAV later, choose it again.

A stereo file is mixed to mono. Only the first second is used, and anything longer than 0.2 seconds shows a warning, because it is probably not a single hit.

## Load a hit from code

```csharp
var car = ScriptableObject.CreateInstance<RevCarSound>();
car.SetHit(samples, 48000); // mono, values from -1 to 1
engine.Sound = car;
```
