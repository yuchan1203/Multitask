using System;
using Multitask.Progress;
using UnityEngine;

namespace Multitask.Core
{
    [DisallowMultipleComponent]
    public sealed class GameSettingsService : MonoBehaviour
    {
        private const string VolumeKey = "multitask.effects-volume";
        private const string EffectsKey = "multitask.effects-enabled";
        private const string ContrastKey = "multitask.high-contrast";
        private const string FullscreenKey = "multitask.fullscreen";
        private const string ResolutionIndexKey = "multitask.resolution-index";
        private static readonly Vector2Int[] SupportedResolutions =
        {
            new(1280, 720),
            new(1920, 1080),
            new(2560, 1440)
        };

        /// <summary>
        /// 브라우저에서 <see cref="Screen.SetResolution"/>은 게임 캔버스 엘리먼트 크기를 바꿔 페이지 레이아웃과 충돌한다.
        /// 웹에서는 창/전체 화면과 해상도를 게임이 다루지 않고 브라우저에 맡긴다.
        /// </summary>
        public static bool ScreenControlsSupported => Application.platform != RuntimePlatform.WebGLPlayer;

        public float EffectsVolume { get; private set; } = 0.65f;
        public bool EffectsEnabled { get; private set; } = true;
        public bool HighContrast { get; private set; }
        public bool Fullscreen { get; private set; }
        public int ResolutionIndex { get; private set; } = 1;
        public string ResolutionLabel => $"{SupportedResolutions[ResolutionIndex].x} x {SupportedResolutions[ResolutionIndex].y}";

        public event Action Changed;

        private void Awake()
        {
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.65f));
            EffectsEnabled = PlayerPrefs.GetInt(EffectsKey, 1) != 0;
            HighContrast = PlayerPrefs.GetInt(ContrastKey, 0) != 0;
            Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionIndexKey, ClosestResolutionIndex(Screen.width, Screen.height)), 0, SupportedResolutions.Length - 1);
            Apply();
        }

        public void CopyTo(PlayerAccountState state)
        {
            if (state == null)
            {
                return;
            }

            state.effectsVolume = EffectsVolume;
            state.effectsEnabled = EffectsEnabled;
            state.highContrast = HighContrast;
            state.fullscreen = Fullscreen;
            state.resolutionIndex = ResolutionIndex;
        }

        public void ApplyFrom(PlayerAccountState state)
        {
            if (state == null)
            {
                return;
            }

            EffectsVolume = Mathf.Clamp01(state.effectsVolume);
            EffectsEnabled = state.effectsEnabled;
            HighContrast = state.highContrast;
            Fullscreen = state.fullscreen;
            ResolutionIndex = Mathf.Clamp(state.resolutionIndex, 0, SupportedResolutions.Length - 1);
            SaveAndApply();
        }

        public bool SetEffectsVolume(float value)
        {
            float next = Mathf.Clamp01(value);
            if (Mathf.Approximately(EffectsVolume, next))
            {
                return false;
            }

            EffectsVolume = next;
            SaveAndApply();
            return true;
        }

        public bool ToggleEffects()
        {
            EffectsEnabled = !EffectsEnabled;
            SaveAndApply();
            return true;
        }

        public bool ToggleHighContrast()
        {
            HighContrast = !HighContrast;
            SaveAndApply();
            return true;
        }

        public bool ToggleFullscreen()
        {
            Fullscreen = !Fullscreen;
            SaveAndApply();
            return true;
        }

        public bool CycleResolution()
        {
            ResolutionIndex = (ResolutionIndex + 1) % SupportedResolutions.Length;
            SaveAndApply();
            return true;
        }

        private void SaveAndApply()
        {
            PlayerPrefs.SetFloat(VolumeKey, EffectsVolume);
            PlayerPrefs.SetInt(EffectsKey, EffectsEnabled ? 1 : 0);
            PlayerPrefs.SetInt(ContrastKey, HighContrast ? 1 : 0);
            PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(ResolutionIndexKey, ResolutionIndex);
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }

        private void Apply()
        {
            AudioListener.volume = EffectsEnabled ? EffectsVolume : 0f;
            if (Application.isBatchMode || !ScreenControlsSupported)
            {
                return;
            }

            Vector2Int resolution = SupportedResolutions[ResolutionIndex];
            Screen.SetResolution(resolution.x, resolution.y,
                Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private static int ClosestResolutionIndex(int width, int height)
        {
            int bestIndex = 0;
            int bestDistance = int.MaxValue;
            for (int index = 0; index < SupportedResolutions.Length; index++)
            {
                Vector2Int candidate = SupportedResolutions[index];
                int distance = Mathf.Abs(candidate.x - width) + Mathf.Abs(candidate.y - height);
                if (distance >= bestDistance) continue;
                bestIndex = index;
                bestDistance = distance;
            }
            return bestIndex;
        }
    }
}
