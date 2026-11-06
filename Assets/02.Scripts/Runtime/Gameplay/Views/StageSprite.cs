using System.Collections.Generic;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// A sprite on a world stage that is placed and sized in reference UI pixels (1 world unit = 100 pixels), the
    /// numbers the minigame tuning is written in. The prefab keeps a real <see cref="SpriteRenderer"/> with a real
    /// sprite; this component only maps pixel position, size, rotation and a flip/scale multiplier onto its transform.
    /// Collision is the same forgiving box test the UI versions used (<see cref="Overlaps"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class StageSprite : MonoBehaviour
    {
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;

        [Tooltip("그림이 차지하는 크기(참조 픽셀). 판정에도 쓰인다. 그림은 이 안에 비율을 지켜 맞춘다.")]
        [SerializeField] private Vector2 sizePx = new(48f, 48f);
        [Tooltip("켜면 그림 비율을 무시하고 크기를 꽉 채운다(단색 상자, 게이지 막대).")]
        [SerializeField] private bool stretch;

        private SpriteRenderer spriteRenderer;
        private Vector2 scale = Vector2.one;

        public SpriteRenderer Renderer => spriteRenderer != null ? spriteRenderer : spriteRenderer = GetComponent<SpriteRenderer>();

        /// <summary>Logical size in pixels; collision uses it times <see cref="Scale"/>.</summary>
        public Vector2 SizePx
        {
            get => sizePx;
            set
            {
                sizePx = value;
                Refit();
            }
        }

        /// <summary>Extra multiplier on the size, like a UI localScale: pulses, bigger hazards, a negative x to face left.</summary>
        public Vector2 Scale
        {
            get => scale;
            set
            {
                scale = value;
                Refit();
            }
        }

        public bool Stretch
        {
            get => stretch;
            set
            {
                stretch = value;
                Refit();
            }
        }

        /// <summary>Centre position in pixels, relative to the stage root.</summary>
        public Vector2 Position
        {
            get => (Vector2)transform.localPosition / Px;
            set => transform.localPosition = new Vector3(value.x * Px, value.y * Px, transform.localPosition.z);
        }

        public float RotationZ
        {
            get => transform.localEulerAngles.z;
            set => transform.localEulerAngles = new Vector3(0f, 0f, value);
        }

        public Color Color
        {
            get => Renderer.color;
            set => Renderer.color = value;
        }

        /// <summary>True when the sprite is real art (not the plain-box stand-in).</summary>
        public bool HasArt => Renderer.sprite != null && !stretch;

        /// <summary>The real art, or null when this is only a plain box.</summary>
        public Sprite Art => HasArt ? Renderer.sprite : null;

        /// <summary>
        /// Shows <paramref name="sprite"/> in the colour white, or, without one, a plain box in <paramref name="fallback"/>.
        /// </summary>
        public void SetArt(Sprite sprite, Color fallback)
        {
            if (sprite != null)
            {
                stretch = false;
                Renderer.sprite = sprite;
                Renderer.color = Color.white;
            }
            else
            {
                stretch = true;
                Renderer.sprite = Multitask.UI.UiFactory.GetUiWhiteSprite();
                Renderer.color = fallback;
            }

            Refit();
        }

        /// <summary>Applies size, flip and sprite shape to the transform scale. Call after changing the sprite by hand.</summary>
        public void Refit()
        {
            Vector2 world = sizePx * Px;
            Sprite sprite = Renderer.sprite;
            Vector2 fitted = world;
            if (sprite != null && !stretch)
            {
                Vector2 native = sprite.rect.size / sprite.pixelsPerUnit;
                float uniform = Mathf.Min(world.x / native.x, world.y / native.y);
                fitted = new Vector2(uniform, uniform);
            }
            else if (sprite != null)
            {
                // A stretched box: the sprite's own size is what a scale of one covers.
                Vector2 native = sprite.rect.size / sprite.pixelsPerUnit;
                fitted = new Vector2(world.x / native.x, world.y / native.y);
            }

            transform.localScale = new Vector3(fitted.x * scale.x, fitted.y * scale.y, 1f);
        }

        /// <summary>Creates a sprite object (a box when there is no sprite) under <paramref name="parent"/>.</summary>
        public static StageSprite Create(string name, Transform parent, Sprite sprite, Vector2 sizePx, int sortingOrder, Color fallback)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(StageSprite));
            go.transform.SetParent(parent, false);
            var result = go.GetComponent<StageSprite>();
            result.Renderer.sortingOrder = sortingOrder;
            result.sizePx = sizePx;
            result.SetArt(sprite, fallback);
            return result;
        }

        /// <summary>The forgiving box test: centres closer than half the summed sizes (times <paramref name="forgiveness"/>) on both axes.</summary>
        public static bool Overlaps(StageSprite first, StageSprite second, float forgiveness = 0.82f)
        {
            Vector2 delta = first.Position - second.Position;
            Vector2 firstSize = Vector2.Scale(first.sizePx, new Vector2(Mathf.Abs(first.scale.x), Mathf.Abs(first.scale.y)));
            Vector2 secondSize = Vector2.Scale(second.sizePx, new Vector2(Mathf.Abs(second.scale.x), Mathf.Abs(second.scale.y)));
            Vector2 threshold = (firstSize + secondSize) * 0.5f * forgiveness;
            return Mathf.Abs(delta.x) < threshold.x && Mathf.Abs(delta.y) < threshold.y;
        }
    }

    /// <summary>One falling, flying or sliding object as a bot or test sees it, in stage pixels.</summary>
    public readonly struct StageObjectSnapshot
    {
        public readonly Vector2 Position;
        public readonly Vector2 Velocity;

        public StageObjectSnapshot(Vector2 position, Vector2 velocity)
        {
            Position = position;
            Velocity = velocity;
        }
    }

    /// <summary>Reuses cloned copies of one template sprite object so spawning does not allocate every time.</summary>
    public sealed class StageSpritePool
    {
        private readonly StageSprite template;
        private readonly Transform parent;
        private readonly Stack<StageSprite> idle = new();

        public StageSpritePool(StageSprite template, Transform parent)
        {
            this.template = template;
            this.parent = parent;
        }

        /// <summary>A fresh copy with the template's picture, size and colour, unrotated and unscaled.</summary>
        public StageSprite Rent()
        {
            StageSprite item;
            if (idle.Count > 0)
            {
                item = idle.Pop();
            }
            else
            {
                GameObject instance = Object.Instantiate(template.gameObject, parent);
                instance.name = template.name;
                item = instance.GetComponent<StageSprite>();
            }

            item.gameObject.SetActive(true);
            item.transform.localRotation = Quaternion.identity;
            item.Renderer.sprite = template.Renderer.sprite;
            item.Renderer.color = template.Renderer.color;
            item.Stretch = template.Stretch;
            item.SizePx = template.SizePx;
            item.Scale = Vector2.one;
            return item;
        }

        public void Return(StageSprite item)
        {
            if (item == null)
            {
                return;
            }

            item.gameObject.SetActive(false);
            idle.Push(item);
        }

        public void Clear()
        {
            idle.Clear();
        }
    }
}
