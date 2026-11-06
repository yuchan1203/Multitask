using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class LaneGridModel
    {
        public const int LaneCount = 5;

        public int CurrentLane { get; private set; } = LaneCount / 2;

        public bool Move(int direction)
        {
            int next = Mathf.Clamp(CurrentLane + Mathf.Clamp(direction, -1, 1), 0, LaneCount - 1);
            if (next == CurrentLane)
            {
                return false;
            }

            CurrentLane = next;
            return true;
        }

        public void Reset()
        {
            CurrentLane = LaneCount / 2;
        }
    }

    public sealed class GridMovementModel
    {
        public const int MinimumCell = -2;
        public const int MaximumCell = 2;

        public Vector2Int Cell { get; private set; }

        public bool Move(Vector2Int direction)
        {
            direction.x = Mathf.Clamp(direction.x, -1, 1);
            direction.y = Mathf.Clamp(direction.y, -1, 1);
            Vector2Int next = new(
                Mathf.Clamp(Cell.x + direction.x, MinimumCell, MaximumCell),
                Mathf.Clamp(Cell.y + direction.y, MinimumCell, MaximumCell));
            if (next == Cell)
            {
                return false;
            }

            Cell = next;
            return true;
        }

        public void Reset()
        {
            Cell = Vector2Int.zero;
        }
    }

    public sealed class FlightMotionModel
    {
        // Scratch: flap velocity 4, then gravity -0.2 every 1/30-second frame.
        public const float Gravity = -180f;
        public const float FlapVelocity = 120f;

        public float Position { get; private set; }
        public float Velocity { get; private set; }

        public float Step(float deltaTime, bool flap, float minimum, float maximum, out bool hitBoundary)
        {
            hitBoundary = false;
            if (deltaTime <= 0f)
            {
                return Position;
            }

            if (flap)
            {
                Velocity = FlapVelocity;
            }

            Velocity += Gravity * deltaTime;
            Position += Velocity * deltaTime;
            if (Position < minimum || Position > maximum)
            {
                Position = Mathf.Clamp(Position, minimum, maximum);
                Velocity = 0f;
                hitBoundary = true;
            }

            return Position;
        }

        public void Reset(float position = 0f)
        {
            Position = position;
            Velocity = 0f;
        }
    }

    public sealed class JumpMotionModel
    {
        private const float FrameDuration = 1.2f / 28f;
        private static readonly float[] FrameDisplacements =
        {
            33f, 33f, 16.5f, 16.5f, 16.5f, 16.5f,
            3f, 3f, 3f, 3f, 3f, 3f, 3f, 3f,
            -3f, -3f, -3f, -3f, -3f, -3f, -3f, -3f,
            -16.5f, -16.5f, -16.5f, -16.5f, -33f, -33f
        };
        private float accumulator;
        private int frameIndex = FrameDisplacements.Length;

        public float PeakHeight
        {
            get
            {
                float peak = 0f;
                float height = 0f;
                for (int index = 0; index < FrameDisplacements.Length; index++)
                {
                    height += FrameDisplacements[index];
                    peak = Mathf.Max(peak, height);
                }

                return peak;
            }
        }

        public float AirtimeSeconds => FrameDisplacements.Length * FrameDuration;

        public float Height { get; private set; }
        public bool IsGrounded => frameIndex >= FrameDisplacements.Length;

        public float Step(float deltaTime, bool jumpPressed)
        {
            if (jumpPressed && IsGrounded)
            {
                frameIndex = 0;
                accumulator = 0f;
            }

            if (deltaTime <= 0f)
            {
                return Height;
            }

            accumulator += deltaTime;
            while (accumulator >= FrameDuration && !IsGrounded)
            {
                accumulator -= FrameDuration;
                Height += FrameDisplacements[frameIndex++];
                if (IsGrounded) Height = 0f;
            }

            return Height;
        }

        public void Reset()
        {
            Height = 0f;
            accumulator = 0f;
            frameIndex = FrameDisplacements.Length;
        }
    }
}
