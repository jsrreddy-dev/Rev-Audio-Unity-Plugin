using System;
using UnityEngine;

namespace RevAudio
{
    /// Everything that makes one car sound the way it does. Many cars can share one.
    [HelpURL("https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/blob/main/Documentation~/settings.md#car-sound")]
    [CreateAssetMenu(menuName = "Rev Audio/Car Sound", fileName = "New Car Sound")]
    public class RevCarSound : ScriptableObject
    {
        [Header("Engine")]
        [Tooltip("How many times the engine fires per turn. Usually half the number of cylinders: 2 for a four-cylinder, 4 for a V8.")]
        [Range(0.5f, 8)] public float hitsPerTurn = 2;
        [Tooltip("RPM when the car is standing still.")]
        [Min(100)] public float idleRpm = 900;
        [Tooltip("Highest RPM.")]
        [Min(200)] public float redline = 7000;
        [Tooltip("How high the engine sounds, from idle (left) to redline (right). 1 = the original recording.")]
        public AnimationCurve pitch = AnimationCurve.Linear(0, 1, 1, 1.4f);
        [Tooltip("How loud the engine is, from idle (left) to redline (right).")]
        public AnimationCurve volume = AnimationCurve.Linear(0, 0.5f, 1, 1);
        [Tooltip("How long each hit rings, in seconds. Longer is fuller and smoother, shorter is drier.")]
        [Range(0.005f, 0.3f)] public float ring = 0.06f;
        [Tooltip("How hard the engine is driven. Higher is louder, then harsher.")]
        [Range(0, 20)] public float gain = 6;
        [Tooltip("Engine loudness compared with the noise layers.")]
        [Range(0, 1)] public float engineLevel = 0.8f;
        [Tooltip("Loudness of each cylinder in firing order. Uneven numbers add growl. All 1 is smooth.")]
        public float[] cylinderLevels = { 1, 0.7f, 0.9f, 0.75f };
        [Tooltip("Random loudness change from hit to hit. Needs Randomize on the Rev Engine.")]
        [Range(0, 1)] public float roughness = 0.2f;

        [Header("Gears")]
        [Tooltip("First gear to top. Bigger steps between numbers mean bigger RPM jumps on each change.")]
        public float[] gearRatios = { 3.2f, 2.3f, 1.8f, 1.45f, 1.2f, 1 };
        [Tooltip("Seconds the engine is cut on the way up, or blipped on the way down.")]
        [Range(0.02f, 0.5f)] public float shiftTime = 0.08f;
        [Tooltip("RPM gained per second in first gear at full throttle. Not used when your game sends the RPM.")]
        [Min(100)] public float revSpeed = 6000;
        [Tooltip("On = low gears top out below redline. Not used when your game sends the RPM.")]
        public bool limitRpmPerGear = true;
        [Tooltip("How much of redline first gear can reach. Gears in between are spread evenly.")]
        [Range(0.3f, 1)] public float firstGearLimit = 0.65f;

        [Header("Sounds around the engine")]
        public RevNoiseMix noise = new RevNoiseMix();

        // The hit is stored here, not as an AudioClip: web builds re-compress clips and limit reading them.
        [SerializeField, HideInInspector] byte[] samples = Array.Empty<byte>();
        [SerializeField, HideInInspector] int sampleRate = 48000;
        [SerializeField, HideInInspector] internal string sourceClipGuid = "";
        [NonSerialized] float[] decoded;
        [NonSerialized] bool recheck;

        public bool HasHit => samples != null && samples.Length >= 4;
        internal int HitRate => sampleRate;

        internal float[] Hit
        {
            get
            {
                if (decoded != null && !recheck) return decoded;
                recheck = false;
                int n = samples == null ? 0 : samples.Length / 2;
                var x = new float[n];
                for (int i = 0; i < n; i++) x[i] = (short)(samples[i * 2] | samples[i * 2 + 1] << 8) / 32768f;
                // Same sound: keep the same array, so editing other settings doesn't restart the engine.
                if (decoded != null && decoded.AsSpan().SequenceEqual(x)) return decoded;
                return decoded = x;
            }
        }

        /// Uses your own engine hit: one short mono sound, values from -1 to 1.
        public void SetHit(float[] mono, int rate)
        {
            if (mono == null) throw new ArgumentNullException(nameof(mono));
            if (rate <= 0) throw new ArgumentOutOfRangeException(nameof(rate));
            var bytes = new byte[mono.Length * 2];
            for (int i = 0; i < mono.Length; i++)
            {
                short v = (short)Mathf.RoundToInt(Mathf.Clamp(mono[i], -1, 1) * 32767);
                bytes[i * 2] = (byte)v;
                bytes[i * 2 + 1] = (byte)(v >> 8);
            }
            samples = bytes;
            sampleRate = rate;
            decoded = null;
        }

        void OnValidate()
        {
            redline = Mathf.Max(redline, idleRpm + 100);
            recheck = true;
        }
    }
}
