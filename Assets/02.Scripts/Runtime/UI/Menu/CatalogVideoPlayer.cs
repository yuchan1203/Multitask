using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Multitask.UI
{
    /// <summary>
    /// Loops a catalog family's video (StreamingAssets/Catalog/{familyId}.mp4, made with Tools/CatalogVideo) into the
    /// catalog's RawImage. The family's poster (Resources/UI/CatalogPosters/{familyId}, the video's first frame) shows
    /// until the first video frame is ready and stays when the video cannot play; a family without a poster has no
    /// video and shows its slot colour with a "coming soon" label instead. One player and one render texture are
    /// reused for every page.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CatalogVideoPlayer : MonoBehaviour
    {
        public const string Folder = "Catalog";
        public const string PosterFolder = "UI/CatalogPosters";

        /// <summary>Twice the session slot's play area (838x376 at 1080p).</summary>
        public const int Width = 1676;
        public const int Height = 752;

        private VideoPlayer player;
        private RenderTexture texture;
        private RawImage target;

        public string FamilyId { get; private set; }
        public bool HasPoster { get; private set; }
        public bool IsShowingVideo { get; private set; }

        public static string RelativePath(string familyId) => $"{Folder}/{familyId}.mp4";
        public static string Url(string familyId) => Application.streamingAssetsPath + "/" + RelativePath(familyId);

        public static Texture2D LoadPoster(string familyId)
        {
            return string.IsNullOrEmpty(familyId) ? null : Resources.Load<Texture2D>($"{PosterFolder}/{familyId}");
        }

        /// <summary>Shows <paramref name="familyId"/> in <paramref name="image"/>. Calling it again for the same page does nothing.</summary>
        public void Show(RawImage image, TMPro.TMP_Text comingSoon, string familyId, Color emptyColor)
        {
            if (image != null && image == target && familyId == FamilyId)
            {
                return;
            }

            StopPlayback();
            target = image;
            FamilyId = familyId;
            if (image == null)
            {
                return;
            }

            Texture2D poster = LoadPoster(familyId);
            HasPoster = poster != null;
            image.texture = poster;
            image.color = HasPoster ? Color.white : emptyColor;
            if (comingSoon != null) comingSoon.gameObject.SetActive(!HasPoster);
            if (!HasPoster || Application.isBatchMode || !VideoExists(familyId))
            {
                return;
            }

            EnsurePlayer();
            player.sendFrameReadyEvents = true;
            player.url = Url(familyId);
            player.Prepare();
        }

        /// <summary>Stops playback and frees the render texture (leaving the catalog).</summary>
        public void Stop()
        {
            StopPlayback();
            target = null;
            FamilyId = null;
            HasPoster = false;
            if (player != null) player.targetTexture = null;
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
                texture = null;
            }
        }

        private void StopPlayback()
        {
            if (player != null)
            {
                player.Stop();
            }

            if (IsShowingVideo && target != null && target.texture == texture)
            {
                target.texture = LoadPoster(FamilyId);
            }

            IsShowingVideo = false;
        }

        private void EnsurePlayer()
        {
            if (texture == null)
            {
                texture = new RenderTexture(Width, Height, 0) { name = "CatalogVideo" };
            }

            if (player == null)
            {
                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.isLooping = true;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.waitForFirstFrame = true;
                player.skipOnDrop = true;
                player.prepareCompleted += HandlePrepared;
                player.frameReady += HandleFrameReady;
                player.errorReceived += HandleError;
            }

            player.targetTexture = texture;
        }

        private void Update()
        {
            // The catalog lives in GuideScene; once it unloads (main menu, practice) the image is gone.
            if (FamilyId != null && target == null)
            {
                Stop();
            }
        }

        private void OnDestroy()
        {
            Stop();
        }

        private static bool VideoExists(string familyId)
        {
            // StreamingAssets is a URL on the web, so only check the file where it is on disk.
            return Application.platform == RuntimePlatform.WebGLPlayer ||
                   File.Exists(Path.Combine(Application.streamingAssetsPath, RelativePath(familyId)));
        }

        private void HandlePrepared(VideoPlayer source)
        {
            if (target != null)
            {
                source.Play();
            }
        }

        private void HandleFrameReady(VideoPlayer source, long frameIndex)
        {
            // Swap the poster for the video only once a frame is in the texture, so the page never flashes black.
            source.sendFrameReadyEvents = false;
            if (target == null)
            {
                return;
            }

            target.texture = texture;
            target.color = Color.white;
            IsShowingVideo = true;
        }

        private void HandleError(VideoPlayer source, string message)
        {
            // Keep the poster on screen.
            Debug.LogWarning($"[CatalogVideoPlayer] {FamilyId}: {message}");
        }
    }
}
