using UnityEngine;

namespace RevAudio
{
    /// Settings for the whole game. Change them from code at any time.
    public static class RevAudioSettings
    {
        /// How many cars get full quality when their Quality is Auto. The nearest win.
        public static int FullQualityCars { get; set; }

        /// Web only: seconds of sound kept ready. More survives longer freezes, less reacts faster. 0.05 to 0.5.
        public static float WebDelay { get; set; }

        /// Volume of every Rev Engine, 0 to 1. Works on every platform, including web where mixer groups don't.
        public static float MasterVolume { get; set; }

        static RevAudioSettings() => Reset();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            FullQualityCars = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? 3 : 8;
            WebDelay = 0.1f;
            MasterVolume = 1;
        }
    }
}
