#nullable enable
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Sfx", menuName = "Mouse/Audio/Sfx")]
    public class SfxDefinition : ScriptableObject
    {
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0f, 0.5f)] private float volumeJitter = 0.05f;
        [SerializeField, Range(0.1f, 3f)] private float pitch = 1f;
        [SerializeField, Range(0f, 0.5f)] private float pitchJitter = 0.05f;
        [SerializeField, Min(0)] private int maxVoices = 4;
        [SerializeField, Min(0f)] private float cooldown = 0f;

        private int lastClipIndex = -1;

        public string Id => this.name;
        public int MaxVoices => this.maxVoices;
        public float Cooldown => this.cooldown;
        public bool HasClips => this.clips != null && this.clips.Length > 0;

        public AudioClip? PickClip()
        {
            if (!this.HasClips)
            {
                return null;
            }

            if (this.clips.Length == 1)
            {
                return this.clips[0];
            }

            var index = Random.Range(0, this.clips.Length - 1);
            if (index >= this.lastClipIndex)
            {
                index++;
            }

            this.lastClipIndex = index;
            return this.clips[index];
        }

        public float PickVolume() => Mathf.Clamp01(this.volume + Random.Range(-this.volumeJitter, this.volumeJitter));

        public float PickPitch() => this.pitch + Random.Range(-this.pitchJitter, this.pitchJitter);
    }
}
