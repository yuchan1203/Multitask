using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// A short screen shake for a world stage: the stage camera jitters around its rest position and settles. A stronger
    /// kick replaces a weaker one that is still running; a weaker one never cuts a strong shake short.
    /// </summary>
    public sealed class StageCameraShake
    {
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;
        private static readonly Vector3 RestPosition = new(0f, 0f, -10f);

        private float duration = 0.01f;
        private float remaining;
        private float amplitudePx;

        public bool IsShaking => remaining > 0f;

        /// <summary>Strength right now in reference pixels (0 when idle).</summary>
        public float CurrentStrengthPx => remaining > 0f ? amplitudePx * (remaining / duration) : 0f;

        public void Kick(float seconds, float strengthPx)
        {
            if (seconds <= 0f || strengthPx <= CurrentStrengthPx)
            {
                return;
            }

            duration = seconds;
            remaining = seconds;
            amplitudePx = strengthPx;
        }

        public void Reset()
        {
            remaining = 0f;
        }

        /// <summary>Moves <paramref name="camera"/> for this frame; call every frame, also while idle, so it returns to rest.</summary>
        public void Apply(Camera camera, float deltaTime)
        {
            if (camera == null)
            {
                return;
            }

            Vector3 position = RestPosition;
            if (remaining > 0f)
            {
                remaining = Mathf.Max(0f, remaining - deltaTime);
                float strength = CurrentStrengthPx * Px;
                position += new Vector3(Random.Range(-1f, 1f) * strength, Random.Range(-1f, 1f) * strength, 0f);
            }

            camera.transform.localPosition = position;
        }
    }
}
