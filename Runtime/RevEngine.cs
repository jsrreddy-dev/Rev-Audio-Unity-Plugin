using System;
using UnityEngine;
using UnityEngine.Audio;

namespace RevAudio
{
    public enum RevRpmSource
    {
        [InspectorName("From my game")] FromGame,
        [InspectorName("Estimate from speed")] EstimateFromSpeed,
        [InspectorName("Rev from throttle")] FromThrottle
    }

    public enum RevPlacement
    {
        [InspectorName("In the world")] InTheWorld,
        [InspectorName("Always close (cockpit, menu)")] AlwaysClose
    }

    public enum RevQuality { Auto, Full, Light }

    /// Add this to a car, choose a car sound, and tell it what the car is doing.
    [AddComponentMenu("Audio/Rev Engine")]
    [HelpURL("https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/blob/main/Documentation~/settings.md#rev-engine")]
    [DefaultExecutionOrder(1000)] // after the game has moved its cars
    [DisallowMultipleComponent]
    public class RevEngine : MonoBehaviour
    {
        const float FastestRoadNoise = 80;

        [Tooltip("Which car this is. Pick one that comes with Rev Audio, or make your own.")]
        [SerializeField] RevCarSound sound;
        [Tooltip("Loudness of this car.")]
        [Range(0, 1), SerializeField] float volume = 1;
        [Tooltip("Where the RPM comes from.\nFrom my game: your script sets Rpm.\nEstimate from speed: your script sets Speed, and gears change by themselves.\nRev from throttle: your script only sets Throttle.")]
        [SerializeField] RevRpmSource rpmSource = RevRpmSource.FromGame;
        [Tooltip("The car's top speed in metres per second (km/h divided by 3.6). Used by Estimate from speed.")]
        [Min(1), SerializeField] float topSpeed = 80;
        [Tooltip("How far away the car seems. 0 = ear on the engine, 1 = quieter and muffled.")]
        [Range(0, 1), SerializeField] float distance = 0.35f;
        [Tooltip("Reflections from the surroundings. 0 = none, 1 = tunnel.")]
        [Range(0, 1), SerializeField] float echo = 0.35f;
        [Tooltip("On = revs and volume wander like a real engine, most at idle. Off = perfectly steady.")]
        [SerializeField] bool randomize = true;

        [Tooltip("How far the revs wander at idle. 0.03 = about 3%.")]
        [Range(0, 0.1f), SerializeField] float randomAmount = 0.03f;
        [Tooltip("In the world: left/right and loudness follow the car's position.\nAlways close: same loudness everywhere, for cockpit cameras and menus.")]
        [SerializeField] RevPlacement placement = RevPlacement.InTheWorld;
        [Tooltip("Full loudness up to this many metres away.")]
        [Min(0.1f), SerializeField] float fullVolumeWithin = 10;
        [Tooltip("Silent beyond this many metres.")]
        [Min(1), SerializeField] float silentBeyond = 300;
        [Tooltip("How much the note changes as the car passes by. 0 = none, 1 = real.")]
        [Range(0, 1), SerializeField] float passByEffect = 1;
        [Tooltip("Auto gives the nearest cars full quality. Light uses less than half the processing.")]
        [SerializeField] RevQuality quality = RevQuality.Auto;
        [Tooltip("Optional mixer group. Not used on web: browsers don't support it, so use Volume there.")]
        [SerializeField] AudioMixerGroup mixerGroup;

        CarOutput output;
        Drivetrain drivetrain;
        RevCarSound builtFor;
        float gameRpm = float.NaN, throttle, speed, seed, doppler = 1;
        PassBy passBy;
        bool warned;

        // Test panel in the Inspector.
        internal bool Testing;
        internal float TestThrottle;

        public RevCarSound Sound { get => sound; set => sound = value; }
        public float Volume { get => volume; set => volume = CarMixer.Safe(value, 0, 1); }
        public RevRpmSource RpmSource { get => rpmSource; set => rpmSource = value; }
        public float TopSpeed { get => topSpeed; set => topSpeed = CarMixer.Safe(value, 1, 1000); }
        public float Distance { get => distance; set => distance = CarMixer.Safe(value, 0, 1); }
        public float Echo { get => echo; set => echo = CarMixer.Safe(value, 0, 1); }
        public bool Randomize { get => randomize; set => randomize = value; }
        public RevPlacement Placement { get => placement; set => placement = value; }
        public RevQuality Quality { get => quality; set => quality = value; }

