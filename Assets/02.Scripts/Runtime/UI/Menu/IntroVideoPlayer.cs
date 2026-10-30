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
    /// <see cref="Prepare"/> loads the video and holds it before its first frame while the boot cover asks for a key;
    /// <see cref="Begin"/> starts it on that key press. The video has no sound: the caller starts the intro music when
    /// <c>started</c> fires, and the music is the one clock. When the video is more than <see cref="MaxDriftSeconds"/>
    /// off it is seeked onto the music once, and no new seek is issued until that one lands (every frame of the video
    /// is a keyframe, so a seek is cheap). Seeking every frame with the old 250-frame GOP never landed and froze the
    /// picture after any hitch. <see cref="SetPaused"/> holds the video while the window is out of focus.
    /// The video ends on the main menu's own frame (title only), so the caller moves on as soon as it finishes and
    /// <see cref="FadeOutAndStop"/> cross-fades the held frame into the real menu. When the video cannot play
    /// (missing file, decode error, batch mode) it finishes at once with the image hidden.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroVideoPlayer : MonoBehaviour
    {
        public const string RelativePath = "Intro/multitask-intro.mp4";
        // Give up on a video that does not prepare or start in this long. Each frame counts at most
        // MaxCountedFrameSeconds, so a frozen window (focus loss, loading) does not use the time up.
        private const float WaitTimeoutSeconds = 10f;
        private const float MaxCountedFrameSeconds = 0.1f;
        // Seek onto the music past this drift (a clean run stays within about 0.07 s).
        public const double MaxDriftSeconds = 0.15;
        // After a seek lands (or playback resumes), let the player settle before judging the drift again.
        public const float SeekCooldownSeconds = 0.5f;
        // Some platforms may never report a finished seek; stop waiting for it after this long.
        private const float SeekTimeoutSeconds = 1f;

        private VideoPlayer player;
        private RenderTexture texture;
        private RawImage target;
        private Action onStarted;
        private Action onFinished;
        private Func<double> clock;
        private float waited = -1f;
        private float seekPendingSince = -1f;
        private float nextSeekAt;

        /// <summary>Prepared and holding before its first frame, waiting for <see cref="Begin"/>.</summary>
        public bool IsReady { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsFadingOut { get; private set; }
        public bool IsFinished { get; private set; } = true;
        /// <summary>Seeks issued onto the music since the last <see cref="Prepare"/> (diagnostics).</summary>
        public int SeekCount { get; private set; }
        public bool ShowsVideo => target != null && target.gameObject.activeSelf && texture != null;

        public static string Url => Application.streamingAssetsPath + "/" + RelativePath;

        /// <summary>
        /// Whether to seek the video onto the music now: only past <see cref="MaxDriftSeconds"/>, never while a seek is
        /// still on its way or during the cool-down after one, and not in the last moment of the video.
        /// </summary>
        public static bool ShouldSeek(double videoTime, double musicTime, double length, bool seekPending, float now, float nextSeekAt)
        {
            return !seekPending && now >= nextSeekAt && musicTime >= 0d && musicTime < length - MaxDriftSeconds &&
                   Math.Abs(videoTime - musicTime) > MaxDriftSeconds;
        }

        /// <summary>
        /// Loads the intro and holds it before its first frame (<see cref="IsReady"/>). <paramref name="musicClock"/>
        /// returns the intro music's position in seconds (negative while it is not playing). Returns false when it
        /// finished immediately without a video.
        /// </summary>
        public bool Prepare(RawImage image, Func<double> musicClock, Action finished)
        {
            try
            {
                return PrepareInternal(image, musicClock, finished);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(keepLastFrame: false);
                return false;
            }
        }

        private bool PrepareInternal(RawImage image, Func<double> musicClock, Action finished)
        {
            Stop();
            clock = musicClock;
            target = image;
            onFinished = finished;
            IsFinished = false;
            SeekCount = 0;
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
            player.timeReference = VideoTimeReference.InternalTime;
            player.prepareCompleted += HandlePrepared;
            player.started += HandleStarted;
            player.loopPointReached += HandleEnded;
            player.errorReceived += HandleError;
            player.seekCompleted += HandleSeekCompleted;

            // Black until the first frame arrives.
            image.texture = texture;
            image.color = Color.black;
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
            waited = 0f;
            player.Prepare();
            return true;
        }

        /// <summary>Starts the prepared intro. <paramref name="started"/> runs when its first frame is on screen.</summary>
        public void Begin(Action started)
        {
            if (!IsReady || player == null)
            {
                return;
            }

            IsReady = false;
            onStarted = started;
            waited = 0f;
            player.Play();
        }

        /// <summary>Holds the playing video (window out of focus) and carries on from the same frame afterwards.</summary>
        public void SetPaused(bool paused)
        {
            if (!IsPlaying || player == null || paused == IsPaused)
            {
                return;
            }

            IsPaused = paused;
            if (paused)
            {
                player.Pause();
            }
            else
            {
                nextSeekAt = Time.unscaledTime + SeekCooldownSeconds;
                player.Play();
            }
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

            IsReady = false;
            IsPlaying = false;
            IsPaused = false;
        }

        private void Detach()
        {
            if (player != null)
            {
                player.prepareCompleted -= HandlePrepared;
                player.started -= HandleStarted;
                player.loopPointReached -= HandleEnded;
                player.errorReceived -= HandleError;
                player.seekCompleted -= HandleSeekCompleted;
            }

            waited = -1f;
            seekPendingSince = -1f;
            onStarted = null;
            onFinished = null;
            clock = null;
        }

        private void Update()
        {
            // Web browsers can block or stall media; never leave the player stuck on a black screen.
            if (waited >= 0f && !IsReady)
            {
                waited += Mathf.Min(Time.unscaledDeltaTime, MaxCountedFrameSeconds);
                if (waited > WaitTimeoutSeconds)
                {
                    Debug.LogWarning("[IntroVideoPlayer] Intro video did not prepare or start in time; showing the main menu instead.");
                    Finish(keepLastFrame: false);
                    return;
                }
            }

            if (seekPendingSince >= 0f && Time.unscaledTime - seekPendingSince > SeekTimeoutSeconds)
            {
                seekPendingSince = -1f;
            }

            if (!IsPlaying || IsPaused || player == null || !player.isPlaying)
            {
                return;
            }

            // Without the music (missing audio import) the video keeps its own pace.
            double music = clock?.Invoke() ?? -1d;
            if (ShouldSeek(player.time, music, player.length, seekPendingSince >= 0f, Time.unscaledTime, nextSeekAt))
            {
                seekPendingSince = Time.unscaledTime;
                SeekCount++;
                player.time = music;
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
            waited = -1f;
            IsReady = true;
        }

        private void HandleStarted(VideoPlayer source)
        {
            // Also fires again when playback resumes after a seek or a pause.
            if (IsPlaying)
            {
                return;
            }

            IsPlaying = true;
            waited = -1f;
            nextSeekAt = Time.unscaledTime + SeekCooldownSeconds;
            if (target != null)
            {
                target.color = Color.white;
            }

            // The first frame is on screen: the music starts now and the video follows its clock from here.
            Action started = onStarted;
            onStarted = null;
            started?.Invoke();
        }

        private void HandleSeekCompleted(VideoPlayer source)
        {
            seekPendingSince = -1f;
            nextSeekAt = Time.unscaledTime + SeekCooldownSeconds;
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
            IsReady = false;
            IsPlaying = false;
            IsPaused = false;
            IsFinished = true;
            waited = -1f;
            if (!keepLastFrame && target != null)
            {
                target.gameObject.SetActive(false);
            }

            // A video that started late or failed after Begin still owes its caller the music cue.
            Action started = onStarted;
            onStarted = null;
            started?.Invoke();
            Action finished = onFinished;
            onFinished = null;
            finished?.Invoke();
        }
    }
}
