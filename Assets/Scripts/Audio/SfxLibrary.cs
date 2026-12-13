#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "SfxLibrary", menuName = "Mouse/Audio/Sfx Library")]
    public class SfxLibrary : ScriptableObject
    {
        [SerializeField] private SfxDefinition[] sounds = new SfxDefinition[0];

        private Dictionary<string, SfxDefinition>? lookup;

        public bool TryGet(string id, out SfxDefinition sfx)
        {
            if (this.lookup == null)
            {
                this.lookup = new Dictionary<string, SfxDefinition>();
                foreach (var sound in this.sounds)
                {
                    if (sound != null)
                    {
                        this.lookup[sound.Id] = sound;
                    }
                }
            }

            return this.lookup.TryGetValue(id, out sfx);
        }

        void OnValidate()
        {
            this.lookup = null;
        }
    }
}
