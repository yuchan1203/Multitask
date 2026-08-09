using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class DodgeMovementModel
    {
        private readonly float maxSpeed;
        private readonly float acceleration;
        private readonly float deceleration;

        public DodgeMovementModel(float maxSpeed = 430f, float acceleration = 1800f, float deceleration = 2200f)
        {
            this.maxSpeed = Mathf.Max(1f, maxSpeed);
            this.acceleration = Mathf.Max(1f, acceleration);
            this.deceleration = Mathf.Max(1f, deceleration);
        }

        public float Velocity { get; private set; }

        public float Step(float position, float input, float deltaTime, float minimum, float maximum)
        {
            if (deltaTime <= 0f)
            {
                return Mathf.Clamp(position, minimum, maximum);
            }

            float normalizedInput = Mathf.Clamp(input, -1f, 1f);
            float targetVelocity = normalizedInput * maxSpeed;
            float rate = Mathf.Abs(normalizedInput) > 0.001f ? acceleration : deceleration;
            Velocity = Mathf.MoveTowards(Velocity, targetVelocity, rate * deltaTime);
            float nextPosition = Mathf.Clamp(position + Velocity * deltaTime, minimum, maximum);
            if ((nextPosition <= minimum && Velocity < 0f) || (nextPosition >= maximum && Velocity > 0f))
            {
                Velocity = 0f;
            }
            return nextPosition;
        }

        public void Reset()
        {
            Velocity = 0f;
        }
    }
}