        /// Engine speed. Set it every frame when RPM Source is From my game. 0 = engine off. Reads back the RPM being played.
        public float Rpm { get => drivetrain != null ? drivetrain.Rpm : 0; set { if (!float.IsNaN(value)) gameRpm = value; } }

        /// 0 to 1. Drives the intake, turbo, exhaust and pops.
        public float Throttle { get => throttle; set => throttle = CarMixer.Safe(value, 0, 1); }

        /// Metres per second. Drives road and wind noise, and the RPM when estimating from speed.
        public float Speed { get => speed; set { if (!float.IsNaN(value)) speed = Mathf.Min(Mathf.Abs(value), 1000); } }

        /// Current gear, starting at 1.
        public int Gear => drivetrain != null ? drivetrain.Gear : 1;
        public int GearCount => drivetrain != null ? drivetrain.GearCount : 1;

        /// Highest RPM in the current gear.
        public float MaxRpm => drivetrain != null ? drivetrain.MaxRpm : 0;

        internal bool IsLight { get; set; }
        internal float Metres { get; private set; }
        internal CarOutput Output => output;

        /// Plays a gear change. False when there is no higher gear or a change is under way. With From my game only the latter counts.
        public bool ShiftUp() => Shift(1);

        /// Plays a gear change. False when there is no lower gear, a change is under way, or it would over-rev. With From my game only a change under way counts.
        public bool ShiftDown() => Shift(-1);

        bool Shift(int step) => drivetrain != null && drivetrain.Shift(step, !Testing && rpmSource == RevRpmSource.FromGame);

#if UNITY_EDITOR
        // A newly added engine starts with a car, so it can be heard straight away.
        void Reset()
        {
            var cars = UnityEditor.AssetDatabase.FindAssets("t:RevCarSound", new[] { "Packages/com.jsrreddy.rev-audio" });
            if (cars.Length > 0) sound = UnityEditor.AssetDatabase.LoadAssetAtPath<RevCarSound>(UnityEditor.AssetDatabase.GUIDToAssetPath(cars[0]));
        }
#endif

        void OnEnable()
        {
            seed = UnityEngine.Random.value * 1000; // so two cars don't wander together
            doppler = 1;
            passBy = default;
            output = RevAudioHost.Add(this);
        }

        void OnDisable()
        {
            RevAudioHost.Remove(this, output);
            output = null;
        }

        void LateUpdate()
        {
            if (output == null) return;
            if (!Prepare())
            {
                if (output != null) output.SetMixer(null);
                return;
            }

            float dt = Time.deltaTime, pedal = throttle;
            if (Testing) drivetrain.FreeRev(pedal = TestThrottle, dt);
            else if (rpmSource == RevRpmSource.EstimateFromSpeed) drivetrain.FollowSpeed(speed, topSpeed, throttle, dt);
            else if (rpmSource == RevRpmSource.FromThrottle) drivetrain.FreeRev(throttle, dt);
            else drivetrain.FollowRpm(float.IsNaN(gameRpm) ? sound.idleRpm : gameRpm, dt);

            float rpm = drivetrain.Rpm, rev = Mathf.InverseLerp(sound.idleRpm, sound.redline, rpm);
            int shifted = drivetrain.TakeShift();
            if (shifted != 0) output.Mixer.Crack(CarMixer.Safe(sound.noise?.shiftCrack ?? 0, 0, 1) * (shifted > 0 ? 1 : 0.5f) * Mathf.Clamp01(rpm / sound.redline));

            // Engines hunt around at idle and steady up as they rev, so fade to a quarter at redline.
            float amount = randomize ? randomAmount * Mathf.Lerp(1, 0.25f, rev) : 0;
            float wander = amount * (Noise(0.8f, 0) + 0.6f * Noise(7, 10)); // slow drift plus quick flutter

            Place(dt, out float loudness, out float pan, out float far);
            bool paused = Time.timeScale == 0 || AudioListener.pause;

            output.Set(new CarState
            {
                HitsPerSecond = rpm / 60 * sound.hitsPerTurn * (1 + wander) * doppler,
                Pitch = Curve(sound.pitch, rev) * doppler,
                EngineLevel = Curve(sound.volume, rev) * (1 + 3 * amount * Noise(5, 20)) * (drivetrain.Cutting ? 0.2f : 1),
                Rpm = rpm,
                Rev = rev,
                Throttle = drivetrain.Cutting ? 0 : drivetrain.Blipping ? 1 : pedal,
                Speed = speed / FastestRoadNoise,
                Running = Mathf.InverseLerp(0.2f, 0.5f, rpm / sound.idleRpm), // fades as the engine stalls or is switched off
                Lifting = drivetrain.Falling && pedal < 0.1f,
                Level = paused ? 0 : volume * RevAudioSettings.MasterVolume * loudness * (1 - 0.6f * distance),
                Pan = pan,
                Muffle = 1 - (1 - distance) * (1 - far),
                Echo = echo,
                Light = IsLight,
                Steady = !randomize
            });
        }

