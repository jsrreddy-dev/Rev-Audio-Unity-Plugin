using System.Collections.Generic;
using UnityEngine;

namespace RevAudio
{
    /// One hidden object for the whole game: finds the listener, shares out quality, and feeds the browser on web.
    [AddComponentMenu("")]
    [DefaultExecutionOrder(10000)] // after every Rev Engine
    internal sealed class RevAudioHost : MonoBehaviour
    {
        static RevAudioHost instance;
        static readonly List<RevEngine> engines = new List<RevEngine>();
        static readonly List<CarOutput> outputs = new List<CarOutput>();
        static AudioListener listener;
        static float nextRank;
        static int lookedAt;
        static bool quitting;

        internal static IReadOnlyList<CarOutput> Outputs => outputs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            instance = null;
            engines.Clear();
            outputs.Clear();
            listener = null;
            nextRank = 0;
            lookedAt = -1;
            quitting = false;
        }

        public static CarOutput Add(RevEngine engine)
        {
            if (quitting) return null;
            if (instance == null)
            {
                var g = new GameObject("Rev Audio") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(g);
                instance = g.AddComponent<RevAudioHost>();
            }
            var child = new GameObject(engine.name);
            child.transform.SetParent(instance.transform, false);
            var output = child.AddComponent<CarOutput>();
            engines.Add(engine);
            outputs.Add(output);
            nextRank = 0;
            return output;
        }

        public static void Remove(RevEngine engine, CarOutput output)
        {
            engines.Remove(engine);
            nextRank = 0;
            if (output != null) output.Release();
        }

        /// The active Audio Listener, or null. Looks again at most once a frame.
        public static AudioListener Listener
        {
            get
            {
                if (listener != null && listener.isActiveAndEnabled) return listener;
                listener = null;
                if (Time.frameCount == lookedAt) return null;
                lookedAt = Time.frameCount;
                // Games often keep one listener per camera and switch them on and off, so check each one.
#pragma warning disable CS0618 // the replacement doesn't exist in Unity 6000.3
                foreach (var found in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
#pragma warning restore CS0618
                    if (found.isActiveAndEnabled) return listener = found;
                return null;
            }
        }

        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += DeviceChanged;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= DeviceChanged;
        void OnApplicationQuit() => quitting = true;

        // Headphones unplugged, for example. Unity stops every source; each engine rebuilds itself for the new rate.
        void DeviceChanged(bool deviceWasChanged)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            foreach (var o in outputs) if (o != null) o.Source.Play();
#endif
        }

        void LateUpdate()
        {
            outputs.RemoveAll(o => o == null);
            if (Time.unscaledTime >= nextRank)
            {
                nextRank = Time.unscaledTime + 0.25f;
                Rank(engines, RevAudioSettings.FullQualityCars);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            RevWebOutput.Pump(outputs);
#endif
        }

        /// Nearest cars get full quality.
        internal static void Rank(List<RevEngine> cars, int fullCars)
        {
            cars.Sort((a, b) => a.Metres.CompareTo(b.Metres));
            int full = 0;
            foreach (var car in cars)
            {
                bool wantsFull = car.Quality == RevQuality.Full || car.Quality == RevQuality.Auto && full < fullCars;
                if (car.Quality == RevQuality.Auto && wantsFull) full++;
                car.IsLight = !wantsFull;
            }
        }
    }
}
