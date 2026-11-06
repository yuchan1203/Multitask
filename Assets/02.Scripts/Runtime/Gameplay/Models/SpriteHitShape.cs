using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Hit shape of a UI image: the sprite's own outline (its physics shape) fitted to the image's rectangle, shrunk a
    /// little so a graze is a miss. Overlap is asked pair by pair, so slots never see each other. Without a sprite
    /// outline it falls back to a box the size of the rectangle.
    /// </summary>
    public static class SpriteHitShape
    {
        private static readonly List<Vector2> PathBuffer = new();

        /// <summary>Builds or refreshes the trigger collider on the image's object. Call again after the size or sprite changes.</summary>
        public static Collider2D Fit(Image image, float shrink = 0.85f)
        {
            RectTransform rect = image.rectTransform;
            Vector2 size = rect.rect.size;
            Vector2 center = rect.rect.center;
            Sprite sprite = image.sprite;
            if (sprite != null && sprite.GetPhysicsShapeCount() > 0 && size.x > 0f && size.y > 0f)
            {
                return FitPolygon(image, rect, sprite, size, center, shrink);
            }

            var polygon = image.GetComponent<PolygonCollider2D>();
            if (polygon != null)
            {
                polygon.enabled = false;
            }

            var box = image.GetComponent<BoxCollider2D>();
            if (box == null)
            {
                box = image.gameObject.AddComponent<BoxCollider2D>();
            }

            box.enabled = true;
            box.isTrigger = true;
            box.size = size * shrink;
            box.offset = center;
            return box;
        }

        private static Collider2D FitPolygon(Image image, RectTransform rect, Sprite sprite, Vector2 size, Vector2 center, float shrink)
        {
            var box = image.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.enabled = false;
            }

            var polygon = image.GetComponent<PolygonCollider2D>();
            if (polygon == null)
            {
                polygon = image.gameObject.AddComponent<PolygonCollider2D>();
            }

            polygon.enabled = true;
            polygon.isTrigger = true;

            float pixelsPerUnit = sprite.pixelsPerUnit;
            Vector2 spriteUnits = sprite.rect.size / pixelsPerUnit;
            // Physics shape points are relative to the sprite pivot; move them to the sprite's centre first.
            Vector2 centreFromPivot = (sprite.rect.size * 0.5f - sprite.pivot) / pixelsPerUnit;
            Vector2 scale = new(size.x / spriteUnits.x, size.y / spriteUnits.y);
            if (image.preserveAspect)
            {
                float uniform = Mathf.Min(scale.x, scale.y);
                scale = new Vector2(uniform, uniform);
            }

            int shapeCount = sprite.GetPhysicsShapeCount();
            polygon.pathCount = shapeCount;
            Vector2 anchor = center;
            for (int shape = 0; shape < shapeCount; shape++)
            {
                PathBuffer.Clear();
                sprite.GetPhysicsShape(shape, PathBuffer);
                for (int index = 0; index < PathBuffer.Count; index++)
                {
                    Vector2 fromCentre = PathBuffer[index] - centreFromPivot;
                    Vector2 point = new(fromCentre.x * scale.x, fromCentre.y * scale.y);
                    PathBuffer[index] = anchor + point * shrink;
                }

                polygon.SetPath(shape, PathBuffer);
            }

            return polygon;
        }

        /// <summary>
        /// Builds the trigger collider of a world sprite from its outline (or a one-unit box without a sprite, to be
        /// scaled with the transform), shrunk about its centre. Meant for prefab authoring; edit the result freely.
        /// </summary>
        public static Collider2D FitSprite(SpriteRenderer renderer, float shrink = 0.85f)
        {
            Sprite sprite = renderer.sprite;
            if (sprite != null && sprite.GetPhysicsShapeCount() > 0)
            {
                var polygon = renderer.GetComponent<PolygonCollider2D>();
                if (polygon == null)
                {
                    polygon = renderer.gameObject.AddComponent<PolygonCollider2D>();
                }

                polygon.isTrigger = true;
                int shapeCount = sprite.GetPhysicsShapeCount();
                var paths = new List<List<Vector2>>();
                Vector2 min = new(float.MaxValue, float.MaxValue);
                Vector2 max = new(float.MinValue, float.MinValue);
                for (int shape = 0; shape < shapeCount; shape++)
                {
                    var points = new List<Vector2>();
                    sprite.GetPhysicsShape(shape, points);
                    foreach (Vector2 point in points)
                    {
                        min = Vector2.Min(min, point);
                        max = Vector2.Max(max, point);
                    }

                    paths.Add(points);
                }

                Vector2 centre = (min + max) * 0.5f;
                polygon.pathCount = paths.Count;
                for (int shape = 0; shape < paths.Count; shape++)
                {
                    List<Vector2> points = paths[shape];
                    for (int index = 0; index < points.Count; index++)
                    {
                        points[index] = centre + (points[index] - centre) * shrink;
                    }

                    polygon.SetPath(shape, points);
                }

                return polygon;
            }

            var box = renderer.GetComponent<BoxCollider2D>();
            if (box == null)
            {
                box = renderer.gameObject.AddComponent<BoxCollider2D>();
            }

            box.isTrigger = true;
            box.size = Vector2.one * shrink;
            box.offset = Vector2.zero;
            return box;
        }

        /// <summary>True when the two shapes overlap right now. Missing or disabled colliders never overlap.</summary>
        public static bool Overlaps(Collider2D first, Collider2D second)
        {
            if (first == null || second == null || !first.enabled || !second.enabled)
            {
                return false;
            }

            Physics2D.SyncTransforms();
            return first.Distance(second).isOverlapped;
        }
    }
}