        // Builds what is needed for the current car sound and sample rate. False when there is nothing to play.
        bool Prepare()
        {
            if (builtFor != null && builtFor != sound)
            {
                // A new output for the new car, so the old one fades out instead of being cut off.
                RevAudioHost.Remove(this, output);
                output = RevAudioHost.Add(this);
                builtFor = null;
                if (output == null) return false;
            }
            if (sound == null || !sound.HasHit)
            {
                if (!warned) Debug.LogWarning(sound == null
                    ? $"Rev Engine on '{name}' has no car sound, so it is silent. Choose one in its Car Sound field."
                    : $"Car sound '{sound.name}' has no engine hit, so it is silent. Select it and choose an Engine Hit.", this);
                warned = true;
                builtFor = null;
                return false;
            }
            warned = false;
            if (builtFor != sound) { drivetrain = new Drivetrain(sound); builtFor = sound; }
            int rate = OutputRate;
            var mixer = output.Mixer;
            if (mixer == null || mixer.Rate != rate || mixer.Hit != sound.Hit) output.SetMixer(new CarMixer(sound, rate));
            if (output.Source.outputAudioMixerGroup != mixerGroup) output.Source.outputAudioMixerGroup = mixerGroup;
            return true;
        }

        static int OutputRate =>
#if UNITY_WEBGL && !UNITY_EDITOR
            RevWebOutput.Rate;
#else
            AudioSettings.outputSampleRate;
#endif

        void Place(float dt, out float loudness, out float pan, out float far)
        {
            loudness = 1;
            pan = far = 0;
            Metres = 0;
            var ear = RevAudioHost.Listener;
            if (ear == null || placement == RevPlacement.AlwaysClose) { doppler = 1; passBy = default; return; }

            Vector3 local = ear.transform.InverseTransformDirection(transform.position - ear.transform.position);
            float metres = Metres = local.magnitude;
            Fade(metres, fullVolumeWithin, silentBeyond, out loudness, out far);
            // Centred when on top of the car, so a chase camera doesn't swing it from ear to ear.
            pan = metres < 0.01f ? 0 : local.x / metres * Mathf.Clamp01(metres / fullVolumeWithin);

            doppler = passBy.Step(metres, passByEffect, dt, Time.fixedDeltaTime);
        }

        /// loudness: 1 up close, halving with each doubling of distance, 0 at the limit. far: 0 to 1, how muffled.
        internal static void Fade(float metres, float full, float silent, out float loudness, out float far)
        {
            silent = Mathf.Max(silent, full + 1);
            far = Mathf.Clamp01((metres - full) / (silent - full));
            loudness = metres <= full ? 1 : full / metres * Mathf.Clamp01((1 - far) * 5);
        }

        static float Curve(AnimationCurve curve, float x) => curve == null || curve.length == 0 ? 1 : curve.Evaluate(x);

        // Smooth random value, roughly -1..1.
        float Noise(float rate, float offset) => Mathf.PerlinNoise(Time.time * rate, seed + offset) * 2 - 1;
    }
}
