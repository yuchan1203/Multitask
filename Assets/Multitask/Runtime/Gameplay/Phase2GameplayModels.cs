using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class BalanceMotionModel
    {
        private const float RotationDegreesPerSecond = 90f;
        private const float RollUnitsPerSecond = 30f;
        private const float GravityUnitsPerSecondSquared = 420f;
        private const float BarHalfWidth = 150f;

        public float Angle { get; private set; }
        public Vector2 BallPosition { get; private set; }

        public bool Step(float deltaTime, float input, Rect bounds)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            Angle += Mathf.Clamp(input, -1f, 1f) * RotationDegreesPerSecond * deltaTime;
            float slope = Mathf.Sin(Angle * Mathf.Deg2Rad);
            BallPosition += Vector2.right * (slope * RollUnitsPerSecond * deltaTime);

            float supportY = 32f + Mathf.Tan(Angle * Mathf.Deg2Rad) * BallPosition.x;
            bool overBar = Mathf.Abs(BallPosition.x) <= BarHalfWidth;
            if (overBar && BallPosition.y <= supportY)
            {
                BallPosition = new Vector2(BallPosition.x, supportY);
            }
            else
            {
                BallPosition += Vector2.down * (GravityUnitsPerSecondSquared * deltaTime * deltaTime);
            }

            return BallPosition.x < bounds.xMin - 24f || BallPosition.x > bounds.xMax + 24f ||
                BallPosition.y < bounds.yMin - 24f || BallPosition.y > bounds.yMax + 24f;
        }

        public void Reset()
        {
            Angle = 0f;
            BallPosition = new Vector2(0f, 32f);
        }
    }

    public sealed class TwoAxisMovementModel
    {
        public Vector2 Step(Vector2 position, Vector2 input, float deltaTime, Rect bounds, Vector2 halfSize)
        {
            // Scratch moves this game by eight units every 1/30-second frame.
            position += Vector2.ClampMagnitude(input, 1f) * (240f * Mathf.Max(0f, deltaTime));
            position.x = Mathf.Clamp(position.x, bounds.xMin + halfSize.x, bounds.xMax - halfSize.x);
            position.y = Mathf.Clamp(position.y, bounds.yMin + halfSize.y, bounds.yMax - halfSize.y);
            return position;
        }

        public void Reset() { }
    }
}
