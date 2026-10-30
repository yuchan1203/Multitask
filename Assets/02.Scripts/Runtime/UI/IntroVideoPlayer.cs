using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Multitask.UI
{
    /// <summary>
    /// Plays the boot intro (StreamingAssets/Intro/multitask-intro.mp4, made with Tools/IntroVideo) into a RawImage.
    /// The video has no sound; the caller starts the intro music when <c>started</c> fires so both stay in step.
    /// When the video cannot play (missing file, decode error, batch mode) it finishes at once and hides the image,
    /// which leaves the code-built intro logo screen underneath.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroVideoPlayer : MonoBehaviour
    {
        public const string RelativePath = "Intro/multitask-intro.mp4";
        private const float StartTimeoutSeconds = 6f;

        private VideoPlayer player;
        private RenderTexture texture;
        private RawImage target;
        private Action onStarted;
        private Action onFinished;
        private float waitingSince = -1f;

        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; } = true;
        public bool ShowsVideo => target != null && target.gameObject.activeSelf && texture != null;

        public static string Url => Application.streamingAssetsPath + "/" + RelativePath;

        /// <summary>True when the player should leave the intro: Esc always skips, any other input only after the video ends.</summary>
        public static bool ShouldLeave(bool finished, bool escapePressed, bool otherInputPressed)
        {
            return escapePressed || (finished && otherInputPressed);
        }

        /// <summary>Starts the intro. Returns false when it finished immediately without a video.</summary>
        public bool Play(RawImage image, Action started, Action finished)
        {
            try
            {
                return PlayInternal(image, started, finished);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(keepLastFrame: false);
                return false;
            }
        }

        private bool PlayInternal(RawImage image, Action started, Action finished)
        {
            Stop();
            target = image;
            onStarted = started;
            onFinished = finished;
            IsFinished = false;
            if (image == null || Application.isBatchMode || !VideoExists())
            {
                Finish(keepLastFrame: false);
                return false;
            }

            texture = new RenderTexture(1280, 720, 0) { name = "IntroVideo" };
            if (player == null)
            {
                player = gameObject.AddComponent<VideoPlayer>();
            }

            player.playOnAwake = false;
            player.source = VideoSource.Url;
            player.url = Url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.isLooping = false;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.prepareCompleted += HandlePrepared;
            player.started += HandleStarted;
            player.loopPointReached += HandleEnded;
            player.errorReceived += HandleError;

            // Black until the first frame arrives, so the logo screen underneath never flashes through.
            image.texture = texture;
            image.color = Color.black;
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
            waitingSince = Time.unscaledTime;
            player.Prepare();
            return true;
        }

        /// <summary>Stops playback and frees the render texture (leaving the intro or skipping it).</summary>
        public void Stop()
        {
            if (player != null)
            {
                player.prepareCompleted -= HandlePrepared;
                player.started -= HandleStarted;
                player.loopPointReached -= HandleEnded;
                player.errorReceived -= HandleError;
                player.Stop();
                player.targetTexture = null;
            }

            if (target != null)
            {
                target.texture = null;
            }

            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
                texture = null;
            }

            IsPlaying = false;
            waitingSince = -1f;
            onStarted = null;
            onFinished = null;
        }

        private void Update()
        {
            // Web browsers can block or stall media; never leave the player stuck on a black screen.
            if (waitingSince >= 0f && !IsPlaying && !IsFinished && Time.unscaledTime - waitingSince > StartTimeoutSeconds)
            {
                Debug.LogWarning("[IntroVideoPlayer] Intro video did not start in time; showing the title screen instead.");
                Finish(keepLastFrame: false);
            }
        }

        private void OnDestroy()
        {
            Stop();
        }

        private static bool VideoExists()
        {
            // StreamingAssets is a URL on the web, so only check the file where it is on disk.
            return Application.platform == RuntimePlatform.WebGLPlayer ||
                   File.Exists(Path.Combine(Application.streamingAssetsPath, RelativePath));
        }

        private void HandlePrepared(VideoPlayer source)
        {
            source.Play();
        }

        private void HandleStarted(VideoPlayer source)
        {
            IsPlaying = true;
            waitingSince = -1f;
            if (target != null)
            {
                target.color = Color.white;
            }

            Action started = onStarted;
            onStarted = null;
            started?.Invoke();
        }

        private void HandleEnded(VideoPlayer source)
        {
            // Hold the last frame (the title with "press any key") until the player leaves the intro.
            source.Pause();
            Finish(keepLastFrame: true);
        }

        private void HandleError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[IntroVideoPlayer] {message}");
            Finish(keepLastFrame: false);
        }

        private void Finish(bool keepLastFrame)
        {
            IsPlaying = false;
            IsFinished = true;
            waitingSince = -1f;
            if (!keepLastFrame && target != null)
            {
                target.gameObject.SetActive(false);
            }

            // A video that never started still owes its caller the music cue.
            Action started = onStarted;
            onStarted = null;
            started?.Invoke();
            Action finished = onFinished;
            onFinished = null;
            finished?.Invoke();
        }
    }
}
