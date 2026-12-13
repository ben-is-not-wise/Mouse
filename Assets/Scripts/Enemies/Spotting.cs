#nullable enable
using System;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Shared "Mouse was spotted" event, raised by guards and security cameras. Handled by AlarmHandler.
    /// </summary>
    public static class Spotting
    {
        /// <summary>The spotter, and where Mouse was when spotted.</summary>
        public static event Action<Component, Vector3>? OnSpotted;

        public static void Raise(Component spotter, Vector3 position) => OnSpotted?.Invoke(spotter, position);
    }
}
