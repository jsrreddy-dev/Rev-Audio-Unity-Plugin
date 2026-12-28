#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RevAudio
{
    /// Browsers don't let Unity make sound live, so this mixes all cars itself and hands the result to the browser.
    internal static class RevWebOutput
    {
        const int Block = 512;

        [DllImport("__Internal")] static extern int RevAudio_Start();
        [DllImport("__Internal")] static extern int RevAudio_Waiting();
        [DllImport("__Internal")] static extern void RevAudio_Push(float[] stereo, int frames);

        static readonly float[] car = new float[Block * 2], mix = new float[Block * 2];
        static int rate, calmFrames;

        /// The browser's sample rate. 48000 if it has no sound at all, so everything else keeps working.
        public static int Rate
        {
            get
            {
                if (rate == 0) { rate = RevAudio_Start(); if (rate <= 0) rate = 48000; }
                return rate;
            }
        }

        public static void Pump(List<CarOutput> outputs)
        {
            // Loading a scene freezes the page and would break the sound up, so wait for a few normal frames.
            if (calmFrames < 5) { calmFrames = Time.unscaledDeltaTime < 0.1f ? calmFrames + 1 : 0; return; }
            int waiting = RevAudio_Waiting();
            if (waiting < 0) return;

            int wanted = (int)(Mathf.Clamp(RevAudioSettings.WebDelay, 0.05f, 0.5f) * Rate);
            float volume = AudioListener.volume;
            for (; waiting < wanted; waiting += Block)
            {
                Array.Clear(mix, 0, mix.Length);
                foreach (var output in outputs)
                {
                    if (output == null) continue;
                    output.Render(car, Block);
                    for (int i = 0; i < car.Length; i++) mix[i] += car[i] * volume;
                }
                CarMixer.Limit(mix, Block);
                RevAudio_Push(mix, Block);
            }
        }
    }
}
#endif
