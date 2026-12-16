using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// The three parallax background layers' building prefabs, as one swappable asset
    /// (e.g. warm / cool / purple / teal sets). Layer 1 = nearest, Layer 3 = furthest.
    /// </summary>
    [CreateAssetMenu(fileName = "BackgroundSet", menuName = "Mouse/Environment/Background Set")]
    public class BackgroundSet : ScriptableObject
    {
        public List<GameObject> layer1 = new List<GameObject>();
        public List<GameObject> layer2 = new List<GameObject>();
        public List<GameObject> layer3 = new List<GameObject>();
    }
}
