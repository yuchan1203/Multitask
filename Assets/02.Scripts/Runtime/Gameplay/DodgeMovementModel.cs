using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class DodgeMovementModel
    {
        private const float FrameDuration = 1f / 30f;
        private float accumulator;

        public float Velocity { get; private set; }

        public float Step(float position, float input, float deltaTime, float minimum, float maximum, float inputGain = 1f)
        {
            if (deltaTime <= 0f)
            {
                return Mathf.Clamp(position, minimum, maximum);
            }

            accumulator += deltaTime;
            float normalizedInput = Mathf.Clamp(input, -1f, 1f) * Mathf.Max(0f, inputGain);
            while (accumulator >= FrameDuration)
            {
                accumulator -= FrameDuration;
                Velocity += normalizedInput;
                position += Velocity;
                Velocity *= 0.9f;
                if (Mathf.Abs(Velocity) < 0.1f) Velocity = 0f;
                position = Mathf.Clamp(position, minimum, maximum);
                if ((position <= minimum && Velocity < 0f) || (position >= maximum && Velocity > 0f)) Velocity = 0f;
            }
            return position;
        }

        public void Reset()
        {
            Velocity = 0f;
            accumulator = 0f;
        }
    }
}
