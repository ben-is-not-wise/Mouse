#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace HackedDesign
{
    public class AudioManager : AutoSingleton<AudioManager>
    {
        [SerializeField] private SfxLibrary? library;
        [SerializeField] private AudioMixerGroup? sfxGroup;
        [SerializeField, Min(1)] private int poolSize = 24;
        [SerializeField, Range(0f, 1f)] private float spatialBlend = 0f;

        private readonly List<AudioSource> pool = new List<AudioSource>();
        private readonly Dictionary<SfxDefinition, List<AudioSource>> activeVoices = new Dictionary<SfxDefinition, List<AudioSource>>();
        private readonly Dictionary<SfxDefinition, float> lastPlayed = new Dictionary<SfxDefinition, float>();
        private readonly Dictionary<AudioSource, SfxDefinition> owners = new Dictionary<AudioSource, SfxDefinition>();
        private int nextSource = 0;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
            {
                return;
            }

            for (var i = 0; i < this.poolSize; i++)
            {
                var child = new GameObject($"Sfx {i}");
                child.transform.SetParent(this.transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = this.sfxGroup;
                source.spatialBlend = this.spatialBlend;
                this.pool.Add(source);
            }
        }

        public AudioSource? Play(string id) => this.Play(id, this.transform.position);

        public AudioSource? Play(string id, Vector3 position)
        {
            if (this.library == null || !this.library.TryGet(id, out var sfx))
            {
                Debug.LogWarning($"AudioManager: no sfx named '{id}'", this);
                return null;
            }

            return this.Play(sfx, position);
        }

        public AudioSource? Play(SfxDefinition? sfx) => this.Play(sfx, this.transform.position);

        public AudioSource? Play(SfxDefinition? sfx, Vector3 position)
        {
            if (sfx == null || !sfx.HasClips)
            {
                return null;
            }

            if (sfx.Cooldown > 0f && this.lastPlayed.TryGetValue(sfx, out var last) && Time.unscaledTime - last < sfx.Cooldown)
            {
                return null;
            }

            var voices = this.GetVoices(sfx);
            AudioSource source;
            if (sfx.MaxVoices > 0 && voices.Count >= sfx.MaxVoices)
            {
                source = voices[0];
                voices.RemoveAt(0);
            }
            else
            {
                source = this.NextFreeSource();
            }

            this.Release(source);
            source.transform.position = position;
            source.clip = sfx.PickClip();
            source.volume = sfx.PickVolume();
            source.pitch = sfx.PickPitch();
            source.Play();

            voices.Add(source);
            this.owners[source] = sfx;
            this.lastPlayed[sfx] = Time.unscaledTime;
            return source;
        }

        public void StopAll()
        {
            foreach (var source in this.pool)
            {
                source.Stop();
                this.Release(source);
            }
        }

        private List<AudioSource> GetVoices(SfxDefinition sfx)
        {
            if (!this.activeVoices.TryGetValue(sfx, out var voices))
            {
                voices = new List<AudioSource>();
                this.activeVoices[sfx] = voices;
            }

            voices.RemoveAll(v => !v.isPlaying);
            return voices;
        }

        private AudioSource NextFreeSource()
        {
            for (var i = 0; i < this.pool.Count; i++)
            {
                var source = this.pool[(this.nextSource + i) % this.pool.Count];
                if (!source.isPlaying)
                {
                    this.nextSource = (this.nextSource + i + 1) % this.pool.Count;
                    return source;
                }
            }

            var stolen = this.pool[this.nextSource];
            this.nextSource = (this.nextSource + 1) % this.pool.Count;
            return stolen;
        }

        private void Release(AudioSource source)
        {
            if (this.owners.TryGetValue(source, out var owner))
            {
                this.owners.Remove(source);
                if (this.activeVoices.TryGetValue(owner, out var voices))
                {
                    voices.Remove(source);
                }
            }
        }
    }
}
