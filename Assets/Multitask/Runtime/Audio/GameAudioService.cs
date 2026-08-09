using UnityEngine;

namespace Multitask.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameAudioService : MonoBehaviour
    {
        [SerializeField] private AudioClip projectileClip;
        [SerializeField] private AudioClip heavyProjectileClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip movementClip;
        [SerializeField] private AudioClip spawnClip;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.65f;

        private AudioSource source;
        private AudioClip clickTone;

        public AudioClip ProjectileClip => projectileClip;
        public AudioClip HeavyProjectileClip => heavyProjectileClip;
        public AudioClip HitClip => hitClip;
        public AudioClip MovementClip => movementClip;
        public AudioClip SpawnClip => spawnClip;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            clickTone = CreateClickTone();
        }

        public void ConfigureForAuthoring(AudioClip projectile, AudioClip heavyProjectile, AudioClip hit)
        {
            projectileClip = projectile;
            heavyProjectileClip = heavyProjectile;
            hitClip = hit;
        }

        public void ConfigureMovementWaveForAuthoring(AudioClip movement, AudioClip spawn, AudioClip hit)
        {
            movementClip = movement;
            spawnClip = spawn;
            if (hit != null)
            {
                hitClip = hit;
            }
        }

        public void PlayProjectile(bool heavy)
        {
            PlayOneShot(heavy ? heavyProjectileClip : projectileClip, 0.45f);
        }

        public void PlayHit()
        {
            PlayOneShot(hitClip, 0.8f);
        }

        public void PlayMove()
        {
            PlayOneShot(movementClip, 0.42f);
        }

        public void PlaySpawn()
        {
            PlayOneShot(spawnClip, 0.34f);
        }

        public void PlayClick(float normalizedGauge)
        {
            EnsureSource();
            if (clickTone == null)
            {
                return;
            }

            source.pitch = Mathf.Lerp(0.8f, 1.45f, Mathf.Clamp01(normalizedGauge));
            source.PlayOneShot(clickTone, effectsVolume * 0.42f);
            source.pitch = 1f;
        }

        private void PlayOneShot(AudioClip clip, float volumeScale)
        {
            EnsureSource();
            if (clip != null)
            {
                source.PlayOneShot(clip, effectsVolume * volumeScale);
            }
        }

        private void EnsureSource()
        {
            if (source == null)
            {
                source = GetComponent<AudioSource>();
            }
        }

        private static AudioClip CreateClickTone()
        {
            const int sampleRate = 22050;
            const int sampleCount = 1103;
            var samples = new float[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                float envelope = 1f - index / (float)sampleCount;
                samples[index] = Mathf.Sin(index * 2f * Mathf.PI * 520f / sampleRate) * envelope * 0.18f;
            }

            AudioClip clip = AudioClip.Create("M3ClickTone", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
