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

    /// <summary>
    /// A jump under real gravity: 9.81 m/s² pulls the runner down. At full power the take-off speed makes the runner hang
    /// in the air for 1.2 s, and the stage is drawn at 88.3453 px per metre, so the peak is 156 px, the same as the old
    /// frame-by-frame table. <paramref name="power"/> scales the take-off speed (0.75 = a quarter slower, so a lower and
    /// shorter jump under the same gravity) and <paramref name="pixelScale"/> zooms the picture (bigger sprites jump
    /// proportionally higher).
    /// </summary>
    public sealed class JumpMotionModel
    {
        public const float GravityMetersPerSecondSquared = 9.81f;
        public const float PixelsPerMeter = 88.3453f;
        private const float FullPowerHangSeconds = 1.2f;
        private const float LandingEpsilon = 1e-4f;

        private readonly float takeoffMetersPerSecond;
        private readonly float pixelsPerMeter;
        private float elapsed;
        private bool airborne;

        public JumpMotionModel(float power = 1f, float pixelScale = 1f)
        {
            takeoffMetersPerSecond = GravityMetersPerSecondSquared * FullPowerHangSeconds * 0.5f * Mathf.Max(0.05f, power);
            pixelsPerMeter = PixelsPerMeter * Mathf.Max(0.05f, pixelScale);
        }

        public float PeakHeight => takeoffMetersPerSecond * takeoffMetersPerSecond / (2f * GravityMetersPerSecondSquared) * pixelsPerMeter;

        public float AirtimeSeconds => 2f * takeoffMetersPerSecond / GravityMetersPerSecondSquared;

        public float Height { get; private set; }
        public bool IsGrounded => !airborne;

        public float Step(float deltaTime, bool jumpPressed)
        {
            if (jumpPressed && IsGrounded)
            {
                airborne = true;
                elapsed = 0f;
            }

            if (deltaTime <= 0f || !airborne)
            {
                return Height;
            }

            elapsed += deltaTime;
            if (elapsed >= AirtimeSeconds - LandingEpsilon)
            {
                Reset();
                return Height;
            }

            float meters = takeoffMetersPerSecond * elapsed - 0.5f * GravityMetersPerSecondSquared * elapsed * elapsed;
            Height = Mathf.Max(0f, meters * pixelsPerMeter);
            return Height;
        }

        public void Reset()
        {
            Height = 0f;
            elapsed = 0f;
            airborne = false;
        }
    }
}
