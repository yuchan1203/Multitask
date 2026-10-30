using Multitask.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>Which content scene a UI half belongs to.</summary>
    public enum UiHalf
    {
        Title,
        Guide,
        Setting,
        Game
    }

    /// <summary>
    /// Root component of the UI prefabs in Assets/03.Prefabs/UI (TitleUI, GuideUI, SettingUI, GameUI), one per content scene.
    /// It keeps references to every element the game code drives, so screens can be rearranged, recoloured or restyled
    /// in the prefab editor.
    /// Keep the referenced objects (rename or move them freely); delete one and the matching feature stops working.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiLayout : MonoBehaviour
    {
        [SerializeField] private UiHalf half;
        [SerializeField] private UiView view = new();

        public UiView View => view;
        public UiHalf Half => half;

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

        /// <summary>Adds the intro video layer and skip hint to a Title half that predates them. Returns true if it changed.</summary>
        public static bool EnsureIntroVideo(UiView target)
        {
            if (target?.IntroScreen == null || (target.IntroVideoImage != null && target.IntroSkipHint != null))
            {
                return false;
            }

            UiFactory.BuildIntroVideo(target);
            return true;
        }

        /// <summary>Name of the canvas (and prefab) for a scene half, e.g. "TitleUI".</summary>
        public static string CanvasName(UiHalf target) => UiFactory.CanvasName(target);

        /// <summary>Hides the window/resolution row and closes the gap where it is unsupported (web). Runs once.</summary>
        public static void ApplyPlatformLayout(UiView target, bool screenControlsSupported)
        {
            UiFactory.ApplyPlatformLayout(target, screenControlsSupported);
        }

        /// <summary>
        /// Builds the code-defined UI under <paramref name="owner"/> with a <see cref="UiLayout"/> on its root and
        /// clears references to runtime-generated sprites, textures and materials, ready to be saved as a prefab.
        /// </summary>
        public static UiLayout BuildForPrefab(Transform owner, UiHalf half, string introSubtitle = "ORIGINAL PRESERVATION PORT")
        {
            UiView built = UiFactory.CreateHalf(owner, half, introSubtitle, randomizedSession: true);
            UiLayout layout = built.Root.AddComponent<UiLayout>();
            layout.half = half;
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
