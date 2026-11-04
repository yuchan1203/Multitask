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

        /// <summary>
        /// Removes the pre-video logo screen (MULTI / TASK logo, subtitle, start button, zigzag stripes) from a Title
        /// half and turns the intro screen black, keeping the video layer and skip hint. Returns true if it changed.
        /// </summary>
        public static bool RemoveLegacyIntroLogo(UiView target)
        {
            if (target?.IntroScreen == null)
            {
                return false;
            }

            bool changed = false;
            Transform screen = target.IntroScreen.transform;
            for (int index = screen.childCount - 1; index >= 0; index--)
            {
                GameObject child = screen.GetChild(index).gameObject;
                if (child.name is "LogoMulti" or "LogoTask" or "Subtitle" or "IntroContinue" or "MenuZigzag")
                {
                    Object.DestroyImmediate(child);
                    changed = true;
                }
            }

            if (screen.TryGetComponent(out Image background) && background.color != Color.black)
            {
                background.color = Color.black;
                changed = true;
            }

            return changed;
        }

        /// <summary>Colour of a main menu cell from the exported layout (0 top left, 1 top right, 2 bottom left, 3 bottom right).</summary>
        public static Color MainMenuCellColor(int quadrant)
        {
            ColorUtility.TryParseHtmlString(UiFactory.LoadMainMenuLayout().colors[quadrant], out Color color);
            return color;
        }

        /// <summary>Number of label images in the exported main menu layout (PLAY, GUIDE, SETTING).</summary>
        public static int MainMenuLabelCount => UiFactory.LoadMainMenuLayout().labels?.Length ?? 0;

        /// <summary>
        /// Swaps the contents of the main menu screen for the quadrant menu (the screen object itself stays, so its
        /// place among the Title screens is kept). Returns false when the half has no main menu.
        /// </summary>
        public static bool RebuildMainMenu(UiView target)
        {
            if (target?.MainMenuScreen == null)
            {
                return false;
            }

            Transform screen = target.MainMenuScreen.transform;
            for (int index = screen.childCount - 1; index >= 0; index--)
            {
                Object.DestroyImmediate(screen.GetChild(index).gameObject);
            }

            foreach (QuadrantMenu old in screen.GetComponents<QuadrantMenu>()) Object.DestroyImmediate(old);
            if (screen.TryGetComponent(out Image background)) background.color = Color.clear;
            UiFactory.BuildQuadrantMainMenu(target, screen, randomizedSession: true);
            return true;
        }

        /// <summary>
        /// Swaps the contents of the difficulty screen for the current layout (the screen object itself stays, so its
        /// place among the Title screens is kept). Returns false when the half has no difficulty screen.
        /// </summary>
        public static bool RebuildDifficulty(UiView target)
        {
            if (target?.DifficultyScreen == null)
            {
                return false;
            }

            Transform screen = target.DifficultyScreen.transform;
            for (int index = screen.childCount - 1; index >= 0; index--)
            {
                Object.DestroyImmediate(screen.GetChild(index).gameObject);
            }

            foreach (MenuZigzagMotion old in screen.GetComponents<MenuZigzagMotion>()) Object.DestroyImmediate(old);
            if (screen.TryGetComponent(out Image background)) background.color = MenuTheme.Paper;
            UiFactory.BuildDifficultyContents(target, screen, randomizedSession: true);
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
        public static UiLayout BuildForPrefab(Transform owner, UiHalf half)
        {
            UiView built = UiFactory.CreateHalf(owner, half, randomizedSession: true);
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
