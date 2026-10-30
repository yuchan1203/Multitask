using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Multitask.UI
{
    /// <summary>
    /// Plays the boot intro (StreamingAssets/Intro/multitask-intro.mp4, made with Tools/IntroVideo) into a RawImage.
    /// The video has no sound; the caller starts the intro music when <c>started</c> fires, and from then on the video
    /// is pulled back onto the music's clock (<c>clock</c>) whenever they drift apart, so a hitch or a late-starting
    /// audio stream never puts the beats out of step. (The player runs on its own clock: with
    /// <see cref="VideoTimeReference.ExternalTime"/> it never fires <c>started</c> while the external time sits at 0,
    /// and the music only starts on <c>started</c>, so the intro used to stall until its timeout.)
    /// The video ends on the main menu's own frame (title only), so the caller moves on as soon as it finishes and
    /// <see cref="FadeOutAndStop"/> cross-fades the held frame into the real menu. When the video cannot play
    /// (missing file, decode error, batch mode) it finishes at once with the image hidden.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroVideoPlayer : MonoBehaviour
    {
        public const string RelativePath = "Intro/multitask-intro.mp4";
        private const float StartTimeoutSeconds = 6f;
        // Playback (video and music together) starts only after this many smooth frames: loading hitches right after
        // boot would otherwise let the music run on while the picture freezes, and the video would skip the first letters.
        private const int SettleFrames = 4;
        private const float SettleFrameSeconds = 0.05f;
        private const float SettleTimeoutSeconds = 1.5f;
        // Re-seek the video when it is further than this from the music (about three frames).
        private const double MaxDriftSeconds = 0.1;

        private VideoPlayer player;
        private RenderTexture texture;
        private RawImage target;
        private Action onStarted;
        private Action onFinished;
        private Func<double> clock;
        private float preparedAt = -1f;
        private int smoothFrames;
        private float waitingSince = -1f;

        public bool IsPlaying { get; private set; }
        public bool IsFadingOut { get; private set; }
        public bool IsFinished { get; private set; } = true;
        public bool ShowsVideo => target != null && target.gameObject.activeSelf && texture != null;

        public static string Url => Application.streamingAssetsPath + "/" + RelativePath;

        /// <summary>
        /// Starts the intro. <paramref name="clock"/> returns the intro music's position in seconds (negative while it is
        /// not playing); the video follows it. Returns false when it finished immediately without a video.
        /// </summary>
        public bool Play(RawImage image, Action started, Action finished, Func<double> clock = null)
        {
            try
            {
                return PlayInternal(image, started, finished, clock);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(keepLastFrame: false);
                return false;
            }
        }

        private bool PlayInternal(RawImage image, Action started, Action finished, Func<double> musicClock)
        {
            Stop();
            clock = musicClock;
            target = image;
            onStarted = started;
            onFinished = finished;
            IsFinished = false;
            if (image == null || Application.isBatchMode || !VideoExists())
            {
                Finish(keepLastFrame: false);
                return false;
            }

            texture = new RenderTexture(1920, 1080, 0) { name = "IntroVideo" };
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
            // The music is the master clock; Update seeks the video back onto it when they drift apart.
            player.timeReference = VideoTimeReference.InternalTime;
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

        /// <summary>
        /// Intro → menu hand-off: freezes the current frame, lifts <paramref name="introScreen"/> (video only) above the
        /// screen that replaced it, fades it out, then stops. Without a visible video it just stops.
        /// </summary>
        public void FadeOutAndStop(GameObject introScreen, float seconds)
        {
            // A video skipped before its first frame must not start the intro music late.
            Detach();
            if (!ShowsVideo || introScreen == null || seconds <= 0f || !isActiveAndEnabled)
            {
                Stop();
                return;
            }

            StartCoroutine(FadeOut(introScreen, target, seconds));
        }

        private IEnumerator FadeOut(GameObject screen, RawImage image, float seconds)
        {
            IsFadingOut = true;
            if (player != null && player.isPlaying) player.Pause();
            var hidden = new List<GameObject>();
            foreach (Transform child in screen.transform)
            {
                if (child.gameObject == image.gameObject || !child.gameObject.activeSelf) continue;
                child.gameObject.SetActive(false);
                hidden.Add(child.gameObject);
            }

            int sibling = screen.transform.GetSiblingIndex();
            screen.transform.SetAsLastSibling();
            screen.SetActive(true);
            // Keep the tint (black while a skipped video had no frame yet) and fade only the alpha.
            Color tint = image.color;
            for (float elapsed = 0f; elapsed < seconds && image != null; elapsed += Time.unscaledDeltaTime)
            {
                image.color = new Color(tint.r, tint.g, tint.b, 1f - elapsed / seconds);
                yield return null;
            }

            if (screen != null)
            {
                screen.SetActive(false);
                screen.transform.SetSiblingIndex(sibling);
                foreach (GameObject child in hidden)
                {
                    if (child != null) child.SetActive(true);
                }
            }

            if (image != null) image.color = Color.white;
            IsFadingOut = false;
            Stop();
        }

        /// <summary>Stops playback and frees the render texture (leaving the intro or skipping it).</summary>
        public void Stop()
        {
            if (IsFadingOut)
            {
                StopAllCoroutines();
                IsFadingOut = false;
            }

            Detach();
            if (player != null)
            {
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
        }

        private void Detach()
        {
            if (player != null)
            {
                player.prepareCompleted -= HandlePrepared;
                player.started -= HandleStarted;
                player.loopPointReached -= HandleEnded;
                player.errorReceived -= HandleError;
            }

            waitingSince = -1f;
            preparedAt = -1f;
            onStarted = null;
            onFinished = null;
            clock = null;
        }

        private void Update()
        {
            if (preparedAt >= 0f && player != null)
            {
                Settle();
            }

            if (IsPlaying && player != null && player.isPlaying)
            {
                // Without the music (missing audio import) the video keeps its own pace.
                double music = clock?.Invoke() ?? -1d;
                if (music >= 0d && music < player.length && System.Math.Abs(player.time - music) > MaxDriftSeconds)
                {
                    player.time = music;
                }
            }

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
            preparedAt = Time.realtimeSinceStartup;
            smoothFrames = 0;
        }

        /// <summary>Starts playback once the video is ready and the frame rate has settled (see SettleFrames).</summary>
        private void Settle()
        {
            smoothFrames = Time.unscaledDeltaTime <= SettleFrameSeconds ? smoothFrames + 1 : 0;
            if (smoothFrames < SettleFrames && Time.realtimeSinceStartup - preparedAt < SettleTimeoutSeconds)
            {
                return;
            }

            preparedAt = -1f;
            player.Play();
        }

        private void HandleStarted(VideoPlayer source)
        {
            IsPlaying = true;
            waitingSince = -1f;
            if (target != null)
            {
                target.color = Color.white;
            }

            // The first frame is on screen: the music starts now and the video follows its clock from here.
            Action started = onStarted;
            onStarted = null;
            started?.Invoke();
        }

        private void HandleEnded(VideoPlayer source)
        {
            // Hold the last frame (the main menu without its labels) while it cross-fades into the real menu.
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
