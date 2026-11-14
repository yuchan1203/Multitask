using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Multitask.Compatibility;
using Multitask.Data;
using Multitask.Events;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Pooling;
using Multitask.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Records a catalog loop (GAME_DESIGN_SPEC §6.3): runs the real minigame module and world stage prefab with an
    /// automatic player, finds a stretch whose last frame leads straight back into its first, and writes that stretch
    /// as PNG frames plus the catalog poster. <c>Tools/CatalogVideo/encode_catalog_video.py</c> turns the frames into
    /// StreamingAssets/Catalog/{familyId}.mp4.
    /// Batch: -executeMethod Multitask.EditorTools.CatalogVideoRecorder.RecordCatch
    /// </summary>
    public static partial class CatalogVideoRecorder
    {
        public const string FrameRoot = "ValidationArtifacts/CatalogVideo";
        public const string PosterFolder = "Assets/Resources/UI/CatalogPosters";
        public const int FramesPerSecond = 30;

        private const string SpriteLibraryPath = "Assets/07.Datas/Visuals/SpriteLibrary.asset";
        private const string ViewSetPath = "Assets/07.Datas/Visuals/MinigameViews.asset";
        private const string PalettePath = "Assets/07.Datas/Visuals/MinigameThemePalette.asset";
        private const int UiLayer = 5;
        private const int SeedsToTry = 200;
        private const float MaxSeamOffsetPixels = 1f;

        /// <summary>One family's automatic player and where its loop may be cut.</summary>
        private interface ILoopScript
        {
            string FamilyId { get; }
            string VariantPath { get; }

            /// <summary>Number of cut points (spawns) the loop spans.</summary>
            int LoopLength { get; }

            /// <summary>Upper bound on simulated time while searching a seed.</summary>
            float SearchSeconds { get; }

            /// <summary>Advances one frame. Returns true when this frame is a cut point.</summary>
            bool Step(IMinigameModule module, float deltaTime);

            /// <summary>What must match on both sides of the seam (e.g. the player's position and speed).</summary>
            Vector2 SeamState(IMinigameModule module);

            /// <summary>Whether the stretch shows enough play (states at its cut points, first to last).</summary>
            bool ShowsEnough(IReadOnlyList<Vector2> cutStates);
        }

        /// <summary>
        /// Catch (arrow, falling food): the bowl moves under each item and then rests where it caught it.
        /// A cut point is the frame an item spawns (above the masked play area, so not yet visible).
        /// </summary>
        private sealed class CatchLoop : ILoopScript
        {
            private float previousX;
            private bool hasPrevious;

            public string FamilyId => "catch";
            public string VariantPath => "Assets/07.Datas/Variants/catch-arrow.asset";
            public int LoopLength => 3;
            public float SearchSeconds => 150f;

            public bool Step(IMinigameModule module, float deltaTime)
            {
                var catchModule = (CatchMinigameModule)module;
                float x = catchModule.CatcherPosition.x;
                float velocity = hasPrevious ? x - previousX : 0f;
                float target = catchModule.TryGetFirstItemPosition(out Vector2 item) ? item.x : x;
                float axis = Mathf.Clamp((target - x - 4f * velocity) / 30f, -1f, 1f);
                int before = catchModule.ActiveItemCount;
                previousX = x;
                hasPrevious = true;
                catchModule.TickGame(deltaTime, axis);
                return catchModule.ActiveItemCount > before;
            }

            public Vector2 SeamState(IMinigameModule module)
            {
                var catchModule = (CatchMinigameModule)module;
                float x = catchModule.CatcherPosition.x;
                return new Vector2(x, hasPrevious ? x - previousX : 0f);
            }

            /// <summary>The bowl crosses most of the play area and the seam is not pinned against a wall.</summary>
            public bool ShowsEnough(IReadOnlyList<Vector2> cutStates)
            {
                float minimum = float.MaxValue;
                float maximum = float.MinValue;
                foreach (Vector2 state in cutStates)
                {
                    minimum = Mathf.Min(minimum, state.x);
                    maximum = Mathf.Max(maximum, state.x);
                }

                return maximum - minimum >= 300f && Mathf.Abs(cutStates[0].x) <= 250f;
            }
        }

        private sealed class Rig : IDisposable
        {
            public Camera Camera;
            public RenderTexture Texture;
            public RectTransform Area;
            /// <summary>The world stage host under the play area; its camera draws the stage into the texture the area shows.</summary>
            public WorldStageHost Host;
            public IMinigameModule Module;
            public int Damage;
            private readonly List<Object> owned = new();

            public void Own(Object value) => owned.Add(value);

            public void Dispose()
            {
                if (Camera != null) Camera.targetTexture = null;
                for (int index = owned.Count - 1; index >= 0; index--)
                {
                    if (owned[index] != null) Object.DestroyImmediate(owned[index]);
                }

                if (Texture != null)
                {
                    Texture.Release();
                    Object.DestroyImmediate(Texture);
                }
            }
        }

        [MenuItem("Multitask/Catalog/Record Catch Loop Frames")]
        public static void RecordCatch() => Record(new CatchLoop());

        /// <summary>Every family except catch (which has its own exact seam, above), one after another.</summary>
        [MenuItem("Multitask/Catalog/Record Other Loop Frames")]
        public static void RecordOthers()
        {
            foreach (CatalogBot bot in AllBots()) RecordWithBot(bot);
        }

        internal static IEnumerable<CatalogBot> AllBots()
        {
            yield return new DodgeBot();
            yield return new ClickBot();
            yield return new ShootBot();
            yield return new LaneBot();
            yield return new BalanceBot();
            yield return new JumpBot();
            yield return new ArcheryBot();
            yield return new FlightBot();
            yield return new EnterBot();
            yield return new GridBot();
        }

        /// <summary>Batch: -executeMethod ...RecordFamily -catalogFamily dodge</summary>
        public static void RecordFamily()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-catalogFamily");
            string familyId = index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : string.Empty;
            RecordFamily(familyId);
        }

        public static void RecordFamily(string familyId)
        {
            if (familyId == "catch")
            {
                RecordCatch();
                return;
            }

            foreach (CatalogBot bot in AllBots())
            {
                if (bot.FamilyId == familyId)
                {
                    RecordWithBot(bot);
                    return;
                }
            }

            throw new ArgumentException($"[CatalogVideoRecorder] No catalog bot for '{familyId}'.");
        }

        private static void Record(ILoopScript script)
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scratch);
            Random.State randomState = Random.state;
            try
            {
                if (!FindLoop(script, out int seed, out int startCut, out float seam))
                {
                    throw new InvalidOperationException($"[CatalogVideoRecorder] No seamless {script.FamilyId} loop in {SeedsToTry} seeds.");
                }

                string frameFolder = Path.Combine(FrameRoot, script.FamilyId);
                int frames = RenderLoop(Activator.CreateInstance(script.GetType()) as ILoopScript, seed, startCut, frameFolder);
                Debug.Log($"[CatalogVideoRecorder] {script.FamilyId}: seed {seed}, cuts {startCut}..{startCut + script.LoopLength}, " +
                          $"seam offset {seam:0.00}px, {frames} frames in {frameFolder}");
            }
            finally
            {
                Random.state = randomState;
                if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
                EditorSceneManager.CloseScene(scratch, true);
            }
        }

        /// <summary>Simulates seeds (without drawing) until one has a stretch of cut points that loops seamlessly.</summary>
        private static bool FindLoop(ILoopScript prototype, out int seed, out int startCut, out float seam)
        {
            float frameTime = 1f / FramesPerSecond;
            for (seed = 1; seed <= SeedsToTry; seed++)
            {
                ILoopScript script = Activator.CreateInstance(prototype.GetType()) as ILoopScript;
                using Rig rig = BuildRig(script.VariantPath, seed, render: false);
                var cuts = new List<(Vector2 state, int damage)>();
                int maxFrames = Mathf.CeilToInt(script.SearchSeconds * FramesPerSecond);
                for (int frame = 0; frame < maxFrames; frame++)
                {
                    if (script.Step(rig.Module, frameTime)) cuts.Add((script.SeamState(rig.Module), rig.Damage));
                }

                // Skip the first cut: the bowl still starts from the centre, unlike every later one.
                for (startCut = 1; startCut + script.LoopLength < cuts.Count; startCut++)
                {
                    (Vector2 first, int firstDamage) = cuts[startCut];
                    (Vector2 last, int lastDamage) = cuts[startCut + script.LoopLength];
                    seam = Mathf.Abs(first.x - last.x);
                    bool resting = Mathf.Abs(first.y) < 0.01f && Mathf.Abs(last.y) < 0.01f;
                    var window = new List<Vector2>();
                    for (int cut = startCut; cut <= startCut + script.LoopLength; cut++) window.Add(cuts[cut].state);
                    if (seam <= MaxSeamOffsetPixels && resting && firstDamage == lastDamage && script.ShowsEnough(window))
                    {
                        return true;
                    }
                }
            }

            seed = 0;
            startCut = 0;
            seam = 0f;
            return false;
        }

        private static int RenderLoop(ILoopScript script, int seed, int startCut, string frameFolder)
        {
            if (Directory.Exists(frameFolder)) Directory.Delete(frameFolder, true);
            Directory.CreateDirectory(frameFolder);
            float frameTime = 1f / FramesPerSecond;
            using Rig rig = BuildRig(script.VariantPath, seed, render: true);
            var readback = new Texture2D(CatalogVideoPlayer.Width, CatalogVideoPlayer.Height, TextureFormat.RGB24, false);
            try
            {
                int cut = -1;
                int written = 0;
                while (cut < startCut + script.LoopLength)
                {
                    if (script.Step(rig.Module, frameTime)) cut++;
                    if (cut < startCut || cut >= startCut + script.LoopLength) continue;
                    byte[] png = Capture(rig, readback);
                    File.WriteAllBytes(Path.Combine(frameFolder, $"frame_{written:0000}.png"), png);
                    if (written == 0) WritePoster(script.FamilyId, readback);
                    written++;
                }

                return written;
            }
            finally
            {
                Object.DestroyImmediate(readback);
            }
        }

        private static byte[] Capture(Rig rig, Texture2D readback)
        {
            RenderRig(rig);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rig.Texture;
            readback.ReadPixels(new Rect(0, 0, readback.width, readback.height), 0, 0);
            readback.Apply();
            RenderTexture.active = previous;
            return readback.EncodeToPNG();
        }

        /// <summary>
        /// Draws one frame: the stage camera into the host's texture first (a run does this every frame by itself; the
        /// editor does not), then the UI camera that shows that texture in the play area.
        /// </summary>
        private static void RenderRig(Rig rig)
        {
            Canvas.ForceUpdateCanvases();
            if (rig.Host != null && rig.Host.StageCamera != null)
            {
                rig.Host.Refresh();
                rig.Host.StageCamera.Render();
            }

            rig.Camera.Render();
        }

        /// <summary>The loop's first frame at half size, shown while the video loads or when it cannot play.</summary>
        private static void WritePoster(string familyId, Texture2D frame)
        {
            int width = frame.width / 2;
            int height = frame.height / 2;
            RenderTexture scaled = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(frame, scaled);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = scaled;
            var poster = new Texture2D(width, height, TextureFormat.RGB24, false);
            poster.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            poster.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(scaled);
            Directory.CreateDirectory(PosterFolder);
            string path = $"{PosterFolder}/{familyId}.png";
            File.WriteAllBytes(path, poster.EncodeToPNG());
            Object.DestroyImmediate(poster);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// A play area the size of a session slot's (838x376) drawn at twice that resolution, with the family's slot
        /// colour, stage prefab and module, exactly as a run builds them.
        /// </summary>
        private static Rig BuildRig(string variantPath, int seed, bool render)
        {
            var rig = new Rig();
            var definition = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(variantPath);
            var sprites = AssetDatabase.LoadAssetAtPath<GameSpriteLibrary>(SpriteLibraryPath);
            var views = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(ViewSetPath);
            var palette = AssetDatabase.LoadAssetAtPath<MinigameThemePalette>(PalettePath);
            if (definition == null || sprites == null || views == null || palette == null)
            {
                throw new FileNotFoundException("[CatalogVideoRecorder] Missing variant, sprite library, view set or palette asset.");
            }

            Color theme = palette.ColorFor(definition.ModuleKind);
            rig.Texture = new RenderTexture(CatalogVideoPlayer.Width, CatalogVideoPlayer.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cameraObject = new GameObject("CatalogRecorderCamera", typeof(Camera));
            rig.Own(cameraObject);
            rig.Camera = cameraObject.GetComponent<Camera>();
            rig.Camera.enabled = false;
            rig.Camera.orthographic = true;
            // A screen-space-camera canvas is scaled to the camera's view; this size gives it the same scale (the video
            // width over the slot width) a run's overlay canvas has, so the world stage texture is drawn at full size.
            rig.Camera.orthographicSize = CatalogVideoPlayer.Height * 0.5f;
            rig.Camera.clearFlags = CameraClearFlags.SolidColor;
            rig.Camera.backgroundColor = theme;
            rig.Camera.cullingMask = 1 << UiLayer;
            rig.Camera.targetTexture = rig.Texture;

            var canvasObject = new GameObject("CatalogRecorderCanvas", typeof(RectTransform), typeof(Canvas));
            rig.Own(canvasObject);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = rig.Camera;
            canvas.planeDistance = 1f;
            canvas.scaleFactor = (float)CatalogVideoPlayer.Width / 838f;

            var areaObject = new GameObject("PlayArea", typeof(RectTransform), typeof(Image));
            var area = (RectTransform)areaObject.transform;
            area.SetParent(canvasObject.transform, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            areaObject.GetComponent<Image>().color = theme;
            areaObject.GetComponent<Image>().raycastTarget = false;
            rig.Area = area;

            var poolObject = new GameObject("CatalogRecorderPool", typeof(PoolService));
            rig.Own(poolObject);
            var factory = new MinigameModuleFactory(sprites, null,
                ControllerSprite("dodgePlayerSprite"), ControllerSprite("dodgeProjectileSprite"), ControllerSprite("dodgeHeavySprite"),
                ControllerSprite("clickButtonSprite"), ControllerSprite("laneBoardSprite"), ControllerSprite("laneHazardSprite"),
                ControllerSprite("gridPlayerSprite"), ControllerSprite("gridHazardSprite"), ControllerSprite("flightPlayerSprite"),
                ControllerSprite("flightObstacleSprite"), ControllerSprite("jumpPlayerSprite"), ControllerSprite("jumpObstacleSprite"), views);
            Canvas.ForceUpdateCanvases();
            Random.InitState(seed);
            rig.Module = factory.Create(0, area, definition);
            SetLayer(canvasObject.transform, UiLayer);
            rig.Host = area.GetComponentInChildren<WorldStageHost>(true);
            rig.Module.Initialize(new MinigameContext(0, null, null, new GameEventBus(), new ScratchCoordinateAdapter(),
                poolObject.GetComponent<PoolService>(), _ => rig.Damage++));
            rig.Module.StartGame();
            if (!render) rig.Camera.targetTexture = null;
            return rig;
        }

        /// <summary>
        /// A sprite the BootScene GameController hands the module factory (read from the scene file, so the recorder
        /// builds modules exactly like a run without opening BootScene).
        /// </summary>
        private static Sprite ControllerSprite(string field)
        {
            controllerSceneText ??= File.ReadAllText(GameController.BootScenePath);
            Match match = Regex.Match(controllerSceneText, $@"^\s+{field}: {{fileID: -?\d+, guid: ([0-9a-f]{{32}})", RegexOptions.Multiline);
            return match.Success ? AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(match.Groups[1].Value)) : null;
        }

        private static string controllerSceneText;

        private static void SetLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayer(child, layer);
        }
    }
}
