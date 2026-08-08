using UnityEngine;

namespace Multitask.Compatibility
{
    public sealed class ScratchCoordinateAdapter
    {
        public const float StageWidth = 480f;
        public const float StageHeight = 360f;

        public ScratchCoordinateAdapter(float unitsPerPixel = 0.01f)
        {
            UnitsPerPixel = Mathf.Max(0.0001f, unitsPerPixel);
        }

        public float UnitsPerPixel { get; }

        public Vector2 ToWorld(Vector2 scratchPosition, Vector2 worldOrigin = default)
        {
            return worldOrigin + scratchPosition * UnitsPerPixel;
        }

        public Vector2 ToViewport(Vector2 scratchPosition)
        {
            return new Vector2(
                (scratchPosition.x + StageWidth * 0.5f) / StageWidth,
                (scratchPosition.y + StageHeight * 0.5f) / StageHeight);
        }

        public Vector2 CostumePivot(float width, float height, float rotationCenterX, float rotationCenterY)
        {
            if (width <= 0f || height <= 0f)
            {
                return new Vector2(0.5f, 0.5f);
            }

            return new Vector2(
                Mathf.Clamp01(rotationCenterX / width),
                Mathf.Clamp01(1f - rotationCenterY / height));
        }
    }
}
