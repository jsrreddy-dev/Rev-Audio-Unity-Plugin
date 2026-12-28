using System;
using UnityEngine;

namespace RevAudio
{
    /// The sounds around the engine. 0 turns a layer off.
    [Serializable]
    public class RevNoiseMix
    {
        [Tooltip("Rush of gas from the exhaust.")]
        [Range(0, 1)] public float exhaust = 0.35f;
        [Tooltip("Air being sucked in. Strongest on throttle.")]
        [Range(0, 1)] public float intake = 0.35f;
        [Tooltip("Turbo whistle. Spools up and down with the throttle.")]
        [Range(0, 1)] public float turbo;
        [Tooltip("Gear whine. Follows RPM.")]
        [Range(0, 1)] public float gearbox = 0.2f;
        [Tooltip("Tyres and wind. Follows the car's speed, so it is silent when parked.")]
        [Range(0, 1)] public float roadAndWind = 0.4f;
        [Tooltip("Bangs from the exhaust when you lift off the throttle.")]
        [Range(0, 1)] public float pops = 0.3f;
        [Tooltip("Crack from the exhaust on each gear change.")]
        [Range(0, 1)] public float shiftCrack = 0.5f;
    }
}
