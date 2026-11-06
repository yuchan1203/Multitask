using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Scratch-like seesaw: left input lowers the left side (clockwise / negative Z),
    /// right input lowers the right side. Ball rides the bar with gravity when unsupported.
    /// </summary>
    public sealed class BalanceMotionModel
    {
        // Pedal snaps harder than Scratch 3°/frame so players must counter continuously.
        private const float RotationDegreesPerSecond = 165f;
        private const float IdleDriftDegreesPerSecond = 36f;
        // Steep downhill accel — main difficulty lever (was too gentle at ~95).
        private const float RollUnitsPerSecond = 220f;
        private const float RollAccelFactor = 2.4f;
        private const float GravityUnitsPerSecondSquared = 1200f;
        public const float BarHalfLength = 150f;
        public const float BallSurfaceOffset = 30f;
        private const float MaxTiltDegrees = 78f;
        private const float AirborneDriftFactor = 0.55f;

        private float alongBar;
        private float verticalVelocity;
        private bool onBar = true;
        private float lastInputDirection;
        private bool needsRandomDriftWhenIdle;

        /// <summary>
        /// How much the bar and ball move, as a multiple of the original tuning (1 = original). It scales how fast the bar
        /// tilts and drifts and how fast the ball rolls, so a smaller value is an easier game.
        /// </summary>
        public float MotionScale { get; set; } = 1f;

        /// <summary>False while the ball is waiting to appear: the bar still tilts but there is no ball to roll or fall.</summary>
        public bool BallActive { get; set; } = true;

        public float Angle { get; private set; }
        public Vector2 BallPosition { get; private set; }
        public bool IsOnBar => onBar;
        public float AlongBar => alongBar;

        public bool Step(float deltaTime, float input, Rect bounds)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            // input +1 = left key (left side down / CCW), -1 = right key (right side down / CW).
            float activeInput = Mathf.Clamp(input, -1f, 1f);
            if (Mathf.Abs(activeInput) > 0.01f)
            {
                lastInputDirection = activeInput;
                needsRandomDriftWhenIdle = false;
                Angle = Mathf.Clamp(
                    Angle + activeInput * RotationDegreesPerSecond * MotionScale * deltaTime,
                    -MaxTiltDegrees,
                    MaxTiltDegrees);
            }
            else
            {
                if (needsRandomDriftWhenIdle)
                {
                    AssignRandomIdleDriftWhenNoInput();
                    needsRandomDriftWhenIdle = false;
                }
                else if (Mathf.Abs(lastInputDirection) > 0.01f)
                {
                    Angle = Mathf.Clamp(
                        Angle + lastInputDirection * IdleDriftDegreesPerSecond * MotionScale * deltaTime,
                        -MaxTiltDegrees,
                        MaxTiltDegrees);
                }
            }

            float radians = Angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            if (!BallActive)
            {
                BallPosition = SurfacePoint(0f, cos, sin);
                return false;
            }

            if (onBar)
            {
                // Downhill: left-down (sin>0) rolls toward -along (left); right-down rolls +along.
                // Extra |sin| factor makes steep tilts punish instantly.
                float roll = sin * RollUnitsPerSecond * (1f + Mathf.Abs(sin) * RollAccelFactor) * MotionScale;
                alongBar -= roll * deltaTime;
                verticalVelocity = 0f;

                if (Mathf.Abs(alongBar) > BarHalfLength)
                {
                    alongBar = Mathf.Sign(alongBar) * BarHalfLength;
                    onBar = false;
                    BallPosition = SurfacePoint(alongBar, cos, sin);
                    BallPosition += new Vector2(Mathf.Sign(alongBar) * cos, Mathf.Sign(alongBar) * sin) * 10f;
                    verticalVelocity = -120f;
                    needsRandomDriftWhenIdle = true;
                    if (Mathf.Abs(activeInput) < 0.01f)
                    {
                        AssignRandomIdleDriftWhenNoInput();
                        needsRandomDriftWhenIdle = false;
                    }
                }
                else
                {
                    BallPosition = SurfacePoint(alongBar, cos, sin);
                }
            }
            else
            {
                verticalVelocity -= GravityUnitsPerSecondSquared * deltaTime;
                BallPosition += new Vector2(cos, sin) * (-sin * RollUnitsPerSecond * AirborneDriftFactor * MotionScale * deltaTime);
                BallPosition += new Vector2(0f, verticalVelocity * deltaTime);

                if (TryLand(cos, sin))
                {
                    onBar = true;
                    verticalVelocity = 0f;
                    BallPosition = SurfacePoint(alongBar, cos, sin);
                }
            }

            return BallPosition.x < bounds.xMin - 28f || BallPosition.x > bounds.xMax + 28f ||
                   BallPosition.y < bounds.yMin - 28f || BallPosition.y > bounds.yMax + 28f;
        }

        /// <summary>Puts a fresh ball in the air at a position (bar space) with no speed; it drops onto the bar.</summary>
        public void SpawnAbove(Vector2 position)
        {
            BallActive = true;
            onBar = false;
            alongBar = 0f;
            verticalVelocity = 0f;
            needsRandomDriftWhenIdle = false;
            BallPosition = position;
        }

        public void Reset()
        {
            Angle = 0f;
            alongBar = 0f;
            verticalVelocity = 0f;
            onBar = true;
            lastInputDirection = 0f;
            needsRandomDriftWhenIdle = false;
            BallPosition = SurfacePoint(0f, 1f, 0f);
        }

        /// <summary>
        /// When the stage starts flat with no prior input, pick a random idle drift direction.
        /// </summary>
        public void AssignRandomIdleDriftIfFlat()
        {
            if (Mathf.Abs(Angle) < 0.01f)
            {
                AssignRandomIdleDriftWhenNoInput();
            }
        }

        public void AssignRandomIdleDriftWhenNoInput()
        {
            lastInputDirection = Random.value < 0.5f ? 1f : -1f;
        }

        private bool TryLand(float cos, float sin)
        {
            // Project ball onto bar axis; land if near the top surface and within length.
            float s = BallPosition.x * cos + BallPosition.y * sin;
            if (Mathf.Abs(s) > BarHalfLength)
            {
                return false;
            }

            Vector2 onSurface = SurfacePoint(s, cos, sin);
            Vector2 normal = new(-sin, cos);
            float heightAbove = Vector2.Dot(BallPosition - onSurface, normal);
            if (heightAbove > 6f || heightAbove < -8f)
            {
                return false;
            }

            if (verticalVelocity > 20f)
            {
                return false;
            }

            // Near the tips, require a clean settle — no easy mid-air saves.
            if (Mathf.Abs(s) > BarHalfLength * 0.82f && verticalVelocity < -80f)
            {
                return false;
            }

            alongBar = s;
            return true;
        }

        private static Vector2 SurfacePoint(float s, float cos, float sin)
        {
            // Bar local +X maps to (cos,sin) after Z rotation; upward normal is (-sin, cos).
            return new Vector2(s * cos, s * sin) + new Vector2(-sin, cos) * BallSurfaceOffset;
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
