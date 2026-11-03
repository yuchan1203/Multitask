using System;
using System.Collections.Generic;
using System.IO;
using Multitask.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Loop search for families played by a <see cref="CatalogBot"/>. Instead of a family-specific seam rule it
    /// renders a long run in small thumbnails, picks the 7-11 second stretch whose last frame looks most like the
    /// frame before its first (and takes no damage), and hides what difference is left by cross-fading the last
    /// <see cref="FadeFrames"/> frames into the frames that lead up to the first one.
    /// </summary>
    public static partial class CatalogVideoRecorder
    {
        private const float WarmupSeconds = 3f;
        private const float BotSearchSeconds = 45f;
        private const int TuningSeeds = 6;
        private const int MinLoopFrames = 7 * FramesPerSecond;
        private const int MaxLoopFrames = 11 * FramesPerSecond;
        private const int FadeFrames = 10;
        /// <summary>A wrap this close to invisible needs no cross-fade; blending would only smear real events (an arrow hit) into the lead-in.</summary>
        private const float ExactSeamLimit = 0.05f;
        private const int ThumbWidth = 84;
        private const int ThumbHeight = 38;

        private static void RecordWithBot(CatalogBot prototype)
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scratch);
            Random.State randomState = Random.state;
            try
            {
                (int seed, int variant, int damage) = ChoosePlay(prototype);
                List<float[]> thumbs = RenderThumbnails(prototype, seed, variant, out List<int> damageAt);
                (int start, int length, float difference) = FindStretch(thumbs, damageAt);
                string frameFolder = Path.Combine(FrameRoot, prototype.FamilyId);
                WriteStretch(prototype, seed, variant, start, length, difference <= ExactSeamLimit ? 0 : FadeFrames, frameFolder);
                Debug.Log($"[CatalogVideoRecorder] {prototype.FamilyId}: seed {seed}, variant {variant} ({damage} damage in {BotSearchSeconds}s), " +
                          $"frames {start}..{start + length} ({length / (float)FramesPerSecond:0.0}s), seam difference {difference:0.00}/255, " +
                          $"damage in loop {damageAt[start + length] - damageAt[start]}");
            }
            finally
            {
                Random.state = randomState;
                if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
                EditorSceneManager.CloseScene(scratch, true);
            }
        }

        private static CatalogBot Fresh(CatalogBot prototype) => (CatalogBot)Activator.CreateInstance(prototype.GetType());

        private static Rig StartBot(CatalogBot bot, int seed, int variant, bool render)
        {
            Rig rig = BuildRig(bot.VariantPath, seed, render);
            bot.Begin(rig.Module, rig.Area, variant);
            return rig;
        }

        /// <summary>The seed and bot variant that take the least damage (the first clean one wins).</summary>
        private static (int seed, int variant, int damage) ChoosePlay(CatalogBot prototype)
        {
            float frameTime = 1f / FramesPerSecond;
            int frames = Mathf.CeilToInt(BotSearchSeconds * FramesPerSecond);
            (int seed, int variant, int damage) best = (1, 0, int.MaxValue);
            for (int seed = 1; seed <= TuningSeeds; seed++)
            for (int variant = 0; variant < prototype.Variants; variant++)
            {
                CatalogBot bot = Fresh(prototype);
                using Rig rig = StartBot(bot, seed, variant, render: false);
                for (int frame = 0; frame < frames && rig.Damage < best.damage; frame++) bot.Step(frameTime);
                if (rig.Damage < best.damage) best = (seed, variant, rig.Damage);
                if (best.damage == 0) return best;
            }

            return best;
        }

        private static List<float[]> RenderThumbnails(CatalogBot prototype, int seed, int variant, out List<int> damageAt)
        {
            float frameTime = 1f / FramesPerSecond;
            int frames = Mathf.CeilToInt(BotSearchSeconds * FramesPerSecond);
            var thumbs = new List<float[]>(frames);
            damageAt = new List<int>(frames);
            CatalogBot bot = Fresh(prototype);
            using Rig rig = StartBot(bot, seed, variant, render: true);
            RenderTexture small = RenderTexture.GetTemporary(ThumbWidth, ThumbHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var readback = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGB24, false);
            try
            {
                for (int frame = 0; frame < frames; frame++)
                {
                    bot.Step(frameTime);
                    Canvas.ForceUpdateCanvases();
                    rig.Camera.Render();
                    Graphics.Blit(rig.Texture, small);
                    RenderTexture previous = RenderTexture.active;
                    RenderTexture.active = small;
                    readback.ReadPixels(new Rect(0, 0, ThumbWidth, ThumbHeight), 0, 0);
                    RenderTexture.active = previous;
                    Color32[] pixels = readback.GetPixels32();
                    var thumb = new float[pixels.Length * 3];
                    for (int index = 0; index < pixels.Length; index++)
                    {
                        thumb[index * 3] = pixels[index].r;
                        thumb[index * 3 + 1] = pixels[index].g;
                        thumb[index * 3 + 2] = pixels[index].b;
                    }

                    thumbs.Add(thumb);
                    damageAt.Add(rig.Damage);
                }
            }
            finally
            {
                RenderTexture.ReleaseTemporary(small);
                Object.DestroyImmediate(readback);
            }

            return thumbs;
        }

        /// <summary>
        /// Start and length of the stretch to loop. Among the clean stretches (no damage) whose wrap is nearly
        /// invisible (frame start+length looks like frame start), it takes the one with the most going on, so a
        /// quiet wait between objects does not win just because nothing moves in it.
        /// </summary>
        private static (int start, int length, float difference) FindStretch(List<float[]> thumbs, List<int> damageAt)
        {
            int count = thumbs.Count;
            // activity[k]: mean change from frame k-1 to k; prefix sums give a stretch's average quickly.
            var activitySum = new double[count + 1];
            for (int frame = 1; frame < count; frame++)
            {
                float[] a = thumbs[frame - 1];
                float[] b = thumbs[frame];
                double sum = 0;
                for (int index = 0; index < a.Length; index++) sum += Mathf.Abs(a[index] - b[index]);
                activitySum[frame + 1] = activitySum[frame] + sum / a.Length;
            }

            int first = Mathf.CeilToInt(WarmupSeconds * FramesPerSecond) + FadeFrames;
            var candidates = new List<(int start, int length, float difference, double activity)>();
            (int start, int length, float score, float difference) fallback = (first, MinLoopFrames, float.MaxValue, 0f);
            const float candidateLimit = 2f;
            for (int start = first; start + MinLoopFrames < count; start++)
            {
                float[] a = thumbs[start];
                for (int length = MinLoopFrames; length <= MaxLoopFrames && start + length < count; length++)
                {
                    bool clean = damageAt[start + length] == damageAt[start];
                    float penalty = clean ? 0f : 1000f;
                    float limit = Mathf.Max(candidateLimit, fallback.score - penalty) * a.Length;
                    float[] b = thumbs[start + length];
                    float sum = 0f;
                    for (int index = 0; index < a.Length && sum < limit; index++) sum += Mathf.Abs(a[index] - b[index]);
                    float difference = sum / a.Length;
                    if (difference + penalty < fallback.score) fallback = (start, length, difference + penalty, difference);
                    if (clean && difference <= candidateLimit)
                    {
                        double activity = (activitySum[start + length] - activitySum[start + 1]) / (length - 1);
                        candidates.Add((start, length, difference, activity));
                    }
                }
            }

            if (candidates.Count == 0) return (fallback.start, fallback.length, fallback.difference);
            float best = float.MaxValue;
            foreach (var candidate in candidates) best = Mathf.Min(best, candidate.difference);
            float threshold = Mathf.Max(0.6f, best * 1.5f);
            (int start, int length, float difference, double activity) chosen = candidates[0];
            chosen.activity = double.MinValue;
            foreach (var candidate in candidates)
            {
                if (candidate.difference <= threshold && candidate.activity > chosen.activity) chosen = candidate;
            }

            return (chosen.start, chosen.length, chosen.difference);
        }

        /// <summary>Writes frames start..start+length-1, the last fadeFrames blended into the frames before start.</summary>
        private static void WriteStretch(CatalogBot prototype, int seed, int variant, int start, int length, int fadeFrames, string frameFolder)
        {
            if (Directory.Exists(frameFolder)) Directory.Delete(frameFolder, true);
            Directory.CreateDirectory(frameFolder);
            float frameTime = 1f / FramesPerSecond;
            CatalogBot bot = Fresh(prototype);
            using Rig rig = StartBot(bot, seed, variant, render: true);
            var readback = new Texture2D(CatalogVideoPlayer.Width, CatalogVideoPlayer.Height, TextureFormat.RGB24, false);
            var lead = new Color32[Mathf.Max(1, fadeFrames)][];
            try
            {
                for (int frame = 0; frame < start + length; frame++)
                {
                    bot.Step(frameTime);
                    if (frame < start - fadeFrames) continue;
                    Capture(rig, readback);
                    if (frame < start)
                    {
                        lead[frame - (start - fadeFrames)] = readback.GetPixels32();
                        continue;
                    }

                    int output = frame - start;
                    int fade = output - (length - fadeFrames);
                    if (fadeFrames > 0 && fade >= 0)
                    {
                        Color32[] pixels = readback.GetPixels32();
                        Color32[] target = lead[fade];
                        float weight = (fade + 1f) / (fadeFrames + 1f);
                        for (int index = 0; index < pixels.Length; index++) pixels[index] = Color32.Lerp(pixels[index], target[index], weight);
                        readback.SetPixels32(pixels);
                        readback.Apply();
                    }

                    File.WriteAllBytes(Path.Combine(frameFolder, $"frame_{output:0000}.png"), readback.EncodeToPNG());
                    if (output == 0) WritePoster(prototype.FamilyId, readback);
                }
            }
            finally
            {
                Object.DestroyImmediate(readback);
            }
        }
    }
}
