# Fix a problem

## No sound at all

| Check | Fix |
|---|---|
| Is there a yellow message on the Rev Engine, or in the Console? | It names the problem: no car chosen, or a car sound without an engine hit. |
| Is **Mute Audio** on in the Game window? | Turn it off. |
| Does the scene have an active **Audio Listener**? | Without one, Unity plays nothing. Add it to your camera. |
| Is the car further away than **Silent Beyond**? | Raise it, or set **Placement** to *Always close* to test. |
| Is **RPM Source** on *From my game*, with an RPM well below **Idle Rpm**? | That counts as engine off. Match **Idle Rpm** to your car. |
| Is `Time.timeScale` 0, or `AudioListener.pause` on? | Both silence the engine on purpose, for pause menus. |
| On web: have you clicked or tapped the page? | Browsers allow no sound before that. |

## It sounds wrong

| You hear | Try |
|---|---|
| Ear inside the engine | Raise **Distance** and **Echo** |
| A toy or a chipmunk | Lower the right end of the **Pitch** curve |
| A buzz or an electric razor | Make **Cylinder Levels** uneven, turn **Randomize** on, raise **Exhaust** |
| Harsh or distorted | Lower **Gain** |
| Thin | Raise **Ring**, lower the **Pitch** curve |
| Mushy at high revs | Lower **Ring** |
| A click on every hit, with your own sound | Fade out the end of the hit before importing it |
| Engine too quiet next to the wind | Raise **Engine Level**, lower **Road And Wind** |
| Wobbling at idle | Lower **Random Amount** or **Roughness** |
| Many cars together sound squashed | Lower **Volume** on each |

## It behaves wrong

| Problem | Fix |
|---|---|
| Stays at idle | Your script isn't setting the value that **RPM Source** needs. See [Connect your car script](connect-your-car.md). Or **Take Control** is still ticked in the Test panel. |
| Never reaches top gear, or gets there too early | Set **Top Speed** to the car's real top speed, in metres per second |
| Won't change down | It would over-rev. Lift off first. |
| First gear stops early | Turn off **Limit Rpm Per Gear** |
| Note jumps when the camera cuts | Jumps faster than 200 m/s are ignored. For slower ones set **Pass By Effect** to 0. |
| My changes to a car vanished after an update | You changed a car inside the package. Use **Customize This Car** first. |

## Crackling

- **Web:** the game froze for longer than the sound kept ready. Raise `RevAudioSettings.WebDelay` to 0.2.
- **Phone:** lower `RevAudioSettings.FullQualityCars` to 1 or 2. Or set **Edit > Project Settings > Audio > DSP Buffer Size** to *Best performance*.
- **Everywhere:** test in a build. The Editor is slower.

## Errors

| Message | Fix |
|---|---|
| `The type or namespace name 'RevAudio' could not be found` | Your scripts use an assembly definition. Add **RevAudio** to its references. |
| `Unity couldn't read '…'` on an engine hit | Save the sound as a 16-bit WAV |
| Installing fails with a Git error | Install [Git](https://git-scm.com/downloads), then restart Unity Hub and Unity |

Still stuck? [Open an issue](https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/issues) with your Unity version, platform and what you hear.
