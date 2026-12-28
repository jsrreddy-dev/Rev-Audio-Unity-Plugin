using System;
using UnityEngine;

namespace RevAudio
{
    /// Plays one car. Lives on its own hidden object, so a car that is disabled or destroyed can fade out instead of clicking.
    [AddComponentMenu("")]
    internal sealed class CarOutput : MonoBehaviour
    {
        readonly object gate = new object();
        CarMixer mixer;
        CarState state;
        bool releasing;
        float[] stereo = new float[8192];

        public AudioSource Source { get; private set; }
        public CarMixer Mixer => mixer;
        /// Loudest value in the last piece of sound. Read by tests.
        public volatile float Peak;

        void Awake()
        {
            Source = gameObject.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.spatialBlend = 0; // position is worked out by the mixer
            Source.bypassReverbZones = true;
            Source.dopplerLevel = 0;
#if !UNITY_WEBGL || UNITY_EDITOR
            Source.Play();
#endif
        }

        public void SetMixer(CarMixer next) { lock (gate) mixer = next; }

        public void Set(in CarState next) { lock (gate) state = next; }

        public void Release()
        {
            lock (gate) releasing = true;
            Destroy(gameObject, 0.3f);
        }

        /// Fills the first frames * 2 values of target with finished stereo.
        public void Render(float[] target, int frames)
        {
            CarMixer m;
            CarState s;
            lock (gate) { m = mixer; s = state; if (releasing) s.Level = 0; }
            if (m == null) Array.Clear(target, 0, frames * 2);
            else m.Render(target, frames, s);
            float peak = 0;
            for (int i = 0; i < frames * 2; i++) peak = Math.Max(peak, Math.Abs(target[i]));
            Peak = peak;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        void OnAudioFilterRead(float[] data, int channels)
        {
            int frames = data.Length / channels;
            if (stereo.Length < frames * 2) stereo = new float[frames * 2];
            Render(stereo, frames);
            for (int i = 0; i < frames; i++)
            {
                if (channels == 1) data[i] = (stereo[i * 2] + stereo[i * 2 + 1]) * 0.5f;
                else { data[i * channels] = stereo[i * 2]; data[i * channels + 1] = stereo[i * 2 + 1]; }
            }
        }
#endif
    }
}
