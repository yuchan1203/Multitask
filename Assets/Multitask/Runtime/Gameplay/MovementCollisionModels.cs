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
        public const float Gravity = -720f;
        public const float FlapVelocity = 315f;
        public const float MaximumFallVelocity = -430f;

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

            Velocity = Mathf.Max(MaximumFallVelocity, Velocity + Gravity * deltaTime);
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
        public const float Gravity = -1100f;
        public const float JumpVelocity = 460f;

        public float Height { get; private set; }
        public float Velocity { get; private set; }
        public bool IsGrounded => Height <= 0.001f;

        public float Step(float deltaTime, bool jumpPressed)
        {
            if (jumpPressed && IsGrounded)
            {
                Velocity = JumpVelocity;
            }

            if (deltaTime <= 0f)
            {
                return Height;
            }

            Velocity += Gravity * deltaTime;
            Height += Velocity * deltaTime;
            if (Height <= 0f)
            {
                Height = 0f;
                Velocity = 0f;
            }

            return Height;
        }

        public void Reset()
        {
            Height = 0f;
            Velocity = 0f;
        }
    }

    internal static class UiCollision
    {
        public static bool Overlaps(RectTransform first, RectTransform second, float forgiveness = 0.82f)
        {
            Vector2 delta = first.anchoredPosition - second.anchoredPosition;
            Vector2 firstSize = Vector2.Scale(first.rect.size, new Vector2(Mathf.Abs(first.localScale.x), Mathf.Abs(first.localScale.y)));
            Vector2 secondSize = Vector2.Scale(second.rect.size, new Vector2(Mathf.Abs(second.localScale.x), Mathf.Abs(second.localScale.y)));
            Vector2 threshold = (firstSize + secondSize) * 0.5f * forgiveness;
            return Mathf.Abs(delta.x) < threshold.x && Mathf.Abs(delta.y) < threshold.y;
        }
    }
}
