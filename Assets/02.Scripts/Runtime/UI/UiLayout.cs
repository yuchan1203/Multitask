using Multitask.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Root component of the UI prefab (Assets/03.Prefabs/UI/GameUI.prefab). It keeps references to every element
    /// the game code drives, so screens can be rearranged, recoloured or restyled in the prefab editor.
    /// Keep the referenced objects (rename or move them freely); delete one and the matching feature stops working.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiLayout : MonoBehaviour
    {
        public const string RootName = "MultitaskRuntimeUI";

        [SerializeField] private UiView view = new();

        public UiView View => view;

        public void Capture(UiView source)
        {
            view = source;
        }

        /// <summary>Restores the runtime-only pieces a prefab cannot store and applies the platform layout.</summary>
        public UiView Bind()
        {
            view.Root = gameObject;
            view.HealthBar = MaskedFillBar.AttachHorizontal(view.HealthBarMask, view.HealthFill);
            view.PracticeHealthBar = MaskedFillBar.AttachHorizontal(view.PracticeHealthBarMask, view.PracticeHealthFill);
            UiFactory.ApplyPlatformLayout(view, GameSettingsService.ScreenControlsSupported);
            return view;
        }

        /// <summary>Hides the window/resolution row and closes the gap where it is unsupported (web). Runs once.</summary>
        public static void ApplyPlatformLayout(UiView target, bool screenControlsSupported)
        {
            UiFactory.ApplyPlatformLayout(target, screenControlsSupported);
        }

        /// <summary>
        /// Builds the code-defined UI under <paramref name="owner"/> with a <see cref="UiLayout"/> on its root and
        /// clears references to runtime-generated sprites, textures and materials, ready to be saved as a prefab.
        /// </summary>
        public static UiLayout BuildForPrefab(Transform owner, string introSubtitle = "ORIGINAL PRESERVATION PORT")
        {
            UiView built = UiFactory.Create(owner, introSubtitle, randomizedSession: true);
            UiLayout layout = built.Root.AddComponent<UiLayout>();
            layout.Capture(built);
            foreach (Image image in built.Root.GetComponentsInChildren<Image>(true))
            {
                // Runtime white sprites draw exactly like "no sprite"; the rounded-corner material is rebuilt on enable.
                if (image.sprite != null && image.sprite.name.Length == 0) image.sprite = null;
                if (image.material != null && image.material != image.defaultMaterial) image.material = null;
            }

            foreach (RawImage rawImage in built.Root.GetComponentsInChildren<RawImage>(true))
            {
                // The repeat-wrapped stripe texture is recreated by MenuZigzagMotion.Awake.
                if (rawImage.GetComponent<MenuZigzagMotion>() != null)
                {
                    rawImage.texture = null;
                    rawImage.color = Color.white;
                }
            }

            return layout;
        }
    }
}
