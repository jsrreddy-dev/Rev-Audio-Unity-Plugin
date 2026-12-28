# Every setting

Point at any setting in Unity to see a short version of this.

- [Rev Engine](#rev-engine): on each car in your scene
- [Car Sound](#car-sound): the file that makes one type of car
- [Whole game](#whole-game): set from code

## Rev Engine

| Setting | What it does | Try |
|---|---|---|
| **Car** | A list of every car sound in your project. | |
| **Car Sound** | The same choice, as a file you can drag in. | |
| **Volume** | Loudness of this car. | 1 |
| **RPM Source** | Where the RPM comes from. *From my game*: your script sets it. *Estimate from speed*: worked out from the speed, and gears change by themselves. *Rev from throttle*: the engine revs by itself when you give it throttle. | |
| **Top Speed** | The car's top speed in metres per second. Divide km/h by 3.6. Only used and shown with *Estimate from speed*. | 80 (288 km/h) |
| **Distance** | How far away the car seems. Higher is quieter and more muffled. This is a matter of taste, on top of the real distance to the camera. | 0.1 cockpit, 0.35 chase camera, 0.7 grandstand |
| **Echo** | Sound bouncing back from the surroundings. | 0.1 desert, 0.35 track, 1 tunnel |
| **Randomize** | On: revs and volume wander like a real engine, most at idle. Off: perfectly steady. | On |

**Customize This Car** copies a car that came with Rev Audio into *Assets/Rev Audio Cars* and opens it, so you can change it. Package updates never touch your copy.

### Advanced

| Setting | What it does | Try |
|---|---|---|
| **Random Amount** | How far the revs wander at idle. Fades to a quarter of this at redline. | 0.02 smooth, 0.03 normal, 0.06 rough |
| **Placement** | *In the world*: left/right and loudness follow the car's position. *Always close*: the same everywhere, for cockpit cameras and menus. | |
| **Full Volume Within** | Full loudness up to this many metres. Past it, loudness halves each time the distance doubles. | 10 |
| **Silent Beyond** | Fades to nothing at this many metres. Sound also gets more muffled on the way there. | 300 |
| **Pass By Effect** | How much the note drops as a car passes the camera. 0 is none, 1 is real life. | 1 |
| **Quality** | *Auto*: the nearest cars get full quality. *Full* or *Light*: always that. See [Platforms and quality](platforms.md). | Auto |
| **Mixer Group** | Optional Audio Mixer group. Not used on web. | |

### Test panel

Shown while playing. **Take Control** lets the panel drive the engine instead of your game. **Throttle**, **Full Throttle** and **Lift Off** rev it. **Gear Up** and **Gear Down** change gear.

## Car Sound

One file per type of car. Any number of cars can share it. Changes made while playing are heard at once **and are kept** when you stop.

To make a new one, click **Customize This Car** on a Rev Engine, or right-click in the Project window and choose **Create > Rev Audio > Car Sound**.

### Engine

| Setting | What it does | Try |
|---|---|---|
| **Engine Hit** | One short engine sound. It is copied into this file, so the clip itself isn't added to your game. See [Make your own car](your-own-car.md). | 30 to 110 ms long |
| **Hits Per Turn** | How often the engine fires in one turn. Half the number of cylinders. Sets the note of the engine more than anything else. | 2 four-cylinder, 3 six, 4 V8, 5 V10, 6 V12 |
| **Idle Rpm** | RPM when standing still. | 900 road car, 5000 F1 |
| **Redline** | Highest RPM. | 7000 road car, 19000 F1 |
| **Pitch** | How high each hit sounds, from idle (left) to redline (right). 1 is the original sound. Too much sounds like a toy. | From 1 up to about 1.4 |
| **Volume** | How loud the engine is, from idle (left) to redline (right). | From 0.5 up to 1 |
| **Ring** | How long each hit lasts, in seconds. Longer is fuller and smoother. Shorter is drier and sharper. | 0.015 F1, 0.045 GT3, 0.07 V8 |
| **Gain** | How hard the engine is driven. Louder first, then harsher. | 5 to 10 |
| **Engine Level** | Loudness of the engine compared with the noises around it. | 0.8 |
| **Cylinder Levels** | Loudness of each cylinder, in firing order. Uneven numbers growl. All 1 is smooth, like an electric razor. | 1, 0.45, 0.5, 0.95 for a V8 burble |
| **Roughness** | Random loudness change from hit to hit. Only with **Randomize** on. | 0.15 smooth, 0.4 rally |

### Gears

| Setting | What it does | Try |
|---|---|---|
| **Gear Ratios** | First gear to top. The bigger the step between two numbers, the bigger the RPM drop on that change. An empty list means one gear. | 3.1, 2.3, 1.8, 1.45, 1.2, 1 |
| **Shift Time** | Seconds the engine is cut on the way up, or blipped on the way down. | 0.05 F1, 0.08 race car, 0.16 manual |
| **Rev Speed** | RPM gained per second in first gear at full throttle. Higher gears are slower. Not used when your game sends the RPM. | 6000 |
| **Limit Rpm Per Gear** | On: low gears stop below redline. Off: every gear reaches redline. Not used when your game sends the RPM. | On |
| **First Gear Limit** | How much of redline first gear reaches. Gears in between are spread evenly. | 0.65 |

### Sounds around the engine

0 turns a sound off.

| Setting | What it does | When you hear it |
|---|---|---|
| **Exhaust** | Rush of gas. | Always, more with revs and throttle |
| **Intake** | Air being sucked in. | On throttle |
| **Turbo** | Whistle that spools up and down. | On throttle, and shortly after |
| **Gearbox** | Gear whine. | Rises with RPM |
| **Road And Wind** | Tyres and wind. | Follows `Speed`, silent when parked |
| **Pops** | Bangs from the exhaust. | Lifting off the throttle at high revs |
| **Shift Crack** | Crack from the exhaust. | Each gear change, softer on the way down |

## Whole game

Set these from any script. They reset each time the game starts.

| Setting | What it does | Normally |
|---|---|---|
| **RevAudioSettings.MasterVolume** | Volume of every Rev Engine, 0 to 1. Works on every platform, so use it for your sound slider. | 1 |
| **RevAudioSettings.FullQualityCars** | How many *Auto* cars get full quality. | 8 on PC and console, 3 on mobile and web |
| **RevAudioSettings.WebDelay** | Web only. Seconds of sound kept ready, 0.05 to 0.5. More survives longer freezes. Less reacts faster. | 0.1 |
