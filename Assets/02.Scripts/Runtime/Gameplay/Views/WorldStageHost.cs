using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Shows a world-space stage inside a UI play area. A camera renders the stage into a RenderTexture and a RawImage
    /// fills the play area with it, so the stage is clipped to the area by construction and the UI layout (slot frame,
    /// HUD, hit flash, pause card) is untouched. The stage lives far from the origin, one spot per live stage, so the
    /// four slots never see each other. Destroying the play area's children destroys the stage with them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldStageHost : MonoBehaviour
    {
        /// <summary>World units are 1/100 of a reference UI pixel, matching sprites imported at 100 pixels per unit.</summary>
        public const float PixelsPerUnit = 100f;

        private const float SlotSpacing = 60f;
        private const float OriginX = 400f;
        private const float OriginY = 400f;
        private static readonly HashSet<int> UsedSlots = new();

        private RectTransform area;
        private RawImage image;
        private Camera stageCamera;
        private RenderTexture texture;
        private Vector2Int textureSize;
        private Color background;
        private int slot = -1;

        public Transform Root { get; private set; }
        /// <summary>The UI play area the stage is shown in; screen-space labels (score, pop-ups) can be children of it.</summary>
        public RectTransform Area => area;
        public Camera StageCamera => stageCamera;

        /// <summary>Play-area rectangle in reference pixels, centred on the stage origin (y up).</summary>
        public Rect BoundsPx
        {
            get
            {
                Vector2 size = area != null ? area.rect.size : Vector2.zero;
                return new Rect(-size.x * 0.5f, -size.y * 0.5f, size.x, size.y);
            }
        }

        public static WorldStageHost Create(RectTransform playArea, Color background)
        {
            var go = new GameObject("WorldStage", typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)go.transform;
            rect.SetParent(playArea, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            var host = go.AddComponent<WorldStageHost>();
            host.Initialize(playArea, background);
            return host;
        }

        /// <summary>
        /// The material the slot shows the stage texture with; null is the plain UI material. A stage with large
        /// half-transparent overlays passes an opaque one so the slot colour does not shine through.
        /// </summary>
        public void SetDisplayMaterial(Material material)
        {
            if (image != null)
            {
                image.material = material;
            }
        }

        /// <summary>Hands the stage camera to the host; it renders into the host's texture from now on.</summary>
        public void AttachCamera(Camera camera)
        {
            stageCamera = camera;
            stageCamera.orthographic = true;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = background;
            stageCamera.allowMSAA = false;
            stageCamera.allowHDR = false;
            // Off until it has a texture to draw into; a camera without a target would draw to the screen.
            stageCamera.enabled = false;
            Refresh();
        }

        private void Initialize(RectTransform playArea, Color background)
        {
            area = playArea;
            this.background = background;
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            slot = 0;
            while (UsedSlots.Contains(slot))
            {
                slot++;
            }

            UsedSlots.Add(slot);
            var root = new GameObject($"Stage{slot}");
            root.transform.position = new Vector3(OriginX + slot * SlotSpacing, OriginY, 0f);
            Root = root.transform;
        }

        private void OnEnable()
        {
            Refresh();
            if (stageCamera != null)
            {
                stageCamera.enabled = texture != null;
            }
        }

        private void OnDisable()
        {
            // A hidden screen must not keep rendering its stage.
            if (stageCamera != null)
            {
                stageCamera.enabled = false;
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Resizes the render texture and camera to the play area (window or resolution changes).</summary>
        public void Refresh()
        {
            if (area == null || stageCamera == null)
            {
                return;
            }

            Rect rect = area.rect;
            Vector3 scale = area.lossyScale;
            int width = Mathf.Max(16, Mathf.RoundToInt(rect.width * Mathf.Abs(scale.x)));
            int height = Mathf.Max(16, Mathf.RoundToInt(rect.height * Mathf.Abs(scale.y)));
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            if (texture == null || textureSize.x != width || textureSize.y != height)
            {
                ReleaseTexture();
                texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    name = $"Stage{slot}Texture",
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false
                };
                texture.Create();
                textureSize = new Vector2Int(width, height);
                stageCamera.targetTexture = texture;
                image.texture = texture;
            }

            if (isActiveAndEnabled)
            {
                stageCamera.enabled = true;
            }

            stageCamera.orthographicSize = rect.height * 0.5f / PixelsPerUnit;
        }

        private void ReleaseTexture()
        {
            if (stageCamera != null && stageCamera.targetTexture == texture)
            {
                // A camera without a target would draw to the screen until the stage is actually destroyed.
                stageCamera.enabled = false;
                stageCamera.targetTexture = null;
            }

            if (texture != null)
            {
                texture.Release();
                DestroyStageObject(texture);
                texture = null;
            }
        }

        private void OnDestroy()
        {
            Release();
        }

        /// <summary>Frees the texture, the stage and its spot. Runs on destroy; safe to call twice.</summary>
        public void Release()
        {
            ReleaseTexture();
            if (Root != null)
            {
                DestroyStageObject(Root.gameObject);
            }

            if (slot >= 0)
            {
                UsedSlots.Remove(slot);
                slot = -1;
            }
        }

        private static void DestroyStageObject(Object target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
